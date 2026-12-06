using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Combat;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using MoonpetalValley.TimeSystem;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    public enum MistWardenCombatState
    {
        Dormant = 0,
        Awakening = 1,
        Phase1_SoloStruggle = 2,
        Phase1_SignalQuest = 9,
        Phase1_AllyArrivalCutscene = 3,
        Phase1_AlliesHoldMirror = 4,
        Phase1_ArmorBreaking = 5,
        Phase2_Ready = 6,
        Phase3_Kneeling = 7,
        Purified = 8
    }

    /// <summary>
    /// Mist Warden Boss Controller (Step 63 + Step 64 Phase 2 routing + Step 65 Phase 3 hooks + Step 67 WeatherVFX projectile fix + Step 68 Narrative Signal Quest & Lumi Moon Pulse VFX).
    /// </summary>
    public class Ch5MistWardenController : MonoBehaviour, IDamageable, IStunnable
    {
        public static Ch5MistWardenController Instance { get; private set; }

        [Header("References")]
        [SerializeField] private Ch5MistWardenAnimator bossAnimator;
        [SerializeField] private Ch5BossHudView bossHud;
        [SerializeField] private MoonpetalPointLight2D bossLight;
        [SerializeField] private Ch5StoneMirrorInteractable[] stoneMirrors;
        [SerializeField] private Ch5AllyMirrorHolder[] mirrorAllies;
        [SerializeField] private Vector2 homeAnchor = new Vector2(0f, 3.8f);

        [Header("Step 68: Lumi Signal Quest")]
        [SerializeField] private Ch5LumiSignalNode[] signalNodes;
        [SerializeField] private GameObject phase1MinionPrefab;

        [Header("Encounter Trigger & Phase 1 Tuning")]
        [SerializeField] private float arenaTriggerY = -5.2f;
        [SerializeField] private float moveSpeed = 4.35f;
        [SerializeField] private float attackCooldown = 1.35f;
        [SerializeField] private float sweepRange = 4.4f;
        [SerializeField] private int sweepDamage = 18;
        [SerializeField] private int boltDamage = 13;
        [SerializeField] private float soloTimeForAllyTrigger = 22f;
        [SerializeField] private float convergenceDuration = 1.65f;

        private readonly List<GameObject> _phase1Minions = new List<GameObject>(4);
        private Ch5MistWardenPhase2Controller _phase2Controller;
        private Ch5MistWardenSkillKit _skillKit;
        private int _p1SkillCycle;
        private float _orbitSign = 1f;
        private float _orbitFlipTimer = 2.2f;
        private float _phantomGlideTimer = 2.6f;
        private PlayerController2D _player;
        private MistWardenCombatState _state = MistWardenCombatState.Dormant;
        private float _attackTimer = 2.0f;
        private float _soloElapsed;
        private int _soloMirrorAttempts;
        private int _mirrorSnapBackCount;
        private bool _firstSnapDialogueShown;
        private bool _isShowingNarrativeBeat;
        private int _chargedSignalCount;
        private float _convergenceTimer;
        private float _stunTimer;
        private float _lastDeflectToastTime = -10f;
        private bool _isAttacking;

        private const string ExitLocksRootName = "Ch5BossExitLocks";
        private GameObject _exitLocksRoot;
        private SpriteRenderer[] _exitLockVisuals;
        private Texture2D _sealTex;
        private Sprite _sealSprite;
        private bool _exitsLocked;

        private SpriteRenderer _telegraphSr;
        private Texture2D _telegraphTex;
        private Sprite _telegraphSprite;

        public MistWardenCombatState CombatState => _state;
        public Ch5MistWardenAnimator BossAnimator => bossAnimator;
        public Ch5BossHudView BossHud => bossHud;
        public bool IsRootArmorActive => _state == MistWardenCombatState.Phase1_SoloStruggle
                                      || _state == MistWardenCombatState.Phase1_SignalQuest
                                      || _state == MistWardenCombatState.Phase1_AlliesHoldMirror
                                      || _state == MistWardenCombatState.Phase1_ArmorBreaking;
        public bool IsDefeated => _state == MistWardenCombatState.Phase3_Kneeling || _state == MistWardenCombatState.Purified;
        public bool IsStunned => _stunTimer > 0f;

        public event Action OnPhase1ArmorShattered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            if (bossAnimator == null) bossAnimator = GetComponent<Ch5MistWardenAnimator>();
            if (bossLight == null) bossLight = GetComponent<MoonpetalPointLight2D>();
            _phase2Controller = GetComponent<Ch5MistWardenPhase2Controller>();
            _skillKit = GetComponent<Ch5MistWardenSkillKit>();
            if (_skillKit == null) _skillKit = gameObject.AddComponent<Ch5MistWardenSkillKit>();
            BuildTelegraphRing();
            EnsureExitLocksBuilt();
            SetExitLocksActive(false);
        }

        private void OnEnable()
        {
            PlayerStatsController.OnPlayerKnockedOut += HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut += HandleLateNightPassOut;
        }

        private void OnDisable()
        {
            PlayerStatsController.OnPlayerKnockedOut -= HandlePlayerKnockedOut;
            TimeOfDayManager.OnLateNightPassOut -= HandleLateNightPassOut;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController2D>();
            if (_phase2Controller == null) _phase2Controller = GetComponent<Ch5MistWardenPhase2Controller>();
            BindMirrors();
            HideAllSignalNodes();
            EnsureExitLocksBuilt();
            SyncInitialStateFromFlags();
        }

        private void OnDestroy()
        {
            UnbindMirrorEvents();
            ClearPhase1Minions();
            Ch5AllyMirrorHolder.ClearSharedTrail();
            if (Instance == this) Instance = null;
            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(false);
            }
            if (_telegraphSprite != null) { Destroy(_telegraphSprite); _telegraphSprite = null; }
            if (_telegraphTex != null) { Destroy(_telegraphTex); _telegraphTex = null; }
            if (_sealSprite != null) { Destroy(_sealSprite); _sealSprite = null; }
            if (_exitLocksRoot != null) { Destroy(_exitLocksRoot); _exitLocksRoot = null; }
            if (_sealTex != null) { Destroy(_sealTex); _sealTex = null; }
        }

        public void ConfigureReferences(
            Ch5MistWardenAnimator anim,
            Ch5BossHudView hud,
            MoonpetalPointLight2D light2D,
            Ch5StoneMirrorInteractable[] mirrors,
            Ch5AllyMirrorHolder[] allies,
            Vector2 anchorPos)
        {
            bossAnimator = anim;
            bossHud = hud;
            bossLight = light2D;
            stoneMirrors = mirrors;
            mirrorAllies = allies;
            homeAnchor = anchorPos;
        }

        public void ConfigureSignalQuest(Ch5LumiSignalNode[] nodes, GameObject minionPrefab)
        {
            signalNodes = nodes;
            phase1MinionPrefab = minionPrefab;
        }

        public void ForceEnterPhase2ReadyState()
        {
            if (IsDefeated) return;
            StopAllCoroutines();
            _state = MistWardenCombatState.Phase2_Ready;
            _isAttacking = false;
            _isShowingNarrativeBeat = false;
            HideTelegraph();
            HideAllSignalNodes();
            ClearPhase1Minions();
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(false);
            }
            SetAllMirrorsArmorBroken();
            SnapAlliesToMirrors();
        }

        public void EnterPhase3KneelingState()
        {
            _state = MistWardenCombatState.Phase3_Kneeling;
            _isAttacking = false;
            SetExitLocksActive(false);
            HideTelegraph();
            HideAllSignalNodes();
            ClearPhase1Minions();
            if (bossHud != null) bossHud.Show(false);
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(false);
                bossAnimator.PlayOneShot(MistWardenAnimState.Stagger, 6f, true);
            }
        }

        public void EnterPurifiedState()
        {
            _state = MistWardenCombatState.Purified;
            _isAttacking = false;
            SetExitLocksActive(false);
            HideTelegraph();
            HideAllSignalNodes();
            ClearPhase1Minions();
            if (bossHud != null) bossHud.Show(false);
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(false);
                bossAnimator.PlayOneShot(MistWardenAnimState.Purify, 7f, true);
            }
        }

        private void BindMirrors()
        {
            if (stoneMirrors == null) return;
            for (int i = 0; i < stoneMirrors.Length; i++)
            {
                if (stoneMirrors[i] != null)
                {
                    stoneMirrors[i].BindEncounter(transform, HandleMirrorInteracted);
                    stoneMirrors[i].OnMirrorSnappedBack -= HandleMirrorSnappedBack;
                    stoneMirrors[i].OnMirrorSnappedBack += HandleMirrorSnappedBack;
                }
            }
        }

        private void UnbindMirrorEvents()
        {
            if (stoneMirrors == null) return;
            for (int i = 0; i < stoneMirrors.Length; i++)
            {
                if (stoneMirrors[i] != null)
                {
                    stoneMirrors[i].OnMirrorSnappedBack -= HandleMirrorSnappedBack;
                }
            }
        }

        private void SyncInitialStateFromFlags()
        {
            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (flags == null) return;

            if (flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated) || flags.HasFlag(Chapter5StateManager.FlagCh5Completed))
            {
                EnterPurifiedState();
                SetAllMirrorsArmorBroken();
                SetAlliesHidden();
                return;
            }

            if (flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared))
            {
                EnterPhase3KneelingState();
                SetAllMirrorsArmorBroken();
                SnapAlliesToMirrors();
                return;
            }

            bool playerOutsideArena = _player != null && _player.transform.position.y < arenaTriggerY;
            bool alliesArrived = flags.HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);

            if (flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared))
            {
                if (bossAnimator != null)
                {
                    bossAnimator.SetRootArmorVisible(false);
                    bossAnimator.PlayLoop(MistWardenAnimState.Idle, 7f);
                }
                SetAllMirrorsArmorBroken();
                if (playerOutsideArena && alliesArrived)
                {
                    _state = MistWardenCombatState.Dormant;
                    StartAlliesFollowingPlayer((Vector2)_player.transform.position);
                }
                else
                {
                    _state = MistWardenCombatState.Phase2_Ready;
                    SnapAlliesToMirrors();
                }
                return;
            }

            _state = MistWardenCombatState.Dormant;
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(true);
                bossAnimator.PlayLoop(MistWardenAnimState.Idle, 5f);
            }
            if (alliesArrived)
            {
                if (playerOutsideArena)
                {
                    StartAlliesFollowingPlayer((Vector2)_player.transform.position);
                }
                else
                {
                    SnapAlliesToMirrors();
                }
            }
            else
            {
                SetAlliesHidden();
            }
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerController2D>();
            if (_player == null) return;

            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
            }

            if (_state == MistWardenCombatState.Dormant)
            {
                CheckEncounterTrigger();
                return;
            }

            if (_state != MistWardenCombatState.Phase1_SoloStruggle &&
                _state != MistWardenCombatState.Phase1_SignalQuest &&
                _state != MistWardenCombatState.Phase1_AlliesHoldMirror &&
                _state != MistWardenCombatState.Phase1_ArmorBreaking)
            {
                return;
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState != GameState.Gameplay)
            {
                return;
            }

            if (_isShowingNarrativeBeat || _stunTimer > 0f) return;

            int activeMirrors = CountActiveMirrors();
            bool alliesArrived = _state == MistWardenCombatState.Phase1_AlliesHoldMirror || _state == MistWardenCombatState.Phase1_ArmorBreaking;

            if (_state == MistWardenCombatState.Phase1_SoloStruggle)
            {
                _soloElapsed += Time.deltaTime;
                EnforceSoloSafetyFloor();
                if (ShouldStartSignalQuest())
                {
                    StartCoroutine(StartSignalQuestCutsceneRoutine());
                    return;
                }
                if (bossHud != null)
                {
                    bossHud.UpdatePhase1Armor(activeMirrors, false, 0f);
                }
            }
            else if (_state == MistWardenCombatState.Phase1_SignalQuest)
            {
                EnforceSoloSafetyFloor();
                if (bossHud != null)
                {
                    bossHud.UpdatePhase1SignalQuest(_chargedSignalCount, TotalSignalNodeCount());
                }
            }
            else if (_state == MistWardenCombatState.Phase1_AlliesHoldMirror)
            {
                if (activeMirrors >= 3)
                {
                    _convergenceTimer += Time.deltaTime;
                    if (bossAnimator != null) bossAnimator.TriggerHitFlash(new Color(0.86f, 0.96f, 1f, 1f), 0.1f);
                    if (_convergenceTimer >= convergenceDuration)
                    {
                        StartCoroutine(BreakRootArmorRoutine());
                        return;
                    }
                }
                else
                {
                    _convergenceTimer = Mathf.Max(0f, _convergenceTimer - Time.deltaTime * 0.5f);
                }

                if (bossHud != null)
                {
                    bossHud.UpdatePhase1Armor(activeMirrors, alliesArrived, _convergenceTimer / Mathf.Max(0.1f, convergenceDuration));
                }
            }

            UpdateBossMovementAndAttacks();
        }

        private void LateUpdate()
        {
            if (_exitsLocked && _exitLockVisuals != null)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.time * 5.0f);
                for (int i = 0; i < _exitLockVisuals.Length; i++)
                {
                    if (_exitLockVisuals[i] != null)
                    {
                        _exitLockVisuals[i].color = new Color(1f, 0.94f, 1f, pulse);
                    }
                }
            }

            if (_phase1Minions.Count == 0) return;
            for (int i = _phase1Minions.Count - 1; i >= 0; i--)
            {
                GameObject minion = _phase1Minions[i];
                if (minion == null)
                {
                    _phase1Minions.RemoveAt(i);
                    continue;
                }
                Vector3 pos = minion.transform.position;
                float cx = Mathf.Clamp(pos.x, -8.4f, 8.4f);
                float cy = Mathf.Clamp(pos.y, -4.8f, 7.8f);
                if (Mathf.Abs(cx - pos.x) > 0.001f || Mathf.Abs(cy - pos.y) > 0.001f)
                {
                    minion.transform.position = new Vector3(cx, cy, pos.z);
                }
            }
        }

        private void CheckEncounterTrigger()
        {
            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (flags != null && !flags.HasFlag(Chapter5StateManager.FlagCh5SoloIntroDone)) return;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState != GameState.Gameplay) return;

            if (_player.transform.position.y >= arenaTriggerY)
            {
                if (flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared))
                {
                    ForceEnterPhase2ReadyState();
                    if (_phase2Controller != null) _phase2Controller.BeginPhase2();
                    return;
                }
                bool alreadyHasAllies = flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);
                if (alreadyHasAllies)
                {
                    StartCoroutine(ReenterBossWithAlliesRoutine());
                }
                else
                {
                    StartCoroutine(AwakenBossRoutine());
                }
            }
        }

        private IEnumerator ReenterBossWithAlliesRoutine()
        {
            _state = MistWardenCombatState.Awakening;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            if (_player != null && _player.transform.position.y < -4.75f)
            {
                Vector3 p = _player.transform.position;
                _player.TeleportTo(new Vector2(Mathf.Clamp(p.x, -2.0f, 2.0f), -4.70f));
            }
            SetExitLocksActive(true);

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistWardenAwakenSfx();
            }

            // Full boss room reset: always restart from Phase 1 with fresh Stone Mirrors
            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared))
            {
                flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, false);
            }
            if (_phase2Controller != null)
            {
                _phase2Controller.ResetPhase2ForRetry();
            }
            if (stoneMirrors != null)
            {
                for (int i = 0; i < stoneMirrors.Length; i++)
                {
                    if (stoneMirrors[i] != null)
                    {
                        stoneMirrors[i].ResetForRetry();
                        stoneMirrors[i].SetHeldByAlly(false);
                        stoneMirrors[i].SetEncounterActive(true);
                    }
                }
            }

            // Allies disperse from behind Wen to hold their 3 reset Stone Mirrors
            if (mirrorAllies != null && stoneMirrors != null)
            {
                int count = Mathf.Min(mirrorAllies.Length, stoneMirrors.Length);
                for (int i = 0; i < count; i++)
                {
                    if (mirrorAllies[i] != null)
                    {
                        mirrorAllies[i].DisperseToMirror(stoneMirrors[i]);
                    }
                }
            }

            bool awakenDone = false;
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(true);
                if (_player != null) bossAnimator.SetFacing((_player.transform.position - transform.position).normalized);
                bossAnimator.PlayOneShot(MistWardenAnimState.Awaken, 9f, true, () => awakenDone = true);
            }
            else
            {
                awakenDone = true;
            }

            float wait = 0f;
            while (!awakenDone && wait < 1.35f)
            {
                wait += Time.deltaTime;
                yield return null;
            }

            _convergenceTimer = 0f;
            _attackTimer = 1.85f;
            _state = MistWardenCombatState.Phase1_AlliesHoldMirror;
            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(true);
                bossAnimator.PlayLoop(MistWardenAnimState.Idle, 7f);
            }
            if (bossHud != null)
            {
                bossHud.ResetBarImmediate();
                bossHud.Show(true);
                bossHud.UpdatePhase1Armor(0, true, 0f);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }
            GameEventBus.RaiseToastRequested("[!] Mọi lối thoát đã phong ấn! Ông Bach, Ông Kael & Bà Mara chia ra giữ 3 Gương Đá — xoay đủ 3 gương để đánh lại từ Pha I!");
        }

        private IEnumerator AwakenBossRoutine()
        {
            _state = MistWardenCombatState.Awakening;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            if (_player != null && _player.transform.position.y < -4.75f)
            {
                Vector3 p = _player.transform.position;
                _player.TeleportTo(new Vector2(Mathf.Clamp(p.x, -2.0f, 2.0f), -4.70f));
            }
            SetExitLocksActive(true);

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistWardenAwakenSfx();
            }

            bool awakenDone = false;
            if (bossAnimator != null)
            {
                bossAnimator.SetFacing((_player.transform.position - transform.position).normalized);
                bossAnimator.PlayOneShot(MistWardenAnimState.Awaken, 8f, true, () => awakenDone = true);
            }
            else
            {
                awakenDone = true;
            }

            float wait = 0f;
            while (!awakenDone && wait < 2.0f)
            {
                wait += Time.deltaTime;
                yield return null;
            }

            bool dialogueDone = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Cẩn thận Wen! Lớp Giáp Rễ quanh Mist Warden đang nuốt chửng mọi nhát chém thường!"),
                    ("Lumi", "Nhìn 3 Gương Đá Cổ quanh sàn đấu kìa! Chỉ khi hội tụ đủ cả 3 tia ánh trăng vào nó mới phá vỡ được lớp giáp này!"),
                    ("Wen", "Lần trước ở Rừng Bắc mình đã suýt gục trước Bóng Vọng... nhưng lần này mình đủ nhanh rồi. Để mình tự xoay cả 3 trụ gương!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                while (!dialogueDone) yield return null;
            }

            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            bool alreadyHasAllies = flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);

            SetMirrorsEncounterActive(true);
            if (alreadyHasAllies)
            {
                SnapAlliesToMirrors();
                _state = MistWardenCombatState.Phase1_AlliesHoldMirror;
            }
            else
            {
                _state = MistWardenCombatState.Phase1_SoloStruggle;
                _soloElapsed = 0f;
                _soloMirrorAttempts = 0;
                _mirrorSnapBackCount = 0;
                _firstSnapDialogueShown = false;
            }

            if (bossAnimator != null) bossAnimator.PlayLoop(MistWardenAnimState.Idle, 7f);
            if (bossHud != null)
            {
                bossHud.ResetBarImmediate();
                bossHud.Show(true);
                bossHud.UpdatePhase1Armor(0, alreadyHasAllies, 0f);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }
            GameEventBus.RaiseToastRequested("Chạy tới 3 Gương Đá bấm [E] để dọi tia ánh trăng phá Giáp Rễ!");
        }

        private void HandleMirrorSnappedBack(Ch5StoneMirrorInteractable mirror)
        {
            if (_state != MistWardenCombatState.Phase1_SoloStruggle) return;
            _mirrorSnapBackCount++;

            if (_mirrorSnapBackCount == 1 && !_firstSnapDialogueShown && !_isShowingNarrativeBeat)
            {
                _firstSnapDialogueShown = true;
                StartCoroutine(PlayFirstMirrorSnapDialogueRoutine());
            }
        }

        private IEnumerator PlayFirstMirrorSnapDialogueRoutine()
        {
            _isShowingNarrativeBeat = true;
            _isAttacking = false;
            HideTelegraph();

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            bool dialogueDone = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Ôi không! Rễ sương vừa kéo Gương Đá bật ngược lại vị trí cũ rồi! Một mình Wen không kịp chạy giữ cả 3 trụ cùng lúc đâu!"),
                    ("Wen", "Chưa chắc! Mình chỉ cần chạy nhanh hơn một chút thôi... Đừng gọi mọi người lên đây, sương này nguy hiểm lắm!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                while (!dialogueDone) yield return null;
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }
            _isShowingNarrativeBeat = false;
        }

        private void EnforceSoloSafetyFloor()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Stats == null) return;
            if (GameRoot.Instance.Stats.CurrentLightHP < 20)
            {
                GameRoot.Instance.Stats.RestoreStats(0, 20 - GameRoot.Instance.Stats.CurrentLightHP, false);
            }
        }

        private bool ShouldStartSignalQuest()
        {
            if (_mirrorSnapBackCount >= 2) return true;
            if (_soloMirrorAttempts >= 3) return true;
            if (_soloElapsed >= soloTimeForAllyTrigger) return true;
            if (_soloMirrorAttempts >= 1 && GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                float ratio = (float)GameRoot.Instance.Stats.CurrentLightHP / Mathf.Max(1, GameRoot.Instance.Stats.MaxLightHP);
                if (ratio <= 0.50f) return true;
            }
            return false;
        }

        private IEnumerator StartSignalQuestCutsceneRoutine()
        {
            _isShowingNarrativeBeat = true;
            _isAttacking = false;
            HideTelegraph();
            if (bossAnimator != null) bossAnimator.PlayLoop(MistWardenAnimState.Idle, 6f);

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            bool dialogueDone = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Wen nhìn lại đi! Trụ gương lại bật ngược rồi, tay Wen cũng run lên rồi... Ở Rừng Bắc, ký ức của Bà đã dạy chúng ta rằng không ai có thể một mình gánh cả thung lũng này."),
                    ("Wen", "...Đúng thật. Mình cứ cố chấp nghĩ tự ôm hết vào mình là đang bảo vệ mọi người, nhưng hóa ra mình chỉ tự đẩy bản thân vào đường cùng."),
                    ("Wen", "Lumi, giúp mình gọi Ông Bach, Ông Kael và Bà Mara lên đây đi! Trận này... mình cần họ!"),
                    ("Lumi", "Em chờ câu này mãi! Nhưng màn sương trên đỉnh quá dày, Wen hãy chạy tới nạp ánh trăng vào 3 Điểm Cộng Hưởng vừa hiện ra để em khuếch đại Xung Ánh Trăng bay xuyên mây gọi mọi người!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                while (!dialogueDone) yield return null;
            }

            // Fallback: if signal nodes are not configured in scene, proceed directly to ally arrival
            if (signalNodes == null || signalNodes.Length == 0)
            {
                _isShowingNarrativeBeat = false;
                StartCoroutine(AllyArrivalCutsceneRoutine());
                yield break;
            }

            _chargedSignalCount = 0;
            int total = TotalSignalNodeCount();
            for (int i = 0; i < signalNodes.Length; i++)
            {
                if (signalNodes[i] != null)
                {
                    signalNodes[i].ActivateForQuest(HandleSignalNodeCharged, total);
                }
            }

            SpawnPhase1HarassMinions();

            _state = MistWardenCombatState.Phase1_SignalQuest;
            _attackTimer = 2.6f;

            if (bossHud != null)
            {
                bossHud.UpdatePhase1SignalQuest(0, total);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }

            GameEventBus.RaiseToastRequested("Nhiệm vụ: Chạy tới 3 Điểm Cộng Hưởng [E] truyền ánh trăng cho Lumi gọi đồng đội (0/" + total + ")!");
            _isShowingNarrativeBeat = false;
        }

        private void HandleSignalNodeCharged(Ch5LumiSignalNode node)
        {
            if (_state != MistWardenCombatState.Phase1_SignalQuest) return;
            _chargedSignalCount++;
            int total = TotalSignalNodeCount();

            if (signalNodes != null)
            {
                for (int i = 0; i < signalNodes.Length; i++)
                {
                    if (signalNodes[i] != null)
                    {
                        signalNodes[i].SetProgressDisplay(_chargedSignalCount, total);
                    }
                }
            }

            if (bossHud != null)
            {
                bossHud.UpdatePhase1SignalQuest(_chargedSignalCount, total);
            }

            if (_chargedSignalCount < total)
            {
                GameEventBus.RaiseToastRequested("Lumi đang tụ ánh trăng (" + _chargedSignalCount + "/" + total + ")! Còn " + (total - _chargedSignalCount) + " Điểm Cộng Hưởng nữa!");
            }
            else
            {
                StartCoroutine(AllyArrivalCutsceneRoutine());
            }
        }

        private IEnumerator AllyArrivalCutsceneRoutine()
        {
            _state = MistWardenCombatState.Phase1_AllyArrivalCutscene;
            _isAttacking = false;
            HideTelegraph();
            if (bossAnimator != null) bossAnimator.PlayLoop(MistWardenAnimState.Idle, 6f);

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Cutscene);
            }

            // Dramatic Lumi Moon Pulse sky-pillar & shockwaves!
            LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
            Vector3 pulseOrigin = lumi != null
                ? lumi.transform.position + new Vector3(0f, 0.35f, 0f)
                : (_player != null ? _player.transform.position + new Vector3(0f, 0.85f, 0f) : Vector3.zero);

            if (lumi != null) lumi.PlayMoonPulseAnimation(1.85f);
            Ch5LumiMoonPulseVfx.Spawn(pulseOrigin);

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            // Dissolve signal nodes & purify Phase 1 harass minions in the shockwave
            HideAllSignalNodes();
            ClearPhase1Minions();

            if (bossAnimator != null)
            {
                bossAnimator.TriggerHitFlash(new Color(0.88f, 0.97f, 1f, 1f), 0.35f);
                bossAnimator.PlayOneShot(MistWardenAnimState.Stagger, 6f, false);
            }

            yield return new WaitForSeconds(1.55f);

            bool dialogueDone = false;
            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Xung Ánh Trăng đã xuyên thủng màn sương rồi! Phía Nam có ánh đèn bão đang đáp lời!"),
                    ("Ông Bach", "Đừng có giấu chúng tôi nữa, Wen! Thấy cột sáng của Lumi là cả ba người già này chạy thẳng lên ngay. Chúng tôi đã lặng lẽ đi theo cháu từ rìa Rừng Bắc rồi."),
                    ("Ông Kael", "Gương phía Đông để tôi giữ! Cánh tay thợ rèn này chưa yếu đến mức để rễ sương bật nổi đâu."),
                    ("Bà Mara", "Tôi giữ gương phía Nam! Cháu chỉ cần chạy tới lái tia sáng vào con quái, còn lại để chúng tôi giữ chặt!")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, () => dialogueDone = true);
                while (!dialogueDone) yield return null;
            }

            if (mirrorAllies != null && stoneMirrors != null)
            {
                int count = Mathf.Min(mirrorAllies.Length, stoneMirrors.Length);
                for (int i = 0; i < count; i++)
                {
                    if (mirrorAllies[i] != null)
                    {
                        mirrorAllies[i].BeginArrivalToMirror(stoneMirrors[i]);
                    }
                }
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.RestoreStats(35, 40, false);
                if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayHealSfx();
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5AlliesArrived, true);
            }

            yield return new WaitForSeconds(1.1f);

            _state = MistWardenCombatState.Phase1_AlliesHoldMirror;
            _attackTimer = 2.4f;
            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
            {
                GameRoot.Instance.State.SetState(GameState.Gameplay);
            }
            GameEventBus.RaiseToastRequested("Đồng minh đã giữ chặt 3 trụ gương! Bấm [E] xoay đủ 3 Gương Đá để phá Giáp Rễ.");
        }

        private IEnumerator BreakRootArmorRoutine()
        {
            _state = MistWardenCombatState.Phase1_ArmorBreaking;
            _isAttacking = false;
            HideTelegraph();

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }
            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerBuffBurstVfx(transform.position + new Vector3(0f, 0.5f, 0f), new Color(0.85f, 0.96f, 1f, 1f));
            }

            if (bossAnimator != null)
            {
                bossAnimator.SetRootArmorVisible(false);
                bossAnimator.PlayOneShot(MistWardenAnimState.Stagger, 7f, true);
            }

            yield return new WaitForSeconds(1.35f);

            SetAllMirrorsArmorBroken();
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, true);
            }

            _state = MistWardenCombatState.Phase2_Ready;
            GameEventBus.RaiseToastRequested("Giáp Rễ đã vỡ tan! Mist Warden bước vào Pha II: Vỡ Giáp.");
            OnPhase1ArmorShattered?.Invoke();
        }

        private void UpdateBossMovementAndAttacks()
        {
            if (_isAttacking) return;

            Vector2 toPlayer = (Vector2)(_player.transform.position - transform.position);
            float dist = toPlayer.magnitude;
            Vector2 dirToPlayer = dist > 0.05f ? toPlayer / dist : Vector2.down;
            if (bossAnimator != null) bossAnimator.SetFacing(toPlayer);

            // Fluid Orbit/Strafe movement so Final Boss never feels sluggish or idle
            _orbitFlipTimer -= Time.deltaTime;
            if (_orbitFlipTimer <= 0f)
            {
                _orbitSign = -_orbitSign;
                _orbitFlipTimer = UnityEngine.Random.Range(1.8f, 2.8f);
            }

            Vector2 tangent = new Vector2(-dirToPlayer.y, dirToPlayer.x) * _orbitSign;
            Vector2 desiredDir;
            if (dist > 3.6f)
            {
                desiredDir = (dirToPlayer * 0.82f + tangent * 0.57f).normalized;
            }
            else if (dist < 1.85f)
            {
                desiredDir = (tangent * 0.85f - dirToPlayer * 0.52f).normalized;
            }
            else
            {
                desiredDir = (tangent * 0.88f + dirToPlayer * 0.36f).normalized;
            }

            Vector2 nextPos = (Vector2)transform.position + desiredDir * (moveSpeed * Time.deltaTime);
            nextPos.x = Mathf.Clamp(nextPos.x, -8.2f, 8.2f);
            nextPos.y = Mathf.Clamp(nextPos.y, -4.6f, 7.2f);
            transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
            if (bossAnimator != null) bossAnimator.PlayLoop(MistWardenAnimState.Move, 9.5f);

            // Periodic elusive Phantom Glide around Wen
            _phantomGlideTimer -= Time.deltaTime;
            if (_phantomGlideTimer <= 0f && _skillKit != null)
            {
                _phantomGlideTimer = UnityEngine.Random.Range(2.4f, 3.6f);
                StartCoroutine(Phase1PhantomGlideRoutine(dist > 4.2f));
                return;
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = attackCooldown;
                int slot = _p1SkillCycle % 5;
                _p1SkillCycle++;
                bool soloFloor = _state == MistWardenCombatState.Phase1_SoloStruggle || _state == MistWardenCombatState.Phase1_SignalQuest;

                if (_skillKit != null)
                {
                    switch (slot)
                    {
                        case 0:
                            StartCoroutine(Phase1RootEruptionRoutine(soloFloor));
                            return;
                        case 1:
                            if (_skillKit.CanCastSnare)
                                StartCoroutine(Phase1RootSnareRoutine(soloFloor));
                            else
                                StartCoroutine(Phase1RootEruptionRoutine(soloFloor));
                            return;
                        case 2:
                            StartCoroutine(Phase1BlinkStrikeRoutine(soloFloor));
                            return;
                        case 3:
                            StartCoroutine(Phase1MistNovaRoutine(soloFloor));
                            return;
                    }
                }

                if (dist <= sweepRange)
                {
                    StartCoroutine(MistSweepAttackRoutine());
                }
                else
                {
                    StartCoroutine(MistCastAttackRoutine());
                }
            }
        }

        private IEnumerator MistSweepAttackRoutine()
        {
            _isAttacking = true;
            ShowTelegraph(sweepRange);
            if (bossAnimator != null) bossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 8f, true);
            yield return new WaitForSeconds(0.68f);

            HideTelegraph();
            if (!IsInActivePhase1Combat())
            {
                _isAttacking = false;
                yield break;
            }

            if (bossAnimator != null) bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistSweep, 10f);
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4HollowEchoWhisperSfx();
            }

            yield return new WaitForSeconds(0.18f);

            if (_player != null && Vector2.Distance(transform.position, _player.transform.position) <= sweepRange + 0.35f)
            {
                DealPlayerMistDamage(sweepDamage);
                Vector2 pushDir = ((Vector2)(_player.transform.position - transform.position)).normalized;
                _player.ApplyExternalKnockback(pushDir, 6.8f, 0.22f);
            }

            yield return new WaitForSeconds(0.45f);
            _isAttacking = false;
        }

        private IEnumerator MistCastAttackRoutine()
        {
            _isAttacking = true;
            if (bossAnimator != null) bossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 8f, true);
            yield return new WaitForSeconds(0.55f);

            if (!IsInActivePhase1Combat())
            {
                _isAttacking = false;
                yield break;
            }

            if (bossAnimator != null) bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistCast, 10f);
            yield return new WaitForSeconds(0.2f);

            if (_player != null)
            {
                Vector2 baseDir = ((Vector2)(_player.transform.position - transform.position)).normalized;
                float[] angles = { -20f, 0f, 20f };
                for (int i = 0; i < angles.Length; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, angles[i]) * baseDir;
                    SpawnMistBolt(transform.position + new Vector3(0f, 0.35f, 0f), dir);
                }
            }

            yield return new WaitForSeconds(0.5f);
            _isAttacking = false;
        }

        private IEnumerator Phase1PhantomGlideRoutine(bool flankTowardPlayer)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteMistPhantomGlide(bossAnimator, _player, flankTowardPlayer, IsInActivePhase1Combat);
            _isAttacking = false;
        }

        private IEnumerator Phase1BlinkStrikeRoutine(bool soloFloor)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteMistBlinkStrike(bossAnimator, _player, sweepRange + 0.25f, sweepDamage + 2, soloFloor, IsInActivePhase1Combat);
            _isAttacking = false;
        }

        private IEnumerator Phase1RootEruptionRoutine(bool soloFloor)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteRootEruptionBarrage(bossAnimator, _player, 4, sweepDamage, 1.65f, 0.58f, soloFloor, IsInActivePhase1Combat);
            _isAttacking = false;
        }

        private IEnumerator Phase1RootSnareRoutine(bool soloFloor)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteRootSnareCast(bossAnimator, _player, 2, boltDamage, soloFloor, IsInActivePhase1Combat);
            _isAttacking = false;
        }

        private IEnumerator Phase1MistNovaRoutine(bool soloFloor)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteMistNovaPulse(bossAnimator, 8.4f, sweepDamage, IsInActivePhase1Combat, soloFloor, false);
            _isAttacking = false;
        }

        private bool IsInActivePhase1Combat()
        {
            return _state == MistWardenCombatState.Phase1_SoloStruggle
                || _state == MistWardenCombatState.Phase1_SignalQuest
                || _state == MistWardenCombatState.Phase1_AlliesHoldMirror;
        }

        private void SpawnMistBolt(Vector3 origin, Vector2 dir)
        {
            GameObject boltGo = new GameObject("Ch5_MistBolt");
            boltGo.transform.position = origin;
            Ch5MistBoltProjectile bolt = boltGo.AddComponent<Ch5MistBoltProjectile>();
            bool soloFloor = _state == MistWardenCombatState.Phase1_SoloStruggle || _state == MistWardenCombatState.Phase1_SignalQuest;
            bolt.Launch(dir, 5.6f, boltDamage, 3.2f, soloFloor);
        }

        private void DealPlayerMistDamage(int amount)
        {
            if (_player == null || _player.IsInvulnerable) return;
            if (GameRoot.Instance == null || GameRoot.Instance.Stats == null) return;

            int finalDmg = amount;
            if (_state == MistWardenCombatState.Phase1_SoloStruggle || _state == MistWardenCombatState.Phase1_SignalQuest)
            {
                int maxAllowed = Mathf.Max(0, GameRoot.Instance.Stats.CurrentLightHP - 20);
                finalDmg = Mathf.Min(finalDmg, maxAllowed);
            }

            if (finalDmg > 0)
            {
                GameRoot.Instance.Stats.TakeLightDamage(finalDmg);
            }
        }

        public void TakePurifyDamage(int amount, Vector2 knockbackDir, float knockbackForce)
        {
            if (IsDefeated) return;

            if (IsRootArmorActive)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                {
                    GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
                }
                if (bossAnimator != null)
                {
                    bossAnimator.TriggerHitFlash(new Color(0.75f, 0.55f, 1f, 1f), 0.14f);
                }
                CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
                if (vfx != null)
                {
                    vfx.SpawnHitSpark(transform.position + new Vector3(0f, 0.4f, 0f), knockbackDir, false, new Color(0.68f, 0.42f, 0.98f, 1f));
                }
                if (Time.time - _lastDeflectToastTime > 3.2f)
                {
                    _lastDeflectToastTime = Time.time;
                    if (_state == MistWardenCombatState.Phase1_SignalQuest)
                    {
                        GameEventBus.RaiseToastRequested("Giáp Rễ chặn đòn thường! Hãy nạp đủ 3 Điểm Cộng Hưởng [E] cho Lumi trước!");
                    }
                    else
                    {
                        GameEventBus.RaiseToastRequested("Liềm không xuyên nổi Giáp Rễ! Chạy tới 3 Gương Đá bấm [E] để dọi tia ánh trăng.");
                    }
                }
                return;
            }

            if (_state == MistWardenCombatState.Phase2_Ready && _phase2Controller != null)
            {
                _phase2Controller.ReceivePhase2Damage(amount, knockbackDir);
            }
        }

        public void ApplyStun(float duration)
        {
            if (IsRootArmorActive || IsDefeated) return;
            _stunTimer = Mathf.Max(_stunTimer, duration * 0.5f);
        }

        private void HandleMirrorInteracted(Ch5StoneMirrorInteractable mirror)
        {
            if (_state == MistWardenCombatState.Phase1_SoloStruggle)
            {
                _soloMirrorAttempts++;
            }
        }

        private void SpawnPhase1HarassMinions()
        {
            ClearPhase1Minions();
            if (phase1MinionPrefab == null) return;
            Vector2[] positions =
            {
                new Vector2(-3.2f, 1.4f),
                new Vector2(3.2f, 1.4f)
            };
            for (int i = 0; i < positions.Length; i++)
            {
                GameObject go = Instantiate(phase1MinionPrefab, new Vector3(positions[i].x, positions[i].y, 0f), Quaternion.identity);
                go.name = "Ch5_Phase1_SignalMinion_" + (i + 1);
                _phase1Minions.Add(go);
            }
        }

        private void ClearPhase1Minions()
        {
            for (int i = 0; i < _phase1Minions.Count; i++)
            {
                if (_phase1Minions[i] != null) Destroy(_phase1Minions[i]);
            }
            _phase1Minions.Clear();
        }

        private void HideAllSignalNodes()
        {
            if (signalNodes == null) return;
            for (int i = 0; i < signalNodes.Length; i++)
            {
                if (signalNodes[i] != null) signalNodes[i].HideInactive();
            }
        }

        private int TotalSignalNodeCount()
        {
            if (signalNodes == null) return 0;
            int count = 0;
            for (int i = 0; i < signalNodes.Length; i++)
            {
                if (signalNodes[i] != null) count++;
            }
            return count;
        }

        private int CountActiveMirrors()
        {
            if (stoneMirrors == null) return 0;
            int count = 0;
            for (int i = 0; i < stoneMirrors.Length; i++)
            {
                if (stoneMirrors[i] != null && stoneMirrors[i].IsBeamActive) count++;
            }
            return count;
        }

        private void SetMirrorsEncounterActive(bool active)
        {
            if (stoneMirrors == null) return;
            for (int i = 0; i < stoneMirrors.Length; i++)
            {
                if (stoneMirrors[i] != null) stoneMirrors[i].SetEncounterActive(active);
            }
        }

        private void SetAllMirrorsArmorBroken()
        {
            if (stoneMirrors == null) return;
            for (int i = 0; i < stoneMirrors.Length; i++)
            {
                if (stoneMirrors[i] != null) stoneMirrors[i].SetArmorBrokenState();
            }
        }

        private void SetAlliesHidden()
        {
            if (mirrorAllies == null) return;
            for (int i = 0; i < mirrorAllies.Length; i++)
            {
                if (mirrorAllies[i] != null) mirrorAllies[i].SetHidden();
            }
        }

        private void SnapAlliesToMirrors()
        {
            if (mirrorAllies == null || stoneMirrors == null) return;
            int count = Mathf.Min(mirrorAllies.Length, stoneMirrors.Length);
            for (int i = 0; i < count; i++)
            {
                if (mirrorAllies[i] != null) mirrorAllies[i].SnapImmediatelyToHoldMirror(stoneMirrors[i]);
            }
        }

        private void HandlePlayerKnockedOut(string _)
        {
            ResetBossRoomOnDefeat(new Vector2(0f, -11.5f));
        }

        private void HandleLateNightPassOut()
        {
            ResetBossRoomOnDefeat(new Vector2(0f, -11.5f));
        }

        public void ResetBossRoomOnDefeat(Vector2 outsidePlayerPos)
        {
            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (IsDefeated) return;
            if (flags != null && (flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared)
                                  || flags.HasFlag(Chapter5StateManager.FlagCh5ChairSeated)
                                  || flags.HasFlag(Chapter5StateManager.FlagCh5Completed)))
            {
                return;
            }

            StopAllCoroutines();

            _isAttacking = false;
            _isShowingNarrativeBeat = false;
            _convergenceTimer = 0f;
            _stunTimer = 0f;
            _chargedSignalCount = 0;
            _soloElapsed = 0f;
            _soloMirrorAttempts = 0;
            _mirrorSnapBackCount = 0;
            _firstSnapDialogueShown = false;
            _p1SkillCycle = 0;
            _attackTimer = 2.0f;
            _phantomGlideTimer = 2.6f;

            HideTelegraph();
            HideAllSignalNodes();
            ClearPhase1Minions();

            if (_skillKit != null) _skillKit.ClearAllActiveHazards();

            Ch5MistBoltProjectile[] bolts = FindObjectsByType<Ch5MistBoltProjectile>(FindObjectsInactive.Include);
            for (int i = 0; i < bolts.Length; i++) if (bolts[i] != null) Destroy(bolts[i].gameObject);

            Ch5MistTendrilProjectile[] tendrils = FindObjectsByType<Ch5MistTendrilProjectile>(FindObjectsInactive.Include);
            for (int i = 0; i < tendrils.Length; i++) if (tendrils[i] != null) Destroy(tendrils[i].gameObject);

            Ch5MistRootEruption[] eruptions = FindObjectsByType<Ch5MistRootEruption>(FindObjectsInactive.Include);
            for (int i = 0; i < eruptions.Length; i++) if (eruptions[i] != null) Destroy(eruptions[i].gameObject);

            Ch5MistNovaRing[] novas = FindObjectsByType<Ch5MistNovaRing>(FindObjectsInactive.Include);
            for (int i = 0; i < novas.Length; i++) if (novas[i] != null) Destroy(novas[i].gameObject);

            if (_phase2Controller != null)
            {
                _phase2Controller.ResetPhase2ForRetry();
            }

            SetExitLocksActive(false);

            transform.position = new Vector3(homeAnchor.x, homeAnchor.y, 0f);

            // Reset full boss room back to Phase 1 (Root Armor restored + 3 Stone Mirrors reset)
            if (flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared))
            {
                flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase1Cleared, false);
            }
            bool alliesArrived = flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);

            _state = MistWardenCombatState.Dormant;

            if (bossAnimator != null)
            {
                if (bossAnimator.Renderer != null) bossAnimator.Renderer.color = Color.white;
                bossAnimator.SetRootArmorVisible(true);
                bossAnimator.PlayLoop(MistWardenAnimState.Idle, 5f);
            }

            if (stoneMirrors != null)
            {
                for (int i = 0; i < stoneMirrors.Length; i++)
                {
                    if (stoneMirrors[i] != null)
                    {
                        stoneMirrors[i].ResetForRetry();
                        stoneMirrors[i].SetHeldByAlly(false);
                        stoneMirrors[i].SetEncounterActive(false);
                    }
                }
            }

            if (bossHud != null)
            {
                bossHud.ResetBarImmediate();
                bossHud.Show(false);
            }

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(false);
            }

            if (alliesArrived)
            {
                StartAlliesFollowingPlayer(outsidePlayerPos);
            }
            else
            {
                SetAlliesHidden();
            }
        }

        private void StartAlliesFollowingPlayer(Vector2 leaderPos)
        {
            if (mirrorAllies == null) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController2D>();
            Transform leaderTr = _player != null ? _player.transform : null;
            Ch5AllyMirrorHolder.ClearSharedTrail();

            Vector2[] offsets =
            {
                new Vector2(-0.85f, -1.05f),
                new Vector2(0.85f, -1.05f),
                new Vector2(0.0f, -1.75f)
            };

            for (int i = 0; i < mirrorAllies.Length; i++)
            {
                if (mirrorAllies[i] != null)
                {
                    Vector2 slotPos = leaderPos + offsets[i % offsets.Length];
                    mirrorAllies[i].BeginFollowingPlayer(leaderTr, i, slotPos);
                }
            }
        }

        public void SetExitLocksActive(bool locked)
        {
            _exitsLocked = locked;
            if (_exitLocksRoot == null) EnsureExitLocksBuilt();
            if (_exitLocksRoot != null)
            {
                _exitLocksRoot.SetActive(locked);
            }
        }

        private void EnsureExitLocksBuilt()
        {
            if (_exitLocksRoot != null) return;

            const int w = 64;
            const int h = 24;
            _sealTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _sealTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float band = Mathf.Exp(-Mathf.Pow((ny - 0.5f) / 0.24f, 2f));
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float edgeFade = Mathf.Sin(nx * Mathf.PI);
                    float wave = 0.85f + 0.15f * Mathf.Sin(nx * Mathf.PI * 6f);
                    float a = Mathf.Clamp01(band * edgeFade * wave);
                    Color c = Color.Lerp(new Color(0.50f, 0.22f, 0.92f, a * 0.84f), new Color(0.90f, 0.82f, 1f, a * 0.96f), band * band);
                    _sealTex.SetPixel(x, y, c);
                }
            }
            _sealTex.Apply();
            _sealSprite = Sprite.Create(_sealTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);

            _exitLocksRoot = new GameObject(ExitLocksRootName);
            _exitLocksRoot.transform.position = Vector3.zero;

            SpriteRenderer southSr = CreateBarrierSeal("Ch5_ExitSeal_South", new Vector2(0f, -7.2f), new Vector2(4.2f, 1.4f));
            SpriteRenderer northSr = CreateBarrierSeal("Ch5_ExitSeal_North", new Vector2(0f, 10.2f), new Vector2(4.2f, 1.4f));
            _exitLockVisuals = new SpriteRenderer[] { southSr, northSr };
            _exitLocksRoot.SetActive(false);
        }

        private SpriteRenderer CreateBarrierSeal(string goName, Vector2 worldPos, Vector2 size)
        {
            GameObject go = new GameObject(goName);
            go.transform.SetParent(_exitLocksRoot.transform, true);
            go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            go.layer = 10; // Obstacle

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sealSprite;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = Mathf.RoundToInt(-worldPos.y * 100f) + 40;
            go.transform.localScale = new Vector3(size.x / 2.4f, size.y / 0.85f, 1f);
            return sr;
        }

        private void BuildTelegraphRing()
        {
            if (_telegraphSr != null) return;
            const int size = 64;
            _telegraphTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _telegraphTex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float edge = Mathf.Exp(-Mathf.Pow((r - 0.92f) / 0.06f, 2f));
                    float fill = r < 0.92f ? 0.22f : 0f;
                    _telegraphTex.SetPixel(x, y, new Color(0.88f, 0.34f, 0.96f, Mathf.Clamp01(edge * 0.85f + fill)));
                }
            }
            _telegraphTex.Apply();
            _telegraphSprite = Sprite.Create(_telegraphTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);

            GameObject go = new GameObject("SweepTelegraph");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            _telegraphSr = go.AddComponent<SpriteRenderer>();
            _telegraphSr.sprite = _telegraphSprite;
            _telegraphSr.sortingLayerName = "FloorDecal";
            _telegraphSr.sortingOrder = 8;
            _telegraphSr.enabled = false;
        }

        private void ShowTelegraph(float radius)
        {
            if (_telegraphSr == null) return;
            _telegraphSr.transform.localScale = new Vector3(radius, radius, 1f);
            _telegraphSr.enabled = true;
        }

        private void HideTelegraph()
        {
            if (_telegraphSr != null) _telegraphSr.enabled = false;
        }
    }

    /// <summary>
    /// Self-cleaning dark mist bolt fired by Mist Warden during MistCast.
    /// Step 67 fix: uses WeatherVFX sorting layer (instead of invalid Effects layer) with visible outer glow.
    /// </summary>
    public class Ch5MistBoltProjectile : MonoBehaviour
    {
        private Vector2 _dir;
        private float _speed;
        private int _damage;
        private float _life;
        private bool _respectSoloFloor;
        private Texture2D _tex;
        private Sprite _sprite;
        private Transform _glowTr;

        public void Launch(Vector2 direction, float speed, int damage, float lifetime, bool respectSoloFloor)
        {
            _dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.down;
            _speed = speed;
            _damage = damage;
            _life = lifetime;
            _respectSoloFloor = respectSoloFloor;

            const int size = 24;
            _tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - r);
                    Color c = Color.Lerp(new Color(0.56f, 0.24f, 0.92f, a * a), new Color(0.95f, 0.84f, 1f, a), Mathf.Clamp01(1f - r * 1.4f));
                    _tex.SetPixel(x, y, c);
                }
            }
            _tex.Apply();
            _sprite = Sprite.Create(_tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 28f);

            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = _sprite;
            sr.sortingLayerName = "WeatherVFX";
            sr.sortingOrder = 22;

            GameObject glowGo = new GameObject("BoltGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = Vector3.zero;
            glowGo.transform.localScale = new Vector3(1.85f, 1.85f, 1f);
            SpriteRenderer glowSr = glowGo.AddComponent<SpriteRenderer>();
            glowSr.sprite = _sprite;
            glowSr.color = new Color(0.55f, 0.22f, 0.88f, 0.48f);
            glowSr.sortingLayerName = "WeatherVFX";
            glowSr.sortingOrder = 21;
            _glowTr = glowGo.transform;
        }

        private void Update()
        {
            transform.position += (Vector3)(_dir * (_speed * Time.deltaTime));
            _life -= Time.deltaTime;
            if (_glowTr != null)
            {
                float s = 1.75f + 0.22f * Mathf.Sin(Time.time * 14f);
                _glowTr.localScale = new Vector3(s, s, 1f);
            }
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            PlayerController2D player = FindAnyObjectByType<PlayerController2D>();
            if (player != null && !player.IsInvulnerable && Vector2.Distance(transform.position, player.transform.position) <= 0.72f)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                {
                    int dmg = _damage;
                    if (_respectSoloFloor)
                    {
                        int maxAllowed = Mathf.Max(0, GameRoot.Instance.Stats.CurrentLightHP - 20);
                        dmg = Mathf.Min(dmg, maxAllowed);
                    }
                    if (dmg > 0) GameRoot.Instance.Stats.TakeLightDamage(dmg);
                }
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (_sprite != null) { Destroy(_sprite); _sprite = null; }
            if (_tex != null) { Destroy(_tex); _tex = null; }
        }
    }
}
