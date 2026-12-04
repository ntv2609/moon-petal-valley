using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Inventory;
using MoonpetalValley.Player;

namespace MoonpetalValley.UI
{
    public class InventoryUIView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private Image[] slotIcons;
        [SerializeField] private TMP_Text[] slotCounts;
        [SerializeField] private TMP_Text detailNameText;
        [SerializeField] private TMP_Text detailDescText;
        [SerializeField] private Sprite normalSlotSprite;
        [SerializeField] private Sprite selectedSlotSprite;

        private GameInputReader _input;
        private bool _isOpen;
        private int _selectedSlotIndex = 0;
        private int _pickedSlotIndex = -1;
        private int _draggingSlotIndex = -1;
        private Image _dragGhostImage;
        private RectTransform _dragGhostRect;
        private Button _btnDropOne;
        private Button _btnDropAll;
        private RectTransform _panelRect;

        private readonly Color _hotbarBgColor = new Color(0.95f, 0.92f, 0.86f, 1f);
        private readonly Color _bagBgColor = new Color(0.86f, 0.82f, 0.76f, 1f);
        private readonly Color _pickedBgColor = new Color(1f, 0.96f, 0.82f, 1f);
        private readonly Color _selectedBgColor = new Color(0.98f, 0.93f, 0.74f, 1f);

        private void Awake()
        {
            if (panelRoot != null)
            {
                _panelRect = panelRoot.GetComponent<RectTransform>();
                panelRoot.SetActive(false);
            }
            CreateDragGhost();
            EnsureDropButtons();

            if (slotButtons != null)
            {
                for (int i = 0; i < slotButtons.Length; i++)
                {
                    int captured = i;
                    if (slotButtons[i] != null)
                    {
                        slotButtons[i].onClick.AddListener(() => OnSlotClicked(captured));
                        var dragHandler = slotButtons[i].gameObject.GetComponent<InventorySlotDragHandler>();
                        if (dragHandler == null) dragHandler = slotButtons[i].gameObject.AddComponent<InventorySlotDragHandler>();
                        dragHandler.Initialize(this, captured);
                    }
                }
            }
        }

        private void Start()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                GameRoot.Instance.Inventory.OnInventoryChanged += HandleInventoryChanged;
        }

        private void OnDestroy()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                GameRoot.Instance.Inventory.OnInventoryChanged -= HandleInventoryChanged;
        }

        private void HandleInventoryChanged()
        {
            RefreshGrid();
            if (_isOpen) ShowSlotDetails(_selectedSlotIndex);
        }

        private void Update()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.State == null) return;

            if (_input == null)
            {
                var p = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (p != null) _input = p.GetComponent<GameInputReader>();
            }
            if (_input == null) return;

            if (_input.InventoryPressed)
            {
                if (!_isOpen && GameRoot.Instance.State.IsGameplayActive) Open();
                else if (_isOpen) Close();
            }
            else if (_isOpen && _input.PausePressed)
            {
                Close();
            }
            else if (_isOpen && WasDropHotkeyPressed())
            {
                OnClickDropOne();
            }
        }

        private void LateUpdate()
        {
            if (!_isOpen || GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            if (slotIcons == null) return;
            var inv = GameRoot.Instance.Inventory;
            float t = Time.unscaledTime;
            for (int i = 0; i < InventoryManager.TotalSlots && i < slotIcons.Length; i++)
            {
                if (slotIcons[i] == null) continue;
                var slot = inv.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.item != null && slot.item.HasAnimatedIcon)
                {
                    Sprite frame = slot.item.GetDisplayIcon(t);
                    if (frame != null && slotIcons[i].sprite != frame)
                    {
                        slotIcons[i].sprite = frame;
                    }
                }
            }
            if (_draggingSlotIndex >= 0 && _dragGhostImage != null && _dragGhostImage.gameObject.activeSelf)
            {
                var dSlot = inv.GetSlot(_draggingSlotIndex);
                if (dSlot != null && !dSlot.IsEmpty && dSlot.item != null && dSlot.item.HasAnimatedIcon)
                {
                    Sprite frame = dSlot.item.GetDisplayIcon(t);
                    if (frame != null && _dragGhostImage.sprite != frame)
                    {
                        _dragGhostImage.sprite = frame;
                    }
                }
            }
        }

        private bool WasDropHotkeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.xKey.wasPressedThisFrame) return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.X)) return true;
