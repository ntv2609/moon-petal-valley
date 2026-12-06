using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Mist Warden Phase 2 (Vỡ Giáp):
    /// Step 68 Overhaul: Removes Hollow Echo (defeated in Ch4) completely and replaces summons
    /// with denser minion waves (GloomSlime, BigGloomSlime, ThornCrawler, LanternMoth) up to 7 concurrent adds,
    /// while preserving 3 Loneliness Echoes (Bach, Mara, Kael) and Phase 3 (The Chair) transition.
    /// </summary>
    public class Ch5MistWardenPhase2Controller : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Ch5MistWardenController bossController;
        [SerializeField] private Ch5LonelinessEchoNode[] lonelinessEchoes;
        [SerializeField] private GameObject gloomSlimePrefab;
        [Header("Step 68 Minion Pool (No Hollow Echo)")]
        [SerializeField] private GameObject bigGloomSlimePrefab;
        [SerializeField] private GameObject thornCrawlerPrefab;
        [SerializeField] private GameObject lanternMothPrefab;
        [SerializeField] private int maxConcurrentMinions = 7;

        [Header("Phase 2 Tuning")]
        [SerializeField] private int maxPhase2Hp = 1500;
        [SerializeField] private int echoSootheResonanceDamage = 150;
        [SerializeField] private float moveSpeed = 5.15f;
        [SerializeField] private float attackCooldown = 1.05f;
        [SerializeField] private float sweepRange = 4.8f;
        [SerializeField] private int sweepDamage = 22;
        [SerializeField] private int boltDamage = 15;
        [SerializeField] private float arenaTriggerY = -5.2f;

        private readonly List<GameObject> _activeSummons = new List<GameObject>(10);
        private PlayerController2D _player;
        private int _currentHp;
        private int _soothedEchoCount;
        private bool _phase2Active;
        private bool _phase2Completed;
        private bool _isAttacking;
        private bool _wave1Spawned;
        private bool _wave2Spawned;
        private bool _wave3Spawned;
        private bool _echo1Spawned;
        private bool _echo2Spawned;
        private bool _echo3Spawned;
        private float _attackTimer = 1.35f;
        private Ch5MistWardenSkillKit _skillKit;
        private int _p2SkillCycle;
        private float _orbitSign = -1f;
        private float _orbitFlipTimer = 1.8f;
        private float _phantomGlideTimer = 1.9f;

        public bool IsPhase2Active => _phase2Active;
        public bool IsPhase2Completed => _phase2Completed;
        public int CurrentHp => _currentHp;
        public int MaxHp => maxPhase2Hp;
        public int SoothedEchoCount => _soothedEchoCount;

        public event Action OnPhase2KneelTransitioned;

        private void Awake()
        {
            if (bossController == null) bossController = GetComponent<Ch5MistWardenController>();
            _skillKit = GetComponent<Ch5MistWardenSkillKit>();
            if (_skillKit == null) _skillKit = gameObject.AddComponent<Ch5MistWardenSkillKit>();
        }

        private void OnEnable()
        {
            if (bossController != null)
            {
                bossController.OnPhase1ArmorShattered += HandlePhase1ArmorShattered;
            }
        }

        private void OnDisable()
        {
            if (bossController != null)
            {
                bossController.OnPhase1ArmorShattered -= HandlePhase1ArmorShattered;
            }
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController2D>();
            HideAllEchoes();

            StoryFlagManager flags = GameRoot.Instance != null ? GameRoot.Instance.Flags : null;
            if (flags != null && flags.HasFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared))
            {
                _phase2Completed = true;
                _phase2Active = false;
            }
        }

        /// <summary>
        /// Backward-compatible configuration hook (hollowPrefab is intentionally ignored in Step 68+).
        /// </summary>
        public void Configure(Ch5MistWardenController ctrl, Ch5LonelinessEchoNode[] echoes, GameObject slimePrefab, GameObject hollowPrefab)
        {
            bossController = ctrl;
            lonelinessEchoes = echoes;
            gloomSlimePrefab = slimePrefab;
        }

        public void ConfigureMinionPrefabs(
            GameObject slimePrefab,
            GameObject bigSlimePrefab,
            GameObject thornPrefab,
            GameObject mothPrefab)
        {
            gloomSlimePrefab = slimePrefab;
            bigGloomSlimePrefab = bigSlimePrefab;
            thornCrawlerPrefab = thornPrefab;
            lanternMothPrefab = mothPrefab;
        }

        private void HandlePhase1ArmorShattered()
        {
            BeginPhase2();
        }

        public void BeginPhase2()
        {
            if (_phase2Active || _phase2Completed) return;
            _phase2Active = true;
            _currentHp = maxPhase2Hp;
            _soothedEchoCount = 0;
            _wave1Spawned = false;
            _wave2Spawned = false;
            _wave3Spawned = false;
            _echo1Spawned = false;
            _echo2Spawned = false;
            _echo3Spawned = false;
            _attackTimer = 1.6f;

            if (bossController != null)
            {
                bossController.ForceEnterPhase2ReadyState();
                bossController.SetExitLocksActive(true);
            }

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(true);
            }

            if (bossController != null && bossController.BossHud != null)
            {
                bossController.BossHud.ResetBarImmediate();
                bossController.BossHud.Show(true);
                bossController.BossHud.UpdatePhase2Health(_currentHp, maxPhase2Hp, _soothedEchoCount, TotalEchoCount());
            }

            SpawnWave1AndEcho1();
        }

        private void Update()
        {
            if (_phase2Completed) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerController2D>();
            if (_player == null) return;

            // Resume directly into Phase 2 if player loaded save with Phase 1 already cleared
            if (!_phase2Active)
            {
                if (bossController != null &&
                    bossController.CombatState == MistWardenCombatState.Phase2_Ready &&
                    _player.transform.position.y >= arenaTriggerY &&
                    (GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.CurrentState == GameState.Gameplay))
                {
                    BeginPhase2();
                }
                return;
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState != GameState.Gameplay)
            {
                return;
            }

            if (bossController != null && bossController.IsStunned) return;

            CheckHpThresholds();
            UpdatePhase2CombatAI();
        }

        private void LateUpdate()
        {
            if (!_phase2Active || _phase2Completed) return;

            for (int i = _activeSummons.Count - 1; i >= 0; i--)
            {
                GameObject summon = _activeSummons[i];
                if (summon == null)
                {
                    _activeSummons.RemoveAt(i);
                    continue;
                }
                Vector3 pos = summon.transform.position;
                float cx = Mathf.Clamp(pos.x, -8.4f, 8.4f);
                float cy = Mathf.Clamp(pos.y, -4.8f, 7.8f);
                if (Mathf.Abs(cx - pos.x) > 0.001f || Mathf.Abs(cy - pos.y) > 0.001f)
                {
                    summon.transform.position = new Vector3(cx, cy, pos.z);
                }
            }
        }

        public void ResetPhase2ForRetry()
        {
            if (_phase2Completed) return;
            StopAllCoroutines();
            _phase2Active = false;
            _isAttacking = false;
            _currentHp = maxPhase2Hp;
            _soothedEchoCount = 0;
            _wave1Spawned = false;
            _wave2Spawned = false;
            _wave3Spawned = false;
            _echo1Spawned = false;
            _echo2Spawned = false;
            _echo3Spawned = false;
            _p2SkillCycle = 0;
            _attackTimer = 1.35f;
            _phantomGlideTimer = 1.9f;
            ClearAllSummons();
            HideAllEchoes();
            if (_skillKit != null) _skillKit.ClearAllActiveHazards();
        }

        public void ReceivePhase2Damage(int rawAmount, Vector2 knockbackDir)
        {
            if (!_phase2Active || _phase2Completed) return;

            float resonanceMult = 1f + (_soothedEchoCount * 0.15f);
            int finalDamage = Mathf.Max(1, Mathf.RoundToInt(rawAmount * resonanceMult));
            _currentHp = Mathf.Max(0, _currentHp - finalDamage);

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayEnemyHitCrispSfx(finalDamage >= 30);
            }

            if (bossController != null && bossController.BossAnimator != null)
            {
                bossController.BossAnimator.TriggerHitFlash(new Color(0.92f, 0.98f, 1.0f, 1f), 0.14f);
                if (!_isAttacking)
                {
                    bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Hit, 10f);
                }
            }

            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.SpawnHitSpark(transform.position + new Vector3(0f, 0.45f, 0f), knockbackDir, finalDamage >= 30, new Color(0.75f, 0.94f, 1f, 1f));
            }

            RefreshHud();

            if (_currentHp <= 0)
            {
                StartCoroutine(CompletePhase2ToKneelRoutine());
            }
        }

        private void CheckHpThresholds()
        {
            float ratio = (float)_currentHp / Mathf.Max(1, maxPhase2Hp);

            if (!_echo2Spawned && ratio <= 0.75f)
            {
                _echo2Spawned = true;
                ManifestEchoIndex(1);
            }

            if (!_wave2Spawned && ratio <= 0.70f)
            {
                _wave2Spawned = true;
                SpawnMinionWave(2, 1, 0, 2);
                GameEventBus.RaiseToastRequested("Sương Mù dâng trào! Mist Warden gọi thêm Bọt Sương Khổng Lồ và Bướm Sương!");
            }

            if (!_echo3Spawned && ratio <= 0.45f)
            {
                _echo3Spawned = true;
                ManifestEchoIndex(2);
            }

            if (!_wave3Spawned && ratio <= 0.35f)
            {
                _wave3Spawned = true;
                SpawnMinionWave(2, 1, 2, 1);
                GameEventBus.RaiseToastRequested("Đợt sương cuối cùng! Bầy Bọt Sương, Rễ Gai và Bướm Sương tràn lên sàn đấu!");
            }
        }

        private void SpawnWave1AndEcho1()
        {
            if (!_wave1Spawned)
            {
                _wave1Spawned = true;
                SpawnMinionWave(3, 0, 2, 0);
            }
            if (!_echo1Spawned)
            {
                _echo1Spawned = true;
                ManifestEchoIndex(0);
            }
        }

        private void SpawnMinionWave(int slimeCount, int bigSlimeCount, int thornCount, int mothCount)
        {
            PruneDeadSummons();
            Vector2[] spawnAnchors =
            {
                new Vector2(-4.2f, 2.2f),
                new Vector2(4.2f, 2.2f),
                new Vector2(-3.4f, -0.4f),
                new Vector2(3.4f, -0.4f),
                new Vector2(0.0f, 0.6f),
                new Vector2(0.0f, 5.2f)
            };

            int slot = 0;
            int cap = Mathf.Max(4, maxConcurrentMinions);

            SpawnBatch(gloomSlimePrefab, "Ch5_Minion_GloomSlime_", slimeCount, cap, spawnAnchors, ref slot);
            SpawnBatch(bigGloomSlimePrefab != null ? bigGloomSlimePrefab : gloomSlimePrefab, "Ch5_Minion_BigSlime_", bigSlimeCount, cap, spawnAnchors, ref slot);
            SpawnBatch(thornCrawlerPrefab != null ? thornCrawlerPrefab : gloomSlimePrefab, "Ch5_Minion_ThornCrawler_", thornCount, cap, spawnAnchors, ref slot);
            SpawnBatch(lanternMothPrefab != null ? lanternMothPrefab : gloomSlimePrefab, "Ch5_Minion_LanternMoth_", mothCount, cap, spawnAnchors, ref slot);
        }

        private void SpawnBatch(GameObject prefab, string namePrefix, int count, int cap, Vector2[] anchors, ref int slot)
        {
            if (prefab == null) return;
            for (int i = 0; i < count && _activeSummons.Count < cap; i++)
            {
                Vector2 pos = anchors[slot % anchors.Length];
                slot++;
                GameObject go = Instantiate(prefab, new Vector3(pos.x, pos.y, 0f), Quaternion.identity);
                go.name = namePrefix + slot;
                _activeSummons.Add(go);
            }
        }

        private void ManifestEchoIndex(int idx)
        {
            if (lonelinessEchoes == null || idx < 0 || idx >= lonelinessEchoes.Length) return;
            if (lonelinessEchoes[idx] != null)
            {
                lonelinessEchoes[idx].Manifest(HandleEchoSoothed);
            }
        }

        private void HandleEchoSoothed(Ch5LonelinessEchoNode node)
        {
            if (!_phase2Active || _phase2Completed) return;
            _soothedEchoCount++;
            _currentHp = Mathf.Max(0, _currentHp - echoSootheResonanceDamage);

            if (bossController != null)
            {
                bossController.ApplyStun(1.4f);
                if (bossController.BossAnimator != null)
                {
                    bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Stagger, 7f);
                }
            }

            GameEventBus.RaiseToastRequested("Đã xoa dịu " + _soothedEchoCount + "/" + TotalEchoCount() + " mảnh Dư Âm! Lớp sương quanh Mist Warden mỏng đi rõ rệt.");
            RefreshHud();

            if (_currentHp <= 0)
            {
                StartCoroutine(CompletePhase2ToKneelRoutine());
            }
        }

        private void UpdatePhase2CombatAI()
        {
            if (_isAttacking || bossController == null) return;

            bool enraged = maxPhase2Hp > 0 && ((float)_currentHp / maxPhase2Hp) <= 0.50f;
            float effectiveSpeed = enraged ? moveSpeed * 1.16f : moveSpeed;
            float effectiveCd = enraged ? Mathf.Max(0.75f, attackCooldown * 0.74f) : attackCooldown;

            Vector2 toPlayer = (Vector2)(_player.transform.position - transform.position);
            float dist = toPlayer.magnitude;
            Vector2 dirToPlayer = dist > 0.05f ? toPlayer / dist : Vector2.down;
            if (bossController.BossAnimator != null) bossController.BossAnimator.SetFacing(toPlayer);

            // Aggressive Orbit/Strafe + Advance movement
            _orbitFlipTimer -= Time.deltaTime;
            if (_orbitFlipTimer <= 0f)
            {
                _orbitSign = -_orbitSign;
                _orbitFlipTimer = UnityEngine.Random.Range(1.4f, 2.2f);
            }

            Vector2 tangent = new Vector2(-dirToPlayer.y, dirToPlayer.x) * _orbitSign;
            Vector2 desiredDir;
            if (dist > 3.4f)
            {
                desiredDir = (dirToPlayer * 0.85f + tangent * 0.52f).normalized;
            }
            else if (dist < 1.8f)
            {
                desiredDir = (tangent * 0.86f - dirToPlayer * 0.50f).normalized;
            }
            else
            {
                desiredDir = (tangent * 0.84f + dirToPlayer * 0.42f).normalized;
            }

            Vector2 next = (Vector2)transform.position + desiredDir * (effectiveSpeed * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, -8.2f, 8.2f);
            next.y = Mathf.Clamp(next.y, -4.6f, 7.2f);
            transform.position = new Vector3(next.x, next.y, 0f);
            if (bossController.BossAnimator != null) bossController.BossAnimator.PlayLoop(MistWardenAnimState.Move, enraged ? 11.5f : 10f);

            // Frequent spectral Phantom Glide
            _phantomGlideTimer -= Time.deltaTime;
            if (_phantomGlideTimer <= 0f && _skillKit != null)
            {
                _phantomGlideTimer = enraged ? UnityEngine.Random.Range(1.5f, 2.3f) : UnityEngine.Random.Range(2.1f, 2.9f);
                StartCoroutine(Phase2PhantomGlideRoutine(dist > 3.8f));
                return;
            }

            _attackTimer -= Time.deltaTime;
            if (_attackTimer <= 0f)
            {
                _attackTimer = effectiveCd;
                int slot = _p2SkillCycle % 5;
                _p2SkillCycle++;

                if (_skillKit != null)
                {
                    switch (slot)
                    {
                        case 0:
                            if (_skillKit.CanCastSnare)
                                StartCoroutine(Phase2RootSnareRoutine(enraged));
                            else
                                StartCoroutine(Phase2RootEruptionRoutine(enraged));
                            return;
                        case 1:
                            StartCoroutine(Phase2BlinkStrikeRoutine(enraged));
                            return;
                        case 2:
                            StartCoroutine(Phase2RootEruptionRoutine(enraged));
                            return;
                        case 3:
                            StartCoroutine(Phase2MistNovaRoutine(enraged));
                            return;
                    }
                }

                if (dist <= sweepRange)
                {
                    StartCoroutine(Phase2SweepRoutine());
                }
                else
                {
                    StartCoroutine(Phase2CastFanRoutine());
                }
            }
        }

        private IEnumerator Phase2SweepRoutine()
        {
            _isAttacking = true;
            if (bossController != null && bossController.BossAnimator != null)
                bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 9f, true);
            yield return new WaitForSeconds(0.58f);

            if (!_phase2Active || _phase2Completed) { _isAttacking = false; yield break; }

            if (bossController != null && bossController.BossAnimator != null)
                bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistSweep, 11f);
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4HollowEchoWhisperSfx();

            yield return new WaitForSeconds(0.16f);

            if (_player != null && !_player.IsInvulnerable &&
                Vector2.Distance(transform.position, _player.transform.position) <= sweepRange + 0.35f &&
                GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                GameRoot.Instance.Stats.TakeLightDamage(sweepDamage);
                Vector2 pushDir = ((Vector2)(_player.transform.position - transform.position)).normalized;
                _player.ApplyExternalKnockback(pushDir, 7.6f, 0.24f);
            }

            yield return new WaitForSeconds(0.42f);
            _isAttacking = false;
        }

        private IEnumerator Phase2CastFanRoutine()
        {
            _isAttacking = true;
            if (bossController != null && bossController.BossAnimator != null)
                bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 9f, true);
            yield return new WaitForSeconds(0.50f);

            if (!_phase2Active || _phase2Completed) { _isAttacking = false; yield break; }

            if (bossController != null && bossController.BossAnimator != null)
                bossController.BossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistCast, 11f);
            yield return new WaitForSeconds(0.18f);

            if (_player != null)
            {
                Vector2 baseDir = ((Vector2)(_player.transform.position - transform.position)).normalized;
                float[] angles = { -32f, -16f, 0f, 16f, 32f };
                for (int i = 0; i < angles.Length; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, angles[i]) * baseDir;
                    GameObject boltGo = new GameObject("Ch5_Phase2_MistBolt");
                    boltGo.transform.position = transform.position + new Vector3(0f, 0.35f, 0f);
                    Ch5MistBoltProjectile bolt = boltGo.AddComponent<Ch5MistBoltProjectile>();
                    bolt.Launch(dir, 6.2f, boltDamage, 3.2f, false);
                }
            }

            yield return new WaitForSeconds(0.45f);
            _isAttacking = false;
        }

        private bool IsPhase2CombatRunning()
        {
            return _phase2Active && !_phase2Completed;
        }

        private IEnumerator Phase2PhantomGlideRoutine(bool flankTowardPlayer)
        {
            _isAttacking = true;
            yield return _skillKit.ExecuteMistPhantomGlide(bossController.BossAnimator, _player, flankTowardPlayer, IsPhase2CombatRunning);
            _isAttacking = false;
        }

        private IEnumerator Phase2BlinkStrikeRoutine(bool enraged)
        {
            _isAttacking = true;
            int dmg = enraged ? sweepDamage + 4 : sweepDamage + 2;
            if (enraged)
            {
                yield return _skillKit.ExecuteDoubleBlinkStrike(bossController.BossAnimator, _player, sweepRange + 0.3f, dmg, false, IsPhase2CombatRunning);
            }
            else
            {
                yield return _skillKit.ExecuteMistBlinkStrike(bossController.BossAnimator, _player, sweepRange + 0.3f, dmg, false, IsPhase2CombatRunning);
            }
            _isAttacking = false;
        }

        private IEnumerator Phase2RootEruptionRoutine(bool enraged)
        {
            _isAttacking = true;
            int pillars = enraged ? 7 : 5;
            int dmg = enraged ? sweepDamage + 2 : sweepDamage;
            float tele = enraged ? 0.48f : 0.56f;
            yield return _skillKit.ExecuteRootEruptionBarrage(bossController.BossAnimator, _player, pillars, dmg, 1.80f, tele, false, IsPhase2CombatRunning);
            _isAttacking = false;
        }

        private IEnumerator Phase2RootSnareRoutine(bool enraged)
        {
            _isAttacking = true;
            int followUps = enraged ? 3 : 0;
            yield return _skillKit.ExecuteRootSnareCast(bossController.BossAnimator, _player, 3, boltDamage, false, IsPhase2CombatRunning, followUps, sweepDamage);
            _isAttacking = false;
        }

        private IEnumerator Phase2MistNovaRoutine(bool enraged)
        {
            _isAttacking = true;
            int dmg = enraged ? sweepDamage + 2 : sweepDamage;
            yield return _skillKit.ExecuteMistNovaPulse(bossController.BossAnimator, 8.8f, dmg, IsPhase2CombatRunning, false, enraged);
            _isAttacking = false;
        }

        private IEnumerator CompletePhase2ToKneelRoutine()
        {
            if (_skillKit != null) _skillKit.ClearAllActiveHazards();
            _phase2Active = false;
            _phase2Completed = true;
            _isAttacking = false;

            ClearAllSummons();
            DissolveRemainingEchoes();

            if (bossController != null)
            {
                bossController.EnterPhase3KneelingState();
            }

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.SetBossEncounterActive(false);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5BossPhase2Cleared, true);
            }

            yield return new WaitForSeconds(0.85f);

            if (GameRoot.Instance != null && GameRoot.Instance.Dialogue != null)
            {
                var lines = new (string speaker, string body)[]
                {
                    ("Lumi", "Mist Warden quỳ xuống rồi... Nó không còn tấn công nữa, chỉ còn lại tiếng thở rất nhỏ giữa sương lạnh."),
                    ("Lumi", "Wen ơi... đừng chém nữa. Hãy cất Liềm đi và đến ngồi xuống chiếc ghế đá hai chỗ dưới gốc Cây Ánh Trăng kìa.")
                };
                GameRoot.Instance.Dialogue.StartQuickLines(lines, null);
            }

            GameEventBus.RaiseToastRequested("Pha III: Chiếc Ghế - Cất Liềm và ngồi xuống chiếc ghế đá dưới gốc Cây Ánh Trăng.");
            OnPhase2KneelTransitioned?.Invoke();
        }

        private void ClearAllSummons()
        {
            for (int i = 0; i < _activeSummons.Count; i++)
            {
                if (_activeSummons[i] != null) Destroy(_activeSummons[i]);
            }
            _activeSummons.Clear();
        }

        private void PruneDeadSummons()
        {
            for (int i = _activeSummons.Count - 1; i >= 0; i--)
            {
                if (_activeSummons[i] == null) _activeSummons.RemoveAt(i);
            }
        }

        private void HideAllEchoes()
        {
            if (lonelinessEchoes == null) return;
            for (int i = 0; i < lonelinessEchoes.Length; i++)
            {
                if (lonelinessEchoes[i] != null) lonelinessEchoes[i].HideInactive();
            }
        }

        private void DissolveRemainingEchoes()
        {
            if (lonelinessEchoes == null) return;
            for (int i = 0; i < lonelinessEchoes.Length; i++)
            {
                if (lonelinessEchoes[i] != null) lonelinessEchoes[i].DissolveQuietly();
            }
        }

        private int TotalEchoCount() => lonelinessEchoes != null ? lonelinessEchoes.Length : 3;

        private void RefreshHud()
        {
            if (bossController != null && bossController.BossHud != null)
            {
                bossController.BossHud.UpdatePhase2Health(_currentHp, maxPhase2Hp, _soothedEchoCount, TotalEchoCount());
            }
        }
    }
}
