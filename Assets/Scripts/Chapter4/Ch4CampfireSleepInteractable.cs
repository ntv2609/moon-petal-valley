using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Cho phep Wen ngu qua ngay moi ngay canh dong lua trai cua Ong Bach va Linh o Chuong 4.
    /// Noi truc tiep vao SleepAndKnockoutController.TriggerNormalSleep().
    /// </summary>
    public class Ch4CampfireSleepInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private float interactRadius = 2.45f;
        [SerializeField] private string promptLabel = "Ngủ Cạnh Đống Lửa (Qua Ngày Mới)";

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
        public Vector3 PointerAnchorPosition => new Vector3(transform.position.x, transform.position.y + 0.85f, 0f);
        public string InteractionPromptLabel => promptLabel;

        private void OnEnable()
        {
            InteractionManager.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
        }

        public void HideLegacyPrompt() { }

        public void Interact()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Sleep == null) return;
            GameRoot.Instance.Sleep.TriggerNormalSleep();
        }
    }
}
