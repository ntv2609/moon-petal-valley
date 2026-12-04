using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter4
{
    public enum Ch4FlashbackObjectRole
    {
        EvelynPlot = 0,
        BachYoungNPC = 1,
        WoodenSeedBox = 2
    }

    public class Ch4FlashbackInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Ch4FlashbackObjectRole role = Ch4FlashbackObjectRole.EvelynPlot;
        [SerializeField] private Ch4FlashbackTenNightsController controller;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private float animFps = 5f;

        private float _animTimer;
        private int _animIdx;

        public Ch4FlashbackObjectRole Role => role;

        public bool CanInteract => controller == null || controller.CanInteractWith(role);
        public float InteractRadius => 2.15f;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, role == Ch4FlashbackObjectRole.BachYoungNPC ? 1.15f : 0.75f, 0f);
        public string InteractionPromptLabel => controller != null ? controller.GetPromptFor(role) : "[E] Tương tác";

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

        private void Update()
        {
            if (spriteRenderer == null || idleFrames == null || idleFrames.Length <= 1) return;
            _animTimer += Time.deltaTime;
            float step = 1f / Mathf.Max(1f, animFps);
            if (_animTimer >= step)
            {
                _animTimer -= step;
                _animIdx = (_animIdx + 1) % idleFrames.Length;
                if (idleFrames[_animIdx] != null) spriteRenderer.sprite = idleFrames[_animIdx];
            }
        }

        public void Interact()
        {
            if (controller != null) controller.HandleInteract(role);
        }

        public void HideLegacyPrompt() { }
    }
}