#endif
            return false;
        }

        public void Open()
        {
            _isOpen = true;
            _pickedSlotIndex = -1;
            _selectedSlotIndex = GameRoot.Instance != null && GameRoot.Instance.Inventory != null
                ? GameRoot.Instance.Inventory.SelectedHotbarIndex : 0;
            CancelDrag();
            if (panelRoot != null) panelRoot.SetActive(true);
            GameRoot.Instance.State.SetState(GameState.InventoryUI);
            RefreshGrid();
            ShowSlotDetails(_selectedSlotIndex);
        }

        public void Close()
        {
            _isOpen = false;
            _pickedSlotIndex = -1;
            CancelDrag();
            if (panelRoot != null) panelRoot.SetActive(false);
            GameInputReader.SuppressMouseAction(0.22f);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState == GameState.InventoryUI)
            {
                GameRoot.Instance.State.ReturnToGameplay();
            }
        }

        private void EnsureDropButtons()
        {
            if (panelRoot == null) return;
            TMP_FontAsset font = detailNameText != null ? detailNameText.font : null;
            _btnDropOne = CreateOrFindActionButton("BtnDropOne", "Vứt 1 [X]", new Vector2(126f, 34f), new Vector2(-150f, 16f), new Color(0.56f, 0.28f, 0.16f, 1f), font);
            _btnDropAll = CreateOrFindActionButton("BtnDropAll", "Vứt hết", new Vector2(116f, 34f), new Vector2(-24f, 16f), new Color(0.46f, 0.18f, 0.14f, 1f), font);
            if (_btnDropOne != null) { _btnDropOne.onClick.RemoveAllListeners(); _btnDropOne.onClick.AddListener(OnClickDropOne); }
            if (_btnDropAll != null) { _btnDropAll.onClick.RemoveAllListeners(); _btnDropAll.onClick.AddListener(OnClickDropAll); }
        }

        private Button CreateOrFindActionButton(string objName, string label, Vector2 size, Vector2 anchoredPos, Color bgColor, TMP_FontAsset font)
        {
            Transform existing = panelRoot.transform.Find(objName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(objName);
            if (existing == null) go.transform.SetParent(panelRoot.transform, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Image img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();

            Button btn = go.GetComponent<Button>();
            if (btn == null) btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            MoonpetalUIStyler.ApplyButton(btn, UIButtonStyle.Danger);

            Transform lblTf = go.transform.Find("Label");
            GameObject lblGo = lblTf != null ? lblTf.gameObject : new GameObject("Label");
            if (lblTf == null) lblGo.transform.SetParent(go.transform, false);
            TMP_Text tmp = lblGo.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = lblGo.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = 15;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.99f, 0.95f, 0.86f, 1f);
            RectTransform lrt = tmp.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;
            return btn;
        }

        private void OnClickDropOne()
        {
            DropFromSlot(_selectedSlotIndex, 1);
        }

        private void OnClickDropAll()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var slot = GameRoot.Instance.Inventory.GetSlot(_selectedSlotIndex);
            if (slot == null || slot.IsEmpty) return;
            DropFromSlot(_selectedSlotIndex, slot.amount);
        }

        private void DropFromSlot(int slotIndex, int amount)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            if (GameRoot.Instance.Inventory.TryDropSlot(slotIndex, amount, out string failReason))
            {
                _pickedSlotIndex = -1;
                if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
                RefreshGrid();
                ShowSlotDetails(slotIndex);
            }
            else if (!string.IsNullOrEmpty(failReason))
            {
                GameEventBus.RaiseToastRequested(failReason);
            }
        }

        private void CreateDragGhost()
        {
            GameObject go = new GameObject("InventoryDragGhost");
            go.transform.SetParent(transform, false);
            _dragGhostRect = go.AddComponent<RectTransform>();
            _dragGhostRect.sizeDelta = new Vector2(54f, 54f);
            _dragGhostImage = go.AddComponent<Image>();
            _dragGhostImage.preserveAspect = true;
            _dragGhostImage.raycastTarget = false;
            go.SetActive(false);
        }

        internal void HandleBeginDrag(int slotIndex, PointerEventData eventData)
        {
            if (!_isOpen || GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var slot = GameRoot.Instance.Inventory.GetSlot(slotIndex);
            if (slot == null || slot.IsEmpty) return;

            _draggingSlotIndex = slotIndex;
            _selectedSlotIndex = slotIndex;
            _pickedSlotIndex = -1;

            if (_dragGhostImage != null)
            {
                _dragGhostImage.sprite = slot.item.GetDisplayIcon(Time.unscaledTime);
                _dragGhostImage.color = new Color(1f, 1f, 1f, 0.92f);
                _dragGhostImage.gameObject.SetActive(true);
                _dragGhostImage.transform.SetAsLastSibling();
                _dragGhostRect.position = eventData.position;
            }
            RefreshGrid();
        }

        internal void HandleDrag(PointerEventData eventData)
        {
            if (_draggingSlotIndex < 0 || _dragGhostRect == null) return;
            _dragGhostRect.position = eventData.position;
        }

        internal void HandleDrop(int targetSlotIndex)
        {
            if (!_isOpen || _draggingSlotIndex < 0 || GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            int source = _draggingSlotIndex;
            CancelDrag();
            if (source != targetSlotIndex)
            {
                GameRoot.Instance.Inventory.SwapOrMergeSlots(source, targetSlotIndex);
                if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            }
            _selectedSlotIndex = targetSlotIndex;
            ShowSlotDetails(targetSlotIndex);
            RefreshGrid();
        }

        internal void HandleEndDrag(PointerEventData eventData)
        {
            int dragged = _draggingSlotIndex;
            CancelDrag();
            if (_isOpen && dragged >= 0 && eventData != null && _panelRect != null)
            {
                bool insidePanel = RectTransformUtility.RectangleContainsScreenPoint(_panelRect, eventData.position, eventData.pressEventCamera);
                if (!insidePanel && GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                {
                    var slot = GameRoot.Instance.Inventory.GetSlot(dragged);
                    if (slot != null && !slot.IsEmpty) DropFromSlot(dragged, slot.amount);
                }
            }
            RefreshGrid();
        }

        private void CancelDrag()
        {
            _draggingSlotIndex = -1;
            if (_dragGhostImage != null) _dragGhostImage.gameObject.SetActive(false);
        }

        private void RefreshGrid()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;

            for (int i = 0; i < InventoryManager.TotalSlots; i++)
            {
                var slot = inv.GetSlot(i);
                bool highlighted = (i == _pickedSlotIndex || i == _draggingSlotIndex);
                bool selected = (i == _selectedSlotIndex);

                if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
                {
                    var bg = slotButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        if (normalSlotSprite != null && selectedSlotSprite != null)
                        {
                            bg.sprite = (highlighted || selected) ? selectedSlotSprite : normalSlotSprite;
                            bg.type = Image.Type.Sliced;
                            bg.color = highlighted ? _pickedBgColor : (selected ? _selectedBgColor : (i < InventoryManager.HotbarSize ? _hotbarBgColor : _bagBgColor));
                        }
                        else
                        {
                            bg.color = highlighted ? new Color(0.84f, 0.68f, 0.24f, 1f) : (selected ? new Color(0.45f, 0.42f, 0.24f, 1f) : (i < InventoryManager.HotbarSize ? new Color(0.18f, 0.24f, 0.34f, 1f) : new Color(0.14f, 0.17f, 0.24f, 1f)));
                        }
                    }
                }

                if (slotIcons != null && i < slotIcons.Length && slotIcons[i] != null)
                {
                    if (slot != null && !slot.IsEmpty && slot.item.icon != null)
                    {
                        slotIcons[i].sprite = slot.item.GetDisplayIcon(Time.unscaledTime);
                        slotIcons[i].color = (i == _draggingSlotIndex) ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
                    }
                    else
                    {
                        slotIcons[i].sprite = null;
                        slotIcons[i].color = new Color(1f, 1f, 1f, 0f);
                    }
                }

                if (slotCounts != null && i < slotCounts.Length && slotCounts[i] != null)
                {
                    if (slot == null || slot.IsEmpty) slotCounts[i].text = "";
                    else if (slot.item.itemID == "item_watering_can" || slot.item.itemID == "item_watering_can_lv2") slotCounts[i].text = inv.WateringCanCharges + "/" + inv.CurrentMaxWaterCharges;
                    else if (slot.amount > 1) slotCounts[i].text = slot.amount.ToString();
                    else slotCounts[i].text = "";
                }
            }
        }

        private void OnSlotClicked(int index)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            _selectedSlotIndex = index;

            if (_pickedSlotIndex < 0)
            {
                var clickedSlot = inv.GetSlot(index);
                if (clickedSlot != null && !clickedSlot.IsEmpty) _pickedSlotIndex = index;
                ShowSlotDetails(index);
                RefreshGrid();
                return;
            }

            if (_pickedSlotIndex == index)
            {
                _pickedSlotIndex = -1;
                ShowSlotDetails(index);
                RefreshGrid();
                return;
            }

            int src = _pickedSlotIndex;
            _pickedSlotIndex = -1;
            inv.SwapOrMergeSlots(src, index);
            if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            ShowSlotDetails(index);
            RefreshGrid();
        }

        private void ShowSlotDetails(int index)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Inventory == null) return;
            var inv = GameRoot.Instance.Inventory;
            var slot = inv.GetSlot(index);
            bool canDrop = slot != null && !slot.IsEmpty && inv.CanDropItem(slot.item);

            if (_btnDropOne != null) _btnDropOne.interactable = canDrop;
            if (_btnDropAll != null) _btnDropAll.interactable = canDrop;

            if (slot == null || slot.IsEmpty)
            {
                if (detailNameText != null) detailNameText.text = "Ô trống";
                if (detailDescText != null) detailDescText.text = "Kéo-thả hoặc bấm chọn 2 ô để sắp xếp. Kéo ra ngoài khung hoặc bấm [X] để vứt đồ.";
                return;
            }

            if (detailNameText != null)
            {
                string protectTag = !inv.CanDropItem(slot.item) ? " [Không thể vứt]" : " [Có thể vứt: X]";
                string pickHint = _pickedSlotIndex == index ? " [ĐANG CHỌN]" : "";
                detailNameText.text = inv.GetLocalizedItemName(slot.item) + " (x" + slot.amount + ")" + protectTag + pickHint;
            }
            if (detailDescText != null)
            {
                detailDescText.text = inv.GetLocalizedItemDesc(slot.item);
            }
        }
    }

    internal class InventorySlotDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        private InventoryUIView _owner;
        private int _slotIndex;

        public void Initialize(InventoryUIView owner, int slotIndex)
        {
            _owner = owner;
            _slotIndex = slotIndex;
        }

        public void OnBeginDrag(PointerEventData eventData) { if (_owner != null) _owner.HandleBeginDrag(_slotIndex, eventData); }
        public void OnDrag(PointerEventData eventData) { if (_owner != null) _owner.HandleDrag(eventData); }
        public void OnDrop(PointerEventData eventData) { if (_owner != null) _owner.HandleDrop(_slotIndex); }
        public void OnEndDrag(PointerEventData eventData) { if (_owner != null) _owner.HandleEndDrag(eventData); }
    }
}
