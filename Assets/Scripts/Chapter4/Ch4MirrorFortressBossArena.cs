using System.Collections.Generic;
using UnityEngine;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;
using MoonpetalValley.TimeSystem;

namespace MoonpetalValley.Chapter4
{
    public class Ch4MirrorFortressBossArena : MonoBehaviour
    {
        public const string FlagCh4BossEchoDefeated = "flag_ch4_boss_hollow_echo_defeated";
        public const string FlagCh4FortressCleared = "flag_ch4_mirror_fortress_cleared";

        private const string ExitLocksRootName = "Ch4BossExitLocks";

        public static Ch4MirrorFortressBossArena Instance { get; private set; }

        [Header("Prefabs & UI")]
        [SerializeField] private GameObject hollowEchoPrefab;
        [SerializeField] private GameObject lanternMothPrefab;
        [SerializeField] private TMP_FontAsset hudFont;
        [SerializeField] private Sprite hollowEchoBossPortrait;

        [Header("Arena Bounds (Inside Mirror Fortress Walls)")]
        [SerializeField] private Vector2 arenaMin = new Vector2(-6.9f, 3.8f);
        [SerializeField] private Vector2 arenaMax = new Vector2(6.9f, 11.4f);
        [SerializeField] private Vector3 bossSpawnPos = new Vector3(0f, 8.8f, 0f);
        [SerializeField] private int bossMaxHp = 1200;

        private Ch4HollowEchoController _boss;
        private readonly List<LanternMothController> _moths = new List<LanternMothController>(12);
        private Ch4BossHudView _hud;
        private PlayerController2D _player;

        private GameObject _exitLocksRoot;
        private SpriteRenderer[] _exitLockVisuals;
        private Texture2D _sealTex;
        private Sprite _sealSprite;
        private bool _exitsLocked;

        private bool _encounterTriggered;
        private bool _bossSpawned;
        private bool _bossDefeated;
        private bool _fortressCleared;

        public bool IsBossMusicActive => !_fortressCleared && (_encounterTriggered || _bossSpawned) && !_bossDefeated;

