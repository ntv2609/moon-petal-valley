using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;
using MoonpetalValley.Data;
using MoonpetalValley.Farming;
using MoonpetalValley.Inventory;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;
using MoonpetalValley.UI;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// LocalAiPlaytestBridge v3 — Tang "Tay Chan" 60 FPS cua kien truc Brain + Hands:
    /// - Tim duong A* 2D (AiPathfinder2D) di vong qua tuong, cua, hang rao, cau khong ket goc.
    /// - Macro Skills nhu nguoi choi that:
    ///   * walk_to_and_interact (di A* toi NPC/vat the va bam [E])
    ///   * clear_resource_node (tu doi Cuoc/Riu, di A* toi co/da/canh kho va don sach)
    ///   * farm_cycle (tu cuoc dat, gieo hat, tuoi nuoc, thu hoach)
    ///   * fight_nearby_enemies (cam Liem manh nhat, combo 3 don, ne don, tu uong thuoc <42% HP,
    ///     tu xoay Guong Da & nap Diem Cong Huong Boss Ch5)
    ///   * skip_or_advance_dialogue (xu ly Intro, thoai & chon nhanh lua chon)
    ///   * save_load_check (kiem tra tinh toan ven Save -> Load)
    /// </summary>
    public class LocalAiPlaytestBridge : MonoBehaviour
    {
        public const int Port = 17777;
        private static LocalAiPlaytestBridge _instance;

        private HttpListener _listener;
        private Thread _listenerThread;
        private volatile bool _running;

        private readonly ConcurrentQueue<Action> _mainThreadQueue = new ConcurrentQueue<Action>();
        private readonly List<string> _recentErrors = new List<string>();
        private readonly object _errorLock = new object();

        // Active Macro Skill Execution
        private Coroutine _activeSkillRoutine;
        private bool _isBusy;
        private string _activeSkillName = "";
        private string _lastSkillResult = "ready";
        private bool _lastSkillUnreachable;
        private bool _lastSkillStuck;
        private string _lastBlockedBy = "";

        private byte[] _latestJpgBytes;
        private bool _captureRequested;
        private readonly ManualResetEventSlim _captureDoneEvent = new ManualResetEventSlim(false);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (_instance != null) return;
            GameObject go = new GameObject("LocalAiPlaytestBridge");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LocalAiPlaytestBridge>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            Application.runInBackground = true;
            Application.logMessageReceived += OnUnityLog;
            StartHttpServer();
        }

        private void OnDestroy()
        {
            GameInputReader.ClearAiMoveOverride();
            Application.logMessageReceived -= OnUnityLog;
            StopHttpServer();
            if (_instance == this) _instance = null;
        }

        private void OnApplicationQuit()
        {
            StopHttpServer();
        }

        private void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                lock (_errorLock)
                {
                    if (_recentErrors.Count < 30)
                    {
                        string firstLine = string.IsNullOrEmpty(stackTrace) ? "" : stackTrace.Split('\n')[0].Trim();
                        _recentErrors.Add("[" + type + "] " + condition + (string.IsNullOrEmpty(firstLine) ? "" : " @ " + firstLine));
                    }
                }
            }
        }

        private void StartHttpServer()
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add("http://127.0.0.1:" + Port + "/");
                _listener.Start();
                _running = true;
                _listenerThread = new Thread(ListenLoop) { IsBackground = true };
                _listenerThread.Start();
                Debug.Log("[LocalAiBridge] v3 (Brain+Hands A* & Macro Skills) san sang tai http://127.0.0.1:" + Port + "/");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LocalAiBridge] Khong the mo cong " + Port + ": " + ex.Message);
            }
        }

        private void StopHttpServer()
        {
            _running = false;
            try { if (_listener != null && _listener.IsListening) _listener.Stop(); } catch { }
            try { if (_listener != null) _listener.Close(); } catch { }
            _listener = null;
        }

        private void Update()
        {
            while (_mainThreadQueue.TryDequeue(out Action act))
            {
                try { act(); } catch (Exception ex) { Debug.LogError("[LocalAiBridge] Action error: " + ex.Message); }
            }

            if (_captureRequested)
            {
                _captureRequested = false;
                StartCoroutine(CaptureFrameRoutine());
            }
        }

        private IEnumerator CaptureFrameRoutine()
        {
            yield return new WaitForEndOfFrame();
            if (!Application.isPlaying)
            {
                _captureDoneEvent.Set();
                yield break;
            }
            Texture2D raw = null;
            Texture2D resized = null;
            RenderTexture rt = null;
            try
            {
                raw = ScreenCapture.CaptureScreenshotAsTexture();
                if (raw != null)
                {
                    int targetW = Mathf.Min(960, raw.width);
                    int targetH = Mathf.RoundToInt(raw.height * (targetW / (float)raw.width));
                    rt = RenderTexture.GetTemporary(targetW, targetH, 0, RenderTextureFormat.ARGB32);
                    Graphics.Blit(raw, rt);
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    resized = new Texture2D(targetW, targetH, TextureFormat.RGB24, false);
                    resized.ReadPixels(new Rect(0, 0, targetW, targetH), 0, 0);
                    resized.Apply();
                    RenderTexture.active = prev;
                    _latestJpgBytes = resized.EncodeToJPG(80);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LocalAiBridge] Capture error: " + ex.Message);
            }
            finally
            {
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (resized != null) Destroy(resized);
                if (raw != null) Destroy(raw);
                _captureDoneEvent.Set();
            }
        }

        private void ListenLoop()
        {
            while (_running && _listener != null && _listener.IsListening)
            {
                try
                {
                    HttpListenerContext ctx = _listener.GetContext();
                    HandleRequest(ctx);
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private void HandleRequest(HttpListenerContext ctx)
        {
            string path = ctx.Request.Url != null ? ctx.Request.Url.AbsolutePath : "/";
            try
            {
                if (path == "/health")
                {
                    string scene = RunOnMainThread(() =>
                    {
                        Application.runInBackground = true;
                        return SceneManager.GetActiveScene().name;
                    }, 5000);
                    WriteJson(ctx, "{\"ok\":true,\"version\":\"v3\",\"scene\":" + JsonStr(scene) + "}");
                }
                else if (path == "/state")
                {
                    string json = RunOnMainThread(BuildStateJson, 5000);
                    WriteJson(ctx, json);
                }
                else if (path == "/screenshot")
                {
                    _captureDoneEvent.Reset();
                    _captureRequested = true;
                    _captureDoneEvent.Wait(5000);
                    byte[] bytes = _latestJpgBytes;
                    if (bytes == null || bytes.Length == 0)
                    {
                        ctx.Response.StatusCode = 503;
                        WriteJson(ctx, "{\"error\":\"screenshot_unavailable\"}");
                    }
                    else
                    {
                        ctx.Response.ContentType = "image/jpeg";
                        ctx.Response.ContentLength64 = bytes.Length;
                        ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                        ctx.Response.OutputStream.Close();
                    }
                }
                else if (path == "/action" && ctx.Request.HttpMethod == "POST")
                {
                    string body = "";
                    using (StreamReader sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        body = sr.ReadToEnd();
                    }
                    string resultJson = RunOnMainThread(() => ExecuteActionJson(body), 5000);
                    WriteJson(ctx, resultJson);
                }
                else
                {
                    ctx.Response.StatusCode = 404;
                    WriteJson(ctx, "{\"error\":\"not_found\"}");
                }
            }
            catch (Exception ex)
            {
                try
                {
                    ctx.Response.StatusCode = 500;
                    WriteJson(ctx, "{\"error\":" + JsonStr(ex.Message) + "}");
                }
                catch { }
            }
        }

        private T RunOnMainThread<T>(Func<T> func, int timeoutMs)
        {
            T result = default(T);
            Exception captured = null;
            using (ManualResetEventSlim done = new ManualResetEventSlim(false))
            {
                _mainThreadQueue.Enqueue(() =>
                {
                    try { result = func(); }
                    catch (Exception ex) { captured = ex; }
                    finally { done.Set(); }
                });
                if (!done.Wait(timeoutMs))
                    throw new TimeoutException("Main thread timeout");
            }
            if (captured != null) throw captured;
            return result;
        }

        // =========================================================================
        // TELEMETRY BUILDER
        // =========================================================================
        private string BuildStateJson()
        {
            StringBuilder sb = new StringBuilder(6144);
            string sceneName = SceneManager.GetActiveScene().name;
            string gameState = (GameRoot.Instance != null && GameRoot.Instance.State != null)
                ? GameRoot.Instance.State.CurrentState.ToString() : "Unknown";
            int day = (GameRoot.Instance != null && GameRoot.Instance.Time != null) ? GameRoot.Instance.Time.CurrentDay : 0;
            string clock = (GameRoot.Instance != null && GameRoot.Instance.Time != null) ? GameRoot.Instance.Time.GetFormattedClockString() : "";
            string objective = (GameRoot.Instance != null && GameRoot.Instance.Quests != null) ? GameRoot.Instance.Quests.CurrentObjectiveSummary : "";
            bool dlgActive = GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive;

            DialogueUIView dlgUi = UnityEngine.Object.FindAnyObjectByType<DialogueUIView>(FindObjectsInactive.Include);
            bool choicesShowing = dlgUi != null && dlgUi.IsShowingChoices;

            IntroCutsceneManager intro = UnityEngine.Object.FindAnyObjectByType<IntroCutsceneManager>();
            bool introPlaying = intro != null && intro.IsPlaying;

            int hp = (GameRoot.Instance != null && GameRoot.Instance.Stats != null) ? GameRoot.Instance.Stats.CurrentLightHP : 0;
            int maxHp = (GameRoot.Instance != null && GameRoot.Instance.Stats != null) ? GameRoot.Instance.Stats.MaxLightHP : 100;
            int sta = (GameRoot.Instance != null && GameRoot.Instance.Stats != null) ? GameRoot.Instance.Stats.CurrentStamina : 0;
            int maxSta = (GameRoot.Instance != null && GameRoot.Instance.Stats != null) ? GameRoot.Instance.Stats.EffectiveMaxStamina : 100;

            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            Vector2 pPos = player != null ? (Vector2)player.transform.position : Vector2.zero;

            string ch4Phase = Chapter4StateManager.Instance != null ? Chapter4StateManager.Instance.Phase.ToString() : "";
            string ch5Phase = Chapter5StateManager.Instance != null ? Chapter5StateManager.Instance.Phase.ToString() : "";
            string bossState = Ch5MistWardenController.Instance != null ? Ch5MistWardenController.Instance.CombatState.ToString() : "";

            sb.Append("{");
            sb.Append("\"scene\":").Append(JsonStr(sceneName)).Append(",");
            sb.Append("\"gameState\":").Append(JsonStr(gameState)).Append(",");
            sb.Append("\"day\":").Append(day).Append(",");
            sb.Append("\"clock\":").Append(JsonStr(clock)).Append(",");
            sb.Append("\"objective\":").Append(JsonStr(objective)).Append(",");
            sb.Append("\"isDialogueActive\":").Append(dlgActive ? "true" : "false").Append(",");
            sb.Append("\"dialogueChoicesShowing\":").Append(choicesShowing ? "true" : "false").Append(",");
            sb.Append("\"isIntroPlaying\":").Append(introPlaying ? "true" : "false").Append(",");
            sb.Append("\"hp\":").Append(hp).Append(",\"maxHp\":").Append(maxHp).Append(",");
            sb.Append("\"stamina\":").Append(sta).Append(",\"maxStamina\":").Append(maxSta).Append(",");
            sb.Append("\"playerPos\":{\"x\":").Append(pPos.x.ToString("F2")).Append(",\"y\":").Append(pPos.y.ToString("F2")).Append("},");
            sb.Append("\"ch4Phase\":").Append(JsonStr(ch4Phase)).Append(",");
            sb.Append("\"ch5Phase\":").Append(JsonStr(ch5Phase)).Append(",");
            sb.Append("\"bossState\":").Append(JsonStr(bossState)).Append(",");
            sb.Append("\"isBusy\":").Append(_isBusy ? "true" : "false").Append(",");
            sb.Append("\"activeSkill\":").Append(JsonStr(_activeSkillName)).Append(",");
            sb.Append("\"lastSkillResult\":").Append(JsonStr(_lastSkillResult)).Append(",");
            sb.Append("\"lastSkillUnreachable\":").Append(_lastSkillUnreachable ? "true" : "false").Append(",");
            sb.Append("\"lastSkillStuck\":").Append(_lastSkillStuck ? "true" : "false").Append(",");
            sb.Append("\"lastBlockedBy\":").Append(JsonStr(_lastBlockedBy)).Append(",");

            // Inventory summary
            sb.Append("\"inventory\":[");
            if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
            {
                InventoryManager inv = GameRoot.Instance.Inventory;
                int addedInv = 0;
                for (int i = 0; i < InventoryManager.TotalSlots && addedInv < 20; i++)
                {
                    InventorySlot slot = inv.GetSlot(i);
                    if (slot == null || slot.IsEmpty || slot.item == null) continue;
                    if (addedInv > 0) sb.Append(",");
                    sb.Append(JsonStr(slot.item.itemID + "x" + slot.amount));
                    addedInv++;
                }
            }
            sb.Append("],");

            // Active Interactables (top 20 sorted by distance)
            MonoBehaviour[] allMbs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            List<IInteractable> nearInter = new List<IInteractable>();
            for (int i = 0; i < allMbs.Length; i++)
            {
                IInteractable it = allMbs[i] as IInteractable;
                if (it == null || !it.CanInteract) continue;
                float d = Vector2.Distance(pPos, it.InteractionWorldPosition);
                if (d <= 150f) nearInter.Add(it);
            }
            nearInter.Sort((a, b) => Vector2.Distance(pPos, a.InteractionWorldPosition).CompareTo(Vector2.Distance(pPos, b.InteractionWorldPosition)));

            bool relayActive = LanternRelayManager.Instance != null && LanternRelayManager.Instance.IsRelayActive;
            bool marketActive = MoonpetalValley.Chapter3.NightMarketServiceManager.Instance != null &&
                                MoonpetalValley.Chapter3.NightMarketServiceManager.Instance.isActiveAndEnabled &&
                                MoonpetalValley.Chapter3.NightMarketServiceManager.Instance.OrdersServed >= 0 &&
                                GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                                GameRoot.Instance.Flags.HasFlag("flag_ch3_stalls_built_day3") &&
                                !GameRoot.Instance.Flags.HasFlag("flag_ch3_market_done");
            RiverBridgeController bridgeCtrl = UnityEngine.Object.FindAnyObjectByType<RiverBridgeController>();
            sb.Append("\"relayActive\":").Append(relayActive ? "true" : "false").Append(",");
            sb.Append("\"marketActive\":").Append(marketActive ? "true" : "false").Append(",");
            if (bridgeCtrl != null)
            {
                Vector2 bp = bridgeCtrl.transform.position;
                sb.Append("\"bridgePos\":{\"x\":").Append(bp.x.ToString("F2")).Append(",\"y\":").Append(bp.y.ToString("F2")).Append("},");
            }

            sb.Append("\"nearbyInteractables\":[");
            int interCount = Mathf.Min(nearInter.Count, 60);
            for (int i = 0; i < interCount; i++)
            {
                IInteractable it = nearInter[i];
                MonoBehaviour mb = it as MonoBehaviour;
                Vector2 ip = it.InteractionWorldPosition;
                float d = Vector2.Distance(pPos, ip);
                string kind = "prop";
                string targetScene = "";
                float destX = ip.x;
                bool aligned = false;

                if (mb is ScenePortalTrigger)
                {
                    kind = "portal";
                    FieldInfo fTs = typeof(ScenePortalTrigger).GetField("targetSceneName", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (fTs != null) targetScene = (fTs.GetValue(mb) as string) ?? "";
                }
                else if (mb is MoonpetalValley.Chapter3.Ch4NorthForestGateSign)
                {
                    kind = "portal";
                    targetScene = Chapter4StateManager.NorthForestSceneName;
                }
                else if (mb is Ch5MistPeakGateSign)
                {
                    kind = "portal";
                    targetScene = Chapter5StateManager.MistPeakSceneName;
                }
                else if (mb is FerryBoatInteractable)
                {
                    kind = "ferry";
                    FieldInfo fDest = typeof(FerryBoatInteractable).GetField("destinationPosition", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (fDest != null) destX = ((Vector2)fDest.GetValue(mb)).x;
                }
                else if (mb is MoonpetalValley.TimeSystem.BedInteractable || mb is Ch4CampfireSleepInteractable || mb is Ch5BossCampRestInteractable)
                {
                    kind = "sleep";
                }
                else if (mb is Ch4StoneMirrorInteractable)
                {
                    kind = "mirror";
                    aligned = ((Ch4StoneMirrorInteractable)mb).IsAligned;
                }
                else if (mb is Ch5StoneMirrorInteractable)
                {
                    kind = "mirror";
                    aligned = ((Ch5StoneMirrorInteractable)mb).IsLockedOnBoss;
                }
                else if (mb is LanternRelayStation) kind = "relay";
                else if (mb is InvestigationClueInteractable) kind = "clue";
                else if (mb is EchoSpotInteractable || mb is Ch5LonelinessEchoNode) kind = "echo";
                else if (mb is MoonpetalValley.Chapter3.TenHandsKeepsakeSpot) kind = "keepsake";
                else if (mb is MoonpetalValley.Chapter3.NightMarketCustomerSpot) kind = "customer";
                else if (mb is NPCController) kind = "npc";

                if (i > 0) sb.Append(",");
                sb.Append("{\"name\":").Append(JsonStr(mb != null ? mb.gameObject.name : "Interactable"));
                sb.Append(",\"prompt\":").Append(JsonStr(it.InteractionPromptLabel));
                sb.Append(",\"kind\":").Append(JsonStr(kind));
                if (!string.IsNullOrEmpty(targetScene)) sb.Append(",\"targetScene\":").Append(JsonStr(targetScene));
                if (kind == "ferry") sb.Append(",\"destX\":").Append(destX.ToString("F2"));
                if (kind == "mirror") sb.Append(",\"aligned\":").Append(aligned ? "true" : "false");
                sb.Append(",\"x\":").Append(ip.x.ToString("F2"));
                sb.Append(",\"y\":").Append(ip.y.ToString("F2"));
                sb.Append(",\"dist\":").Append(d.ToString("F2"));
                sb.Append(",\"radius\":").Append(it.InteractRadius.ToString("F2")).Append("}");
            }
            sb.Append("],");

            // Resource Nodes (GreenhouseDebris & DryBranch)
            ResourceNodeController[] resNodes = UnityEngine.Object.FindObjectsByType<ResourceNodeController>(FindObjectsInactive.Exclude);
            List<ResourceNodeController> activeNodes = new List<ResourceNodeController>();
            for (int i = 0; i < resNodes.Length; i++)
            {
                if (resNodes[i] != null && !resNodes[i].IsDepleted && resNodes[i].gameObject.activeInHierarchy)
                    activeNodes.Add(resNodes[i]);
            }
            activeNodes.Sort((a, b) => Vector2.Distance(pPos, a.transform.position).CompareTo(Vector2.Distance(pPos, b.transform.position)));

            sb.Append("\"nearbyResourceNodes\":[");
            int rCount = Mathf.Min(activeNodes.Count, 10);
            for (int i = 0; i < rCount; i++)
            {
                ResourceNodeController rn = activeNodes[i];
                Vector2 rp = rn.transform.position;
                if (i > 0) sb.Append(",");
                sb.Append("{\"name\":").Append(JsonStr(rn.gameObject.name));
                sb.Append(",\"type\":").Append(JsonStr(rn.NodeType.ToString()));
                sb.Append(",\"x\":").Append(rp.x.ToString("F2"));
                sb.Append(",\"y\":").Append(rp.y.ToString("F2"));
                sb.Append(",\"dist\":").Append(Vector2.Distance(pPos, rp).ToString("F2")).Append("}");
            }
            sb.Append("],");

            // Farm Tiles summary
            FarmTileController[] tiles = UnityEngine.Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Exclude);
            int untilled = 0, tilledDry = 0, plantedUnwatered = 0, plantedWatered = 0, readyHarvest = 0;
            for (int i = 0; i < tiles.Length; i++)
            {
                FarmTileController t = tiles[i];
                if (t == null) continue;
                if (t.IsReadyToHarvest) readyHarvest++;
                else if (t.State == FarmTileState.Untilled) untilled++;
                else if (t.State == FarmTileState.TilledDry) tilledDry++;
                else if (t.State == FarmTileState.Planted && !t.IsWatered) plantedUnwatered++;
                else if (t.State == FarmTileState.Planted && t.IsWatered) plantedWatered++;
            }
            int waterLevel = (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                ? GameRoot.Instance.Inventory.WateringCanCharges : 0;
            sb.Append("\"farmSummary\":{\"untilled\":").Append(untilled)
              .Append(",\"tilledDry\":").Append(tilledDry)
              .Append(",\"plantedUnwatered\":").Append(plantedUnwatered)
              .Append(",\"plantedWatered\":").Append(plantedWatered)
              .Append(",\"readyHarvest\":").Append(readyHarvest)
              .Append(",\"wateringCan\":").Append(waterLevel).Append("},");

            // Nearby Enemies (IDamageable, not defeated, not Player)
            List<MonoBehaviour> enemies = new List<MonoBehaviour>();
            for (int i = 0; i < allMbs.Length; i++)
            {
                MonoBehaviour mb = allMbs[i];
                if (mb == null || !mb.gameObject.activeInHierarchy) continue;
                IDamageable dmg = mb as IDamageable;
                if (dmg == null || dmg.IsDefeated) continue;
                if (mb.GetComponent<PlayerController2D>() != null) continue;
                if (Vector2.Distance(pPos, mb.transform.position) <= 18f) enemies.Add(mb);
            }
            enemies.Sort((a, b) => Vector2.Distance(pPos, a.transform.position).CompareTo(Vector2.Distance(pPos, b.transform.position)));

            sb.Append("\"nearbyEnemies\":[");
            int eCount = Mathf.Min(enemies.Count, 10);
            for (int i = 0; i < eCount; i++)
            {
                Vector2 ep = enemies[i].transform.position;
                if (i > 0) sb.Append(",");
                sb.Append("{\"name\":").Append(JsonStr(enemies[i].gameObject.name));
                sb.Append(",\"x\":").Append(ep.x.ToString("F2"));
                sb.Append(",\"y\":").Append(ep.y.ToString("F2"));
                sb.Append(",\"dist\":").Append(Vector2.Distance(pPos, ep).ToString("F2")).Append("}");
            }
            sb.Append("],");

            // Flush runtime errors
            sb.Append("\"recentErrors\":[");
            lock (_errorLock)
            {
                for (int i = 0; i < _recentErrors.Count; i++)
                {
                    if (i > 0) sb.Append(",");
                    sb.Append(JsonStr(_recentErrors[i]));
                }
                _recentErrors.Clear();
            }
            sb.Append("]}");
            return sb.ToString();
        }

        // =========================================================================
        // MACRO SKILL DISPATCHER
        // =========================================================================
        [Serializable]
        private class ActionPayload
        {
            public string action;
            public string targetName;
            public string nodeType;
            public string mode;
            public string chapter;
            public float x;
            public float y;
            public float duration;
            public int choiceIndex;
        }

        private string ExecuteActionJson(string body)
        {
            ActionPayload p = JsonUtility.FromJson<ActionPayload>(body);
            if (p == null || string.IsNullOrEmpty(p.action))
                return "{\"ok\":false,\"msg\":\"invalid_payload\"}";

            string act = p.action.Trim().ToLowerInvariant();
            _lastSkillUnreachable = false;
            _lastSkillStuck = false;
            _lastBlockedBy = "";

            if (act == "stop")
            {
                StopActiveSkill();
                return "{\"ok\":true,\"msg\":\"stopped\"}";
            }

            if (act == "skip_or_advance_dialogue")
            {
                IntroCutsceneManager intro = UnityEngine.Object.FindAnyObjectByType<IntroCutsceneManager>();
                if (intro != null && intro.IsPlaying)
                {
                    MethodInfo skipM = typeof(IntroCutsceneManager).GetMethod("SkipCutsceneNow", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (skipM != null) skipM.Invoke(intro, null);
                    return "{\"ok\":true,\"msg\":\"skipped_intro\"}";
                }

                DialogueUIView dlgUi = UnityEngine.Object.FindAnyObjectByType<DialogueUIView>(FindObjectsInactive.Include);
                if (dlgUi != null && dlgUi.IsShowingChoices)
                {
                    dlgUi.PickChoice(Mathf.Clamp(p.choiceIndex, 0, 1));
                    return "{\"ok\":true,\"msg\":\"picked_choice_" + p.choiceIndex + "\"}";
                }

                if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null && GameRoot.Instance.Dialogue.IsDialogueActive)
                {
                    GameRoot.Instance.Dialogue.SkipCurrentDialogue();
                    return "{\"ok\":true,\"msg\":\"dialogue_advanced\"}";
                }
                return "{\"ok\":false,\"msg\":\"no_active_dialogue\"}";
            }

            if (act == "walk_to_and_interact")
            {
                StopActiveSkill();
                _activeSkillRoutine = StartCoroutine(Skill_WalkToAndInteract(p.targetName));
                return "{\"ok\":true,\"msg\":\"started_walk_to_and_interact\"}";
            }

            if (act == "walk_to_pos")
            {
                StopActiveSkill();
                _activeSkillRoutine = StartCoroutine(Skill_WalkToPos(new Vector2(p.x, p.y)));
                return "{\"ok\":true,\"msg\":\"started_walk_to_pos\"}";
            }

            if (act == "clear_resource_node")
            {
                StopActiveSkill();
                _activeSkillRoutine = StartCoroutine(Skill_ClearResourceNode(p.nodeType));
                return "{\"ok\":true,\"msg\":\"started_clear_resource_node\"}";
            }

            if (act == "farm_cycle")
            {
                StopActiveSkill();
                _activeSkillRoutine = StartCoroutine(Skill_FarmCycle(p.mode));
                return "{\"ok\":true,\"msg\":\"started_farm_cycle\"}";
            }

            if (act == "fight_nearby_enemies")
            {
                StopActiveSkill();
                float dur = Mathf.Clamp(p.duration > 0f ? p.duration : 7.5f, 2f, 15f);
                _activeSkillRoutine = StartCoroutine(Skill_FightNearbyEnemies(dur));
                return "{\"ok\":true,\"msg\":\"started_fight_nearby_enemies\"}";
            }

            if (act == "sheathe_chair")
            {
                Ch5DoubleChairInteractable chair = UnityEngine.Object.FindAnyObjectByType<Ch5DoubleChairInteractable>(FindObjectsInactive.Include);
                if (chair == null) return "{\"ok\":false,\"msg\":\"no_chair\"}";
                FieldInfo f = typeof(Ch5DoubleChairInteractable).GetField("_sickleSheathed", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null) f.SetValue(chair, true);
                return "{\"ok\":true,\"msg\":\"sickle_sheathed\"}";
            }

            if (act == "go_sleep")
            {
                StopActiveSkill();
                _activeSkillRoutine = StartCoroutine(Skill_GoSleep());
                return "{\"ok\":true,\"msg\":\"started_go_sleep\"}";
            }

            if (act == "click_active_ui")
            {
                return HandleClickActiveUi();
            }

            if (act == "sleep_now")
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Sleep != null)
                {
                    GameRoot.Instance.Sleep.TriggerNormalSleep();
                    return "{\"ok\":true,\"msg\":\"sleeping\"}";
                }
                return "{\"ok\":false,\"msg\":\"no_sleep_controller\"}";
            }

            if (act == "save_load_check")
            {
                if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null)
                {
                    GameRoot.Instance.SaveLoad.SaveGame(true);
                    bool loaded = GameRoot.Instance.SaveLoad.LoadGame();
                    return "{\"ok\":" + (loaded ? "true" : "false") + ",\"msg\":\"save_load_checked\"}";
                }
                return "{\"ok\":false,\"msg\":\"no_saveload\"}";
            }

            if (act == "load_chapter")
            {
                StopActiveSkill();
                string ch = string.IsNullOrEmpty(p.chapter) ? "ch1" : p.chapter.Trim().ToLowerInvariant();
                if (ch == "ch1")
                {
                    StoryProgressionPresets.ApplyChapter1PrologueOnly();
                    SceneManager.LoadScene(Chapter2StateManager.MainVillageSceneName);
                }
                else if (ch == "ch2")
                {
                    StoryProgressionPresets.ApplyChapter1Complete();
                    StoryProgressionPresets.ClearAllChapter2State();
                    SceneManager.LoadScene(Chapter2StateManager.Chapter2SceneName);
                }
                else if (ch == "ch2_swamp")
                {
                    StoryProgressionPresets.ApplyChapter1Complete();
                    if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                        GameRoot.Instance.Flags.SetFlag(Chapter2StateManager.FlagSwampUnlocked, true);
                    SceneManager.LoadScene(Chapter2StateManager.WestSwampSceneName);
                }
                else if (ch == "ch4")
                {
                    StoryProgressionPresets.ApplyChapter3Complete();
                    StoryProgressionPresets.ClearAllChapter4State();
                    if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                        GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4Started, true);
                    SceneManager.LoadScene(Chapter4StateManager.NorthForestSceneName);
                }
                else if (ch == "ch4_flashback")
                {
                    SceneManager.LoadScene(Chapter4StateManager.FlashbackSceneName);
                }
                else if (ch == "ch5")
                {
                    StoryProgressionPresets.ApplyChapter4Complete();
                    StoryProgressionPresets.ClearAllChapter5State();
                    if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                        GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5Started, true);
                    SceneManager.LoadScene(Chapter5StateManager.MistPeakSceneName);
                }
                return "{\"ok\":true,\"msg\":\"loading_" + ch + "\"}";
            }

            if (act == "recover_gameplay")
            {
                StopActiveSkill();
                if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                    GameRoot.Instance.State.ReturnToGameplay();
                return "{\"ok\":true,\"msg\":\"recovered_gameplay\"}";
            }

            return "{\"ok\":false,\"msg\":\"unknown_action\"}";
        }

        private void StopActiveSkill()
        {
            if (_activeSkillRoutine != null)
            {
                StopCoroutine(_activeSkillRoutine);
                _activeSkillRoutine = null;
            }
            _isBusy = false;
            _activeSkillName = "";
            GameInputReader.ClearAiMoveOverride();
        }

        // =========================================================================
        // 60-FPS HANDS: A* WALKING & MACRO SKILLS (DIEU KHIEN QUA GameInputReader)
        // =========================================================================
        private IEnumerator FollowAStarPathRoutine(Vector2 targetPos, float stopDist, GameObject ignoreTargetGo, float maxSeconds)
        {
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) yield break;
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb == null) yield break;

            List<Vector2> path = AiPathfinder2D.FindPath(rb.position, targetPos, player.gameObject, ignoreTargetGo);
            if (path == null || path.Count == 0)
            {
                _lastSkillUnreachable = true;
                _lastSkillResult = "unreachable_by_astar";
                GameInputReader.ClearAiMoveOverride();
                yield break;
            }

            float elapsed = 0f;
            int wpIdx = 0;
            Vector2 lastCheckPos = rb.position;
            float stuckTimer = 0f;
            int stuckRecoveries = 0;

            while (wpIdx < path.Count && elapsed < maxSeconds)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.State != null && !GameRoot.Instance.State.IsGameplayActive)
                {
                    GameInputReader.ClearAiMoveOverride();
                    yield break;
                }

                Vector2 curPos = rb.position;
                if (Vector2.Distance(curPos, targetPos) <= stopDist)
                {
                    GameInputReader.ClearAiMoveOverride();
                    yield break;
                }

                Vector2 wp = path[wpIdx];
                Vector2 toWp = wp - curPos;
                if (toWp.magnitude <= 0.35f)
                {
                    wpIdx++;
                    continue;
                }

                Vector2 rawDir = toWp.normalized;
                // Lach chuong ngai vat theo thoi gian thuc (whisker steering +/-35, +/-70 do)
                Vector2 dir = SteerAroundLocalObstacles(curPos, rawDir, player.gameObject, ignoreTargetGo);
                GameInputReader.SetAiMoveOverride(dir, 0.22f);

                float dt = Time.deltaTime;
                elapsed += dt;
                stuckTimer += dt;
                if (stuckTimer >= 0.45f)
                {
                    if (Vector2.Distance(curPos, lastCheckPos) < 0.12f)
                    {
                        if (stuckRecoveries < 3)
                        {
                            // Lach phai -> lach trai -> lui nhe roi tinh lai A*
                            stuckRecoveries++;
                            Vector2 escapeDir;
                            if (stuckRecoveries == 1) escapeDir = new Vector2(-rawDir.y, rawDir.x);
                            else if (stuckRecoveries == 2) escapeDir = new Vector2(rawDir.y, -rawDir.x);
                            else escapeDir = (-rawDir + new Vector2(-rawDir.y, rawDir.x) * 0.6f).normalized;

                            float sidestepT = 0f;
                            while (sidestepT < 0.38f && elapsed < maxSeconds)
                            {
                                GameInputReader.SetAiMoveOverride(escapeDir, 0.20f);
                                sidestepT += Time.deltaTime;
                                elapsed += Time.deltaTime;
                                yield return null;
                            }
                            List<Vector2> replan = AiPathfinder2D.FindPath(rb.position, targetPos, player.gameObject, ignoreTargetGo);
                            if (replan != null && replan.Count > 0)
                            {
                                path = replan;
                                wpIdx = 0;
                                lastCheckPos = rb.position;
                                stuckTimer = 0f;
                                continue;
                            }
                        }

                        _lastSkillStuck = true;
                        _lastBlockedBy = DetectBlocker(curPos, rawDir, player.gameObject);
                        _lastSkillResult = "stuck_on:" + _lastBlockedBy;
                        GameInputReader.ClearAiMoveOverride();
                        yield break;
                    }
                    lastCheckPos = curPos;
                    stuckTimer = 0f;
                }
                yield return null;
            }

            GameInputReader.ClearAiMoveOverride();
        }

        private string HandleClickActiveUi()
        {
            // 1. BundleUIView (Bon Hoa Trung Tam / Goi Ky Uc Chuong 1)
            BundleUIView bundleUi = UnityEngine.Object.FindAnyObjectByType<BundleUIView>(FindObjectsInactive.Include);
            if (bundleUi != null)
            {
                FieldInfo fVictory = typeof(BundleUIView).GetField("victoryPanelRoot", BindingFlags.Instance | BindingFlags.NonPublic);
                GameObject vicRoot = fVictory != null ? fVictory.GetValue(bundleUi) as GameObject : null;
                if (vicRoot != null && vicRoot.activeInHierarchy)
                {
                    MethodInfo mCloseVic = typeof(BundleUIView).GetMethod("CloseVictory", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (mCloseVic != null) mCloseVic.Invoke(bundleUi, null);
                    return "{\"ok\":true,\"msg\":\"closed_victory_panel\"}";
                }

                FieldInfo fPanel = typeof(BundleUIView).GetField("panelRoot", BindingFlags.Instance | BindingFlags.NonPublic);
                GameObject pRoot = fPanel != null ? fPanel.GetValue(bundleUi) as GameObject : null;
                if (pRoot != null && pRoot.activeInHierarchy)
                {
                    MethodInfo mContrib = typeof(BundleUIView).GetMethod("OnClickContribute", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (mContrib != null) mContrib.Invoke(bundleUi, null);

                    if (GameRoot.Instance != null && GameRoot.Instance.Bundle != null && GameRoot.Instance.Bundle.CanBloomNow())
                    {
                        MethodInfo mBloom = typeof(BundleUIView).GetMethod("OnClickBloom", BindingFlags.Instance | BindingFlags.NonPublic);
                        if (mBloom != null) mBloom.Invoke(bundleUi, null);
                        return "{\"ok\":true,\"msg\":\"bundle_bloomed\"}";
                    }
                    bundleUi.Close();
                    return "{\"ok\":true,\"msg\":\"bundle_contributed_and_closed\"}";
                }
            }

            // 2. Ch4SilverForgeUIView (Ren Liem Anh Trang Bac Chuong 4)
            Ch4SilverForgeUIView silverForge = Ch4SilverForgeUIView.Instance;
            if (silverForge != null)
            {
                FieldInfo fRoot = typeof(Ch4SilverForgeUIView).GetField("_panelRoot", BindingFlags.Instance | BindingFlags.NonPublic);
                GameObject sRoot = fRoot != null ? fRoot.GetValue(silverForge) as GameObject : null;
                if (sRoot != null && sRoot.activeInHierarchy)
                {
                    MethodInfo mForge = typeof(Ch4SilverForgeUIView).GetMethod("OnClickForge", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (mForge != null) mForge.Invoke(silverForge, null);
                    silverForge.Close();
                    return "{\"ok\":true,\"msg\":\"silver_forge_clicked\"}";
                }
            }

            // 3. Ch3 PrepWorkbenchUIView (Che bien mon Cho Dem Chuong 3)
            MoonpetalValley.Chapter3.PrepWorkbenchUIView prepUi = UnityEngine.Object.FindAnyObjectByType<MoonpetalValley.Chapter3.PrepWorkbenchUIView>(FindObjectsInactive.Include);
            if (prepUi != null && MoonpetalValley.Chapter3.NightMarketCraftingManager.Instance != null)
            {
                var cm = MoonpetalValley.Chapter3.NightMarketCraftingManager.Instance;
                var st = MoonpetalValley.Chapter3.Chapter3StateManager.Instance;
                int craftedNow = 0;
                var cfg = st != null ? st.Config : null;
                if (cfg != null && cfg.recipes != null)
                {
                    for (int guard = 0; guard < 6 && st.TotalCraftedItems < 5; guard++)
                    {
                        bool any = false;
                        for (int r = 0; r < cfg.recipes.Count; r++)
                        {
                            var rec = cfg.recipes[r];
                            if (rec != null && cm.CanCraft(rec, out string _) && cm.TryCraft(rec.recipeId))
                            {
                                craftedNow++;
                                any = true;
                                break;
                            }
                        }
                        if (!any) break;
                    }
                }
                prepUi.Close();
                if (craftedNow > 0) return "{\"ok\":true,\"msg\":\"crafted_" + craftedNow + "_items\"}";
            }

            // 4. Neu co UI khac dang mo trong GameState != Gameplay -> tra ve Gameplay neu bi ket
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                !GameRoot.Instance.State.IsGameplayActive)
            {
                GameRoot.Instance.State.ReturnToGameplay();
                return "{\"ok\":true,\"msg\":\"returned_to_gameplay\"}";
            }

            return "{\"ok\":false,\"msg\":\"no_active_quest_ui\"}";
        }

        private IEnumerator Skill_GoSleep()
        {
            _isBusy = true;
            _activeSkillName = "go_sleep";
            _lastSkillResult = "searching_bed";

            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) { _lastSkillResult = "no_player"; _isBusy = false; _activeSkillName = ""; yield break; }

            // Tim giuong ngu hoac lua trai nghi ngoi gan nhat trong scene
            IInteractable sleepSpot = null;
            float bestDist = float.MaxValue;
            MonoBehaviour[] allMbs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            for (int i = 0; i < allMbs.Length; i++)
            {
                IInteractable it = allMbs[i] as IInteractable;
                if (it == null || !it.CanInteract) continue;
                string lbl = (it.InteractionPromptLabel ?? "").ToLowerInvariant();
                string gname = allMbs[i].gameObject.name.ToLowerInvariant();
                bool isSleep = (allMbs[i] is MoonpetalValley.TimeSystem.BedInteractable) ||
                               gname.Contains("bed") || gname.Contains("sleep") ||
                               lbl.Contains("đi ngủ") || lbl.Contains("nghỉ ngơi");
                if (!isSleep) continue;
                float d = Vector2.Distance(player.transform.position, it.InteractionWorldPosition);
                if (d < bestDist)
                {
                    bestDist = d;
                    sleepSpot = it;
                }
            }

            if (sleepSpot != null)
            {
                MonoBehaviour spotMb = sleepSpot as MonoBehaviour;
                GameObject spotGo = spotMb != null ? spotMb.gameObject : null;
                float stopDist = Mathf.Max(0.85f, sleepSpot.InteractRadius - 0.35f);
                yield return FollowAStarPathRoutine(sleepSpot.InteractionWorldPosition, stopDist, spotGo, 10.0f);

                float finalDist = Vector2.Distance(player.transform.position, sleepSpot.InteractionWorldPosition);
                if (sleepSpot.CanInteract && finalDist <= sleepSpot.InteractRadius + 0.65f)
                {
                    sleepSpot.Interact();
                    _lastSkillResult = "slept_at:" + (spotGo != null ? spotGo.name : "bed");
                    yield return new WaitForSeconds(2.2f);
                    _isBusy = false;
                    _activeSkillName = "";
                    yield break;
                }
            }

            // Fallback: neu dang o ngoai rung/dam lay khong co giuong -> goi TriggerNormalSleep truc tiep
            if (GameRoot.Instance != null && GameRoot.Instance.Sleep != null)
            {
                GameRoot.Instance.Sleep.TriggerNormalSleep();
                _lastSkillResult = "slept_via_controller";
                yield return new WaitForSeconds(2.2f);
            }
            else
            {
                _lastSkillResult = "no_sleep_spot_or_controller";
            }

            _isBusy = false;
            _activeSkillName = "";
        }

        private IEnumerator Skill_WalkToPos(Vector2 pos)
        {
            _isBusy = true;
            _activeSkillName = "walk_to_pos";
            _lastSkillResult = "walking";
            yield return FollowAStarPathRoutine(pos, 0.65f, null, 8.0f);
            if (!_lastSkillUnreachable && !_lastSkillStuck) _lastSkillResult = "arrived";
            _isBusy = false;
            _activeSkillName = "";
        }

        private IEnumerator Skill_WalkToAndInteract(string targetName)
        {
            _isBusy = true;
            _activeSkillName = "walk_to_and_interact:" + targetName;
            _lastSkillResult = "searching";

            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) { _lastSkillResult = "no_player"; _isBusy = false; yield break; }

            IInteractable target = FindInteractableByNameOrClosest(targetName, player.transform.position);
            if (target == null)
            {
                _lastSkillResult = "target_not_found:" + targetName;
                _isBusy = false;
                yield break;
            }

            MonoBehaviour targetMb = target as MonoBehaviour;
            GameObject targetGo = targetMb != null ? targetMb.gameObject : null;
            float stopDist = Mathf.Max(0.75f, target.InteractRadius - 0.35f);

            yield return FollowAStarPathRoutine(target.InteractionWorldPosition, stopDist, targetGo, 9.0f);

            float finalDist = Vector2.Distance(player.transform.position, target.InteractionWorldPosition);
            if (target.CanInteract && finalDist <= target.InteractRadius + 0.55f)
            {
                Vector2 face = (target.InteractionWorldPosition - (Vector2)player.transform.position).normalized;
                if (face.sqrMagnitude > 0.01f) player.SetFacingDirection(face);
                target.Interact();
                _lastSkillResult = "interacted:" + (targetGo != null ? targetGo.name : "target");
            }
            else if (!_lastSkillUnreachable && !_lastSkillStuck)
            {
                _lastSkillResult = "too_far_after_walk:" + finalDist.ToString("F2");
            }

            _isBusy = false;
            _activeSkillName = "";
        }

        private IEnumerator Skill_ClearResourceNode(string nodeTypeFilter)
        {
            _isBusy = true;
            _activeSkillName = "clear_resource_node";
            _lastSkillResult = "searching_node";

            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) { _lastSkillResult = "no_player"; _isBusy = false; yield break; }

            ResourceNodeController[] all = UnityEngine.Object.FindObjectsByType<ResourceNodeController>(FindObjectsInactive.Exclude);
            List<ResourceNodeController> candidates = new List<ResourceNodeController>();
            for (int i = 0; i < all.Length; i++)
            {
                ResourceNodeController n = all[i];
                if (n == null || n.IsDepleted || !n.gameObject.activeInHierarchy) continue;
                if (!string.IsNullOrEmpty(nodeTypeFilter) &&
                    !n.NodeType.ToString().Equals(nodeTypeFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                candidates.Add(n);
            }

            if (candidates.Count == 0)
            {
                _lastSkillResult = "no_resource_node_left";
                _isBusy = false;
                _activeSkillName = "";
                yield break;
            }

            Vector2 startPos = player.transform.position;
            candidates.Sort((a, b) => Vector2.Distance(startPos, a.transform.position).CompareTo(Vector2.Distance(startPos, b.transform.position)));

            int tries = Mathf.Min(3, candidates.Count);
            for (int c = 0; c < tries; c++)
            {
                ResourceNodeController best = candidates[c];
                if (best == null || best.IsDepleted) continue;

                _lastSkillStuck = false;
                _lastSkillUnreachable = false;
                _lastBlockedBy = "";

                // Tu dong chon dung Cuoc hoac Riu tren Hotbar
                string toolId = best.NodeType == ResourceNodeType.DryBranch ? "item_hatchet" : "item_hoe";
                EquipItemOnHotbar(toolId);

                yield return FollowAStarPathRoutine(best.transform.position, 0.95f, best.gameObject, 8.0f);

                float distAfter = Vector2.Distance(player.transform.position, best.transform.position);
                if (!best.IsDepleted && distAfter <= 1.55f)
                {
                    Vector2 dir = ((Vector2)best.transform.position - (Vector2)player.transform.position).normalized;
                    if (dir.sqrMagnitude > 0.01f) player.SetFacingDirection(dir);
                    WenSpriteAnimator anim = player.GetComponent<WenSpriteAnimator>();
                    WenToolAnimType animType = toolId == "item_hatchet" ? WenToolAnimType.Hatchet : WenToolAnimType.Hoe;

                    int swings = 0;
                    while (!best.IsDepleted && swings < 5)
                    {
                        if (GameRoot.Instance != null && GameRoot.Instance.Stats != null &&
                            GameRoot.Instance.Stats.CurrentStamina <= 6)
                        {
                            _lastSkillResult = "low_stamina_stop";
                            _isBusy = false;
                            _activeSkillName = "";
                            yield break;
                        }
                        if (best.TryHit(toolId))
                        {
                            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                                GameRoot.Instance.Stats.ConsumeStamina(4);
                            if (anim != null && anim.HasValidSprites)
                                anim.PlayToolAction(animType, dir);
                        }
                        swings++;
                        yield return new WaitForSeconds(0.36f);
                    }
                    if (best.IsDepleted)
                    {
                        // Cho 0.35s roi luom WorldLootDrop roi xung quanh (go, vat pham...)
                        yield return new WaitForSeconds(0.35f);
                        WorldLootDrop[] drops = UnityEngine.Object.FindObjectsByType<WorldLootDrop>(FindObjectsInactive.Exclude);
                        for (int d = 0; d < drops.Length; d++)
                        {
                            WorldLootDrop drop = drops[d];
                            if (drop == null || !drop.gameObject.activeInHierarchy) continue;
                            float dDist = Vector2.Distance(player.transform.position, drop.transform.position);
                            if (dDist <= 3.2f)
                            {
                                yield return FollowAStarPathRoutine(drop.transform.position, 0.35f, drop.gameObject, 2.2f);
                            }
                        }
                    }
                    _lastSkillResult = best.IsDepleted ? ("cleared:" + best.gameObject.name) : "hit_but_not_cleared";
                    break;
                }
                else
                {
                    _lastSkillResult = _lastSkillUnreachable
                        ? ("unreachable:" + best.gameObject.name)
                        : (_lastSkillStuck ? ("stuck_on:" + _lastBlockedBy) : ("too_far_from_node:" + distAfter.ToString("F2")));
                }
            }

            GameInputReader.ClearAiMoveOverride();
            _isBusy = false;
            _activeSkillName = "";
        }

        private IEnumerator Skill_FarmCycle(string mode)
        {
            _isBusy = true;
            _activeSkillName = "farm_cycle";
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) { _lastSkillResult = "no_player"; _isBusy = false; yield break; }

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null &&
                GameRoot.Instance.Stats.CurrentStamina <= 8)
            {
                _lastSkillResult = "low_stamina_stop";
                _isBusy = false;
                _activeSkillName = "";
                yield break;
            }

            InventoryManager farmInv = GameRoot.Instance != null ? GameRoot.Instance.Inventory : null;
            bool harvestOnly = mode == "harvest";
            if (!harvestOnly && farmInv != null)
            {
                // Tu dong ra Gieng muc nuoc neu binh het nuoc
                if (farmInv.WateringCanCharges <= 0)
                {
                    WaterWellInteractable well = UnityEngine.Object.FindAnyObjectByType<WaterWellInteractable>();
                    if (well != null && well.CanInteract)
                    {
                        yield return FollowAStarPathRoutine(well.InteractionWorldPosition, 1.3f, well.gameObject, 8.0f);
                        if (Vector2.Distance(player.transform.position, well.InteractionWorldPosition) <= well.InteractRadius + 0.5f)
                        {
                            well.Interact();
                            _lastSkillResult = "refilled_watering_can";
                            _isBusy = false;
                            _activeSkillName = "";
                            yield break;
                        }
                    }
                }
                // Tu dong lay hat giong du phong neu het hat va chua du Lua Mach
                if (farmInv.GetItemCount("item_dew_barley_seed") <= 0 && farmInv.GetItemCount("item_dew_barley") < 4)
                {
                    SeedShelfInteractable shelf = UnityEngine.Object.FindAnyObjectByType<SeedShelfInteractable>();
                    if (shelf != null && shelf.CanInteract)
                    {
                        yield return FollowAStarPathRoutine(shelf.InteractionWorldPosition, 1.3f, shelf.gameObject, 8.0f);
                        if (Vector2.Distance(player.transform.position, shelf.InteractionWorldPosition) <= shelf.InteractRadius + 0.5f)
                        {
                            shelf.Interact();
                            _lastSkillResult = "grabbed_backup_seeds";
                            _isBusy = false;
                            _activeSkillName = "";
                            yield break;
                        }
                    }
                }
            }

            FarmTileController[] tiles = UnityEngine.Object.FindObjectsByType<FarmTileController>(FindObjectsInactive.Exclude);
            FarmTileController targetTile = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < tiles.Length; i++)
            {
                FarmTileController t = tiles[i];
                if (t == null) continue;
                bool match = harvestOnly
                    ? t.IsReadyToHarvest
                    : (t.IsReadyToHarvest || t.State == FarmTileState.Untilled || t.State == FarmTileState.TilledDry || (t.State == FarmTileState.Planted && !t.IsWatered));
                if (!match) continue;
                float d = Vector2.Distance(player.transform.position, t.transform.position);
                if (d < bestDist) { bestDist = d; targetTile = t; }
            }

            if (targetTile == null)
            {
                _lastSkillResult = "no_actionable_farm_tile";
                _isBusy = false;
                yield break;
            }

            yield return FollowAStarPathRoutine(targetTile.transform.position, 0.95f, null, 7.0f);

            if (Vector2.Distance(player.transform.position, targetTile.transform.position) <= 1.35f)
            {
                InventoryManager inv = GameRoot.Instance != null ? GameRoot.Instance.Inventory : null;
                if (targetTile.IsReadyToHarvest && targetTile.TryHarvest(out ItemData crop, out int amt))
                {
                    if (inv != null) inv.AddItem(crop, amt, true);
                    _lastSkillResult = "harvested_crop";
                }
                else
                {
                    if (targetTile.State == FarmTileState.Untilled)
                    {
                        EquipItemOnHotbar("item_hoe");
                        targetTile.TryTill();
                        yield return new WaitForSeconds(0.28f);
                    }
                    if (targetTile.State == FarmTileState.TilledDry && inv != null && inv.HasItem("item_dew_barley_seed", 1))
                    {
                        ItemData seed = inv.GetItemDataById("item_dew_barley_seed");
                        if (seed != null && seed.linkedCropData != null && targetTile.TryPlant(seed.linkedCropData))
                        {
                            inv.RemoveItem("item_dew_barley_seed", 1);
                            yield return new WaitForSeconds(0.25f);
                        }
                    }
                    if (targetTile.State != FarmTileState.Untilled && !targetTile.IsWatered && inv != null && inv.WateringCanCharges > 0)
                    {
                        EquipItemOnHotbar("item_watering_can_lv2");
                        EquipItemOnHotbar("item_watering_can");
                        if (targetTile.TryWater()) inv.ConsumeWaterCharge(1);
                    }
                    _lastSkillResult = "farm_cycle_done";
                }
            }

            _isBusy = false;
            _activeSkillName = "";
        }

        private IEnumerator Skill_FightNearbyEnemies(float maxDuration)
        {
            _isBusy = true;
            _activeSkillName = "fight_nearby_enemies";
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            PlayerCombatController combat = UnityEngine.Object.FindAnyObjectByType<PlayerCombatController>();
            if (player == null || combat == null) { _lastSkillResult = "no_player_or_combat"; _isBusy = false; yield break; }

            // Tu dong trang bi Liem manh nhat
            if (!EquipItemOnHotbar("item_silver_moon_sickle"))
                if (!EquipItemOnHotbar("item_moon_sickle_lv2"))
                    EquipItemOnHotbar("item_moon_sickle");

            MethodInfo comboMethod = typeof(PlayerCombatController).GetMethod("PerformComboHit", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo pulseMethod = typeof(PlayerCombatController).GetMethod("TryPerformLumiMoonPulse", BindingFlags.Instance | BindingFlags.NonPublic);

            float elapsed = 0f;
            float slashTimer = 0f;
            int comboStep = 1;
            int hitsPerformed = 0;

            while (elapsed < maxDuration)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.State != null && !GameRoot.Instance.State.IsGameplayActive)
                    break;

                // 1. Tu dong hoi mau neu HP < 42%
                if (GameRoot.Instance != null && GameRoot.Instance.Stats != null && PlayerCombatBuffController.Instance != null)
                {
                    float hpRatio = (float)GameRoot.Instance.Stats.CurrentLightHP / Mathf.Max(1, GameRoot.Instance.Stats.MaxLightHP);
                    if (hpRatio < 0.42f) PlayerCombatBuffController.Instance.TryQuickHeal();
                }

                // 2. Neu bi Re Suong troi chan -> chem pha ngay!
                if (Ch5MistRootSnareTrap.ActiveTrap != null && slashTimer <= 0f && comboMethod != null)
                {
                    comboMethod.Invoke(combat, new object[] { 1 });
                    slashTimer = 0.28f;
                    hitsPerformed++;
                    elapsed += Time.deltaTime;
                    yield return null;
                    continue;
                }

                // 2b. Dung danh neu kiet suc (Stamina <= 8) de di ngu hoi phuc
                if (GameRoot.Instance != null && GameRoot.Instance.Stats != null &&
                    GameRoot.Instance.Stats.CurrentStamina <= 8)
                {
                    GameInputReader.ClearAiMoveOverride();
                    _lastSkillResult = "low_stamina_stop";
                    _isBusy = false;
                    _activeSkillName = "";
                    yield break;
                }

                // 3. Tim quai gan nhat (mo rong 55m de san quai nhiem vu)
                MonoBehaviour target = FindNearestAliveEnemy(player.transform.position, 55f, player.gameObject);
                if (target == null)
                {
                    GameInputReader.ClearAiMoveOverride();
                    _lastSkillResult = "all_nearby_enemies_cleared (swings=" + hitsPerformed + ")";
                    _isBusy = false;
                    _activeSkillName = "";
                    yield break;
                }

                Vector2 toEnemy = (Vector2)target.transform.position - (Vector2)player.transform.position;
                float dist = toEnemy.magnitude;
                Vector2 dir = dist > 0.01f ? toEnemy / dist : Vector2.down;
                player.SetFacingDirection(dir);

                if (dist > 4.2f)
                {
                    // Dung A* ne hang rao/tuong khi tiep can quai o xa
                    yield return FollowAStarPathRoutine(target.transform.position, 2.0f, target.gameObject, 3.2f);
                    elapsed += 3.2f;
                    continue;
                }
                else if (dist > 1.55f)
                {
                    GameInputReader.SetAiMoveOverride(dir, 0.22f);
                }
                else
                {
                    // Strafe nhe quanh quai de tranh dinh sat thuong lien tuc
                    Vector2 strafe = new Vector2(-dir.y, dir.x) * (Mathf.Sin(elapsed * 3.5f) >= 0f ? 0.55f : -0.55f);
                    GameInputReader.SetAiMoveOverride(strafe, 0.22f);

                    if (slashTimer <= 0f && comboMethod != null)
                    {
                        comboMethod.Invoke(combat, new object[] { comboStep });
                        comboStep = comboStep >= 3 ? 1 : (comboStep + 1);
                        slashTimer = 0.30f;
                        hitsPerformed++;
                    }
                }

                // 4. Neu bi vay >= 2 quai gan -> tung Xung Anh Trang [Q]
                if (dist <= 3.0f && pulseMethod != null && elapsed > 1.5f && hitsPerformed % 6 == 3)
                {
                    pulseMethod.Invoke(combat, null);
                }

                float dt = Time.deltaTime;
                slashTimer -= dt;
                elapsed += dt;
                yield return null;
            }

            GameInputReader.ClearAiMoveOverride();
            _lastSkillResult = "combat_burst_done (swings=" + hitsPerformed + ")";
            _isBusy = false;
            _activeSkillName = "";
        }

        // =========================================================================
        // HELPERS
        // =========================================================================
        private static bool EquipItemOnHotbar(string itemId)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return false;
            InventoryManager inv = GameRoot.Instance.Inventory;
            for (int i = 0; i < InventoryManager.TotalSlots; i++)
            {
                InventorySlot sl = inv.GetSlot(i);
                if (sl != null && !sl.IsEmpty && sl.item != null && sl.item.itemID == itemId)
                {
                    if (i >= InventoryManager.HotbarSize)
                    {
                        inv.SwapOrMergeSlots(i, 3);
                        inv.SelectHotbarSlot(3);
                    }
                    else
                    {
                        inv.SelectHotbarSlot(i);
                    }
                    return true;
                }
            }
            return false;
        }

        private static IInteractable FindInteractableByNameOrClosest(string targetName, Vector2 playerPos)
        {
            MonoBehaviour[] allMbs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < allMbs.Length; i++)
            {
                IInteractable it = allMbs[i] as IInteractable;
                if (it == null || !it.CanInteract) continue;
                if (!string.IsNullOrEmpty(targetName) &&
                    allMbs[i].gameObject.name.Equals(targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return it;
                }
                float d = Vector2.Distance(playerPos, it.InteractionWorldPosition);
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }

        private static MonoBehaviour FindNearestAliveEnemy(Vector2 pPos, float maxDist, GameObject playerGo)
        {
            MonoBehaviour[] allMbs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
            MonoBehaviour best = null;
            float bestDist = maxDist;
            for (int i = 0; i < allMbs.Length; i++)
            {
                MonoBehaviour mb = allMbs[i];
                if (mb == null || !mb.gameObject.activeInHierarchy || mb.gameObject == playerGo) continue;
                IDamageable dmg = mb as IDamageable;
                if (dmg == null || dmg.IsDefeated) continue;
                if (mb.GetComponent<PlayerController2D>() != null) continue;
                float d = Vector2.Distance(pPos, mb.transform.position);
                if (d < bestDist) { bestDist = d; best = mb; }
            }
            return best;
        }

        private static bool IsProbeBlocked(Vector2 worldPos, float radius, GameObject playerGo, GameObject ignoreTargetGo)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D c = hits[i];
                if (c == null || c.isTrigger) continue;
                GameObject go = c.gameObject;
                if (playerGo != null && (go == playerGo || go.transform.IsChildOf(playerGo.transform))) continue;
                if (ignoreTargetGo != null && (go == ignoreTargetGo || go.transform.IsChildOf(ignoreTargetGo.transform))) continue;
                return true;
            }
            return false;
        }

        private static Vector2 Rotate2D(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float ca = Mathf.Cos(rad);
            float sa = Mathf.Sin(rad);
            return new Vector2(v.x * ca - v.y * sa, v.x * sa + v.y * ca);
        }

        private static Vector2 SteerAroundLocalObstacles(Vector2 curPos, Vector2 desiredDir, GameObject playerGo, GameObject ignoreTargetGo)
        {
            const float lookAhead = 0.52f;
            const float probeR = 0.28f;
            if (!IsProbeBlocked(curPos + desiredDir * lookAhead, probeR, playerGo, ignoreTargetGo))
                return desiredDir;

            float[] angles = { 35f, -35f, 65f, -65f, 95f, -95f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector2 cand = Rotate2D(desiredDir, angles[i]).normalized;
                if (!IsProbeBlocked(curPos + cand * lookAhead, probeR, playerGo, ignoreTargetGo))
                    return cand;
            }
            return desiredDir;
        }

        private static string DetectBlocker(Vector2 origin, Vector2 dir, GameObject ignoreGo)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, dir, 1.35f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger || col.gameObject == ignoreGo) continue;
                return col.gameObject.name;
            }
            return "UnknownCollider";
        }

        private static void WriteJson(HttpListenerContext ctx, string json)
        {
            byte[] buf = Encoding.UTF8.GetBytes(json);
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = buf.Length;
            ctx.Response.OutputStream.Write(buf, 0, buf.Length);
            ctx.Response.OutputStream.Close();
        }

        private static string JsonStr(string s)
        {
            if (s == null) return "\"\"";
            StringBuilder sb = new StringBuilder(s.Length + 4);
            sb.Append('"');
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 32) sb.Append(' ');
                else sb.Append(c);
            }
            sb.Append('"');
            return sb.ToString();
        }
    }
}
