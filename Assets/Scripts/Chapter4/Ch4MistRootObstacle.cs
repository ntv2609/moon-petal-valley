using System;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;
using MoonpetalValley.Player;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Re Suong (Mist Root) chan loi tu Khu 2 Rung Suong sang Khu 3 Hanh Lang Guong.
    /// Chi co the bi chat dut bang Liem Anh Trang Bac (item_silver_moon_sickle) cua Ong Bach.
    /// Luu trang thai da chat qua StoryFlagManager de giu nguyen sau Save/Load va reload scene.
    /// </summary>
    public class Ch4MistRootObstacle : MonoBehaviour, IDamageable, IInteractable
    {
        [Header("Identity & Persistence")]
        [SerializeField] private string rootFlagId = "flag_ch4_mist_root_center_cut";
        [SerializeField] private bool isMainGateRoot = true;
        [SerializeField] private int maxHP = 60;

        [Header("Visuals & Components")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private BoxCollider2D blockingCollider;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite crackedSprite;
        [SerializeField] private Sprite cutSprite;

        private int _currentHP;
        private bool _isCut;
        private float _shakeTimer;
        private float _flashTimer;
        private float _deflectHintCooldown;
        private Vector3 _basePos;
        private Action<Ch4MistRootObstacle> _onCutCallback;

        public bool IsDefeated => _isCut;
        public bool IsCut => _isCut;
        public bool IsMainGateRoot => isMainGateRoot;
        public string RootFlagId => rootFlagId;

        public bool CanInteract => !_isCut;
        public float InteractRadius => 2.15f;
        public Vector2 InteractionWorldPosition => transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 0.85f, 0f);
        public string InteractionPromptLabel => "[E] Kiểm tra Rễ Sương";

        public void SetOnCutCallback(Action<Ch4MistRootObstacle> cb)
        {
            _onCutCallback = cb;
        }

        private void Awake()
        {
            _basePos = transform.position;
            _currentHP = Mathf.Max(10, maxHP);
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (blockingCollider == null) blockingCollider = GetComponent<BoxCollider2D>();
        }

        private void Start()
        {
            SyncFromFlags();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
            GameEventBus.OnSaveLoaded += SyncFromFlags;
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (flagId == rootFlagId
                || flagId == Ch4MirrorFortressBossArena.FlagCh4FortressCleared
                || flagId == Chapter4StateManager.FlagCh4Completed)
            {
                SyncFromFlags();
            }
        }

        private void SyncFromFlags()
        {
            bool savedCut = GameRoot.Instance != null
                && GameRoot.Instance.Flags != null
                && (GameRoot.Instance.Flags.HasFlag(rootFlagId)
                    || GameRoot.Instance.Flags.HasFlag(Ch4MirrorFortressBossArena.FlagCh4FortressCleared)
                    || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed));

            if (savedCut)
            {
                ApplyCutVisualState(false);
            }
            else
            {
                _isCut = false;
                _currentHP = Mathf.Max(10, maxHP);
                if (blockingCollider != null) blockingCollider.enabled = true;

                YSortRenderer ySort = GetComponent<YSortRenderer>();
                if (ySort != null) ySort.enabled = true;

                if (spriteRenderer != null)
                {
                    spriteRenderer.enabled = true;
                    if (intactSprite != null) spriteRenderer.sprite = intactSprite;
                    spriteRenderer.color = Color.white;
                    spriteRenderer.sortingLayerName = "WorldObjects";
                    spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
                }

                MoonpetalPointLight2D lightComp = GetComponentInChildren<MoonpetalPointLight2D>(true);
                if (lightComp != null) lightComp.gameObject.SetActive(true);

                RealisticObjectShadow shadowComp = GetComponent<RealisticObjectShadow>();
                if (shadowComp != null) shadowComp.enabled = true;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_deflectHintCooldown > 0f) _deflectHintCooldown -= dt;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= dt;
                float amp = 0.08f * Mathf.Clamp01(_shakeTimer / 0.18f);
                transform.position = _basePos + new Vector3(Mathf.Sin(Time.time * 58f) * amp, 0f, 0f);
                if (_shakeTimer <= 0f) transform.position = _basePos;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f && spriteRenderer != null && !_isCut)
                {
                    spriteRenderer.color = Color.white;
                }
            }
        }

        public void Interact()
        {
            if (_isCut) return;
            if (!Ch4ThornNestController.IsOuterNestCleared())
            {
                int rem = Ch4NorthForestWaveDirector.Instance != null
                    ? Ch4NorthForestWaveDirector.Instance.GetRemainingOuterThreatCount()
                    : Ch4NorthForestWaveDirector.CountLivingOuterCrawlers();
                GameEventBus.RaiseToastRequested("Rễ Sương đang hút sinh lực từ Ổ Bọ Gai nên không thể chặt! Hãy diệt sạch Bọ Gai vòng ngoài trước (còn " + rem + " con).");
                return;
            }
            bool hasSilver = GameRoot.Instance != null &&
                             GameRoot.Instance.Inventory != null &&
                             GameRoot.Instance.Inventory.HasItem("item_silver_moon_sickle", 1);
            if (!hasSilver)
            {
                GameEventBus.RaiseToastRequested("Rễ Sương đã suy yếu nhưng vẫn quá dai! Cần rèn Liềm Ánh Trăng Bạc ở lò Ông Bach để chặt đứt.");
            }
            else
            {
                GameEventBus.RaiseToastRequested("Nguồn sinh lực Ổ Bọ Gai đã đứt! Hãy cầm Liềm Ánh Trăng Bạc và chém mở cổng Pháo Đài!");
            }
        }

        public void HideLegacyPrompt() { }

        public void TakePurifyDamage(int amount, Vector2 knockbackDir, float knockbackForce)
        {
            if (_isCut) return;

            if (!Ch4ThornNestController.IsOuterNestCleared())
            {
                _shakeTimer = 0.16f;
                _flashTimer = 0.14f;
                if (spriteRenderer != null) spriteRenderer.color = new Color(0.76f, 0.48f, 0.96f, 1f);
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
                if (JuiceEffectsManager.Instance != null)
                    JuiceEffectsManager.Instance.TriggerCameraShake(0.09f, 0.08f);
                if (_deflectHintCooldown <= 0f)
                {
                    _deflectHintCooldown = 1.6f;
                    int rem = Ch4NorthForestWaveDirector.Instance != null
                        ? Ch4NorthForestWaveDirector.Instance.GetRemainingOuterThreatCount()
                        : Ch4NorthForestWaveDirector.CountLivingOuterCrawlers();
                    GameEventBus.RaiseToastRequested("Rễ Sương đang được Ổ Bọ Gai tiếp sinh lực! Hãy diệt sạch Bọ Gai vòng ngoài trước (còn " + rem + " con).");
                }
                return;
            }

            PlayerCombatController combat = UnityEngine.Object.FindAnyObjectByType<PlayerCombatController>();
            bool holdingSilver = combat != null && combat.IsHoldingSilverMoonSickle();

            if (!holdingSilver)
            {
                _shakeTimer = 0.16f;
                _flashTimer = 0.12f;
                if (spriteRenderer != null) spriteRenderer.color = new Color(0.75f, 0.78f, 0.88f, 1f);
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
                if (JuiceEffectsManager.Instance != null)
                {
                    JuiceEffectsManager.Instance.TriggerCameraShake(0.08f, 0.08f);
                }
                if (_deflectHintCooldown <= 0f)
                {
                    _deflectHintCooldown = 1.6f;
                    GameEventBus.RaiseToastRequested("Rễ Sương quá dai! Phải dùng Liềm Ánh Trăng Bạc của Ông Bach mới chặt được.");
                }
                return;
            }

            int appliedDmg = Mathf.Max(18, amount);
            _currentHP = Mathf.Max(0, _currentHP - appliedDmg);
            _shakeTimer = 0.20f;
            _flashTimer = 0.14f;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.82f, 0.98f, 1f, 1f);
                if (_currentHP > 0 && _currentHP <= maxHP / 2 && crackedSprite != null)
                {
                    spriteRenderer.sprite = crackedSprite;
                }
            }

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.SpawnEnemyHitFeedback(
                    transform.position + Vector3.up * 0.25f,
                    knockbackDir,
                    appliedDmg,
                    true);
                JuiceEffectsManager.Instance.TriggerCameraShake(0.11f, 0.12f);
            }

            if (_currentHP <= 0)
            {
                SeverRoot();
            }
        }

        private void SeverRoot()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4MistRootCutSfx();
            ApplyCutVisualState(true);
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(rootFlagId, true);
            }
            if (_onCutCallback != null) _onCutCallback.Invoke(this);
        }

        private void ApplyCutVisualState(bool showToast)
        {
            _isCut = true;
            transform.position = _basePos;

            if (blockingCollider != null) blockingCollider.enabled = false;

            // Tat YSortRenderer de khong bao gio bi keo nguoc len WorldObjects khi reload scene
            YSortRenderer ySort = GetComponent<YSortRenderer>();
            if (ySort != null) ySort.enabled = false;

            // An sach cum Re Suong sau khi chat dut/thanh tay de cong Phao Dai thong thoang hoan toan
            if (spriteRenderer != null)
            {
                if (cutSprite != null) spriteRenderer.sprite = cutSprite;
                spriteRenderer.enabled = false;
            }

            MoonpetalPointLight2D lightComp = GetComponentInChildren<MoonpetalPointLight2D>(true);
            if (lightComp != null) lightComp.gameObject.SetActive(false);

            RealisticObjectShadow shadowComp = GetComponent<RealisticObjectShadow>();
            if (shadowComp != null) shadowComp.enabled = false;

            if (showToast)
            {
                if (isMainGateRoot)
                {
                    GameEventBus.RaiseToastRequested("Đã chặt đứt Rễ Sương! Lối tiến vào Hành Lang Gương Đá đã mở.");
                }
                else
                {
                    GameEventBus.RaiseToastRequested("Đã chặt đứt nhánh Rễ Sương!");
                }
            }
        }
    }
}