        public static bool AreMirrorsUnlocked()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                if (GameRoot.Instance.Flags.HasFlag(FlagCh4FortressCleared)
                    || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved)
                    || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed))
                {
                    return true;
                }
            }
            if (Instance != null) return Instance._fortressCleared;
            return false;
        }

        public static int GetRemainingFortressEnemyCount()
        {
            if (AreMirrorsUnlocked()) return 0;
            if (Instance == null) return 1;
            int bossCount = (Instance._bossDefeated) ? 0 : 1;
            return bossCount + Instance.CountLivingMoths();
        }

        private void Awake()
        {
            Instance = this;
            EnsureExitLocksBuilt();
            SetExitLocksActive(false);
        }

        private void OnEnable()
        {
            PlayerStatsController.OnPlayerKnockedOut += HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut += HandleLateNightPassOut;
            GameEventBus.OnSaveLoaded += SyncFromFlags;
        }

        private void OnDisable()
        {
            PlayerStatsController.OnPlayerKnockedOut -= HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut -= HandleLateNightPassOut;
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.EndCinematicSlowMo(0f);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_sealSprite != null) { Destroy(_sealSprite); _sealSprite = null; }
            if (_sealTex != null) { Destroy(_sealTex); _sealTex = null; }
        }

        private void Start()
        {
            _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            EnsureHud();
            EnsureExitLocksBuilt();
            RegisterBossPortrait();
            SyncFromFlags();
        }

        private void RegisterBossPortrait()
        {
            if (hollowEchoBossPortrait == null) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Dialogue == null) return;
            DialogueManager dlg = GameRoot.Instance.Dialogue;
            dlg.RegisterPortrait("Bóng Vọng Wen", hollowEchoBossPortrait, false, false);
            dlg.RegisterPortrait("hollow_echo_wen", hollowEchoBossPortrait, false, false);
        }

        private void HandlePlayerKnockedOut(string _)
        {
            if (!_fortressCleared)
            {
                ResetEncounterToFreshState();
            }
        }

        private void HandleLateNightPassOut()
        {
            if (!_fortressCleared)
            {
                ResetEncounterToFreshState();
            }
        }

        public void ResetEncounterToFreshState()
        {
            if (_fortressCleared) return;

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.EndCinematicSlowMo(0f);
            }

            SetExitLocksActive(false);

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                if (child.name == "Ch4BossHudCanvas" || child.name == ExitLocksRootName) continue;
                Destroy(child.gameObject);
            }

            Ch4DarkMoonlightWave[] waves = UnityEngine.Object.FindObjectsByType<Ch4DarkMoonlightWave>(FindObjectsInactive.Include);
            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i] != null) Destroy(waves[i].gameObject);
            }

            _boss = null;
            _moths.Clear();
            _encounterTriggered = false;
            _bossSpawned = false;
            _bossDefeated = false;

            if (_hud != null)
            {
                _hud.ResetBarImmediate();
                _hud.SetVisible(false);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(FlagCh4BossEchoDefeated, false);
            }
        }

        private void EnsureHud()
        {
            if (_hud != null) return;
            _hud = GetComponent<Ch4BossHudView>();
            if (_hud == null) _hud = gameObject.AddComponent<Ch4BossHudView>();
            _hud.Initialize(hudFont);
        }

        private void EnsureExitLocksBuilt()
        {
            if (_exitLocksRoot != null) return;

            const int w = 64;
            const int h = 24;
            _sealTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _sealTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float band = Mathf.Exp(-Mathf.Pow((ny - 0.5f) / 0.24f, 2f));
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float edgeFade = Mathf.Sin(nx * Mathf.PI);
                    float wave = 0.85f + 0.15f * Mathf.Sin(nx * Mathf.PI * 6f);
                    float a = Mathf.Clamp01(band * edgeFade * wave);
                    Color c = Color.Lerp(new Color(0.54f, 0.24f, 0.94f, a * 0.82f), new Color(0.92f, 0.82f, 1f, a * 0.96f), band * band);
                    _sealTex.SetPixel(x, y, c);
                }
            }
            _sealTex.Apply();
            _sealSprite = Sprite.Create(_sealTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);

            _exitLocksRoot = new GameObject(ExitLocksRootName);
            _exitLocksRoot.transform.SetParent(transform, false);
            _exitLocksRoot.transform.position = Vector3.zero;

            SpriteRenderer southSr = CreateBarrierSeal("Ch4_ExitSeal_South", new Vector2(0f, 2.25f), new Vector2(3.4f, 1.35f));
            SpriteRenderer northSr = CreateBarrierSeal("Ch4_ExitSeal_North", new Vector2(0f, 12.35f), new Vector2(3.4f, 1.35f));
            _exitLockVisuals = new SpriteRenderer[] { southSr, northSr };
            _exitLocksRoot.SetActive(false);
        }

        private SpriteRenderer CreateBarrierSeal(string goName, Vector2 worldPos, Vector2 size)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(_exitLocksRoot.transform, true);
            go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            go.layer = 10; // Obstacle

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sealSprite;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-worldPos.y * 100f) + 40;
            go.transform.localScale = new Vector3(size.x / 2.4f, size.y / 0.85f, 1f);
            return sr;
        }

        private void SetExitLocksActive(bool locked)
        {
            _exitsLocked = locked;
            if (_exitLocksRoot != null)
            {
                _exitLocksRoot.SetActive(locked);
            }
        }

        private void SyncFromFlags()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            var flags = GameRoot.Instance.Flags;
            if (flags.HasFlag(FlagCh4FortressCleared)
                || flags.HasFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved)
                || flags.HasFlag(Chapter4StateManager.FlagCh4Completed))
            {
                _encounterTriggered = true;
                _bossSpawned = true;
                _bossDefeated = true;
                _fortressCleared = true;
                SetExitLocksActive(false);
                if (_hud != null) _hud.SetVisible(false);
            }
        }

        private void Update()
        {
            if (_exitsLocked && _exitLockVisuals != null)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 5.2f);
                for (int i = 0; i < _exitLockVisuals.Length; i++)
                {
                    if (_exitLockVisuals[i] != null)
                    {
                        _exitLockVisuals[i].color = new Color(1f, 0.94f, 1f, pulse);
                    }
                }
            }

            if (_fortressCleared) return;

            bool gameplayActive = GameRoot.Instance == null
                || GameRoot.Instance.State == null
                || GameRoot.Instance.State.IsGameplayActive;

            if (_player == null)
            {
                _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (_player == null) return;
            }

            if ((_encounterTriggered || _bossSpawned) && _player.transform.position.y < -8.0f)
            {
                ResetEncounterToFreshState();
                return;
            }

            if (!_encounterTriggered && gameplayActive)
            {
                Vector3 p = _player.transform.position;
                if (p.y >= 3.95f && p.y <= 11.8f && p.x >= -7.5f && p.x <= 7.5f)
                {
                    TriggerBossIntroDialogue();
                }
                return;
            }

            if (_bossSpawned)
            {
                int aliveMoths = CountLivingMoths();
                bool bossAlive = _boss != null && !_boss.IsDefeated;

                if (_hud != null)
                {
                    bool inArena = _player.transform.position.y >= 2.6f && _player.transform.position.y <= 13.5f;
                    _hud.SetVisible(inArena && (bossAlive || aliveMoths > 0));
                    _hud.UpdateBossState(
                        bossAlive ? _boss.CurrentHP : 0,
                        bossMaxHp,
                        bossAlive ? _boss.CurrentPhase : 3,
                        aliveMoths,
                        bossAlive);
                }

                if (_bossDefeated && aliveMoths == 0)
                {
                    CompleteFortressEncounter();
                }
            }
        }

        private void LateUpdate()
        {
            if (!_bossSpawned || _fortressCleared) return;

            for (int i = 0; i < transform.childCount; i++)
            {
                Transform ch = transform.GetChild(i);
                if (ch == null || ch.name == "Ch4BossHudCanvas" || ch.name == ExitLocksRootName) continue;
                Vector3 pos = ch.position;
                float cx = Mathf.Clamp(pos.x, arenaMin.x, arenaMax.x);
                float cy = Mathf.Clamp(pos.y, arenaMin.y, arenaMax.y);
                if (Mathf.Abs(cx - pos.x) > 0.001f || Mathf.Abs(cy - pos.y) > 0.001f)
                {
                    ch.position = new Vector3(cx, cy, pos.z);
                }
            }
        }

        private void TriggerBossIntroDialogue()
        {
            _encounterTriggered = true;
            if (_player != null && _player.transform.position.y < 4.2f)
            {
                Vector3 p = _player.transform.position;
                _player.TeleportTo(new Vector2(Mathf.Clamp(p.x, -2.0f, 2.0f), 4.25f));
            }
            SetExitLocksActive(true);

            RegisterBossPortrait();
            DialogueManager dlg = GameRoot.Instance != null ? GameRoot.Instance.Dialogue : null;
            if (dlg != null)
            {
                dlg.StartQuickLines(new (string, string)[]
                {
                    ("Bóng Vọng Wen", "Bước thêm một bước nữa thôi... rồi ngươi cũng sẽ làm vỡ tan mọi thứ giống như ngày xưa."),
                    ("Wen", "Giọng nói đó... khuôn mặt đó... là chính mình sao?"),
                    ("Bóng Vọng Wen", "Ta là tất cả những đêm ngươi cắn răng chịu đựng một mình. Không cần Ông Bach, không cần Linh, cũng chẳng cần ai đứng cạnh — chỉ cần biến mất trong sương là sẽ không ai phải đau vì ngươi nữa."),
                    ("Lumi", "Đừng nghe nó, Wen! Màn sương đang mượn chính nỗi sợ trong lòng cậu để dựng nên chiếc gương giả này!"),
                    ("Wen", "...Nếu ngươi là nỗi sợ của ta, vậy hôm nay ta sẽ tự tay chém tan ngươi ngay tại Hành Lang Gương này!")
                }, SpawnBossAndInitialMoths);
            }
            else
            {
                SpawnBossAndInitialMoths();
            }
        }

        private void SpawnBossAndInitialMoths()
        {
            if (_bossSpawned) return;
            _bossSpawned = true;
            SetExitLocksActive(true);

            if (hollowEchoPrefab != null)
            {
                GameObject bossGo = Instantiate(hollowEchoPrefab, bossSpawnPos, Quaternion.identity, transform);
                bossGo.name = "Ch4Boss_HollowEchoWen";
                _boss = bossGo.GetComponent<Ch4HollowEchoController>();
                if (_boss != null)
                {
                    _boss.ConfigureAsChapter4Boss(
                        bossMaxHp, arenaMin, arenaMax, hollowEchoPrefab,
                        HandleBossPhaseChanged, HandleBossDefeated);
                }
            }

            SpawnSlowMoths(4, 6);
            if (_hud != null)
            {
                _hud.ResetBarImmediate();
                _hud.SetVisible(true);
            }
            GameEventBus.RaiseToastRequested("[!] Mọi lối thoát đã bị phong ấn! Hãy tiêu diệt Bóng Vọng Wen & đàn Bướm để mở khóa.");
        }

        private void HandleBossPhaseChanged(int newPhase)
        {
            RegisterBossPortrait();
            DialogueManager dlg = GameRoot.Instance != null ? GameRoot.Instance.Dialogue : null;
            if (newPhase == 2)
            {
                SpawnSlowMoths(3, 7);
                if (dlg != null)
                {
                    if (JuiceEffectsManager.Instance != null)
                    {
                        JuiceEffectsManager.Instance.BeginCinematicSlowMo(0.06f);
                    }
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Bóng Vọng Wen", "Ngươi vẫn cố gượng sao? Khi đôi chân nặng trĩu và bóng tối vây ba hướng, xem ngươi còn tự mình gánh nổi bao lâu!"),
                        ("Wen", "Ta không còn một mình nữa đâu!")
                    }, ReleasePhaseSlowMo);
                }
                else
                {
                    GameEventBus.RaiseToastRequested("[!] Bóng Vọng Wen bước vào Giai đoạn II — Phân Thân 3 Hướng!");
                }
            }
            else if (newPhase == 3)
            {
                SpawnSlowMoths(4, 8);
                if (dlg != null)
                {
                    if (JuiceEffectsManager.Instance != null)
                    {
                        JuiceEffectsManager.Instance.BeginCinematicSlowMo(0.06f);
                    }
                    dlg.StartQuickLines(new (string, string)[]
                    {
                        ("Bóng Vọng Wen", "Nếu không ai cần phải dựa vào ai... thì tại sao ánh trăng trên lưỡi liềm của ngươi lại ấm đến thế?!")
                    }, ReleasePhaseSlowMo);
                }
                else
                {
                    GameEventBus.RaiseToastRequested("[!] Bóng Vọng Wen bước vào Giai đoạn III — Cuồng Nộ!");
                }
            }
        }

        private void HandleBossDefeated(Ch4HollowEchoController defeatedBoss)
        {
            if (_bossDefeated) return;
            RegisterBossPortrait();
            _bossDefeated = true;

            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(FlagCh4BossEchoDefeated, true);
            }

            int remainingMoths = CountLivingMoths();
            DialogueManager dlg = GameRoot.Instance != null ? GameRoot.Instance.Dialogue : null;
            if (dlg != null)
            {
                if (JuiceEffectsManager.Instance != null)
                {
                    JuiceEffectsManager.Instance.BeginCinematicSlowMo(0.06f);
                }
                string lumiLine = remainingMoths > 0
                    ? "Bóng Vọng tan rồi! Chỉ cần quét sạch nốt " + remainingMoths + " con Bướm Hút Tốc Độ là phong ấn lối thoát và 4 Gương Đá sẽ mở!"
                    : "Bóng Vọng và đàn Bướm đều tan biến rồi! Phong ấn lối thoát và 4 Gương Đá đã hoàn toàn mở!";
                dlg.StartQuickLines(new (string, string)[]
                {
                    ("Bóng Vọng Wen", "...Thì ra... chia sẻ gánh nặng không phải là yếu đuối... Ánh sáng phía sau cánh gương... hãy đi tiếp thay phần ta."),
                    ("Lumi", lumiLine)
                }, ReleasePhaseSlowMo);
            }
        }

        private void ReleasePhaseSlowMo()
        {
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.EndCinematicSlowMo(0.25f);
            }
        }

        private void CompleteFortressEncounter()
        {
            if (_fortressCleared) return;
            _fortressCleared = true;

            SetExitLocksActive(false);
            if (_hud != null) _hud.SetVisible(false);
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(FlagCh4FortressCleared, true);
            }
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.18f, 0.14f);
            }
            GameEventBus.RaiseToastRequested("Pháo Đài Hành Lang Gương đã được thanh tẩy! Mọi lối thoát và 4 Gương Đá đã mở khóa.");
        }

        private void SpawnSlowMoths(int count, int cap)
        {
            if (lanternMothPrefab == null) return;
            int alive = CountLivingMoths();
            int toSpawn = Mathf.Min(count, Mathf.Max(0, cap - alive));
            for (int i = 0; i < toSpawn; i++)
            {
                float angle = (360f / Mathf.Max(1, toSpawn)) * i + Random.Range(-25f, 25f);
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(
                    Mathf.Clamp(Mathf.Cos(rad) * 5.2f, arenaMin.x, arenaMax.x),
                    Mathf.Clamp(7.6f + Mathf.Sin(rad) * 2.8f, arenaMin.y, arenaMax.y),
                    0f);
                GameObject mGo = Instantiate(lanternMothPrefab, pos, Quaternion.identity, transform);
                mGo.name = "Ch4Fortress_SlowMoth_" + (_moths.Count + 1);
                LanternMothController mc = mGo.GetComponent<LanternMothController>();
                if (mc != null)
                {
                    mc.ConfigureAsCh4SpeedDrainMoth(arenaMin, arenaMax);
                    _moths.Add(mc);
                }
            }
        }

        private int CountLivingMoths()
        {
            int count = 0;
            for (int i = _moths.Count - 1; i >= 0; i--)
            {
                if (_moths[i] == null || _moths[i].IsDefeated)
                {
                    _moths.RemoveAt(i);
                }
                else count++;
            }
            return count;
        }
    }
}
