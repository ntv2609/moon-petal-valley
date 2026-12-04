using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Guong Da Co trong Hanh Lang Guong (Khu 3 - NorthForest_Chapter4).
    /// Huong xoay 0=Bac, 1=Dong, 2=Nam, 3=Tay.
    /// Chi cho phep xoay khi dang nhan tia sang tu Tru Phat hoac Guong lien truoc (dung thu tu Phu Dieu).
    /// </summary>
    public class Ch4StoneMirrorInteractable : MonoBehaviour, IInteractable
    {
        [Header("Mirror Config")]
        [SerializeField] private int mirrorIndex = 0;
        [SerializeField] private string mirrorDisplayName = "Gương Đá I";
        [SerializeField] private int requiredDirection = 0; // 0=North, 1=East, 2=South, 3=West
        [SerializeField] private int defaultDirection = 2;

        [Header("Visuals (4 Directions)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite northSprite;
        [SerializeField] private Sprite eastSprite;
        [SerializeField] private Sprite southSprite;
        [SerializeField] private Sprite westSprite;

        private Ch4MirrorCorridorController _controller;
        private int _currentDirection;
        private bool _isReceivingLight;
        private float _shakeTimer;
        private Vector3 _basePos;

        public int MirrorIndex => mirrorIndex;
        public int RequiredDirection => requiredDirection;
        public int CurrentDirection => _currentDirection;
        public bool IsReceivingLight => _isReceivingLight;
        public bool IsAligned => _isReceivingLight && _currentDirection == requiredDirection;

        public bool CanInteract => true;
        public float InteractRadius => 2.15f;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.35f, 0f);
        public string InteractionPromptLabel => "[E] Xoay " + mirrorDisplayName + " (" + GetDirectionName(_currentDirection) + ")";

        private void OnEnable() { InteractionManager.Register(this); }
        private void OnDisable() { InteractionManager.Unregister(this); }

        private void Awake()
        {
            _basePos = transform.position;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void BindController(Ch4MirrorCorridorController controller)
        {
            _controller = controller;
        }

        public void SyncDirectionFromState(bool puzzleAlreadySolved)
        {
            if (puzzleAlreadySolved)
            {
                _currentDirection = requiredDirection;
            }
            else if (Chapter4StateManager.Instance != null)
            {
                _currentDirection = Chapter4StateManager.Instance.GetMirrorRotation(mirrorIndex);
            }
            else
            {
                _currentDirection = ((defaultDirection % 4) + 4) % 4;
            }
            ApplyVisual();
        }

        public void SetReceivingLight(bool lit)
        {
            _isReceivingLight = lit;
            ApplyVisual();
        }

        private void Update()
        {
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                float amp = 0.06f * Mathf.Clamp01(_shakeTimer / 0.16f);
                transform.position = _basePos + new Vector3(Mathf.Sin(Time.time * 55f) * amp, 0f, 0f);
                if (_shakeTimer <= 0f) transform.position = _basePos;
            }
        }

        public void Interact()
        {
            if (_controller != null && _controller.IsSolved)
            {
                GameEventBus.RaiseToastRequested("Hành Lang Gương đã hội tụ hoàn hảo, không cần xoay thêm.");
                return;
            }

            if (!Ch4MirrorFortressBossArena.AreMirrorsUnlocked())
            {
                _shakeTimer = 0.18f;
                int rem = Ch4MirrorFortressBossArena.GetRemainingFortressEnemyCount();
                GameEventBus.RaiseToastRequested("Gương Đá đang bị phong ấn! Hãy tiêu diệt sạch Bóng Vọng Wen và đàn Bướm Hút Tốc Độ trước (còn " + rem + ").");
                return;
            }

            if (!_isReceivingLight)
            {
                _shakeTimer = 0.16f;
                GameEventBus.RaiseToastRequested(mirrorDisplayName + " chưa nhận tia sáng dẫn đường! Hãy đọc Phù Điêu và xoay đúng thứ tự từ Gương Đá I.");
                return;
            }

            _currentDirection = (_currentDirection + 1) % 4;
            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.SetMirrorRotation(mirrorIndex, _currentDirection);
            }
            ApplyVisual();

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4MirrorRotateSfx();
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.05f, 0.05f);
            }

            string dirName = GetDirectionName(_currentDirection);
            bool alignedNow = (_currentDirection == requiredDirection);
            string suffix = alignedNow ? " (Khớp mạch ánh trăng!)" : "";
            GameEventBus.RaiseToastRequested("Đã xoay " + mirrorDisplayName + " hướng về: " + dirName + suffix);

            if (_controller != null)
            {
                _controller.RecomputeBeamChain(true);
            }
        }

        public void HideLegacyPrompt() { }

        public Vector3 GetBeamAnchorPosition()
        {
            return transform.position + new Vector3(0f, 0.35f, 0f);
        }

        public Vector2 GetFacingVector()
        {
            switch (_currentDirection)
            {
                case 0: return Vector2.up;
                case 1: return Vector2.right;
                case 2: return Vector2.down;
                default: return Vector2.left;
            }
        }

        public static string GetDirectionName(int dir)
        {
            switch (((dir % 4) + 4) % 4)
            {
                case 0: return "Bắc";
                case 1: return "Đông";
                case 2: return "Nam";
                default: return "Tây";
            }
        }

        private void ApplyVisual()
        {
            if (spriteRenderer == null) return;
            Sprite chosen = southSprite;
            switch (_currentDirection)
            {
                case 0: chosen = northSprite; break;
                case 1: chosen = eastSprite; break;
                case 2: chosen = southSprite; break;
                case 3: chosen = westSprite; break;
            }
            if (chosen != null) spriteRenderer.sprite = chosen;

            if (IsAligned)
            {
                spriteRenderer.color = new Color(0.92f, 1.0f, 1.0f, 1f);
            }
            else if (_isReceivingLight)
            {
                spriteRenderer.color = new Color(0.96f, 0.96f, 1.0f, 1f);
            }
            else
            {
                spriteRenderer.color = new Color(0.76f, 0.78f, 0.88f, 1f);
            }
        }
    }
}
