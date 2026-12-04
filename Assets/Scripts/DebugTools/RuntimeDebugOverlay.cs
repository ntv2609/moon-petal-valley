using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Farming;
using MoonpetalValley.Inventory;
using MoonpetalValley.Player;
using MoonpetalValley.Chapter2;

namespace MoonpetalValley.DebugTools
{
    public class RuntimeDebugOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button btnTestToast;
        [SerializeField] private Button btnToggleTestFlag;
        [SerializeField] private Button btnClearFlags;
        [SerializeField] private Button btnTogglePause;
        [SerializeField] private Button btnTpGreenhouse;
        [SerializeField] private Button btnTpVillage;
        [SerializeField] private Button btnTpGarden;
        [SerializeField] private Button btnTpForest;
        [SerializeField] private Button btnTimePlus2H;
        [SerializeField] private Button btnTimeSetDusk;
        [SerializeField] private Button btnTimeNextDay;
        [SerializeField] private Button btnRestoreStats;
        [SerializeField] private Button btnForceExhaust;
        [SerializeField] private Button btnDamageLightHP;
        [SerializeField] private Button btnGiveTestKit;
        [SerializeField] private Button btnWaterAllCrops;
        [SerializeField] private Button btnSkipPrologue;
        [SerializeField] private Button btnGiveSickle;
        [SerializeField] private Button btnPrepClimax;

        private bool _isOpen;
        private float _refreshTimer;
        private GameObject _ch2ColumnRoot;
        private GameObject _itemCheatColumnRoot;
        private const string TestFlagId = "flag_debug_step1_verified";

        // Item Cheat Spawner state
        private TMP_InputField _itemSearchInput;
        private Transform _itemListContent;
        private TMP_Text _itemCountSummaryText;
        private int _cheatQty = 1;
        private int _cheatCategoryFilter = 0; // 0=All, 1=Tool, 2=Seed/Crop, 3=Material, 4=Consumable, 5=Key/Quest
        private string _cheatSearchQuery = "";
        private readonly List<Button> _qtyButtons = new List<Button>();
        private readonly List<Button> _catButtons = new List<Button>();
        private readonly List<GameObject> _spawnedItemRows = new List<GameObject>();
        private bool _lockedStateForTyping;
        private GameState _stateBeforeTyping = GameState.Gameplay;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);

            if (btnTestToast != null) btnTestToast.onClick.AddListener(() => GameEventBus.RaiseToastRequested("Kiểm thử thông báo tiếng Việt có dấu thành công!"));
            if (btnToggleTestFlag != null) btnToggleTestFlag.onClick.AddListener(() =>
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                {
                    GameRoot.Instance.Flags.SetFlag(TestFlagId, !GameRoot.Instance.Flags.HasFlag(TestFlagId));
                    RefreshStatusText();
                }
            });
            if (btnClearFlags != null) btnClearFlags.onClick.AddListener(() =>
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                {
                    GameRoot.Instance.Flags.ClearAllFlags();
                    StoryProgressionPresets.ClearAllChapter2State();
                    StoryProgressionPresets.ClearAllChapter3State();
            StoryProgressionPresets.ClearAllChapter4State();
                    StoryProgressionPresets.ClearAllChapter4State();
                    StoryProgressionPresets.RefreshActiveSceneWorldObjects();
                    RefreshStatusText();
                }
            });
            if (btnTogglePause != null) btnTogglePause.onClick.AddListener(OnClickTogglePause);
            if (btnTpGreenhouse != null) btnTpGreenhouse.onClick.AddListener(() => TeleportTo("Spawn_Greenhouse"));
            if (btnTpVillage != null) btnTpVillage.onClick.AddListener(() => TeleportTo("Spawn_Village"));
            if (btnTpGarden != null) btnTpGarden.onClick.AddListener(() => TeleportTo("Spawn_BachGarden"));
            if (btnTpForest != null) btnTpForest.onClick.AddListener(() => TeleportTo("Spawn_ForestEdge"));
            if (btnTimePlus2H != null) btnTimePlus2H.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Time != null) GameRoot.Instance.Time.AddHours(2f); RefreshStatusText(); });
            if (btnTimeSetDusk != null) btnTimeSetDusk.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Time != null) GameRoot.Instance.Time.SetHour(19.83f); RefreshStatusText(); });
            if (btnTimeNextDay != null) btnTimeNextDay.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Time != null) GameRoot.Instance.Time.AdvanceToNextDay(); RefreshStatusText(); });
            if (btnRestoreStats != null) btnRestoreStats.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Stats != null) GameRoot.Instance.Stats.RestoreStats(100, 100, true); RefreshStatusText(); });
            if (btnForceExhaust != null) btnForceExhaust.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Stats != null) GameRoot.Instance.Stats.ConsumeStamina(999, true); RefreshStatusText(); });
            if (btnDamageLightHP != null) btnDamageLightHP.onClick.AddListener(() => { if (GameRoot.Instance != null && GameRoot.Instance.Stats != null) GameRoot.Instance.Stats.TakeLightDamage(25, true); RefreshStatusText(); });
            if (btnGiveTestKit != null) btnGiveTestKit.onClick.AddListener(OnClickGiveTestKit);
            if (btnWaterAllCrops != null) btnWaterAllCrops.onClick.AddListener(() => { if (FarmGridManager.Instance != null) FarmGridManager.Instance.WaterAllTilesDebug(); RefreshStatusText(); });
            if (btnSkipPrologue != null) btnSkipPrologue.onClick.AddListener(OnClickSkipPrologue);
            if (btnGiveSickle != null) btnGiveSickle.onClick.AddListener(OnClickGiveSickle);
            if (btnPrepClimax != null) btnPrepClimax.onClick.AddListener(OnClickPrepClimax);

            BuildChapter2SideColumn();
            BuildItemCheatColumn();
        }

        private void OnEnable()
        {
            GameEventBus.OnStoryFlagChanged += OnAnyStateUpdated;
            GameEventBus.OnGameStateChanged += OnGameStateUpdated;
            GameEventBus.OnItemChanged += OnItemChangedRefreshCheat;
        }

        private void OnDisable()
        {
            GameEventBus.OnStoryFlagChanged -= OnAnyStateUpdated;
            GameEventBus.OnGameStateChanged -= OnGameStateUpdated;
            GameEventBus.OnItemChanged -= OnItemChangedRefreshCheat;
            ReleaseTypingStateLock();
        }

        private void Update()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) return;

            bool isTypingSearch = _isOpen && _itemSearchInput != null && _itemSearchInput.isFocused;
            SyncTypingStateLock(isTypingSearch);

            if (!isTypingSearch && WasF1PressedThisFrame()) TogglePanel();

            if (_isOpen)
            {
                _refreshTimer += Time.unscaledDeltaTime;
                if (_refreshTimer >= 0.25f) { _refreshTimer = 0f; RefreshStatusText(); }
            }
        }

        private void SyncTypingStateLock(bool isTyping)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.State == null) return;
            if (isTyping && !_lockedStateForTyping)
            {
                _stateBeforeTyping = GameRoot.Instance.State.CurrentState;
                if (_stateBeforeTyping == GameState.Gameplay)
                {
                    GameRoot.Instance.State.SetState(GameState.DebugMenu);
                    _lockedStateForTyping = true;
                }
            }
            else if (!isTyping && _lockedStateForTyping)
            {
                ReleaseTypingStateLock();
            }
        }

        private void ReleaseTypingStateLock()
        {
            if (!_lockedStateForTyping) return;
            _lockedStateForTyping = false;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState == GameState.DebugMenu)
            {
                GameRoot.Instance.State.SetState(_stateBeforeTyping);
            }
        }

        private bool WasF1PressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.f1Key.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F1)) return true;
