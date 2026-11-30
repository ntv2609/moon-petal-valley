using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter3
{
    public class TenHandsKeepsakeSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private string keepsakeId;
        [SerializeField] private string villagerName;
        [SerializeField] private string keepsakeTitle;
        [SerializeField] private string giftLine1;
        [SerializeField] private string giftLine2;
        [SerializeField] private float interactRadius = 2.0f;
        [SerializeField] private SpriteRenderer keepsakeBadgeRenderer;

        private Vector3 _badgeBaseLocalPos;
        private bool _badgeInit;
        private bool _isHandingOver;

        public string KeepsakeId => keepsakeId;
        public string VillagerName => villagerName;

        private void OnEnable() { InteractionManager.Register(this); }
        private void OnDisable() { InteractionManager.Unregister(this); }

        private void Awake()
        {
            if (keepsakeBadgeRenderer != null)
            {
                _badgeBaseLocalPos = keepsakeBadgeRenderer.transform.localPosition;
                _badgeInit = true;
                keepsakeBadgeRenderer.enabled = false;
            }
        }

        private bool IsWaitingForCollection()
        {
            if (!gameObject.activeInHierarchy || _isHandingOver) return false;
            Chapter3StateManager st = Chapter3StateManager.Instance;
            if (st == null) return false;
            StoryFlagManager f = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (f == null || !f.HasFlag(Chapter3StateManager.FlagCh3MarketDone) || f.HasFlag(Chapter3StateManager.FlagCh3ClimaxDone))
                return false;
            return !st.HasKeepsake(keepsakeId);
        }

        private void Update()
        {
            if (keepsakeBadgeRenderer == null) return;
            bool show = IsWaitingForCollection();
            if (keepsakeBadgeRenderer.enabled != show)
                keepsakeBadgeRenderer.enabled = show;
            if (show && _badgeInit)
            {
                float bob = Mathf.Sin(Time.time * 3.8f) * 0.08f;
                keepsakeBadgeRenderer.transform.localPosition = _badgeBaseLocalPos + new Vector3(0f, bob, 0f);
            }
        }

        public bool CanInteract
        {
            get
            {
                if (!IsWaitingForCollection()) return false;
                if (GameRoot.Instance == null || GameRoot.Instance.State == null) return false;
                return GameRoot.Instance.State.IsGameplayActive;
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.15f, 0f);
        public string InteractionPromptLabel => "Nhận Kỷ Vật từ " + villagerName + " [E]";

        public void Interact()
        {
            if (!CanInteract) return;
            _isHandingOver = true;

            var lines = new (string speaker, string body)[]
            {
                (villagerName, string.IsNullOrEmpty(giftLine1) ? "Cầm lấy món kỷ vật nhỏ này đi cháu, Wen!" : giftLine1),
                (villagerName, string.IsNullOrEmpty(giftLine2) ? "Mỗi khi nhìn thấy nó, cháu sẽ luôn nhớ đêm Chợ Đêm đầu tiên của thung lũng." : giftLine2),
                ("Wen", "Cháu cảm ơn " + villagerName + " nhiều lắm! Cháu sẽ cất thật kỹ vào Sổ Kỷ Vật.")
            };

            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                GameRoot.Instance.Dialogue.StartQuickLines(lines, CompleteCollection);
            }
            else
            {
                CompleteCollection();
            }
        }

        private void CompleteCollection()
        {
            _isHandingOver = false;
            Chapter3StateManager st = Chapter3StateManager.Instance;
            if (st != null && st.CollectKeepsake(keepsakeId, true))
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    GameRoot.Instance.Audio.PlayUIClick();
                if (JuiceEffectsManager.Instance != null)
                {
                    JuiceEffectsManager.Instance.SpawnFloatingNumber(
                        transform.position + Vector3.up * 1.1f,
                        "+ " + keepsakeTitle,
                        new Color(1f, 0.90f, 0.42f));
                }
                if (GameRoot.Instance != null && GameRoot.Instance.Quests != null)
                    GameRoot.Instance.Quests.RecomputeObjective();

                if (st.CollectedKeepsakeCount >= 7 && Chapter3ClimaxController.Instance != null)
                {
                    Chapter3ClimaxController.Instance.TryTriggerClimaxSequence();
                }
            }
        }

        public void HideLegacyPrompt() { }
    }
}
