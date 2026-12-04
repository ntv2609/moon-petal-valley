using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Inventory;
using MoonpetalValley.Chapter2;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Giao dien Lo Ren Bac cua Ong Bach (Step 55).
    /// Ren Liem Anh Trang Bac (thay the truc tiep vao slot Liem cu trong tui, khong de them slot thua).
    /// </summary>
    public class Ch4SilverForgeUIView : MonoBehaviour
    {
        public static Ch4SilverForgeUIView Instance { get; private set; }

        public const string SilverShardItemId = "item_silver_mist_shard";
        public const string SilverSickleItemId = "item_silver_moon_sickle";
        public const int RequiredShardCount = 5;

        private GameObject _panelRoot;
        private Image _iconPreview;
        private TMP_Text _requirementText;
        private TMP_Text _statusText;
        private Button _forgeButton;
        private TMP_Text _forgeButtonText;
        private bool _isOpen;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUI();
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!_isOpen) return;
            bool escPressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) escPressed = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
#endif
            if (escPressed) Close();
        }

        public void Open()
        {
            if (_panelRoot == null) BuildUI();
            _isOpen = true;
            _panelRoot.SetActive(true);
            RefreshView();
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.BundleUI);
            }
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            if (_panelRoot != null) _panelRoot.SetActive(false);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState == GameState.BundleUI)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }
        }

        private void RefreshView()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null || GameRoot.Instance.Flags == null)
                return;

            InventoryManager inv = GameRoot.Instance.Inventory;
            StoryFlagManager flags = GameRoot.Instance.Flags;

            ItemData silverSickle = inv.GetItemDataById(SilverSickleItemId);
            if (_iconPreview != null && silverSickle != null && silverSickle.icon != null)
            {
                _iconPreview.sprite = silverSickle.icon;
                _iconPreview.color = Color.white;
            }

            bool alreadyForged = flags.HasFlag(Chapter4StateManager.FlagCh4SilverSickleForged);
            int shardCount = inv.GetItemCount(SilverShardItemId);
            bool hasBaseSickle = inv.HasItem("item_moon_sickle_lv2", 1) || inv.HasItem("item_moon_sickle", 1) || inv.HasItem(SilverSickleItemId, 1);

            if (_requirementText != null)
            {
                string shardColor = shardCount >= RequiredShardCount ? "#7FF0B8" : "#FF968A";
                string sickleColor = hasBaseSickle ? "#7FF0B8" : "#FF968A";
                _requirementText.text =
                    "Nguyên liệu rèn:\n" +
                    "- <color=" + shardColor + ">Mảnh Bạc Sương: " + shardCount + "/" + RequiredShardCount + "</color>\n" +
                    "- <color=" + sickleColor + ">Liềm Ánh Trăng cũ: " + (hasBaseSickle ? "Đã sẵn sàng (thay thế tại chỗ)" : "Thiếu") + "</color>\n\n" +
                    "<color=#B8E6FF>Hiệu ứng: +55% sát thương thanh tẩy & chặt đứt Rễ Sương Rừng Bắc.</color>";
            }

            if (alreadyForged)
            {
                if (_statusText != null) _statusText.text = "<color=#7FF0B8>Đã rèn thành công Liềm Ánh Trăng Bạc!</color>";
                if (_forgeButton != null) _forgeButton.interactable = false;
                if (_forgeButtonText != null) _forgeButtonText.text = "ĐÃ RÈN XONG";
            }
            else
            {
                bool canForge = shardCount >= RequiredShardCount && hasBaseSickle;
                if (_statusText != null)
                {
                    _statusText.text = canForge
                        ? "<color=#FFE699>Đủ nguyên liệu! Bấm nút bên dưới để Ông Bach tôi lưỡi bạc.</color>"
                        : "<color=#D0DCE8>Tìm thêm Mảnh Bạc Sương ở ổ Bọ Gai phía Bắc để rèn.</color>";
                }
                if (_forgeButton != null) _forgeButton.interactable = canForge;
                if (_forgeButtonText != null) _forgeButtonText.text = canForge ? "RÈN LIỀM BẠC" : "CHƯA ĐỦ ĐỒ";
            }
        }

        private void OnClickForge()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null || GameRoot.Instance.Flags == null)
                return;

            InventoryManager inv = GameRoot.Instance.Inventory;
            StoryFlagManager flags = GameRoot.Instance.Flags;
            if (flags.HasFlag(Chapter4StateManager.FlagCh4SilverSickleForged)) return;

            int shardCount = inv.GetItemCount(SilverShardItemId);
            if (shardCount < RequiredShardCount)
            {
                GameEventBus.RaiseToastRequested("Chưa đủ " + RequiredShardCount + " Mảnh Bạc Sương!");
                RefreshView();
                return;
            }

            inv.RemoveItem(SilverShardItemId, RequiredShardCount);

            // Thay the truc tiep Liem cu vao dung slot Hotbar (khong de them item thua)
            bool replaced = false;
            if (inv.HasItem("item_moon_sickle_lv2", 1))
            {
                replaced = inv.ReplaceItemInPlace("item_moon_sickle_lv2", SilverSickleItemId);
                if (inv.HasItem("item_moon_sickle", 1))
                    inv.RemoveItem("item_moon_sickle", inv.GetItemCount("item_moon_sickle"));
            }
            else if (inv.HasItem("item_moon_sickle", 1))
            {
                replaced = inv.ReplaceItemInPlace("item_moon_sickle", SilverSickleItemId);
            }

            if (!replaced && !inv.HasItem(SilverSickleItemId, 1))
            {
                inv.AddItemById(SilverSickleItemId, 1, false);
            }

            flags.SetFlag(Chapter4StateManager.FlagCh4SilverSickleForged, true);
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4ForgeSilverSfx();
            KaelForgeUIView.SyncForgePassiveModifiers();
            GameEventBus.RaiseToastRequested("Đã rèn thành công: Liềm Ánh Trăng Bạc (+55% sát thương)!");

            Close();

            // Hoan ho & thoai chuc mung tu Ong Bach va Lumi
            Ch4CampNPCInteractable[] campNpcs = UnityEngine.Object.FindObjectsByType<Ch4CampNPCInteractable>(FindObjectsInactive.Exclude);
            for (int i = 0; i < campNpcs.Length; i++)
            {
                campNpcs[i].TriggerCheer(2.6f);
            }

            if (GameRoot.Instance.Dialogue != null)
            {
                GameRoot.Instance.Dialogue.StartQuickLines(new (string, string)[]
                {
                    ("Ông Bach", "Keng! Xong rồi! Bạc sương ăn rất ngọt vào lưỡi liềm của Bà cháu đấy, Wen."),
                    ("Lumi", "Oa! Lưỡi liềm phát sáng như ánh trăng rằm luôn! Đám Rễ Sương phía trước hết đường chặn mình rồi!"),
                    ("Wen", "Nhẹ tay hơn hẳn, mà ánh sáng ấm quá... Cảm ơn Ông Bach nhiều lắm."),
                    ("Ông Bach", "Đi cẩn thận nhé cháu. Qua khỏi Rừng Sương Cổ là Hành Lang Gương Đá, nhớ giữ vững nhịp thở.")
                });
            }
        }

        private void BuildUI()
        {
            GameObject cGo = new GameObject("Ch4SilverForgeCanvas");
            cGo.transform.SetParent(transform, false);
            Canvas canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 66;
            CanvasScaler scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            _panelRoot = new GameObject("SilverForgeModal", typeof(RectTransform), typeof(Image));
            _panelRoot.transform.SetParent(cGo.transform, false);
            RectTransform rt = _panelRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(760f, 440f);
            _panelRoot.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.16f, 0.96f);

            Outline border = _panelRoot.AddComponent<Outline>();
            border.effectColor = new Color(0.58f, 0.84f, 0.96f, 0.85f);
            border.effectDistance = new Vector2(3f, -3f);

            // Title
            CreateText(_panelRoot.transform, "Title", "LÒ RÈN BẠC DÃ CHIẾN - ÔNG BACH", 26,
                new Color(0.78f, 0.94f, 1f, 1f), TextAlignmentOptions.Center,
                new Vector2(0f, 175f), new Vector2(680f, 44f));

            // Item Icon Box
            GameObject iconBox = new GameObject("IconBox", typeof(RectTransform), typeof(Image));
            iconBox.transform.SetParent(_panelRoot.transform, false);
            RectTransform irt = iconBox.GetComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(-245f, 40f);
            irt.sizeDelta = new Vector2(130f, 130f);
            iconBox.GetComponent<Image>().color = new Color(0.14f, 0.19f, 0.26f, 1f);

            GameObject iconGo = new GameObject("IconImg", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(iconBox.transform, false);
            RectTransform imgRt = iconGo.GetComponent<RectTransform>();
            imgRt.anchorMin = new Vector2(0.12f, 0.12f);
            imgRt.anchorMax = new Vector2(0.88f, 0.88f);
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            _iconPreview = iconGo.GetComponent<Image>();
            _iconPreview.preserveAspect = true;

            CreateText(_panelRoot.transform, "ItemTitle", "Liềm Ánh Trăng Bạc", 22,
                new Color(0.95f, 0.98f, 1f, 1f), TextAlignmentOptions.Left,
                new Vector2(75f, 108f), new Vector2(460f, 34f));

            _requirementText = CreateText(_panelRoot.transform, "ReqText", "", 18,
                new Color(0.88f, 0.93f, 0.98f, 1f), TextAlignmentOptions.TopLeft,
                new Vector2(75f, 15f), new Vector2(460f, 145f));

            _statusText = CreateText(_panelRoot.transform, "StatusText", "", 18,
                new Color(1f, 0.92f, 0.65f, 1f), TextAlignmentOptions.Center,
                new Vector2(0f, -95f), new Vector2(680f, 38f));

            // Forge button
            _forgeButton = CreateButton(_panelRoot.transform, "BtnForge", "RÈN LIỀM BẠC",
                new Color(0.20f, 0.52f, 0.68f, 1f), new Vector2(-120f, -162f), new Vector2(240f, 52f), out _forgeButtonText);
            _forgeButton.onClick.AddListener(OnClickForge);

            // Close button
            Button closeBtn = CreateButton(_panelRoot.transform, "BtnClose", "Đóng [ESC]",
                new Color(0.32f, 0.34f, 0.40f, 1f), new Vector2(150f, -162f), new Vector2(180f, 52f), out _);
            closeBtn.onClick.AddListener(Close);
        }

        private static TMP_Text CreateText(Transform parent, string name, string content, float fontSize, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TMP_Text tmp = go.GetComponent<TextMeshProUGUI>();
            if (JuiceEffectsManager.Instance != null && JuiceEffectsManager.Instance.VnFont != null)
                tmp.font = JuiceEffectsManager.Instance.VnFont;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color bg, Vector2 pos, Vector2 size, out TMP_Text labelTmp)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.GetComponent<Image>().color = bg;
            Button btn = go.GetComponent<Button>();
            labelTmp = CreateText(go.transform, "Label", label, 19, Color.white, TextAlignmentOptions.Center, Vector2.zero, size);
            return btn;
        }
    }
}
