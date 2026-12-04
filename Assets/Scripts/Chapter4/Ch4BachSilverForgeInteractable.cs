using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Lo Ren Bac Da Chien cua Ong Bach tai Trai Bia Rung Bac (Chuong 4 - Step 55).
    /// Co animation ngon lua bac-vang 4 khung hinh va mo giao dien ren Liem Anh Trang Bac.
    /// </summary>
    public class Ch4BachSilverForgeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private float interactRadius = 2.4f;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] flameFrames;
        [SerializeField] private float frameFps = 6.5f;

        private float _animTimer;
        private int _frameIndex;

        public bool CanInteract
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                if (GameRoot.Instance == null || GameRoot.Instance.State == null) return false;
                return GameRoot.Instance.State.IsGameplayActive;
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + Vector3.up * 1.15f;

        public string InteractionPromptLabel
        {
            get
            {
                bool forged = GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                              GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4SilverSickleForged);
                return forged
                    ? "Lò Rèn Bạc Ông Bach (Đã Rèn Liềm Bạc)"
                    : "Lò Rèn Bạc Ông Bach (Rèn Liềm Ánh Trăng Bạc)";
            }
        }

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
        }

        private void Start()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "WorldObjects";
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);
                if (flameFrames != null && flameFrames.Length > 0 && flameFrames[0] != null)
                    spriteRenderer.sprite = flameFrames[0];
            }
        }

        private void Update()
        {
            if (spriteRenderer == null || flameFrames == null || flameFrames.Length <= 1) return;
            _animTimer += Time.deltaTime * Mathf.Max(1f, frameFps);
            if (_animTimer >= 1f)
            {
                _animTimer -= 1f;
                _frameIndex = (_frameIndex + 1) % flameFrames.Length;
                if (flameFrames[_frameIndex] != null) spriteRenderer.sprite = flameFrames[_frameIndex];
            }
        }

        public void HideLegacyPrompt() { }

        public void Interact()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                !GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4MetLinhForest))
            {
                GameEventBus.RaiseToastRequested("Hãy trò chuyện với Linh hoặc Ông Bach bên bếp lửa trước!");
                return;
            }

            if (Ch4SilverForgeUIView.Instance != null)
            {
                Ch4SilverForgeUIView.Instance.Open();
            }
            else
            {
                GameEventBus.RaiseToastRequested("Lò Rèn Bạc đang nhóm lửa, hãy thử lại!");
            }
        }
    }
}
