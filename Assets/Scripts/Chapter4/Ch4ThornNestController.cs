using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Quan ly O Bo Gai Dam Lay (Ch4_ThornNestMound):
    /// - Phap phong khi Bo Gai chui ra tu mieng o.
    /// - Keo tia sinh luc suong tim nuoi duong Re Suong chan cong Phao Dai.
    /// - Khi toan bo Bo Gai vong ngoai bi tieu diet sach, cat dut tia sinh luc & mo khoa Re Suong.
    /// </summary>
    public class Ch4ThornNestController : MonoBehaviour
    {
        public const string FlagThornNestCleared = "flag_ch4_thorn_nest_cleared";

        [SerializeField] private List<ThornCrawlerController> nestCrawlers = new List<ThornCrawlerController>();
        [SerializeField] private SpriteRenderer moundRenderer;

        private bool _nestClearedNotified;
        private float _pulseTimer;
        private Vector3 _baseScale = Vector3.one;
        private LineRenderer _tetherLine;
        private Transform _mainMistRootTransform;
        private float _checkTimer;

        public static bool IsOuterNestCleared()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                if (GameRoot.Instance.Flags.HasFlag(FlagThornNestCleared)
                    || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed))
                {
                    return true;
                }
            }

            if (Ch4NorthForestWaveDirector.Instance != null)
            {
                return Ch4NorthForestWaveDirector.Instance.IsOuterNestFullyCleared();
            }

            return Ch4NorthForestWaveDirector.CountLivingOuterCrawlers() == 0;
        }

        private void Awake()
        {
            _baseScale = transform.localScale;
            if (_baseScale.sqrMagnitude < 0.01f) _baseScale = Vector3.one;
        }

        private void OnEnable()
        {
            GameEventBus.OnEnemyDefeated += HandleEnemyDefeated;
            GameEventBus.OnSaveLoaded += SyncFromFlags;
        }

        private void OnDisable()
        {
            GameEventBus.OnEnemyDefeated -= HandleEnemyDefeated;
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
        }

        private void Start()
        {
            if (moundRenderer == null) moundRenderer = GetComponent<SpriteRenderer>();
            if (moundRenderer != null)
            {
                moundRenderer.sortingLayerName = "WorldObjects";
                moundRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
            }

            FindMainMistRoot();
            BuildEnergyTether();
            SyncFromFlags();
        }

        private void SyncFromFlags()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                GameRoot.Instance.Flags.HasFlag(FlagThornNestCleared))
            {
                _nestClearedNotified = true;
                for (int i = 0; i < nestCrawlers.Count; i++)
                {
                    if (nestCrawlers[i] != null) nestCrawlers[i].gameObject.SetActive(false);
                }
                if (_tetherLine != null) _tetherLine.enabled = false;
            }
        }

        private void FindMainMistRoot()
        {
            Ch4MistRootObstacle[] roots = UnityEngine.Object.FindObjectsByType<Ch4MistRootObstacle>(FindObjectsInactive.Include);
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].IsMainGateRoot)
                {
                    _mainMistRootTransform = roots[i].transform;
                    return;
                }
            }
        }

        private void BuildEnergyTether()
        {
            if (_tetherLine != null) return;
            GameObject lineGo = new GameObject("NestToMistRootTether");
            lineGo.transform.SetParent(transform, false);
            _tetherLine = lineGo.AddComponent<LineRenderer>();
            _tetherLine.positionCount = 10;
            _tetherLine.startWidth = 0.14f;
            _tetherLine.endWidth = 0.08f;
            _tetherLine.useWorldSpace = true;
            _tetherLine.sortingLayerName = "WorldObjects";
            _tetherLine.sortingOrder = 60;
            Shader sprShader = Shader.Find("Sprites/Default");
            if (sprShader != null) _tetherLine.material = new Material(sprShader);
            _tetherLine.startColor = new Color(0.66f, 0.30f, 0.88f, 0.65f);
            _tetherLine.endColor = new Color(0.42f, 0.22f, 0.72f, 0.38f);
        }

        public void TriggerSpawnPulse()
        {
            _pulseTimer = 0.28f;
        }

        private void Update()
        {
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                float p = Mathf.Sin((_pulseTimer / 0.28f) * Mathf.PI);
                transform.localScale = new Vector3(_baseScale.x * (1f + p * 0.13f), _baseScale.y * (1f - p * 0.07f), 1f);
            }
            else
            {
                float idleBreath = _nestClearedNotified ? 0f : Mathf.Sin(Time.time * 2.4f) * 0.025f;
                transform.localScale = new Vector3(_baseScale.x * (1f + idleBreath), _baseScale.y * (1f - idleBreath * 0.6f), 1f);
            }

            UpdateEnergyTether();

            if (!_nestClearedNotified)
            {
                _checkTimer -= Time.deltaTime;
                if (_checkTimer <= 0f)
                {
                    _checkTimer = 0.45f;
                    CheckNestCleared();
                }
            }
        }

        private void UpdateEnergyTether()
        {
            if (_tetherLine == null) return;
            bool show = !_nestClearedNotified && _mainMistRootTransform != null;
            if (show)
            {
                Ch4MistRootObstacle rootComp = _mainMistRootTransform.GetComponent<Ch4MistRootObstacle>();
                if (rootComp != null && rootComp.IsCut) show = false;
            }
            _tetherLine.enabled = show;
            if (!show) return;

            Vector3 start = transform.position + new Vector3(0f, 0.22f, 0f);
            Vector3 end = _mainMistRootTransform.position + new Vector3(0f, 0.10f, 0f);
            float t = Time.time * 3.4f;
            int count = _tetherLine.positionCount;
            for (int i = 0; i < count; i++)
            {
                float u = (float)i / (count - 1);
                Vector3 pt = Vector3.Lerp(start, end, u);
                float sway = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(t - u * 6.0f) * 0.28f;
                pt.x += sway;
                _tetherLine.SetPosition(i, pt);
            }
            float alpha = 0.42f + 0.26f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f));
            _tetherLine.startColor = new Color(0.68f, 0.30f, 0.92f, alpha);
            _tetherLine.endColor = new Color(0.45f, 0.22f, 0.78f, alpha * 0.7f);
        }

        private void HandleEnemyDefeated(string enemyId)
        {
            if (SceneManager.GetActiveScene().name != Chapter4StateManager.NorthForestSceneName) return;
            if (string.IsNullOrEmpty(enemyId) || !enemyId.Contains("thorn_crawler")) return;
            CheckNestCleared();
        }

        private void CheckNestCleared()
        {
            if (_nestClearedNotified) return;

            if (!IsOuterNestCleared()) return;

            // Dam bao ca cac ca the khoi dau (neu co) cung da bi ha
            for (int i = 0; i < nestCrawlers.Count; i++)
            {
                ThornCrawlerController c = nestCrawlers[i];
                if (c != null && c.gameObject.activeInHierarchy && !c.IsDefeated) return;
            }

            _nestClearedNotified = true;
            if (_tetherLine != null) _tetherLine.enabled = false;

            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(FlagThornNestCleared, true);
            }
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.18f, 0.14f);
            }
            GameEventBus.RaiseToastRequested("Ổ Bọ Gai đã bị thanh tẩy hoàn toàn! Nguồn sinh lực nuôi Rễ Sương đã đứt — hãy dùng Liềm Bạc chém mở cổng Pháo Đài!");
        }
    }
}
