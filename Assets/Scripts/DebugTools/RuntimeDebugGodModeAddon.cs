using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.DebugTools
{
    /// <summary>
    /// Tu dong gan nut Bat Tu (God Mode) vao bang F1 Debug (RuntimeDebugOverlay)
    /// va hien thi huy hieu nho [GOD MODE] o goc man hinh khi dang bat.
    /// </summary>
    public class RuntimeDebugGodModeAddon : MonoBehaviour
    {
        private static RuntimeDebugGodModeAddon _instance;
        private Button _godModeButton;
        private TMP_Text _godModeButtonLabel;
        private Image _godModeButtonBg;
        private GameObject _hudBadgeRoot;
        private float _retryAttachTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (_instance != null) return;
            GameObject go = new GameObject("RuntimeDebugGodModeAddon");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RuntimeDebugGodModeAddon>();
        }

        private void OnEnable()
        {
            PlayerStatsController.OnGodModeChanged += HandleGodModeChanged;
        }

        private void OnDisable()
        {
            PlayerStatsController.OnGodModeChanged -= HandleGodModeChanged;
        }

        private void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;
            if (_godModeButton == null)
            {
                _retryAttachTimer -= Time.unscaledDeltaTime;
                if (_retryAttachTimer <= 0f)
                {
                    _retryAttachTimer = 0.5f;
                    TryAttachToDebugOverlay();
                }
            }
        }

        private void TryAttachToDebugOverlay()
        {
            RuntimeDebugOverlay overlay = UnityEngine.Object.FindAnyObjectByType<RuntimeDebugOverlay>(FindObjectsInactive.Include);
            if (overlay == null) return;

            // Find panelRoot (first child with Image or Button children)
            Transform panel = overlay.transform.Find("DebugPanel");
            if (panel == null)
            {
                Button anyBtn = overlay.GetComponentInChildren<Button>(true);
                if (anyBtn != null && anyBtn.transform.parent != null)
                {
                    panel = anyBtn.transform.parent;
                }
            }
            if (panel == null) return;

            Transform existing = panel.Find("Btn_DebugGodMode");
            if (existing != null)
            {
                _godModeButton = existing.GetComponent<Button>();
                _godModeButtonBg = existing.GetComponent<Image>();
                _godModeButtonLabel = existing.GetComponentInChildren<TMP_Text>(true);
                RefreshVisuals();
                return;
            }

            TMP_Text sampleTmp = panel.GetComponentInChildren<TMP_Text>(true);
            TMP_FontAsset font = sampleTmp != null ? sampleTmp.font : TMP_Settings.defaultFontAsset;

            GameObject btnGo = new GameObject(
                "Btn_DebugGodMode",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(panel, false);
            btnGo.transform.SetAsLastSibling();

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = 28f;
            le.minHeight = 26f;

            _godModeButtonBg = btnGo.GetComponent<Image>();
            _godModeButton = btnGo.GetComponent<Button>();
            _godModeButton.onClick.AddListener(OnClickToggleGodMode);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(6f, 2f);
            lrt.offsetMax = new Vector2(-6f, -2f);

            _godModeButtonLabel = lblGo.GetComponent<TextMeshProUGUI>();
            _godModeButtonLabel.font = font;
            _godModeButtonLabel.fontSize = 13f;
            _godModeButtonLabel.alignment = TextAlignmentOptions.Center;
            _godModeButtonLabel.color = Color.white;

            BuildHudBadge(overlay.transform, font);
            RefreshVisuals();
        }

        private void BuildHudBadge(Transform canvasParent, TMP_FontAsset font)
        {
            if (_hudBadgeRoot != null) return;
            Transform rootCanvas = canvasParent;
            Canvas c = canvasParent.GetComponentInParent<Canvas>();
            if (c != null) rootCanvas = c.transform;

            GameObject badge = new GameObject("GodModeHudBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badge.transform.SetParent(rootCanvas, false);
            RectTransform rt = badge.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-14f, -14f);
            rt.sizeDelta = new Vector2(138f, 26f);

            Image bg = badge.GetComponent<Image>();
            bg.color = new Color(0.55f, 0.14f, 0.22f, 0.88f);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(badge.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = 13f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.94f, 0.72f, 1f);
            tmp.text = "<b>[GOD MODE]</b>";
            tmp.raycastTarget = false;

            _hudBadgeRoot = badge;
            _hudBadgeRoot.SetActive(false);
        }

        private void OnClickToggleGodMode()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Stats == null) return;
            bool on = GameRoot.Instance.Stats.ToggleGodMode();
            GameEventBus.RaiseToastRequested(on
                ? "[F1] Đã BẬT chế độ Bất Tử (God Mode: miễn sát thương & không tụt Thể lực)."
                : "[F1] Đã TẮT chế độ Bất Tử (God Mode).");
            RefreshVisuals();
        }

        private void HandleGodModeChanged(bool _)
        {
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            bool on = GameRoot.Instance != null && GameRoot.Instance.Stats != null && GameRoot.Instance.Stats.IsGodMode;
            if (_godModeButtonLabel != null)
            {
                _godModeButtonLabel.text = on ? "<b>BẤT TỬ (GOD MODE): BẬT</b>" : "Bất Tử (God Mode): TẮT";
            }
            if (_godModeButtonBg != null)
            {
                _godModeButtonBg.color = on
                    ? new Color(0.72f, 0.18f, 0.24f, 1f)
                    : new Color(0.20f, 0.26f, 0.34f, 1f);
            }
            if (_hudBadgeRoot != null)
            {
                _hudBadgeRoot.SetActive(on);
            }
        }
    }
}
