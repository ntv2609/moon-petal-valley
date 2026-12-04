using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Audio;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Player;
using MoonpetalValley.Inventory;

namespace MoonpetalValley.Combat
{
    /// <summary>
    /// Bóng Vọng (HollowEcho) - Chương 4: Rừng Thì Thầm (Step 60.fix1 Full Wen Mirror).
    /// Tự chạy WenSpriteAnimator độc lập (sao chép 100% bộ sprite 4 hướng Idle/Walk/Dash/Combo1/Combo2/Combo3/DashStrike
    /// của Wen thật) và dùng trực tiếp WenComboVfxController của Wen thật (vệt chém đa khung hình,
    /// cánh hoa bay Combo 3, hit-spark, afterimage burst, SFX chém combo) + Sóng Trăng Tối.
    /// </summary>
    public class Ch4HollowEchoController : MonoBehaviour, IDamageable, IStunnable
    {
        private enum EchoState
        {
            Dormant,
            Materializing,
            StalkOrbit,
            VoidVanish,
            VoidReappear,
            ClonePincerVanish,
            PhantomDash,
            Combo1Slash,
            Combo2Reverse,
            Combo3Spin,
            DashStrike,
            MoonlightWaveCast,
            Recover,
            HitStun,
            Stunned,
            Dying
        }

        private struct TrailSample
        {
            public Vector3 position;
            public Sprite sprite;
            public bool flipX;
        }

        [Header("Core References")]
        [SerializeField] private EnemyData enemyData;
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer auraRenderer;
        [SerializeField] private SpriteRenderer[] afterimageRenderers;
        [SerializeField] private Transform hpBarFill;
        [SerializeField] private GameObject hpBarRoot;
        [SerializeField] private GameObject lootDropPrefab;
        [SerializeField] private GameObject groundShadow;

        [Header("Visuals & VFX (PPU 32, FullRect)")]
        [SerializeField] private Sprite[] auraFrames;
        [SerializeField] private Sprite fallbackBodySprite;
        [SerializeField] private float auraFps = 9f;

        [Header("Tactical Duelist AI Config")]
        [SerializeField] private float wakeRadius = 7.5f;
        [SerializeField] private float leashRadius = 19.0f;
        [SerializeField] private float moveSpeed = 4.75f;
        [SerializeField] private float phantomDashSpeed = 12.2f;
        [SerializeField] private float dashStrikeSpeed = 13.2f;
        [SerializeField] private float attackDecisionCooldown = 0.56f;
        [SerializeField] private float waveCooldown = 4.0f;

        private readonly List<TrailSample> _trail = new List<TrailSample>(24);
        private EchoState _state = EchoState.Dormant;
        private Vector3 _homeAnchor;
        private int _currentHP;
        private int _maxHP = 105;
        private float _stateTimer;
        private float _stateDuration = 0.01f;
        private float _flashTimer;
        private float _auraTimer;
        private int _auraFrame;
        private float _trailTimer;
        private float _decisionCooldown;
        private float _waveCooldownTimer;
        private float _contactDamageCooldown;
        private float _orbitSwitchTimer;
        private float _orbitSign = 1f;
        private float _materializeProgress;
        private bool _attackHitDone;
        private bool _dashStrikeBurstStarted;
        private bool _isDefeated;
        private Vector2 _facingDir = Vector2.down;
        private Vector2 _attackDir = Vector2.down;
        private Vector2 _dashDir = Vector2.right;
        private Vector2 _knockbackVelocity;
        private Vector3 _baseBodyScale = Vector3.one;
        private Vector3 _hpBarBaseScale = new Vector3(1.15f, 0.11f, 1f);

        private PlayerController2D _player;
        private WenSpriteAnimator _playerAnimator;
        private WenComboVfxController _playerComboVfx;
        private WenSpriteAnimator _echoAnimator;
        private bool _animatorSynced;

        private System.Action<Ch4HollowEchoController> _onAwakenedCallback;
        private System.Action<Ch4HollowEchoController> _onDefeatedCallback;
        private System.Action<int> _onBossPhaseChangedCallback;

        // Boss & Illusion Clone state (Phase 4 Overhaul)
        private bool _isChapter4Boss;
        private bool _isIllusionClone;
        private int _bossPhase = 1;
        private float _voidBlinkCooldownTimer = 1.6f;
        private float _clonePincerCooldownTimer = 6.5f;
        private float _cloneLifetimeRemaining = -1f;
        private bool _hasArenaBounds;
        private Vector2 _arenaMin = new Vector2(-6.9f, 3.8f);
        private Vector2 _arenaMax = new Vector2(6.9f, 11.4f);
        private Vector3 _pendingBlinkTarget;
        private GameObject _clonePrefabSource;
        private readonly List<Ch4HollowEchoController> _activeClones = new List<Ch4HollowEchoController>(4);

        // Tông lam-tím quang phổ rõ nét trên nền rừng tối nhưng vẫn phân biệt rõ với Wen thật
        private static readonly Color SpectralBodyTint = new Color(0.62f, 0.78f, 1.0f, 0.90f);
        private static readonly Color TelegraphTint = new Color(0.90f, 0.96f, 1.0f, 0.98f);
        private static readonly Color StrikeTint = new Color(0.76f, 0.58f, 1.0f, 0.96f);
        private static readonly Color StunTint = new Color(0.92f, 1.0f, 0.72f, 0.94f);

        private static readonly Color EchoCombo1VfxTint = new Color(0.66f, 0.88f, 1.0f, 0.95f);
        private static readonly Color EchoCombo2VfxTint = new Color(0.76f, 0.66f, 1.0f, 0.96f);
        private static readonly Color EchoCombo3VfxTint = new Color(0.84f, 0.64f, 1.0f, 0.98f);
        private static readonly Color EchoDashStrikeVfxTint = new Color(0.62f, 0.94f, 1.0f, 0.96f);
        private static readonly Color EchoAfterimageTint = new Color(0.56f, 0.66f, 1.0f, 0.68f);
        private static readonly Color EchoCombo3AfterimageTint = new Color(0.78f, 0.58f, 1.0f, 0.72f);
        private static readonly Color EchoHitSparkTint = new Color(0.78f, 0.86f, 1.0f, 1.0f);

