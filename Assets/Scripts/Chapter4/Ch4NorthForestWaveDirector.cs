using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Dieu phoi quai Vong Ngoai Chuong 4 (O Bo Gai & 5 Mo Pha Le Bac):
    /// - 100% thuan Thorn Crawler (KHONG co Slime, KHONG co Bong Vong, KHONG co quai tap o vong ngoai).
    /// - Thorn Crawler chui truc tiep tu mieng O Bo Gai (Ch4_ThornNestMound) thanh 3 dot don dap (6 + 7 + 8).
    /// - Khi dap vo Mo Pha Le Bac, Thorn Crawler troi thang tu long dat ngay tai vi tri mo voi hieu ung nut dat.
    /// - Cung cap trang thai sach quai vong ngoai de mo khoa Re Suong chan cong Phao Dai.
    /// </summary>
    public class Ch4NorthForestWaveDirector : MonoBehaviour
    {
        public static Ch4NorthForestWaveDirector Instance { get; private set; }

        [Header("Enemy Prefabs (Auto-wired)")]
        [SerializeField] private GameObject gloomSlimePrefab;
        [SerializeField] private GameObject bigGloomSlimePrefab;
        [SerializeField] private GameObject thornCrawlerPrefab;
        [SerializeField] private GameObject lanternMothPrefab;
        [SerializeField] private GameObject hollowEchoPrefab;

        [Header("Outer Thorn Nest Pacing")]
        [SerializeField] private int maxConcurrentAlive = 14;
        [SerializeField] private float spawnIntervalSeconds = 0.52f;
        [SerializeField] private float interWaveDelaySeconds = 2.0f;
        [SerializeField] private float outerTriggerMinY = -9.6f;
        [SerializeField] private float outerTriggerMaxY = 1.6f;
        [SerializeField] private Vector2 outerArenaMin = new Vector2(-7.8f, -9.2f);
        [SerializeField] private Vector2 outerArenaMax = new Vector2(7.8f, 0.8f);

        private readonly int[] _nestWaveCounts = new int[] { 6, 7, 8 };
        private readonly List<GameObject> _aliveOuterCrawlers = new List<GameObject>(32);
        private readonly Queue<Vector3> _pendingCrystalEruptions = new Queue<Vector3>();

        private PlayerController2D _player;
        private Ch4ThornNestController _nestController;
        private Transform _nestMoundTransform;

        private bool _outerStarted;
        private bool _outerWavesCompleted;
        private int _currentWaveIndex;
        private int _spawnedInWave;
        private float _waveDelayTimer;
        private float _spawnIntervalTimer;
        private float _eruptionSpawnTimer;
        private int _totalSpawnedCount;

        public GameObject LanternMothPrefab => lanternMothPrefab;
        public GameObject HollowEchoPrefab => hollowEchoPrefab;
        public GameObject ThornCrawlerPrefab => thornCrawlerPrefab;
        public int TotalSpawnedCount => _totalSpawnedCount;
        public bool HasOuterWavesStarted => _outerStarted;
        public bool AreOuterWavesCompleted => _outerWavesCompleted;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            Ch4SilverShardNode.OnCrystalStruck += HandleCrystalStruck;
        }

        private void OnDisable()
        {
            Ch4SilverShardNode.OnCrystalStruck -= HandleCrystalStruck;
        }

        private void Start()
        {
            _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            ResolveNestReferences();

            if (IsSavedCleared())
            {
                _outerStarted = true;
                _outerWavesCompleted = true;
            }
        }

        private void ResolveNestReferences()
        {
            if (_nestController == null)
            {
                _nestController = UnityEngine.Object.FindAnyObjectByType<Ch4ThornNestController>(FindObjectsInactive.Include);
            }
            if (_nestMoundTransform == null && _nestController != null)
            {
                _nestMoundTransform = _nestController.transform;
            }
        }

        private static bool IsSavedCleared()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return false;
            return GameRoot.Instance.Flags.HasFlag(Ch4ThornNestController.FlagThornNestCleared)
                || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed);
        }

        private void Update()
        {
            bool gameplayActive = GameRoot.Instance == null
                || GameRoot.Instance.State == null
                || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive) return;

            if (_player == null)
            {
                _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (_player == null) return;
            }

            if (_nestMoundTransform == null) ResolveNestReferences();

            float dt = Time.deltaTime;
            CleanupDeadCrawlers();
            TickCrystalEruptions(dt);
            TickOuterNestWaves(dt, _player.transform.position);
        }

        private void HandleCrystalStruck(Vector3 crystalPos, int hitsTaken, bool harvested)
        {
            if (harvested)
            {
                // Dap vo mo -> 2 Bo Gai troi thang tu long dat ngay tai vi tri mo!
                _pendingCrystalEruptions.Enqueue(crystalPos);
                _pendingCrystalEruptions.Enqueue(crystalPos);
                if (JuiceEffectsManager.Instance != null)
                {
                    JuiceEffectsManager.Instance.TriggerCameraShake(0.16f, 0.14f);
                }
                GameEventBus.RaiseToastRequested("[!] Vỡ tinh thể bạc! Bọ Gai Đầm Lầy đang phá đất trồi lên ngay dưới chân mỏ!");
            }
            else if (hitsTaken == 1)
            {
                Ch4ThornEmergenceEffect.SpawnDustBurst(crystalPos + new Vector3(0f, -0.15f, 0f), 6,
                    new Color(0.40f, 0.32f, 0.25f, 0.9f), new Color(0.75f, 0.92f, 1f, 0.9f));
            }
        }

        private void TickCrystalEruptions(float dt)
        {
            if (_pendingCrystalEruptions.Count == 0) return;
            _eruptionSpawnTimer -= dt;
            if (_eruptionSpawnTimer > 0f) return;

            Vector3 crystalPos = _pendingCrystalEruptions.Dequeue();
            SpawnCrawlerFromEarth(crystalPos);
            _eruptionSpawnTimer = 0.26f;
        }

        private void TickOuterNestWaves(float dt, Vector3 playerPos)
        {
            if (IsSavedCleared())
            {
                _outerStarted = true;
                _outerWavesCompleted = true;
                return;
            }

            if (_outerWavesCompleted) return;

            if (!_outerStarted)
            {
                if (playerPos.y >= outerTriggerMinY && playerPos.y <= outerTriggerMaxY)
                {
                    _outerStarted = true;
                    _currentWaveIndex = 0;
                    _spawnedInWave = 0;
                    _waveDelayTimer = 0.35f;
                    _spawnIntervalTimer = 0f;
                    GameEventBus.RaiseToastRequested("[!] Ổ Bọ Gai Đầm Lầy rung chuyển! Lũ Bọ Gai bắt đầu chui từ miệng ổ tràn ra!");
                }
                return;
            }

            // Chi tiep tuc chui ra khi nguoi choi dang trong khu vuc vong ngoai
            if (playerPos.y < outerTriggerMinY - 4.5f || playerPos.y > outerTriggerMaxY + 2.5f)
            {
                return;
            }

            if (_waveDelayTimer > 0f)
            {
                _waveDelayTimer -= dt;
                return;
            }

            int waveTarget = _nestWaveCounts[_currentWaveIndex];
            if (_spawnedInWave < waveTarget)
            {
                _spawnIntervalTimer -= dt;
                if (_spawnIntervalTimer <= 0f && _aliveOuterCrawlers.Count < maxConcurrentAlive)
                {
                    SpawnCrawlerFromNestMouth(_spawnedInWave, waveTarget);
                    _spawnedInWave++;
                    _spawnIntervalTimer = spawnIntervalSeconds;
                }
            }
            else
            {
                // Chuyen sang dot tiep theo khi lu hien tai giam xuong <= 3 con
                if (_aliveOuterCrawlers.Count <= 3)
                {
                    _currentWaveIndex++;
                    _spawnedInWave = 0;
                    if (_currentWaveIndex >= _nestWaveCounts.Length)
                    {
                        _outerWavesCompleted = true;
                    }
                    else
                    {
                        _waveDelayTimer = interWaveDelaySeconds;
                        GameEventBus.RaiseToastRequested("[!] Đợt Bọ Gai tiếp theo (" + (_currentWaveIndex + 1) + "/" + _nestWaveCounts.Length + ") đang chui khỏi miệng ổ!");
                    }
                }
            }
        }

        private void SpawnCrawlerFromNestMouth(int indexInWave, int waveTotal)
        {
            if (thornCrawlerPrefab == null) return;

            Vector3 mouthPos = _nestMoundTransform != null
                ? _nestMoundTransform.position + new Vector3(0f, 0.18f, 0f)
                : new Vector3(0f, -3.3f, 0f);

            // Quat deu quanh mieng o de khong chong len nhau va giu cam giac bay dan ap dao
            float angleDeg = (360f / Mathf.Max(1, waveTotal)) * indexInWave + Random.Range(-22f, 22f);
            float rad = angleDeg * Mathf.Deg2Rad;
            float dist = Random.Range(1.55f, 2.35f);
            Vector3 exitPos = new Vector3(
                Mathf.Clamp(mouthPos.x + Mathf.Cos(rad) * dist, outerArenaMin.x, outerArenaMax.x),
                Mathf.Clamp(mouthPos.y + Mathf.Sin(rad) * dist * 0.78f, outerArenaMin.y, outerArenaMax.y),
                0f);

            GameObject inst = Instantiate(thornCrawlerPrefab, mouthPos, Quaternion.identity, transform);
            inst.name = "Ch4Nest_ThornCrawler_" + (_totalSpawnedCount + 1);
            _aliveOuterCrawlers.Add(inst);
            _totalSpawnedCount++;

            Ch4ThornEmergenceEffect.PlayNestCrawlOut(inst, mouthPos, exitPos, 0.44f);
            if (_nestController != null) _nestController.TriggerSpawnPulse();
        }

        private void SpawnCrawlerFromEarth(Vector3 crystalPos)
        {
            if (thornCrawlerPrefab == null) return;

            float ang = Random.Range(0f, Mathf.PI * 2f);
            float dist = Random.Range(0.75f, 1.35f);
            Vector3 popPos = new Vector3(
                Mathf.Clamp(crystalPos.x + Mathf.Cos(ang) * dist, outerArenaMin.x, outerArenaMax.x),
                Mathf.Clamp(crystalPos.y + Mathf.Sin(ang) * dist * 0.85f, outerArenaMin.y, outerArenaMax.y),
                0f);

            GameObject inst = Instantiate(thornCrawlerPrefab, crystalPos, Quaternion.identity, transform);
            inst.name = "Ch4Crystal_ThornCrawler_" + (_totalSpawnedCount + 1);
            _aliveOuterCrawlers.Add(inst);
            _totalSpawnedCount++;

            Ch4ThornEmergenceEffect.PlayEarthEruption(inst, crystalPos, popPos, 0.46f);
        }

        public int GetRemainingOuterThreatCount()
        {
            if (IsSavedCleared()) return 0;

            int remainingToSpawn = _pendingCrystalEruptions.Count;
            if (!_outerWavesCompleted)
            {
                if (!_outerStarted)
                {
                    for (int i = 0; i < _nestWaveCounts.Length; i++) remainingToSpawn += _nestWaveCounts[i];
                }
                else
                {
                    remainingToSpawn += Mathf.Max(0, _nestWaveCounts[_currentWaveIndex] - _spawnedInWave);
                    for (int i = _currentWaveIndex + 1; i < _nestWaveCounts.Length; i++)
                        remainingToSpawn += _nestWaveCounts[i];
                }
            }

            int livingOuter = CountLivingOuterCrawlers();
            return remainingToSpawn + livingOuter;
        }

        public bool IsOuterNestFullyCleared()
        {
            if (IsSavedCleared()) return true;
            if (!_outerWavesCompleted) return false;
            if (_pendingCrystalEruptions.Count > 0) return false;
            return CountLivingOuterCrawlers() == 0;
        }

        public static int CountLivingOuterCrawlers()
        {
            ThornCrawlerController[] all = UnityEngine.Object.FindObjectsByType<ThornCrawlerController>(FindObjectsInactive.Exclude);
            int alive = 0;
            for (int i = 0; i < all.Length; i++)
            {
                ThornCrawlerController c = all[i];
                if (c != null && !c.IsDefeated && c.transform.position.y < 2.4f)
                {
                    alive++;
                }
            }
            return alive;
        }

        private void CleanupDeadCrawlers()
        {
            for (int i = _aliveOuterCrawlers.Count - 1; i >= 0; i--)
            {
                GameObject go = _aliveOuterCrawlers[i];
                if (go == null)
                {
                    _aliveOuterCrawlers.RemoveAt(i);
                    continue;
                }
                IDamageable dmg = go.GetComponent<IDamageable>();
                if (dmg != null && dmg.IsDefeated)
                {
                    _aliveOuterCrawlers.RemoveAt(i);
                }
            }
        }
    }
}
