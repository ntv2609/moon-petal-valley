using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// Tu dong gan bang "Kill Quai Theo Loai" (/kill @e[type=...]) vao menu F1 Debug
    /// ngay ben duoi cot DebugItemCheatColumn. Chi chay trong Editor hoac Debug Build.
    /// </summary>
    public class RuntimeDebugKillEnemyAddon : MonoBehaviour
    {
        private static RuntimeDebugKillEnemyAddon _instance;

        private Transform _panelRoot;
        private GameObject _killPanelGo;
        private float _retryAttachTimer;
        private float _countRefreshTimer;

        private TMP_Text _lblThorn;
        private TMP_Text _lblEcho;
        private TMP_Text _lblMoth;
        private TMP_Text _lblSlime;
        private TMP_Text _lblBigSlime;
        private TMP_Text _lblAll;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (_instance != null) return;
            GameObject go = new GameObject("RuntimeDebugKillEnemyAddon");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RuntimeDebugKillEnemyAddon>();
        }

        private void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;

            if (_killPanelGo == null)
            {
                _retryAttachTimer -= Time.unscaledDeltaTime;
                if (_retryAttachTimer <= 0f)
                {
                    _retryAttachTimer = 0.5f;
                    TryAttachToDebugOverlay();
                }
                return;
            }

            if (_panelRoot != null && _panelRoot.gameObject.activeInHierarchy)
            {
                _countRefreshTimer -= Time.unscaledDeltaTime;
                if (_countRefreshTimer <= 0f)
                {
                    _countRefreshTimer = 0.35f;
                    RefreshEnemyCounts();
                }
            }
        }

        private void TryAttachToDebugOverlay()
        {
            RuntimeDebugOverlay overlay = UnityEngine.Object.FindAnyObjectByType<RuntimeDebugOverlay>(FindObjectsInactive.Include);
            if (overlay == null) return;

            Transform panel = FindOverlayPanelRoot(overlay);
            if (panel == null) return;
            _panelRoot = panel;

            Transform existing = panel.Find("DebugKillEnemyPanel");
            if (existing != null) Destroy(existing.gameObject);

            TMP_Text sampleTmp = panel.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = sampleTmp != null ? sampleTmp.font : TMP_Settings.defaultFontAsset;

            GameObject box = new GameObject(
                "DebugKillEnemyPanel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            box.transform.SetParent(panel, false);
            _killPanelGo = box;

            LayoutElement le = box.GetComponent<LayoutElement>();
            le.ignoreLayout = true;

            RectTransform rt = box.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            // Nam gon ngay ben duoi DebugItemCheatColumn (x=736, y=0..-680)
            rt.anchoredPosition = new Vector2(736f, -692f);
            rt.sizeDelta = new Vector2(430f, 246f);

            Image bg = box.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.06f, 0.08f, 0.95f);

            CreateLabel(
                box.transform, "Header",
                "<b>KILL QUÁI THEO LOẠI (/kill @e[type=...])</b>",
                font, 14f, new Color(1f, 0.72f, 0.62f, 1f),
                new Vector2(10f, -10f), new Vector2(410f, 22f));

            CreateLabel(
                box.transform, "SubHeader",
                "Bấm để tiêu diệt tức thì toàn bộ quái cùng loại đang sống:",
                font, 11.5f, new Color(0.84f, 0.78f, 0.80f, 0.95f),
                new Vector2(10f, -32f), new Vector2(410f, 18f));

            float col1X = 10f;
            float col2X = 220f;
            float btnW = 200f;
            float btnH = 52f;
            float row1Y = -58f;
            float row2Y = -118f;
            float row3Y = -178f;

            _lblThorn = CreateKillButton(box.transform, "BtnKillThorn", font, new Vector2(col1X, row1Y), new Vector2(btnW, btnH),
                new Color(0.24f, 0.17f, 0.28f, 1f), () => KillEnemyType<ThornCrawlerController>("ThornCrawler"));

            _lblEcho = CreateKillButton(box.transform, "BtnKillEcho", font, new Vector2(col2X, row1Y), new Vector2(btnW, btnH),
                new Color(0.18f, 0.16f, 0.34f, 1f), () => KillEnemyType<Ch4HollowEchoController>("HollowEcho"));

            _lblMoth = CreateKillButton(box.transform, "BtnKillMoth", font, new Vector2(col1X, row2Y), new Vector2(btnW, btnH),
                new Color(0.16f, 0.26f, 0.30f, 1f), () => KillEnemyType<LanternMothController>("LanternMoth"));

            _lblSlime = CreateKillButton(box.transform, "BtnKillSlime", font, new Vector2(col2X, row2Y), new Vector2(btnW, btnH),
                new Color(0.18f, 0.27f, 0.22f, 1f), () => KillEnemyType<GloomSlimeController>("GloomSlime"));

            _lblBigSlime = CreateKillButton(box.transform, "BtnKillBigSlime", font, new Vector2(col1X, row3Y), new Vector2(btnW, btnH),
                new Color(0.28f, 0.22f, 0.16f, 1f), () => KillEnemyType<BigGloomSlimeController>("BigGloomSlime"));

            _lblAll = CreateKillButton(box.transform, "BtnKillAll", font, new Vector2(col2X, row3Y), new Vector2(btnW, btnH),
                new Color(0.56f, 0.14f, 0.18f, 1f), KillAllEnemies);

            RefreshEnemyCounts();
        }

        private static Transform FindOverlayPanelRoot(RuntimeDebugOverlay overlay)
        {
            Transform[] children = overlay.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name == "DebugItemCheatColumn" && children[i].parent != null)
                {
                    return children[i].parent;
                }
            }
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && (children[i].name == "DebugPanelRoot" || children[i].name == "DebugPanel"))
                {
                    return children[i];
                }
            }
            Button anyBtn = overlay.GetComponentInChildren<Button>(true);
            if (anyBtn != null && anyBtn.transform.parent != null)
            {
                return anyBtn.transform.parent;
            }
            return null;
        }

        private static TMP_Text CreateLabel(
            Transform parent, string name, string text, TMP_FontAsset font,
            float size, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.text = text;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TMP_Text CreateKillButton(
            Transform parent, string name, TMP_FontAsset font,
            Vector2 pos, Vector2 sizeDelta, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnGo = new GameObject(
                name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);

            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Image img = btnGo.GetComponent<Image>();
            img.color = bgColor;

            Button btn = btnGo.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(6f, 4f);
            lrt.offsetMax = new Vector2(-6f, -4f);

            TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 12.5f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static int CountLiving<T>() where T : MonoBehaviour, IDamageable
        {
            T[] list = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
            int count = 0;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && !list[i].IsDefeated) count++;
            }
            return count;
        }

        private static int KillAllOfType<T>() where T : MonoBehaviour, IDamageable
        {
            T[] list = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);
            int killed = 0;
            for (int i = 0; i < list.Length; i++)
            {
                T enemy = list[i];
                if (enemy == null || enemy.IsDefeated) continue;
                enemy.TakePurifyDamage(999999, Vector2.up, 0f);
                killed++;
            }
            return killed;
        }

        private void KillEnemyType<T>(string typeTag) where T : MonoBehaviour, IDamageable
        {
            int killed = KillAllOfType<T>();
            GameEventBus.RaiseToastRequested(killed > 0
                ? "[F1] /kill @e[type=" + typeTag + "] -> Đã tiêu diệt " + killed + " quái."
                : "[F1] /kill @e[type=" + typeTag + "] -> Không có quái nào đang sống.");
            RefreshEnemyCounts();
        }

        private void KillAllEnemies()
        {
            int total = 0;
            total += KillAllOfType<ThornCrawlerController>();
            total += KillAllOfType<Ch4HollowEchoController>();
            total += KillAllOfType<LanternMothController>();
            total += KillAllOfType<GloomSlimeController>();
            total += KillAllOfType<BigGloomSlimeController>();

            GameEventBus.RaiseToastRequested(total > 0
                ? "[F1] /kill @e[type=AllEnemies] -> Đã quét sạch " + total + " quái."
                : "[F1] Không có quái nào đang sống trên bản đồ.");
            RefreshEnemyCounts();
        }

        private void RefreshEnemyCounts()
        {
            int cThorn = CountLiving<ThornCrawlerController>();
            int cEcho = CountLiving<Ch4HollowEchoController>();
            int cMoth = CountLiving<LanternMothController>();
            int cSlime = CountLiving<GloomSlimeController>();
            int cBig = CountLiving<BigGloomSlimeController>();
            int total = cThorn + cEcho + cMoth + cSlime + cBig;

            if (_lblThorn != null) _lblThorn.text = "Bọ Gai (ThornCrawler)\n<color=#FFE082>[" + cThorn + " đang sống]</color>";
            if (_lblEcho != null) _lblEcho.text = "Bóng Vọng (HollowEcho)\n<color=#CE93D8>[" + cEcho + " đang sống]</color>";
            if (_lblMoth != null) _lblMoth.text = "Bướm Đèn (LanternMoth)\n<color=#80DEEA>[" + cMoth + " đang sống]</color>";
            if (_lblSlime != null) _lblSlime.text = "Slime Nhỏ (GloomSlime)\n<color=#A5D6A7>[" + cSlime + " đang sống]</color>";
            if (_lblBigSlime != null) _lblBigSlime.text = "Slime Lớn (BigGloom)\n<color=#FFCC80>[" + cBig + " đang sống]</color>";
            if (_lblAll != null) _lblAll.text = "<b>DIỆT TẤT CẢ QUÁI</b>\n<color=#FFF59D>[Tổng: " + total + "]</color>";
        }
    }
}
