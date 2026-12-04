using System;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Cum Tinh The Bac Suong bi phong an gai (Chuong 4 - Step 60b).
    /// Khong the chi bam [E] nhat nhe: phai chem vo 4 lop vo tinh the bang Liem Anh Trang,
    /// moi nhat chem se kich dong o quai xung quanh ap sat vay rap!
    /// </summary>
    public class Ch4SilverShardNode : MonoBehaviour, IInteractable, IDamageable
    {
        public static event Action<Vector3, int, bool> OnCrystalStruck;

        [SerializeField] private string harvestedFlagId = "flag_ch4_shard_node_0";
        [SerializeField] private string rewardItemId = "item_silver_mist_shard";
        [SerializeField] private int rewardAmount = 1;
        [SerializeField] private int hitsRequired = 4;
        [SerializeField] private float interactRadius = 2.0f;
        [SerializeField] private SpriteRenderer spriteRenderer;

        private bool _harvested;
        private int _hitsTaken;
        private float _hitCooldown;
        private float _shakeTimer;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _basePos;

        public bool IsDefeated => _harvested;

        public bool CanInteract
        {
            get
            {
                if (_harvested || !gameObject.activeInHierarchy) return false;
                if (GameRoot.Instance == null || GameRoot.Instance.State == null) return false;
                return GameRoot.Instance.State.IsGameplayActive;
            }
        }

        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + Vector3.up * 0.95f;
        public string InteractionPromptLabel => "Tinh Thể Bạc Phong Ấn (Chém vỡ " + _hitsTaken + "/" + hitsRequired + ")";

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
            _basePos = transform.position;
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
            GameEventBus.OnSaveLoaded += SyncHarvestState;
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
            GameEventBus.OnSaveLoaded -= SyncHarvestState;
        }

        private void Start()
        {
            _basePos = transform.position;
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingLayerName = "WorldObjects";
                spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
            }
            SyncHarvestState();
        }

        private void Update()
        {
            if (_harvested) return;
            if (_hitCooldown > 0f) _hitCooldown -= Time.deltaTime;

            float pulse = 1f + Mathf.Sin(Time.time * 3.0f + _basePos.x) * 0.035f;
            transform.localScale = _baseScale * pulse;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                transform.position = _basePos + new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), UnityEngine.Random.Range(-0.05f, 0.05f), 0f);
                if (spriteRenderer != null) spriteRenderer.color = new Color(0.75f, 0.98f, 1f, 1f);
            }
            else
            {
                transform.position = _basePos;
                if (spriteRenderer != null) spriteRenderer.color = Color.white;
            }
        }

        public void HideLegacyPrompt() { }

        private void SyncHarvestState()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            bool done = !string.IsNullOrEmpty(harvestedFlagId) && GameRoot.Instance.Flags.HasFlag(harvestedFlagId);
            if (done)
            {
                _harvested = true;
                gameObject.SetActive(false);
            }
        }

        public void Interact()
        {
            if (_harvested) return;
            GameEventBus.RaiseToastRequested("Tinh Thể Bạc bị lớp vỏ gai phong ấn! Hãy dùng Liềm chém vỡ (" + _hitsTaken + "/" + hitsRequired + ") - cẩn thận bầy quái phục kích!");
        }

        public void TakePurifyDamage(int amount, Vector2 knockbackDir, float knockbackForce)
        {
            if (_harvested || _hitCooldown > 0f) return;
            _hitCooldown = 0.22f;
            _hitsTaken++;
            _shakeTimer = 0.18f;

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.10f, 0.10f);
            }

            bool shattered = _hitsTaken >= Mathf.Max(1, hitsRequired);
            OnCrystalStruck?.Invoke(_basePos, _hitsTaken, shattered);

            if (shattered)
            {
                Harvest();
            }
            else if (_hitsTaken == 1)
            {
                GameEventBus.RaiseToastRequested("Mặt đất dưới tinh thể rung chuyển dữ dội — có Bọ Gai đang ẩn bên dưới! (" + _hitsTaken + "/" + hitsRequired + ")");
            }
        }

        private void Harvest()
        {
            if (_harvested) return;
            _harvested = true;

            if (GameRoot.Instance != null)
            {
                if (GameRoot.Instance.Inventory != null)
                {
                    GameRoot.Instance.Inventory.AddItemById(rewardItemId, Mathf.Max(1, rewardAmount), true);
                }
                if (GameRoot.Instance.Flags != null && !string.IsNullOrEmpty(harvestedFlagId))
                {
                    GameRoot.Instance.Flags.SetFlag(harvestedFlagId, true);
                }
            }

            gameObject.SetActive(false);
        }
    }
}