        public bool IsDefeated => _isDefeated;
        public bool IsStunned => _state == EchoState.Stunned;
        public bool IsAwake => !_isDefeated && _state != EchoState.Dormant;
        public bool IsChapter4Boss => _isChapter4Boss;
        public bool IsIllusionClone => _isIllusionClone;
        public int CurrentHP => _currentHP;
        public int MaxHP => _maxHP;
        public int CurrentPhase => _bossPhase;
        public float HpRatio => Mathf.Clamp01((float)_currentHP / Mathf.Max(1, _maxHP));

        public void ConfigureAsChapter4Boss(
            int bossMaxHp,
            Vector2 arenaMin,
            Vector2 arenaMax,
            GameObject clonePrefab,
            System.Action<int> onPhaseChanged,
            System.Action<Ch4HollowEchoController> onDefeated)
        {
            _isChapter4Boss = true;
            _isIllusionClone = false;
            _bossPhase = 1;
            _maxHP = Mathf.Max(400, bossMaxHp);
            _currentHP = _maxHP;
            _hasArenaBounds = true;
            _arenaMin = arenaMin;
            _arenaMax = arenaMax;
            _clonePrefabSource = clonePrefab;
            _onBossPhaseChangedCallback = onPhaseChanged;
            _onDefeatedCallback = onDefeated;
            _voidBlinkCooldownTimer = 1.4f;
            _clonePincerCooldownTimer = 5.5f;
            wakeRadius = 18f;
            leashRadius = 30f;
            moveSpeed = 5.35f;
            phantomDashSpeed = 13.8f;
            dashStrikeSpeed = 15.2f;
            attackDecisionCooldown = 0.24f;
            waveCooldown = 3.2f;
            transform.localScale = new Vector3(1.16f, 1.16f, 1f);
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            BeginMaterialize();
        }

        public void ConfigureAsIllusionClone(int cloneHp, float lifeSeconds, Vector2 arenaMin, Vector2 arenaMax, Vector2 initialAttackDir)
        {
            _isChapter4Boss = false;
            _isIllusionClone = true;
            _maxHP = Mathf.Max(20, cloneHp);
            _currentHP = _maxHP;
            _cloneLifetimeRemaining = Mathf.Max(2.5f, lifeSeconds);
            _hasArenaBounds = true;
            _arenaMin = arenaMin;
            _arenaMax = arenaMax;
            wakeRadius = 22f;
            leashRadius = 30f;
            moveSpeed = 5.0f;
            dashStrikeSpeed = 14.2f;
            attackDecisionCooldown = 0.30f;
            _dashDir = initialAttackDir.sqrMagnitude > 0.001f ? initialAttackDir.normalized : Vector2.down;
            _attackDir = _dashDir;
            _facingDir = _dashDir;
            _materializeProgress = 1f;
            SetAfterimagesVisible(true);
            EnterState(EchoState.DashStrike, 0.42f);
        }

        public void ForceShatterClone()
        {
            if (_isDefeated) return;
            _isDefeated = true;
            EnterState(EchoState.Dying, 0.32f);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            Collider2D[] cols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
        }

        public void SetCallbacks(
            System.Action<Ch4HollowEchoController> onAwakened,
            System.Action<Ch4HollowEchoController> onDefeated)
        {
            _onAwakenedCallback = onAwakened;
            _onDefeatedCallback = onDefeated;
        }

        private void Start()
        {
            _homeAnchor = transform.position;
            if (!_isChapter4Boss && !_isIllusionClone)
            {
                _maxHP = enemyData != null ? Mathf.Max(95, enemyData.maxHP) : 105;
                _currentHP = _maxHP;
            }
            _orbitSign = Random.value < 0.5f ? 1f : -1f;
            _orbitSwitchTimer = Random.Range(0.85f, 1.65f);

            if (hpBarFill != null) _hpBarBaseScale = hpBarFill.localScale;
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            if (bodyRenderer != null)
            {
                _baseBodyScale = bodyRenderer.transform.localScale;
                bodyRenderer.flipX = false;
                if (bodyRenderer.sprite == null && fallbackBodySprite != null)
                    bodyRenderer.sprite = fallbackBodySprite;
                bodyRenderer.color = new Color(SpectralBodyTint.r, SpectralBodyTint.g, SpectralBodyTint.b, 0.28f);
            }
            if (auraRenderer != null && auraFrames != null && auraFrames.Length > 0 && auraFrames[0] != null)
            {
                auraRenderer.sprite = auraFrames[0];
                auraRenderer.color = new Color(0.68f, 0.88f, 1.0f, 0.85f);
            }
            SetAfterimagesVisible(false);
            EnsurePlayerReference();
            UpdateFootYSorting();
        }

        private void Update()
        {
            if (_isDefeated && _state != EchoState.Dying) return;
            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            float dt = Time.deltaTime;
            if (_decisionCooldown > 0f) _decisionCooldown -= dt;
            if (_waveCooldownTimer > 0f) _waveCooldownTimer -= dt;
            if (_contactDamageCooldown > 0f) _contactDamageCooldown -= dt;
            if (_voidBlinkCooldownTimer > 0f) _voidBlinkCooldownTimer -= dt;
            if (_clonePincerCooldownTimer > 0f) _clonePincerCooldownTimer -= dt;

            if (_isIllusionClone && _cloneLifetimeRemaining > 0f)
            {
                _cloneLifetimeRemaining -= dt;
                if (_cloneLifetimeRemaining <= 0f)
                {
                    ForceShatterClone();
                    return;
                }
            }
            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_flashTimer <= 0f) ApplyStateTint();
            }

            UpdateAuraAnimation(dt);

            if (_state == EchoState.Dying)
            {
                _stateTimer -= dt;
                UpdateDyingVisual();
                if (_stateTimer <= 0f) Destroy(gameObject);
                return;
            }

            EnsurePlayerReference();
            if (_player == null) return;

            float distToPlayer = Vector2.Distance(transform.position, _player.transform.position);
            float distFromHome = Vector2.Distance(_homeAnchor, _player.transform.position);