#endif
            return false;
        }

        public void TogglePanel()
        {
            _isOpen = !_isOpen;
            if (!_isOpen) ReleaseTypingStateLock();
            if (panelRoot != null) panelRoot.SetActive(_isOpen);
            if (_ch2ColumnRoot != null) _ch2ColumnRoot.SetActive(_isOpen);
            if (_itemCheatColumnRoot != null) _itemCheatColumnRoot.SetActive(_isOpen);
            if (_isOpen)
            {
                RefreshStatusText();
                RefreshCheatItemList();
            }
        }

        private void OnItemChangedRefreshCheat(string _, int __)
        {
            if (_isOpen) RefreshCheatItemList();
        }

        // =========================================================================
        // COLUMN 4: UNIVERSAL ITEM CHEAT SPAWNER
        // =========================================================================
        private void BuildItemCheatColumn()
        {
            if (panelRoot == null) return;

            Transform oldCol = panelRoot.transform.Find("DebugItemCheatColumn");
            if (oldCol != null) Destroy(oldCol.gameObject);

            GameObject colGo = new GameObject(
                "DebugItemCheatColumn",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            colGo.transform.SetParent(panelRoot.transform, false);
            _itemCheatColumnRoot = colGo;

            colGo.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform colRect = colGo.GetComponent<RectTransform>();
            colRect.anchorMin = new Vector2(1f, 1f);
            colRect.anchorMax = new Vector2(1f, 1f);
            colRect.pivot = new Vector2(0f, 1f);
            // Sits cleanly to the right of DebugCh3SideColumn (x=384, w=340 -> 724 + 12px gap = 736)
            colRect.anchoredPosition = new Vector2(736f, 0f);
            colRect.sizeDelta = new Vector2(430f, 680f);

            colGo.GetComponent<Image>().color = new Color(0.06f, 0.10f, 0.12f, 0.95f);

            TMP_FontAsset font = statusText != null ? statusText.font : TMP_Settings.defaultFontAsset;

            // 1. Header
            CreateAnchoredLabel(
                colGo.transform, "CheatHeader", "<b>CHEAT ITEM (LẤY BẤT KỲ VẬT PHẨM)</b>", font, 14.5f,
                new Color(0.55f, 1.0f, 0.78f, 1f), TextAlignmentOptions.Left,
                new Vector2(10f, -10f), new Vector2(410f, 24f));

            // 2. Search Bar + Clear button
            BuildSearchInputRow(colGo.transform, font, -38f);

            // 3. Category Filter Row (6 compact buttons)
            BuildCategoryFilterRow(colGo.transform, font, -74f);

            // 4. Quantity Selector Row (x1, x5, x10, x50) + Refill Water
            BuildQuantityRow(colGo.transform, font, -106f);

            // 5. Count Summary Line
            _itemCountSummaryText = CreateAnchoredLabel(
                colGo.transform, "CountSummary", "Đang tải danh sách vật phẩm...", font, 12f,
                new Color(0.75f, 0.86f, 0.90f, 0.92f), TextAlignmentOptions.Left,
                new Vector2(10f, -138f), new Vector2(410f, 18f));

            // 6. Scrollable Item List
            BuildCheatScrollView(colGo.transform, -160f, 510f);

            UpdateQuantityButtonVisuals();
            UpdateCategoryButtonVisuals();
            colGo.SetActive(_isOpen);
        }

        private void BuildSearchInputRow(Transform parent, TMP_FontAsset font, float yPos)
        {
            GameObject inputGo = new GameObject(
                "SearchInput",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            inputGo.transform.SetParent(parent, false);
            RectTransform irt = inputGo.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 1f);
            irt.anchorMax = new Vector2(0f, 1f);
            irt.pivot = new Vector2(0f, 1f);
            irt.anchoredPosition = new Vector2(10f, yPos);
            irt.sizeDelta = new Vector2(368f, 30f);

            Image bg = inputGo.GetComponent<Image>();
            bg.color = new Color(0.12f, 0.16f, 0.22f, 1f);

            GameObject textArea = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(inputGo.transform, false);
            RectTransform tart = textArea.GetComponent<RectTransform>();
            tart.anchorMin = Vector2.zero;
            tart.anchorMax = Vector2.one;
            tart.offsetMin = new Vector2(8f, 2f);
            tart.offsetMax = new Vector2(-8f, -2f);

            GameObject phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
            phGo.transform.SetParent(textArea.transform, false);
            RectTransform phrt = phGo.GetComponent<RectTransform>();
            phrt.anchorMin = Vector2.zero;
            phrt.anchorMax = Vector2.one;
            phrt.offsetMin = Vector2.zero;
            phrt.offsetMax = Vector2.zero;
            TextMeshProUGUI phTmp = phGo.GetComponent<TextMeshProUGUI>();
            phTmp.font = font;
            phTmp.fontSize = 13f;
            phTmp.color = new Color(0.60f, 0.68f, 0.74f, 0.78f);
            phTmp.text = "Tìm tên vật phẩm hoặc itemID...";
            phTmp.alignment = TextAlignmentOptions.MidlineLeft;
            phTmp.textWrappingMode = TextWrappingModes.NoWrap;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(textArea.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            TextMeshProUGUI txtTmp = txtGo.GetComponent<TextMeshProUGUI>();
            txtTmp.font = font;
            txtTmp.fontSize = 13.5f;
            txtTmp.color = Color.white;
            txtTmp.alignment = TextAlignmentOptions.MidlineLeft;
            txtTmp.textWrappingMode = TextWrappingModes.NoWrap;

            _itemSearchInput = inputGo.GetComponent<TMP_InputField>();
            _itemSearchInput.textViewport = tart;
            _itemSearchInput.textComponent = txtTmp;
            _itemSearchInput.placeholder = phTmp;
            _itemSearchInput.fontAsset = font;
            _itemSearchInput.pointSize = 13.5f;
            _itemSearchInput.onValueChanged.AddListener(val =>
            {
                _cheatSearchQuery = val != null ? val.Trim() : "";
                RefreshCheatItemList();
            });

            // Clear 'X' Button
            CreateSmallButton(parent, "BtnClearSearch", "X", font, 13f,
                new Vector2(384f, yPos), new Vector2(36f, 30f),
                new Color(0.46f, 0.22f, 0.24f, 1f), () =>
                {
                    if (_itemSearchInput != null) _itemSearchInput.text = "";
                    _cheatSearchQuery = "";
                    RefreshCheatItemList();
                });
        }

        private void BuildCategoryFilterRow(Transform parent, TMP_FontAsset font, float yPos)
        {
            _catButtons.Clear();
            string[] labels = { "Tất cả", "Công cụ", "Hạt/Cây", "N.Liệu", "Ăn/Hồi", "N.Vụ" };
            float x = 10f;
            float w = 65f;
            for (int i = 0; i < labels.Length; i++)
            {
                int captured = i;
                Button btn = CreateSmallButton(parent, "Cat_" + i, labels[i], font, 11.5f,
                    new Vector2(x, yPos), new Vector2(w, 26f),
                    new Color(0.16f, 0.24f, 0.30f, 1f), () =>
                    {
                        _cheatCategoryFilter = captured;
                        UpdateCategoryButtonVisuals();
                        RefreshCheatItemList();
                    });
                _catButtons.Add(btn);
                x += w + 4f;
            }
        }

        private void BuildQuantityRow(Transform parent, TMP_FontAsset font, float yPos)
        {
            _qtyButtons.Clear();
            int[] qtys = { 1, 5, 10, 50 };
            float x = 10f;
            for (int i = 0; i < qtys.Length; i++)
            {
                int q = qtys[i];
                Button btn = CreateSmallButton(parent, "Qty_" + q, "x" + q, font, 12.5f,
                    new Vector2(x, yPos), new Vector2(56f, 26f),
                    new Color(0.20f, 0.34f, 0.28f, 1f), () =>
                    {
                        _cheatQty = q;
                        UpdateQuantityButtonVisuals();
                    });
                _qtyButtons.Add(btn);
                x += 60f;
            }

            // Quick utility: Refill Watering Can
            CreateSmallButton(parent, "BtnRefillWaterCheat", "Đầy Nước Bình", font, 12f,
                new Vector2(x + 8f, yPos), new Vector2(162f, 26f),
                new Color(0.16f, 0.38f, 0.56f, 1f), () =>
                {
                    if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                    {
                        GameRoot.Instance.Inventory.RefillWateringCan(true);
                    }
                });
        }

        private void BuildCheatScrollView(Transform parent, float yPos, float height)
        {
            GameObject scrollGo = new GameObject(
                "ItemCheatScrollView",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(parent, false);
            RectTransform srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(10f, yPos);
            srt.sizeDelta = new Vector2(410f, height);

            scrollGo.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.09f, 0.86f);

            GameObject viewportGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            RectTransform vprt = viewportGo.GetComponent<RectTransform>();
            vprt.anchorMin = Vector2.zero;
            vprt.anchorMax = Vector2.one;
            vprt.offsetMin = new Vector2(4f, 4f);
            vprt.offsetMax = new Vector2(-14f, -4f);

            GameObject contentGo = new GameObject(
                "Content",
                typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(2, 2, 2, 2);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Vertical Scrollbar
            GameObject sbGo = new GameObject("Scrollbar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Scrollbar));
            sbGo.transform.SetParent(scrollGo.transform, false);
            RectTransform sbrt = sbGo.GetComponent<RectTransform>();
            sbrt.anchorMin = new Vector2(1f, 0f);
            sbrt.anchorMax = new Vector2(1f, 1f);
            sbrt.pivot = new Vector2(1f, 0.5f);
            sbrt.sizeDelta = new Vector2(10f, -8f);
            sbrt.anchoredPosition = new Vector2(-2f, 0f);
            sbGo.GetComponent<Image>().color = new Color(0.14f, 0.18f, 0.24f, 0.9f);

            GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            handleGo.transform.SetParent(sbGo.transform, false);
            RectTransform hrt = handleGo.GetComponent<RectTransform>();
            hrt.anchorMin = Vector2.zero;
            hrt.anchorMax = Vector2.one;
            hrt.offsetMin = Vector2.zero;
            hrt.offsetMax = Vector2.zero;
            Image hImg = handleGo.GetComponent<Image>();
            hImg.color = new Color(0.45f, 0.75f, 0.65f, 0.95f);

            Scrollbar sb = sbGo.GetComponent<Scrollbar>();
            sb.handleRect = hrt;
            sb.targetGraphic = hImg;
            sb.direction = Scrollbar.Direction.BottomToTop;

            ScrollRect sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = vprt;
            sr.content = crt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 36f;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;

            _itemListContent = contentGo.transform;
        }

        private void UpdateQuantityButtonVisuals()
        {
            int[] qtys = { 1, 5, 10, 50 };
            for (int i = 0; i < _qtyButtons.Count && i < qtys.Length; i++)
            {
                Image img = _qtyButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = qtys[i] == _cheatQty
                        ? new Color(0.22f, 0.66f, 0.44f, 1f)
                        : new Color(0.16f, 0.22f, 0.26f, 1f);
                }
            }
        }

        private void UpdateCategoryButtonVisuals()
        {
            for (int i = 0; i < _catButtons.Count; i++)
            {
                Image img = _catButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = i == _cheatCategoryFilter
                        ? new Color(0.22f, 0.52f, 0.64f, 1f)
                        : new Color(0.14f, 0.19f, 0.25f, 1f);
                }
            }
        }

        private void RefreshCheatItemList()
        {
            if (_itemListContent == null) return;

            for (int i = 0; i < _spawnedItemRows.Count; i++)
            {
                if (_spawnedItemRows[i] != null) Destroy(_spawnedItemRows[i]);
            }
            _spawnedItemRows.Clear();

            InventoryManager inv = GameRoot.Instance != null ? GameRoot.Instance.Inventory : null;
            ItemDatabaseSO db = inv != null ? inv.Database : null;
            if (inv == null || db == null || db.allItems == null)
            {
                if (_itemCountSummaryText != null) _itemCountSummaryText.text = "Chưa nạp ItemDatabase.";
                return;
            }

            TMP_FontAsset font = statusText != null ? statusText.font : TMP_Settings.defaultFontAsset;
            string qLower = string.IsNullOrEmpty(_cheatSearchQuery) ? "" : _cheatSearchQuery.ToLowerInvariant();
            int totalValid = 0;
            int shownCount = 0;

            for (int i = 0; i < db.allItems.Count; i++)
            {
                ItemData item = db.allItems[i];
                if (item == null || string.IsNullOrEmpty(item.itemID)) continue;
                totalValid++;

                if (!MatchesCategoryFilter(item.category, _cheatCategoryFilter)) continue;

                string displayName = inv.GetLocalizedItemName(item);
                if (string.IsNullOrEmpty(displayName) || displayName.StartsWith("["))
                    displayName = item.itemID;

                if (!string.IsNullOrEmpty(qLower))
                {
                    bool hitName = displayName.ToLowerInvariant().Contains(qLower);
                    bool hitId = item.itemID.ToLowerInvariant().Contains(qLower);
                    if (!hitName && !hitId) continue;
                }

                CreateCheatItemRow(item, displayName, inv.GetItemCount(item.itemID), font);
                shownCount++;
            }

            if (_itemCountSummaryText != null)
            {
                _itemCountSummaryText.text = $"Hiển thị {shownCount}/{totalValid} vật phẩm | Bấm [+ Lấy] để thêm vào túi";
            }
        }

        private static bool MatchesCategoryFilter(ItemCategory cat, int filterIdx)
        {
            if (filterIdx == 0) return true;
            if (filterIdx == 1) return cat == ItemCategory.Tool;
            if (filterIdx == 2) return cat == ItemCategory.Seed || cat == ItemCategory.Crop || cat == ItemCategory.SeedBag;
            if (filterIdx == 3) return cat == ItemCategory.Material;
            if (filterIdx == 4) return cat == ItemCategory.Consumable;
            if (filterIdx == 5) return cat == ItemCategory.KeyItem || cat == ItemCategory.MoonpetalShard;
            return true;
        }

        private void CreateCheatItemRow(ItemData item, string displayName, int ownedCount, TMP_FontAsset font)
        {
            GameObject row = new GameObject(
                "CheatRow_" + item.itemID,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            row.transform.SetParent(_itemListContent, false);

            LayoutElement le = row.GetComponent<LayoutElement>();
            le.preferredHeight = 40f;
            le.minHeight = 40f;
            row.GetComponent<Image>().color = new Color(0.11f, 0.15f, 0.21f, 0.94f);

            // Icon
            GameObject icGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            icGo.transform.SetParent(row.transform, false);
            RectTransform icRt = icGo.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 0.5f);
            icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(6f, 0f);
            icRt.sizeDelta = new Vector2(30f, 30f);
            Image icImg = icGo.GetComponent<Image>();
            icImg.sprite = item.icon;
            icImg.preserveAspect = true;
            icImg.color = item.icon != null ? Color.white : new Color(1f, 1f, 1f, 0.15f);

            // Display Name + Owned count
            GameObject nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGo.transform.SetParent(row.transform, false);
            RectTransform nrt = nameGo.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 0.5f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.offsetMin = new Vector2(42f, 0f);
            nrt.offsetMax = new Vector2(-78f, -2f);
            TextMeshProUGUI nTmp = nameGo.GetComponent<TextMeshProUGUI>();
            nTmp.font = font;
            nTmp.fontSize = 13f;
            nTmp.color = new Color(0.98f, 0.95f, 0.84f, 1f);
            nTmp.alignment = TextAlignmentOptions.BottomLeft;
            nTmp.textWrappingMode = TextWrappingModes.NoWrap;
            nTmp.overflowMode = TextOverflowModes.Ellipsis;
            nTmp.text = ownedCount > 0 ? $"{displayName} <color=#7BE8A6>(x{ownedCount})</color>" : displayName;

            // Sub-label: itemID
            GameObject idGo = new GameObject("Id", typeof(RectTransform), typeof(TextMeshProUGUI));
            idGo.transform.SetParent(row.transform, false);
            RectTransform idrt = idGo.GetComponent<RectTransform>();
            idrt.anchorMin = new Vector2(0f, 0f);
            idrt.anchorMax = new Vector2(1f, 0.5f);
            idrt.offsetMin = new Vector2(42f, 2f);
            idrt.offsetMax = new Vector2(-78f, 0f);
            TextMeshProUGUI idTmp = idGo.GetComponent<TextMeshProUGUI>();
            idTmp.font = font;
            idTmp.fontSize = 10.5f;
            idTmp.color = new Color(0.58f, 0.68f, 0.78f, 0.90f);
            idTmp.alignment = TextAlignmentOptions.TopLeft;
            idTmp.textWrappingMode = TextWrappingModes.NoWrap;
            idTmp.overflowMode = TextOverflowModes.Ellipsis;
            idTmp.text = item.itemID;

            // [+ Lấy] Button
            GameObject btnGo = new GameObject("BtnGive", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(row.transform, false);
            RectTransform brt = btnGo.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 0.5f);
            brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-6f, 0f);
            brt.sizeDelta = new Vector2(66f, 28f);
            btnGo.GetComponent<Image>().color = new Color(0.20f, 0.56f, 0.36f, 1f);

            ItemData capturedItem = item;
            btnGo.GetComponent<Button>().onClick.AddListener(() => OnClickCheatGiveItem(capturedItem));

            GameObject lblGo = new GameObject("Lbl", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            TextMeshProUGUI lTmp = lblGo.GetComponent<TextMeshProUGUI>();
            lTmp.font = font;
            lTmp.fontSize = 12.5f;
            lTmp.color = Color.white;
            lTmp.alignment = TextAlignmentOptions.Center;
            lTmp.text = "+ Lấy";

            _spawnedItemRows.Add(row);
        }

        private void OnClickCheatGiveItem(ItemData item)
        {
            if (item == null || GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            int qty = item.maxStack <= 1 ? 1 : Mathf.Max(1, _cheatQty);
            bool added = GameRoot.Instance.Inventory.AddItem(item, qty, true);
            if (!added)
            {
                GameEventBus.RaiseToastRequested("Túi đồ đã đầy, không thể thêm thêm vật phẩm!");
            }
            if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            RefreshCheatItemList();
        }

        private static TMP_Text CreateAnchoredLabel(
            Transform parent, string name, string text, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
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
            tmp.alignment = align;
            tmp.text = text;
            return tmp;
        }

        private static Button CreateSmallButton(
            Transform parent, string name, string label, TMP_FontAsset font, float fontSize,
            Vector2 pos, Vector2 sizeDelta, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            GameObject lblGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(go.transform, false);
            RectTransform lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(2f, 1f);
            lrt.offsetMax = new Vector2(-2f, -1f);

            TextMeshProUGUI tmp = lblGo.GetComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.text = label;
            return btn;
        }

        // =========================================================================
        // COLUMN 2: CHAPTER 2 DEBUG (PRESERVED VERBATIM)
        // =========================================================================
        private void BuildChapter2SideColumn()
        {
            if (panelRoot == null) return;

            Transform oldInline = panelRoot.transform.Find("Ch2DebugSection");
            if (oldInline != null) Destroy(oldInline.gameObject);
            Transform oldSide = panelRoot.transform.Find("DebugCh2SideColumn");
            if (oldSide != null) Destroy(oldSide.gameObject);

            RectTransform leftRect = panelRoot.GetComponent<RectTransform>();
            if (leftRect != null && leftRect.sizeDelta.y > 960f)
                leftRect.sizeDelta = new Vector2(leftRect.sizeDelta.x, 960f);
            VerticalLayoutGroup leftVlg = panelRoot.GetComponent<VerticalLayoutGroup>();
            if (leftVlg != null)
            {
                leftVlg.spacing = 4f;
                leftVlg.padding = new RectOffset(10, 10, 10, 10);
            }

            GameObject colGo = new GameObject("DebugCh2SideColumn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
            colGo.transform.SetParent(panelRoot.transform, false);
            _ch2ColumnRoot = colGo;

            LayoutElement ignoreLe = colGo.GetComponent<LayoutElement>();
            ignoreLe.ignoreLayout = true;

            RectTransform colRect = colGo.GetComponent<RectTransform>();
            colRect.anchorMin = new Vector2(1f, 1f);
            colRect.anchorMax = new Vector2(1f, 1f);
            colRect.pivot = new Vector2(0f, 1f);
            colRect.anchoredPosition = new Vector2(12f, 0f);
            colRect.sizeDelta = new Vector2(360f, 520f);

            Image bg = colGo.GetComponent<Image>();
            bg.color = new Color(0.07f, 0.09f, 0.14f, 0.94f);

            VerticalLayoutGroup vlg = colGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 5f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = colGo.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_FontAsset font = statusText != null ? statusText.font : TMP_Settings.defaultFontAsset;

            GameObject headerGo = new GameObject("Ch2Header", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            headerGo.transform.SetParent(colGo.transform, false);
            TextMeshProUGUI headerTxt = headerGo.GetComponent<TextMeshProUGUI>();
            headerTxt.text = "<b>DEBUG CHƯƠNG 2 (8 GIAI ĐOẠN)</b>";
            headerTxt.font = font;
            headerTxt.fontSize = 15f;
            headerTxt.color = new Color(0.55f, 0.85f, 1f, 1f);
            headerTxt.alignment = TextAlignmentOptions.Left;
            LayoutElement headerLe = headerGo.GetComponent<LayoutElement>();
            headerLe.preferredHeight = 24f;

            Color cBlue = new Color(0.18f, 0.36f, 0.56f, 1f);
            Color cTeal = new Color(0.14f, 0.44f, 0.38f, 1f);
            Color cAmber = new Color(0.48f, 0.34f, 0.14f, 1f);
            Color cPurple = new Color(0.38f, 0.24f, 0.54f, 1f);
            Color cRed = new Color(0.52f, 0.20f, 0.24f, 1f);

            AddCh2Button(colGo.transform, font, "Vào Bờ Sông (Riverbank_Chapter2)", cBlue, OnClickEnterRiverbank);
            AddCh2Button(colGo.transform, font, "Vào Đầm Lầy Tây (WestSwamp_Chapter2)", cBlue, OnClickEnterWestSwamp);
            AddCh2Button(colGo.transform, font, "Về Làng Chính (Không Intro)", cBlue, OnClickReturnToVillage);

            AddCh2Button(colGo.transform, font, "S0: Reset Đầu Ch2 (Chưa Kéo Cầu)", cTeal, () => SyncCh2Stage(0));
            AddCh2Button(colGo.transform, font, "S2: Đêm Bờ Đông (Soi Phoi Gỗ)", cAmber, () => SyncCh2Stage(2));
            AddCh2Button(colGo.transform, font, "S3: Qua Đò Bờ Tây (Gặp Mara)", cAmber, () => SyncCh2Stage(3));
            AddCh2Button(colGo.transform, font, "S4: Có Khung Đèn -> Xin Dầu Mara", cAmber, () => SyncCh2Stage(4));
            AddCh2Button(colGo.transform, font, "S5a: Chiến Đấu Đầm Lầy (3 Đợt Quái)", cRed, () => SyncCh2Stage(50));
            AddCh2Button(colGo.transform, font, "S5b: Xong Đầm Lầy -> Soi Dư Âm 1", cPurple, () => SyncCh2Stage(51));
            AddCh2Button(colGo.transform, font, "S6: Bến Đò Gãy -> Soi Dư Âm 2", cPurple, () => SyncCh2Stage(6));
            AddCh2Button(colGo.transform, font, "S7: Chạy Ngay Đêm Chuyền Đèn", cAmber, () => SyncCh2Stage(7));
            AddCh2Button(colGo.transform, font, "S8: Hoàn Tất Ch2 (Cầu Đã Nối)", cPurple, () => SyncCh2Stage(8));
            AddCh2Button(colGo.transform, font, "Cấp Đủ Đồ Ch2 (2 Nửa Đèn + Bánh Mì)", cTeal, OnClickGiveCh2Kit);
        }

        private static void AddCh2Button(Transform parent, TMP_FontAsset font, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnGo = new GameObject("Btn_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(parent, false);

            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, 30f);

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            le.preferredHeight = 30f;
            le.minHeight = 30f;

            Image img = btnGo.GetComponent<Image>();
            img.color = bgColor;

            Button btn = btnGo.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(onClick);

            GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(btnGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);

            TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.font = font;
            tmp.fontSize = 13f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
        }

        private void OnClickEnterRiverbank()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag("flag_nv1_completed", true);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_EastEntrance";
            }
            SceneManager.LoadScene(Chapter2StateManager.Chapter2SceneName);
        }

        private void OnClickEnterWestSwamp()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag("flag_nv1_completed", true);
                GameRoot.Instance.Flags.SetFlag(Chapter2StateManager.FlagSwampUnlocked, true);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_SwampEntrance";
            }
            SceneManager.LoadScene(Chapter2StateManager.WestSwampSceneName);
        }

        private void OnClickReturnToVillage()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag("flag_intro_cutscene_done", true);
                GameRoot.Instance.Flags.SetFlag("flag_tutorial_done", true);
            }
            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_FromRiverbank";
            }
            SceneManager.LoadScene(Chapter2StateManager.MainVillageSceneName);
        }

        private void TeleportOrFallback(string spawnId, Vector2 fallbackPos)
        {
            if (WorldSpawnRegistry.Instance != null && WorldSpawnRegistry.Instance.TeleportPlayerTo(spawnId))
            {
                RefreshStatusText();
                return;
            }
            PlayerController2D pc = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (pc != null)
            {
                pc.TeleportTo(fallbackPos);
            }
            else
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player != null) player.transform.position = new Vector3(fallbackPos.x, fallbackPos.y, 0f);
            }
            RefreshStatusText();
        }

        private void SyncCh2Stage(int stageCode)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            var f = GameRoot.Instance.Flags;
            var inv = GameRoot.Instance.Inventory;

            int logicalStage = stageCode >= 50 ? 5 : stageCode;
            bool swampCleared = stageCode == 51 || logicalStage >= 6;

            StoryProgressionPresets.ApplyChapter1Complete();
            StoryProgressionPresets.ClearAllChapter3State();
            f.SetFlag("flag_ch2_entered_riverbank", true);

            f.SetFlag(Chapter2StateManager.FlagSoloBridgeFailed, logicalStage >= 1);
            f.SetFlag(Chapter2StateManager.FlagMetKael, logicalStage >= 2);
            f.SetFlag(Chapter2StateManager.FlagClue1Done, logicalStage >= 3);
            f.SetFlag(Chapter2StateManager.FlagMetMara, logicalStage >= 3);
            f.SetFlag(Chapter2StateManager.FlagClue2Done, logicalStage >= 4);
            f.SetFlag(Chapter2StateManager.FlagOtisMovedToCh2, logicalStage >= 4);
            f.SetFlag(Chapter2StateManager.FlagClue3Done, logicalStage >= 4);
            f.SetFlag(Chapter2StateManager.FlagKaelGaveLantern, logicalStage >= 4);
            f.SetFlag("flag_ch2_choice_tell_truth", logicalStage >= 4);
            f.SetFlag("flag_ch2_choice_keep_secret", false);
            f.SetFlag(Chapter2StateManager.FlagSwampUnlocked, logicalStage >= 5);
            f.SetFlag(Chapter2StateManager.FlagSwampCleared, swampCleared);
            f.SetFlag(Chapter2StateManager.FlagEcho1Done, logicalStage >= 6);
            f.SetFlag(Chapter2StateManager.FlagEcho2Done, logicalStage >= 7);
            f.SetFlag(Chapter2StateManager.FlagRelayAgreed, logicalStage >= 7);
            f.SetFlag(Chapter2StateManager.FlagRelayDone, logicalStage >= 8);
            f.SetFlag(Chapter2StateManager.FlagCh2Completed, logicalStage >= 8);

            if (inv != null)
            {
                if (logicalStage >= 4 && !inv.HasItem("item_storm_lantern_east", 1))
                    inv.AddItemById("item_storm_lantern_east", 1, false);
                if (swampCleared && !inv.HasItem("item_storm_lantern_west", 1))
                    inv.AddItemById("item_storm_lantern_west", 1, false);
            }

            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.SetRelayEventActive(false);
                int invStage = logicalStage >= 4 ? 3 : (logicalStage == 3 ? 1 : 0);
                Chapter2StateManager.Instance.SetInvestigationStage(invStage);
                if (logicalStage >= 8) Chapter2StateManager.Instance.SetBridgeState(RiverBridgeState.Repaired);
                else if (logicalStage == 7) Chapter2StateManager.Instance.SetBridgeState(RiverBridgeState.RelayInProgress);
                else Chapter2StateManager.Instance.SetBridgeState(RiverBridgeState.Broken);
            }

            if (GameRoot.Instance.Time != null)
            {
                if (stageCode == 0) GameRoot.Instance.Time.SetHour(10.0f);
                else if (stageCode == 2 || stageCode == 3 || stageCode == 7) GameRoot.Instance.Time.SetHour(18.5f);
                else if (stageCode == 4 || stageCode == 50) GameRoot.Instance.Time.SetHour(14.5f);
                else if (stageCode == 51 || stageCode == 6) GameRoot.Instance.Time.SetHour(16.0f);
                else GameRoot.Instance.Time.SetHour(7.5f);
            }

            bool wantsSwamp = stageCode == 50 || stageCode == 51;
            string targetScene = wantsSwamp ? Chapter2StateManager.WestSwampSceneName : Chapter2StateManager.Chapter2SceneName;
            string targetSpawn = GetTargetSpawnForStage(stageCode);

            if (SceneManager.GetActiveScene().name != targetScene)
            {
                if (Chapter2StateManager.Instance != null)
                    Chapter2StateManager.Instance.PendingSceneSpawnId = targetSpawn;
                SceneManager.LoadScene(targetScene);
                GameEventBus.RaiseToastRequested($"Đã đồng bộ S{stageCode} -> đang chuyển sang {targetScene}!");
                return;
            }

            StoryProgressionPresets.RefreshActiveSceneWorldObjects();

            if (stageCode == 0)
            {
                TeleportOrFallback("Spawn_EastEntrance", new Vector2(18.0f, 0.5f));
                GameEventBus.RaiseToastRequested("S0: Đầu Chương 2 (10:00, chưa kéo ván cầu).");
            }
            else if (stageCode == 2)
            {
                TeleportOrFallback("Spawn_EastCamp", new Vector2(12.2f, 2.0f));
                GameEventBus.RaiseToastRequested("S2: Đêm Bờ Đông (18:30) -> soi Phoi Bào Gỗ gần Kael.");
            }
            else if (stageCode == 3)
            {
                TeleportOrFallback("Spawn_WestDock", new Vector2(-12.5f, -2.5f));
                GameEventBus.RaiseToastRequested("S3: Đã mở Đò Bờ Tây (18:30) -> nói chuyện bà Mara & soi Dấu Đèn.");
            }
            else if (stageCode == 4)
            {
                TeleportOrFallback("Spawn_WestDock", new Vector2(-12.5f, -2.5f));
                GameEventBus.RaiseToastRequested("S4: Đã có Khung Đèn Bão -> nói chuyện bà Mara để xin dầu mở Đầm Lầy!");
            }
            else if (stageCode == 50)
            {
                TeleportOrFallback("Spawn_SwampEntrance", new Vector2(-14.0f, -1.0f));
                GameEventBus.RaiseToastRequested("S5a: Đầm Lầy Bờ Tây -> bước vào bãi sương để chiến 3 đợt quái!");
            }
            else if (stageCode == 51)
            {
                TeleportOrFallback("Spawn_SwampShrine", new Vector2(12.0f, 3.0f));
                GameEventBus.RaiseToastRequested("S5b: Đã thanh tẩy Đầm Lầy + đủ 2 Nửa Đèn -> bấm [E] soi Dư Âm 1!");
            }
            else if (stageCode == 6)
            {
                TeleportOrFallback("Spawn_WestDock", new Vector2(-12.5f, -2.5f));
                GameEventBus.RaiseToastRequested("S6: Đã xong Dư Âm 1 -> soi Dư Âm 2 tại Bến Đò Gãy!");
            }
            else if (stageCode == 7)
            {
                TeleportOrFallback("Spawn_BridgeEast", new Vector2(9.2f, 0.5f));
                if (LanternRelayManager.Instance != null) LanternRelayManager.Instance.StartRelayEvent();
                GameEventBus.RaiseToastRequested("S7: Bắt đầu Đêm Chuyền Đèn (Cầu dựng giàn giáo + Bướm Hút Sáng)!");
            }
            else if (stageCode >= 8)
            {
                TeleportOrFallback("Spawn_BridgeEast", new Vector2(4.0f, 0.5f));
                GameEventBus.RaiseToastRequested("S8: Hoàn tất Chương 2 (Cầu đã nối liền!).");
            }

            RefreshStatusText();
        }

        private static string GetTargetSpawnForStage(int stageCode)
        {
            if (stageCode == 0) return "Spawn_EastEntrance";
            if (stageCode == 2) return "Spawn_EastCamp";
            if (stageCode == 3 || stageCode == 4 || stageCode == 6) return "Spawn_WestDock";
            if (stageCode == 50) return "Spawn_SwampEntrance";
            if (stageCode == 51) return "Spawn_SwampShrine";
            return "Spawn_BridgeEast";
        }

        private void OnClickGiveCh2Kit()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            if (!inv.HasItem("item_storm_lantern_east", 1)) inv.AddItemById("item_storm_lantern_east", 1, false);
            if (!inv.HasItem("item_storm_lantern_west", 1)) inv.AddItemById("item_storm_lantern_west", 1, false);
            inv.AddItemById("item_sunshine_bread", 2, false);
            GameEventBus.RaiseToastRequested("Đã cấp đủ 2 Nửa Đèn Bão Cổ (Đông + Tây) và 2 Bánh Mì Nắng Ấm!");
            RefreshStatusText();
        }

        private void TeleportTo(string spawnId)
        {
            if (WorldSpawnRegistry.Instance != null)
            {
                WorldSpawnRegistry.Instance.TeleportPlayerTo(spawnId);
                RefreshStatusText();
            }
        }

        private void OnClickGiveTestKit()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            inv.AddItemById("item_sunshine_bread", 2, false);
            inv.AddItemById("item_branch_wood", 10, false);
            inv.AddItemById("item_dew_barley", 4, false);
            inv.AddItemById("item_dew_barley_seed", 6, false);
            GameEventBus.RaiseToastRequested("Đã thêm Bộ Test (2 Bánh Mì, 10 Gỗ, 4 Lúa Mạch, 6 Hạt)!");
            RefreshStatusText();
        }

        private void OnClickGiveSickle()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            if (!inv.HasItem("item_moon_sickle", 1)) inv.AddItemById("item_moon_sickle", 1, true);
            inv.SelectHotbarSlot(3);
            RefreshStatusText();
        }

        private void OnClickSkipPrologue()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryProgressionPresets.ApplyChapter1PrologueOnly();
            if (GameRoot.Instance.Inventory != null && !GameRoot.Instance.Inventory.HasItem("item_moonpetal_seed_core", 1))
                GameRoot.Instance.Inventory.AddItemById("item_moonpetal_seed_core", 1, false);
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();
            GameEventBus.RaiseToastRequested("Đã bỏ qua Mở Đầu (đồng bộ sạch Nhà Kính)!");
            RefreshStatusText();
        }

        private void OnClickPrepClimax()
        {
            if (GameRoot.Instance == null) return;
            StoryProgressionPresets.ApplyChapter1PreClimax();
            StoryProgressionPresets.RefreshActiveSceneWorldObjects();

            var inv = GameRoot.Instance.Inventory;
            if (inv != null)
            {
                if (!inv.HasItem("item_seed_bag_1", 1)) inv.AddItemById("item_seed_bag_1", 1, false);
                if (!inv.HasItem("item_seed_bag_2", 1)) inv.AddItemById("item_seed_bag_2", 1, false);
                if (!inv.HasItem("item_seed_bag_3", 1)) inv.AddItemById("item_seed_bag_3", 1, false);
                if (inv.GetItemCount("item_dew_sap") < 5) inv.AddItemById("item_dew_sap", 5, false);
                if (inv.GetItemCount("item_starlight_dust") < 3) inv.AddItemById("item_starlight_dust", 3, false);
            }

            TeleportTo("Spawn_BachGarden");
            GameEventBus.RaiseToastRequested("Đã gọi đủ 4 Helpers & cấp đủ đồ Bundle! Hãy tới Bồn Hoa bấm [E]!");
            RefreshStatusText();
        }

        private void OnClickTogglePause()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.State == null) return;
            var next = GameRoot.Instance.State.IsGameplayActive ? GameState.PauseMenu : GameState.Gameplay;
            GameRoot.Instance.State.SetState(next);
            RefreshStatusText();
        }

        private void OnAnyStateUpdated(string _, bool __) => RefreshStatusText();
        private void OnGameStateUpdated(GameState _) => RefreshStatusText();

        public void RefreshStatusText()
        {
            if (statusText == null || GameRoot.Instance == null) return;
            var sb = new StringBuilder();
            sb.AppendLine("<b>BẢNG DEBUG MOONPETAL (F1)</b>");
            if (GameRoot.Instance.Time != null) sb.AppendLine(GameRoot.Instance.Time.GetFormattedClockString());

            string sceneName = SceneManager.GetActiveScene().name;
            if ((sceneName == Chapter2StateManager.Chapter2SceneName || sceneName == Chapter2StateManager.WestSwampSceneName)
                && Chapter2StateManager.Instance != null)
            {
                Chapter2Stage st = Chapter2StateManager.Instance.CurrentStage;
                sb.AppendLine($"Ch2 | Stage: {st} ({(int)st}/8) | Cầu: {Chapter2StateManager.Instance.BridgeState}");
            }
            else if (GameRoot.Instance.Bundle != null)
            {
                sb.AppendLine("Helpers: " + GameRoot.Instance.Bundle.GetReadyHelperCount() + "/4 | Bundle: " +
                              (GameRoot.Instance.Bundle.IsBundleItemsComplete() ? "ĐỦ" : "CHƯA"));
            }
            statusText.text = sb.ToString();
        }
    }
}