            if (_state == EchoState.Dormant)
            {
                UpdateDormantIdle();
                if (distToPlayer <= wakeRadius) BeginMaterialize();
                return;
            }

            if (distFromHome > leashRadius)
            {
                ResetToDormant();
                return;
            }

            RecordTrail(dt);

            switch (_state)
            {
                case EchoState.Materializing:
                    TickMaterializing(dt);
                    break;
                case EchoState.StalkOrbit:
                    TickStalkOrbit(dt, distToPlayer);
                    break;
                case EchoState.VoidVanish:
                    TickVoidVanish(dt);
                    break;
                case EchoState.VoidReappear:
                    TickVoidReappear(dt);
                    break;
                case EchoState.ClonePincerVanish:
                    TickClonePincerVanish(dt);
                    break;
                case EchoState.PhantomDash:
                    TickPhantomDash(dt);
                    break;
                case EchoState.Combo1Slash:
                    TickMeleeMove(dt, 1, 1.68f, 120f, 12, 0.22f, 4.8f, EchoState.Combo2Reverse, 0.78f);
                    break;
                case EchoState.Combo2Reverse:
                    TickMeleeMove(dt, 2, 1.82f, 145f, 14, 0.16f, 5.8f, EchoState.Combo3Spin, 0.72f);
                    break;
                case EchoState.Combo3Spin:
                    TickMeleeMove(dt, 3, 2.20f, 360f, 17, 0.22f, 4.2f, EchoState.Recover, 0f);
                    break;
                case EchoState.DashStrike:
                    TickDashStrike(dt);
                    break;
                case EchoState.MoonlightWaveCast:
                    TickMoonlightWaveCast(dt);
                    break;
                case EchoState.Recover:
                    TickRecover(dt);
                    break;
                case EchoState.HitStun:
                    TickHitStun(dt);
                    break;
                case EchoState.Stunned:
                    TickStunned(dt);
                    break;
            }

            UpdateAfterimages();
            UpdateFootYSorting();
        }

        private void BeginMaterialize()
        {
            EnterState(EchoState.Materializing, 0.65f);
            _materializeProgress = 0f;
            if (_player != null)
            {
                Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                if (toP.sqrMagnitude > 0.001f) _facingDir = toP.normalized;
            }
            if (hpBarRoot != null) hpBarRoot.SetActive(true);
            SetAfterimagesVisible(true);
            PlayEchoWhisperSfx();
            if (_onAwakenedCallback != null) _onAwakenedCallback.Invoke(this);
        }

        private void ResetToDormant()
        {
            EnterState(EchoState.Dormant, 0.1f);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            transform.position = _homeAnchor;
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            SetAfterimagesVisible(false);
            _trail.Clear();
        }

        private void EnterState(EchoState next, float duration)
        {
            _state = next;
            _stateDuration = Mathf.Max(0.01f, duration);
            _stateTimer = _stateDuration;
            _attackHitDone = false;
            _dashStrikeBurstStarted = false;
            ApplyStateTint();
        }

        private void UpdateDormantIdle()
        {
            if (_player != null)
            {
                Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                if (toP.sqrMagnitude > 0.001f) _facingDir = toP.normalized;
            }
            TickEchoLocomotion(Vector2.zero, _facingDir, false);
            if (bodyRenderer != null)
            {
                float alpha = 0.24f + Mathf.Sin(Time.time * 2.4f) * 0.08f;
                bodyRenderer.color = new Color(SpectralBodyTint.r, SpectralBodyTint.g, SpectralBodyTint.b, alpha);
            }
        }

        private void TickMaterializing(float dt)
        {
            _stateTimer -= dt;
            _materializeProgress = 1f - Mathf.Clamp01(_stateTimer / _stateDuration);
            TickEchoLocomotion(Vector2.zero, _facingDir, false);
            if (bodyRenderer != null)
            {
                bodyRenderer.color = new Color(SpectralBodyTint.r, SpectralBodyTint.g, SpectralBodyTint.b, Mathf.Lerp(0.25f, SpectralBodyTint.a, _materializeProgress));
            }
            if (_stateTimer <= 0f)
            {
                EnterState(EchoState.StalkOrbit, 1.0f);
            }
        }

        private void TickStalkOrbit(float dt, float dist)
        {
            _orbitSwitchTimer -= dt;
            if (_orbitSwitchTimer <= 0f)
            {
                _orbitSign = -_orbitSign;
                _orbitSwitchTimer = Random.Range(0.75f, 1.50f);
            }

            Vector2 toPlayer = (Vector2)(_player.transform.position - transform.position);
            Vector2 dir = toPlayer.sqrMagnitude > 0.001f ? toPlayer.normalized : Vector2.down;
            Vector2 tangent = new Vector2(-dir.y, dir.x) * _orbitSign;

            float radialWeight = dist > 2.35f ? 0.85f : (dist < 1.30f ? -0.35f : 0.25f);
            Vector2 moveVec = (dir * radialWeight + tangent * 0.78f).normalized;
            if (rb != null) rb.linearVelocity = moveVec * moveSpeed;

            _facingDir = moveVec.sqrMagnitude > 0.01f ? moveVec : dir;
            TickEchoLocomotion(moveVec, _facingDir, false);

            if (_decisionCooldown <= 0f)
            {
                DecideNextAction(dist, dir, tangent);
            }
        }

        private float GetTempoScale()
        {
            if (_isChapter4Boss)
            {
                if (_bossPhase >= 3) return 0.76f;
                if (_bossPhase == 2) return 0.86f;
                return 0.92f;
            }
            return _isIllusionClone ? 0.90f : 1.0f;
        }

        private Vector3 ClampToArena(Vector3 pos)
        {
            if (!_hasArenaBounds) return pos;
            return new Vector3(
                Mathf.Clamp(pos.x, _arenaMin.x, _arenaMax.x),
                Mathf.Clamp(pos.y, _arenaMin.y, _arenaMax.y),
                0f);
        }

        private void DecideNextAction(float dist, Vector2 dirToPlayer, Vector2 tangent)
        {
            _attackDir = dirToPlayer;
            _facingDir = dirToPlayer;
            float roll = Random.value;
            float tempo = GetTempoScale();

            if (_isChapter4Boss && _bossPhase >= 2 && _clonePincerCooldownTimer <= 0f && CountAliveClones() == 0)
            {
                BeginClonePincerVanish();
                return;
            }

            if (!_isIllusionClone && _voidBlinkCooldownTimer <= 0f && dist >= 3.2f)
            {
                BeginVoidBlinkBehindPlayer();
                return;
            }

            if (dist <= 2.25f)
            {
                if (roll < 0.18f)
                {
                    StartPhantomDash((tangent * 0.85f + dirToPlayer * 0.35f).normalized, 0.18f * tempo);
                }
                else
                {
                    EnterState(EchoState.Combo1Slash, 0.38f * tempo);
                }
            }
            else if (dist <= 6.2f)
            {
                if (roll < 0.62f)
                {
                    _dashDir = dirToPlayer;
                    EnterState(EchoState.DashStrike, 0.42f * tempo);
                }
                else if (roll < 0.84f && _waveCooldownTimer <= 0f && !_isIllusionClone)
                {
                    EnterState(EchoState.MoonlightWaveCast, 0.46f * tempo);
                }
                else
                {
                    StartPhantomDash((dirToPlayer * 0.72f + tangent * 0.68f).normalized, 0.20f * tempo);
                }
            }
            else if (_waveCooldownTimer <= 0f && !_isIllusionClone && roll < 0.45f)
            {
                EnterState(EchoState.MoonlightWaveCast, 0.46f * tempo);
            }
            else
            {
                StartPhantomDash((dirToPlayer * 0.88f + tangent * 0.38f).normalized, 0.22f * tempo);
            }
        }

        private void BeginVoidBlinkBehindPlayer()
        {
            _voidBlinkCooldownTimer = _isChapter4Boss
                ? (_bossPhase >= 3 ? 2.4f : (_bossPhase == 2 ? 3.2f : 4.0f))
                : 4.5f;

            if (_playerComboVfx != null && bodyRenderer != null)
            {
                _playerComboVfx.PlayExternalDashBurst(bodyRenderer, EchoCombo3AfterimageTint, 4, 0.03f);
            }
            PlayEchoWhisperSfx();
            SetCollidersEnabled(false);
            if (groundShadow != null) groundShadow.SetActive(false);
            EnterState(EchoState.VoidVanish, 0.28f);
        }

        private void TickVoidVanish(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            float p = Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, _stateDuration));
            if (bodyRenderer != null)
            {
                Color c = SpectralBodyTint;
                c.a = p * 0.85f;
                bodyRenderer.color = c;
            }
            transform.localScale = _baseBodyScale * Mathf.Lerp(0.35f, 1.0f, p);

            if (_stateTimer <= 0f)
            {
                Vector2 pFacing = _player != null && _player.FacingDirection.sqrMagnitude > 0.01f
                    ? _player.FacingDirection.normalized
                    : Vector2.down;
                Vector3 target = _player != null
                    ? _player.transform.position - new Vector3(pFacing.x, pFacing.y, 0f) * 2.35f
                    : transform.position;
                _pendingBlinkTarget = ClampToArena(target);
                transform.position = _pendingBlinkTarget;
                if (_player != null)
                {
                    Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                    if (toP.sqrMagnitude > 0.001f)
                    {
                        _dashDir = toP.normalized;
                        _attackDir = _dashDir;
                        _facingDir = _dashDir;
                    }
                }
                SetCollidersEnabled(true);
                if (groundShadow != null) groundShadow.SetActive(true);
                EnterState(EchoState.VoidReappear, 0.12f);
            }
        }

        private void TickVoidReappear(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            float p = 1f - Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, _stateDuration));
            if (bodyRenderer != null)
            {
                Color c = TelegraphTint;
                c.a = Mathf.Lerp(0.25f, 0.98f, p);
                bodyRenderer.color = c;
            }
            transform.localScale = _baseBodyScale * Mathf.Lerp(0.45f, 1.0f, p);

            if (_stateTimer <= 0f)
            {
                transform.localScale = _baseBodyScale;
                if (_player != null)
                {
                    Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                    if (toP.sqrMagnitude > 0.001f)
                    {
                        _dashDir = toP.normalized;
                        _attackDir = _dashDir;
                        _facingDir = _dashDir;
                    }
                }
                EnterState(EchoState.DashStrike, 0.36f * GetTempoScale());
            }
        }

        private void BeginClonePincerVanish()
        {
            _clonePincerCooldownTimer = _bossPhase >= 3 ? 7.6f : 10.2f;
            if (_playerComboVfx != null && bodyRenderer != null)
            {
                _playerComboVfx.PlayExternalDashBurst(bodyRenderer, EchoCombo3AfterimageTint, 5, 0.03f);
            }
            PlayEchoWhisperSfx();
            SetCollidersEnabled(false);
            if (groundShadow != null) groundShadow.SetActive(false);
            GameEventBus.RaiseToastRequested("[!] Bóng Vọng Wen phân thân thành 3 bóng kẹp 3 hướng!");
            EnterState(EchoState.ClonePincerVanish, 0.34f);
        }

        private void TickClonePincerVanish(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            float p = Mathf.Clamp01(_stateTimer / Mathf.Max(0.01f, _stateDuration));
            if (bodyRenderer != null)
            {
                Color c = EchoCombo3AfterimageTint;
                c.a = p * 0.85f;
                bodyRenderer.color = c;
            }
            transform.localScale = _baseBodyScale * Mathf.Lerp(0.30f, 1.0f, p);

            if (_stateTimer <= 0f)
            {
                Vector3 center = _player != null ? _player.transform.position : transform.position;
                float baseAngle = Random.Range(0f, 360f);
                int realSlot = Random.Range(0, 3);
                float radius = 3.35f;

                SetCollidersEnabled(true);
                if (groundShadow != null) groundShadow.SetActive(true);
                transform.localScale = _baseBodyScale;

                for (int i = 0; i < 3; i++)
                {
                    float rad = (baseAngle + i * 120f) * Mathf.Deg2Rad;
                    Vector3 spawnPos = ClampToArena(center + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f));
                    Vector2 inward = ((Vector2)(center - spawnPos)).normalized;
                    if (inward.sqrMagnitude < 0.01f) inward = Vector2.down;

                    if (i == realSlot)
                    {
                        transform.position = spawnPos;
                        _dashDir = inward;
                        _attackDir = inward;
                        _facingDir = inward;
                        EnterState(EchoState.DashStrike, 0.38f * GetTempoScale());
                    }
                    else if (_clonePrefabSource != null)
                    {
                        GameObject cloneGo = Instantiate(_clonePrefabSource, spawnPos, Quaternion.identity, transform.parent);
                        cloneGo.name = "Ch4Boss_IllusionClone_" + i;
                        Ch4HollowEchoController cloneCtrl = cloneGo.GetComponent<Ch4HollowEchoController>();
                        if (cloneCtrl != null)
                        {
                            cloneCtrl.ConfigureAsIllusionClone(55, 7.2f, _arenaMin, _arenaMax, inward);
                            _activeClones.Add(cloneCtrl);
                        }
                    }
                }
            }
        }

        private int CountAliveClones()
        {
            int count = 0;
            for (int i = _activeClones.Count - 1; i >= 0; i--)
            {
                if (_activeClones[i] == null || _activeClones[i].IsDefeated)
                {
                    _activeClones.RemoveAt(i);
                }
                else count++;
            }
            return count;
        }

        private void ShatterAllClones()
        {
            for (int i = 0; i < _activeClones.Count; i++)
            {
                if (_activeClones[i] != null && !_activeClones[i].IsDefeated)
                {
                    _activeClones[i].ForceShatterClone();
                }
            }
            _activeClones.Clear();
        }

        private void SetCollidersEnabled(bool on)
        {
            Collider2D[] cols = GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = on;
            }
        }

        private void StartPhantomDash(Vector2 direction, float duration)
        {
            _dashDir = direction.sqrMagnitude > 0.001f ? direction.normalized : _facingDir;
            _facingDir = _dashDir;
            EnterState(EchoState.PhantomDash, duration);
            if (_playerComboVfx != null && bodyRenderer != null)
            {
                _playerComboVfx.PlayExternalDashBurst(bodyRenderer, EchoAfterimageTint, 3, 0.045f);
            }
        }

        private void TickPhantomDash(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = _dashDir * phantomDashSpeed;
            _facingDir = _dashDir;
            TickEchoLocomotion(_dashDir, _dashDir, true);

            if (_stateTimer <= 0f)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                float d = Vector2.Distance(transform.position, _player.transform.position);
                if (d <= 2.45f)
                {
                    Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                    _attackDir = toP.sqrMagnitude > 0.001f ? toP.normalized : _dashDir;
                    _facingDir = _attackDir;
                    if (Random.value < 0.45f)
                    {
                        _dashDir = _attackDir;
                        EnterState(EchoState.DashStrike, 0.46f);
                    }
                    else
                    {
                        EnterState(EchoState.Combo1Slash, 0.46f);
                    }
                }
                else
                {
                    _decisionCooldown = 0.24f;
                    EnterState(EchoState.StalkOrbit, 0.55f);
                }
            }
        }

        private void TickMeleeMove(
            float dt,
            int comboStep,
            float radius,
            float arcDegrees,
            int damage,
            float telegraphTime,
            float lungeSpeed,
            EchoState chainNext,
            float chainChance)
        {
            _stateTimer -= dt;
            float elapsed = _stateDuration - _stateTimer;

            if (elapsed < telegraphTime)
            {
                if (rb != null) rb.linearVelocity = -_attackDir * 0.65f;
                _facingDir = _attackDir;
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
                if (bodyRenderer != null && _flashTimer <= 0f)
                {
                    bodyRenderer.color = TelegraphTint;
                }
                return;
            }

            if (!_attackHitDone)
            {
                _attackHitDone = true;
                _facingDir = _attackDir;
                if (rb != null) rb.linearVelocity = _attackDir * lungeSpeed;

                if (_echoAnimator != null && _echoAnimator.HasValidSprites)
                {
                    _echoAnimator.PlayComboSlash(comboStep, _attackDir);
                }

                TriggerWenComboSwingVfx(comboStep, false, _attackDir);
                TryDealArcDamage(radius, arcDegrees, damage, comboStep, false);

                if (bodyRenderer != null && _flashTimer <= 0f) bodyRenderer.color = StrikeTint;
            }
            else
            {
                if (rb != null) rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, dt * 11f);
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
            }

            if (_stateTimer <= 0f)
            {
                float d = Vector2.Distance(transform.position, _player.transform.position);
                if (chainNext != EchoState.Recover && d <= 2.95f && Random.value <= chainChance)
                {
                    Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                    _attackDir = toP.sqrMagnitude > 0.001f ? toP.normalized : _attackDir;
                    _facingDir = _attackDir;
                    float nextDur = chainNext == EchoState.Combo3Spin ? 0.58f : 0.46f;
                    EnterState(chainNext, nextDur);
                }
                else if (comboStep == 3 && Random.value < 0.40f)
                {
                    Vector2 away = ((Vector2)(transform.position - _player.transform.position)).normalized;
                    Vector2 side = new Vector2(-away.y, away.x) * _orbitSign;
                    _decisionCooldown = attackDecisionCooldown;
                    StartPhantomDash((side * 0.8f + away * 0.4f).normalized, 0.22f);
                }
                else
                {
                    _decisionCooldown = attackDecisionCooldown;
                    EnterState(EchoState.Recover, 0.30f);
                }
            }
        }

        private void TickDashStrike(float dt)
        {
            _stateTimer -= dt;
            float elapsed = _stateDuration - _stateTimer;

            if (elapsed < (_isChapter4Boss ? 0.09f : 0.14f))
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                if (toP.sqrMagnitude > 0.001f)
                {
                    _dashDir = toP.normalized;
                    _attackDir = _dashDir;
                    _facingDir = _dashDir;
                }
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
                if (bodyRenderer != null && _flashTimer <= 0f) bodyRenderer.color = TelegraphTint;
                return;
            }

            if (elapsed < (_isChapter4Boss ? 0.28f : 0.34f))
            {
                if (!_dashStrikeBurstStarted)
                {
                    _dashStrikeBurstStarted = true;
                    if (_playerComboVfx != null && bodyRenderer != null)
                    {
                        _playerComboVfx.PlayExternalDashBurst(bodyRenderer, EchoAfterimageTint, 2, 0.035f);
                    }
                }

                if (rb != null) rb.linearVelocity = _dashDir * dashStrikeSpeed;

                if (!_attackHitDone && elapsed >= (_isChapter4Boss ? 0.15f : 0.22f))
                {
                    _attackHitDone = true;
                    _facingDir = _attackDir;
                    if (_echoAnimator != null && _echoAnimator.HasValidSprites)
                    {
                        _echoAnimator.PlayDashStrike(_attackDir);
                    }
                    TriggerWenComboSwingVfx(1, true, _attackDir);
                    TryDealArcDamage(1.95f, 115f, 15, 1, true);
                    if (bodyRenderer != null && _flashTimer <= 0f) bodyRenderer.color = StrikeTint;
                }

                TickEchoLocomotion(_dashDir, _dashDir, !_attackHitDone);
            }
            else
            {
                if (rb != null) rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, dt * 12f);
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
            }

            if (_stateTimer <= 0f)
            {
                // Giống Wen thật: Dash-Strike mở chuỗi mượt sang Combo 2 Ngược -> Combo 3 Xoay 360
                float d = Vector2.Distance(transform.position, _player.transform.position);
                if (d <= 3.25f && Random.value <= (_isChapter4Boss ? 0.90f : 0.72f))
                {
                    Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                    _attackDir = toP.sqrMagnitude > 0.001f ? toP.normalized : _attackDir;
                    _facingDir = _attackDir;
                    EnterState(EchoState.Combo2Reverse, 0.38f * GetTempoScale());
                }
                else
                {
                    _decisionCooldown = attackDecisionCooldown;
                    EnterState(EchoState.Recover, _isChapter4Boss ? 0.14f : 0.26f);
                }
            }
        }

        private void TickMoonlightWaveCast(float dt)
        {
            _stateTimer -= dt;
            float elapsed = _stateDuration - _stateTimer;
            if (rb != null) rb.linearVelocity = Vector2.zero;

            if (elapsed < 0.28f)
            {
                Vector2 toP = (Vector2)(_player.transform.position - transform.position);
                if (toP.sqrMagnitude > 0.001f)
                {
                    _attackDir = toP.normalized;
                    _facingDir = _attackDir;
                }
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
                if (bodyRenderer != null && _flashTimer <= 0f) bodyRenderer.color = TelegraphTint;
                return;
            }

            if (!_attackHitDone)
            {
                _attackHitDone = true;
                _waveCooldownTimer = waveCooldown;
                _facingDir = _attackDir;

                if (_echoAnimator != null && _echoAnimator.HasValidSprites)
                {
                    _echoAnimator.PlayComboSlash(2, _attackDir);
                }
                TriggerWenComboSwingVfx(2, false, _attackDir);

                Vector2 spawnPos = (Vector2)transform.position + _attackDir * 0.65f + new Vector2(0f, 0.22f);
                Ch4DarkMoonlightWave.Spawn(spawnPos, _attackDir, 13, 10.8f);
                if (_isChapter4Boss && _bossPhase >= 3)
                {
                    Vector2 leftDir = Quaternion.Euler(0f, 0f, 22f) * _attackDir;
                    Vector2 rightDir = Quaternion.Euler(0f, 0f, -22f) * _attackDir;
                    Ch4DarkMoonlightWave.Spawn(spawnPos, leftDir.normalized, 12, 10.4f);
                    Ch4DarkMoonlightWave.Spawn(spawnPos, rightDir.normalized, 12, 10.4f);
                }
                PlayEchoWhisperSfx();
                if (bodyRenderer != null && _flashTimer <= 0f) bodyRenderer.color = StrikeTint;
            }
            else
            {
                TickEchoLocomotion(Vector2.zero, _facingDir, false);
            }

            if (_stateTimer <= 0f)
            {
                _decisionCooldown = attackDecisionCooldown;
                EnterState(EchoState.Recover, 0.32f);
            }
        }

        private void TickRecover(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = Vector2.Lerp(rb.linearVelocity, Vector2.zero, dt * 10f);
            TickEchoLocomotion(Vector2.zero, _facingDir, false);
            if (_stateTimer <= 0f)
            {
                EnterState(EchoState.StalkOrbit, 1.0f);
            }
        }

        private void TickHitStun(float dt)
        {
            _stateTimer -= dt;
            if (rb != null)
            {
                rb.linearVelocity = _knockbackVelocity;
                _knockbackVelocity = Vector2.Lerp(_knockbackVelocity, Vector2.zero, dt * 8f);
            }
            TickEchoLocomotion(Vector2.zero, _facingDir, false);
            if (_stateTimer <= 0f)
            {
                EnterState(EchoState.StalkOrbit, 0.8f);
            }
        }

        private void TickStunned(float dt)
        {
            _stateTimer -= dt;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            TickEchoLocomotion(Vector2.zero, _facingDir, false);
            if (_stateTimer <= 0f)
            {
                EnterState(EchoState.StalkOrbit, 0.8f);
            }
        }

        private void TickEchoLocomotion(Vector2 moveVec, Vector2 facing, bool isDashing)
        {
            if (_echoAnimator != null && _echoAnimator.HasValidSprites)
            {
                _echoAnimator.UpdateLocomotion(moveVec, facing, isDashing);
            }
            else if (bodyRenderer != null && fallbackBodySprite != null && bodyRenderer.sprite == null)
            {
                bodyRenderer.sprite = fallbackBodySprite;
            }
        }

        private void TriggerWenComboSwingVfx(int comboStep, bool isDashStrike, Vector2 dir)
        {
            if (_playerComboVfx == null) return;
            Color vfxTint;
            Color afterimageTint;
            if (isDashStrike)
            {
                vfxTint = EchoDashStrikeVfxTint;
                afterimageTint = EchoAfterimageTint;
            }
            else if (comboStep == 3)
            {
                vfxTint = EchoCombo3VfxTint;
                afterimageTint = EchoCombo3AfterimageTint;
            }
            else if (comboStep == 2)
            {
                vfxTint = EchoCombo2VfxTint;
                afterimageTint = EchoAfterimageTint;
            }
            else
            {
                vfxTint = EchoCombo1VfxTint;
                afterimageTint = EchoAfterimageTint;
            }

            _playerComboVfx.PlayExternalComboSwing(
                comboStep,
                isDashStrike,
                transform.position,
                dir,
                bodyRenderer,
                vfxTint,
                afterimageTint,
                true);
        }

        private void TryDealArcDamage(float radius, float arcDegrees, int dmg, int comboStep, bool isDashStrike)
        {
            if (_player == null || _player.IsInvulnerable) return;
            Vector2 delta = (Vector2)(_player.transform.position - transform.position);
            float dist = delta.magnitude;
            if (dist > radius) return;
            if (arcDegrees < 350f && dist > 0.25f)
            {
                float ang = Vector2.Angle(_attackDir, delta.normalized);
                if (ang > arcDegrees * 0.55f) return;
            }

            if (_playerComboVfx != null)
            {
                _playerComboVfx.PlayExternalComboHit(comboStep, isDashStrike, _player.transform.position, EchoHitSparkTint);
            }
            DealEchoDamage(_player, dmg);
        }

        private void PlayEchoWhisperSfx()
        {
            AudioManager audio = (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                ? GameRoot.Instance.Audio
                : UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            if (audio != null) audio.PlayCh4HollowEchoWhisperSfx();
        }

        private void RecordTrail(float dt)
        {
            _trailTimer += dt;
            if (_trailTimer < 0.045f) return;
            _trailTimer = 0f;
            _trail.Add(new TrailSample
            {
                position = transform.position,
                sprite = bodyRenderer != null ? bodyRenderer.sprite : fallbackBodySprite,
                flipX = bodyRenderer != null && bodyRenderer.flipX
            });
            while (_trail.Count > 16) _trail.RemoveAt(0);
        }

        private void UpdateAfterimages()
        {
            if (afterimageRenderers == null || afterimageRenderers.Length == 0 || _trail.Count < 3) return;
            for (int i = 0; i < afterimageRenderers.Length; i++)
            {
                SpriteRenderer sr = afterimageRenderers[i];
                if (sr == null) continue;
                int sampleIdx = Mathf.Max(0, _trail.Count - 1 - (i + 1) * 3);
                TrailSample s = _trail[sampleIdx];
                sr.transform.position = s.position;
                sr.sprite = s.sprite;
                sr.flipX = s.flipX;
                float a = Mathf.Lerp(0.42f, 0.14f, (float)i / Mathf.Max(1, afterimageRenderers.Length - 1));
                sr.color = new Color(0.52f, 0.42f, 0.98f, a);
                sr.sortingLayerName = "WorldObjects";
                sr.sortingOrder = Mathf.RoundToInt(-s.position.y * 100f) - (i + 1);
            }
        }

        private void UpdateAuraAnimation(float dt)
        {
            if (auraRenderer == null || auraFrames == null || auraFrames.Length == 0) return;
            _auraTimer += dt;
            float dur = 1f / Mathf.Max(1f, auraFps);
            if (_auraTimer >= dur)
            {
                _auraTimer -= dur;
                _auraFrame = (_auraFrame + 1) % auraFrames.Length;
                if (auraFrames[_auraFrame] != null) auraRenderer.sprite = auraFrames[_auraFrame];
            }
        }

        private void UpdateDyingVisual()
        {
            float p = 1f - Mathf.Clamp01(_stateTimer / _stateDuration);
            if (bodyRenderer != null)
            {
                bodyRenderer.color = new Color(0.68f, 0.92f, 1f, 1f - p);
                bodyRenderer.transform.localScale = _baseBodyScale * (1f + p * 0.25f);
            }
            if (auraRenderer != null)
            {
                auraRenderer.color = new Color(0.68f, 0.92f, 1f, (1f - p) * 0.7f);
            }
        }

        private void ApplyStateTint()
        {
            if (bodyRenderer == null) return;
            if (_state == EchoState.Stunned) bodyRenderer.color = StunTint;
            else if (_state == EchoState.Combo1Slash || _state == EchoState.Combo2Reverse || _state == EchoState.Combo3Spin || _state == EchoState.DashStrike)
                bodyRenderer.color = StrikeTint;
            else
                bodyRenderer.color = _isIllusionClone ? new Color(0.76f, 0.48f, 1.0f, 0.72f) : SpectralBodyTint;
        }

        private void DealEchoDamage(PlayerController2D player, int customDmg = -1)
        {
            int dmg = customDmg > 0 ? customDmg : (enemyData != null ? enemyData.contactDamage : 12);
            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.TakeLightDamage(dmg, false);
            }
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.14f, 0.18f);
            }
            if (enemyData == null || enemyData.appliesSlowOnHit)
            {
                player.ApplySlow();
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (_isDefeated || _contactDamageCooldown > 0f) return;
            if (_state == EchoState.Dormant || _state == EchoState.Materializing || _state == EchoState.Stunned || _state == EchoState.Dying)
                return;
            if (!other.CompareTag("Player")) return;
            PlayerController2D player = other.GetComponent<PlayerController2D>();
            if (player == null || player.IsInvulnerable) return;
            _contactDamageCooldown = 0.65f;
            DealEchoDamage(player, 10);
        }

        public void ApplyStun(float duration)
        {
            if (_isDefeated || _state == EchoState.Dying) return;
            if (_state == EchoState.Dormant) BeginMaterialize();
            EnterState(EchoState.Stunned, Mathf.Max(0.8f, duration));
            GameEventBus.RaiseToastRequested("Bóng Vọng bị Xung Ánh Trăng làm choáng (+35% sát thương)!");
        }

        public void TakePurifyDamage(int amount, Vector2 knockbackDir, float knockbackForce)
        {
            if (_isDefeated || _state == EchoState.Dying) return;
            if (_state == EchoState.Dormant) BeginMaterialize();

            int appliedDmg = _state == EchoState.Stunned ? Mathf.RoundToInt(amount * 1.35f) : amount;
            _currentHP = Mathf.Max(0, _currentHP - Mathf.Max(1, appliedDmg));

            if (!_isChapter4Boss || _state == EchoState.StalkOrbit || _state == EchoState.Recover)
            {
                EnterState(EchoState.HitStun, _isChapter4Boss ? 0.10f : 0.20f);
                _knockbackVelocity = knockbackDir.normalized * (knockbackForce * (_isChapter4Boss ? 0.30f : 0.75f));
            }
            _flashTimer = 0.12f;
            if (bodyRenderer != null) bodyRenderer.color = new Color(0.88f, 1f, 1f, 1f);

            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.SpawnEnemyHitFeedback(
                    transform.position + Vector3.up * 0.35f,
                    knockbackDir,
                    appliedDmg,
                    appliedDmg >= 24);
            }

            if (!_isChapter4Boss)
            {
                if (hpBarRoot != null) hpBarRoot.SetActive(true);
                if (hpBarFill != null)
                {
                    float ratio = Mathf.Clamp01((float)_currentHP / Mathf.Max(1, _maxHP));
                    hpBarFill.localScale = new Vector3(_hpBarBaseScale.x * ratio, _hpBarBaseScale.y, 1f);
                }
            }
            else if (_currentHP > 0)
            {
                float ratio = (float)_currentHP / Mathf.Max(1, _maxHP);
                if (_bossPhase == 1 && ratio <= 0.65f)
                {
                    _bossPhase = 2;
                    _clonePincerCooldownTimer = 1.2f;
                    InstantRecoveryOrb.TrySpawnRandomDrop(transform.position, 1.0f, true);
                    if (_onBossPhaseChangedCallback != null) _onBossPhaseChangedCallback.Invoke(2);
                }
                else if (_bossPhase == 2 && ratio <= 0.30f)
                {
                    _bossPhase = 3;
                    _clonePincerCooldownTimer = 1.0f;
                    _voidBlinkCooldownTimer = 0.8f;
                    InstantRecoveryOrb.TrySpawnRandomDrop(transform.position, 1.0f, true);
                    if (_onBossPhaseChangedCallback != null) _onBossPhaseChangedCallback.Invoke(3);
                }
            }

            if (_currentHP <= 0) DieAndSpawnLoot();
        }

        private void DieAndSpawnLoot()
        {
            _isDefeated = true;
            EnterState(EchoState.Dying, 0.55f);
            if (rb != null) rb.linearVelocity = Vector2.zero;
            if (hpBarRoot != null) hpBarRoot.SetActive(false);
            if (groundShadow != null) groundShadow.SetActive(false);
            SetAfterimagesVisible(false);

            Collider2D[] cols = GetComponentsInChildren<Collider2D>();
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            if (_isChapter4Boss) ShatterAllClones();
            if (!_isIllusionClone)
            {
                SpawnLoot();
                InstantRecoveryOrb.TrySpawnRandomDrop(transform.position, 1.0f, true);
                GameEventBus.RaiseEnemyDefeated(enemyData != null ? enemyData.enemyID : "enemy_hollow_echo");
            }
            if (_onDefeatedCallback != null) _onDefeatedCallback.Invoke(this);
        }

        private void SpawnLoot()
        {
            if (enemyData == null || enemyData.dropTable == null) return;
            for (int i = 0; i < enemyData.dropTable.Count; i++)
            {
                LootDropEntry entry = enemyData.dropTable[i];
                if (entry.item == null || Random.value > entry.dropChance) continue;
                int amt = Random.Range(Mathf.Max(1, entry.minAmount), Mathf.Max(entry.minAmount, entry.maxAmount) + 1);
                if (lootDropPrefab != null)
                {
                    for (int k = 0; k < amt; k++)
                    {
                        Vector2 off = new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f));
                        GameObject go = Instantiate(lootDropPrefab, transform.position + (Vector3)off, Quaternion.identity);
                        WorldLootDrop drop = go.GetComponent<WorldLootDrop>();
                        if (drop != null) drop.Initialize(entry.item, 1);
                    }
                }
                else if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                {
                    GameRoot.Instance.Inventory.AddItem(entry.item, amt, true);
                }
            }
        }

        private void SetAfterimagesVisible(bool visible)
        {
            if (afterimageRenderers == null) return;
            for (int i = 0; i < afterimageRenderers.Length; i++)
            {
                if (afterimageRenderers[i] != null) afterimageRenderers[i].enabled = visible;
            }
        }

        private void EnsurePlayerReference()
        {
            if (_player == null)
            {
                _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                _playerAnimator = null;
                _playerComboVfx = null;
                _animatorSynced = false;
            }

            if (_player != null)
            {
                if (_playerAnimator == null)
                {
                    _playerAnimator = _player.GetComponentInChildren<WenSpriteAnimator>(true);
                }
                if (_playerComboVfx == null)
                {
                    _playerComboVfx = _player.GetComponentInChildren<WenComboVfxController>(true);
                    if (_playerComboVfx == null)
                    {
                        _playerComboVfx = UnityEngine.Object.FindAnyObjectByType<WenComboVfxController>();
                    }
                }

                if (!_animatorSynced && _playerAnimator != null && bodyRenderer != null)
                {
                    if (_echoAnimator == null)
                    {
                        _echoAnimator = GetComponent<WenSpriteAnimator>();
                        if (_echoAnimator == null)
                        {
                            _echoAnimator = gameObject.AddComponent<WenSpriteAnimator>();
                        }
                    }
                    _playerAnimator.CopyAnimationSetTo(_echoAnimator, bodyRenderer);
                    _animatorSynced = true;
                }
            }
        }

        private void UpdateFootYSorting()
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.sortingLayerName = "WorldObjects";
                float footY = bodyRenderer.sprite != null ? bodyRenderer.bounds.min.y : (transform.position.y - 0.35f);
                bodyRenderer.sortingOrder = Mathf.RoundToInt(-footY * 100f);
            }
            if (auraRenderer != null)
            {
                auraRenderer.sortingLayerName = "WorldObjects";
                auraRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) - 6;
            }
        }
    }
}
