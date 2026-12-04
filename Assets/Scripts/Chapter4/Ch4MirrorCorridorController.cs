using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Dieu phoi toan bo Hanh Lang Guong Da (Khu 3 - NorthForest_Chapter4).
    /// Ve tia sang anh trang theo chuoi phan xa dung thu tu I -> II -> III -> IV -> Cong An Da.
    /// Khi ca 4 Guong khop mach, mo khoa Cong An Da dan vao Bai Trong Cay Anh Trang Hoa Da.
    /// </summary>
    public class Ch4MirrorCorridorController : MonoBehaviour
    {
        [Header("Mirror Chain (In Strict Order 0..3)")]
        [SerializeField] private Transform emitterTransform;
        [SerializeField] private List<Ch4StoneMirrorInteractable> mirrors = new List<Ch4StoneMirrorInteractable>();

        [Header("North Seal Gate")]
        [SerializeField] private Transform sealReceptorTransform;
        [SerializeField] private SpriteRenderer sealGateRenderer;
        [SerializeField] private BoxCollider2D sealGateCollider;
        [SerializeField] private Sprite sealLockedSprite;
        [SerializeField] private Sprite sealOpenSprite;

        [Header("Moonlight Beam Visuals")]
        [SerializeField] private Material beamMaterial;

        private LineRenderer _beamCore;
        private LineRenderer _beamGlow;
        private bool _isSolved;

        public bool IsSolved => _isSolved;

        private void Awake()
        {
            EnsureBeamRenderers();
        }

        private void Start()
        {
            for (int i = 0; i < mirrors.Count; i++)
            {
                if (mirrors[i] != null) mirrors[i].BindController(this);
            }
            SyncFromFlags();
        }

        private void OnEnable()
        {
            GameEventBus.OnSaveLoaded += SyncFromFlags;
            GameEventBus.OnStoryFlagChanged += HandleFlagChanged;
        }

        private void OnDisable()
        {
            GameEventBus.OnSaveLoaded -= SyncFromFlags;
            GameEventBus.OnStoryFlagChanged -= HandleFlagChanged;
        }

        private void HandleFlagChanged(string flagId, bool value)
        {
            if (flagId == Chapter4StateManager.FlagCh4MirrorCorridorSolved
                || flagId == Chapter4StateManager.FlagCh4Completed)
            {
                SyncFromFlags();
            }
        }

        private void SyncFromFlags()
        {
            _isSolved = GameRoot.Instance != null
                && GameRoot.Instance.Flags != null
                && (GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved)
                    || GameRoot.Instance.Flags.HasFlag(Chapter4StateManager.FlagCh4Completed));

            for (int i = 0; i < mirrors.Count; i++)
            {
                if (mirrors[i] != null) mirrors[i].SyncDirectionFromState(_isSolved);
            }
            ApplySealGateState(false);
            RecomputeBeamChain(false);
        }

        private void Update()
        {
            if (!_isSolved && sealGateRenderer != null && sealGateRenderer.enabled)
            {
                float shimmer = 0.88f + 0.12f * Mathf.Sin(Time.time * 2.8f);
                sealGateRenderer.color = new Color(0.95f, 0.99f, 1.0f, shimmer);
            }

            if (_beamGlow == null || _beamCore == null) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.2f);
            float baseW = _isSolved ? 0.17f : 0.13f;
            _beamCore.startWidth = baseW;
            _beamCore.endWidth = baseW;
            _beamGlow.startWidth = baseW * (2.6f + 0.45f * pulse);
            _beamGlow.endWidth = baseW * (2.6f + 0.45f * pulse);
        }

        public void RecomputeBeamChain(bool allowSolveTrigger)
        {
            EnsureBeamRenderers();
            if (emitterTransform == null || mirrors.Count == 0) return;

            List<Vector3> pts = new List<Vector3>(8);
            Vector3 emitterPos = emitterTransform.position + new Vector3(0.35f, 0.35f, 0f);
            pts.Add(emitterPos);

            for (int i = 0; i < mirrors.Count; i++)
            {
                if (mirrors[i] != null) mirrors[i].SetReceivingLight(false);
            }

            bool chainAlive = true;
            for (int i = 0; i < mirrors.Count; i++)
            {
                Ch4StoneMirrorInteractable m = mirrors[i];
                if (m == null) { chainAlive = false; break; }

                m.SetReceivingLight(true);
                Vector3 anchor = m.GetBeamAnchorPosition();
                pts.Add(anchor);

                if (m.CurrentDirection == m.RequiredDirection)
                {
                    if (i == mirrors.Count - 1)
                    {
                        Vector3 receptorPos = sealReceptorTransform != null
                            ? sealReceptorTransform.position
                            : (anchor + (Vector3)m.GetFacingVector() * 2.6f);
                        pts.Add(receptorPos);
                    }
                }
                else
                {
                    Vector3 stubEnd = anchor + (Vector3)m.GetFacingVector() * 1.65f;
                    pts.Add(stubEnd);
                    chainAlive = false;
                    break;
                }
            }

            ApplyBeamPoints(pts, chainAlive);

            if (chainAlive && !_isSolved && allowSolveTrigger)
            {
                SolveMirrorCorridor();
            }
        }

        private void SolveMirrorCorridor()
        {
            _isSolved = true;
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter4StateManager.FlagCh4MirrorCorridorSolved, true);
            }
            ApplySealGateState(true);
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            if (JuiceEffectsManager.Instance != null)
            {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.22f, 0.20f);
            }
            GameEventBus.RaiseToastRequested("Hành Lang Gương đã khai mở! Lối vào Bãi Trống Cây Ánh Trăng Hóa Đá đã thông.");
        }

        private void ApplySealGateState(bool justSolved)
        {
            if (sealGateCollider != null)
            {
                sealGateCollider.enabled = !_isSolved;
            }
            if (sealGateRenderer != null)
            {
                YSortRenderer ySort = sealGateRenderer.GetComponent<YSortRenderer>();
                if (_isSolved)
                {
                    if (ySort != null) ySort.enabled = false;
                    sealGateRenderer.enabled = false;
                }
                else
                {
                    if (ySort != null) ySort.enabled = true;
                    sealGateRenderer.enabled = true;
                    if (sealLockedSprite != null) sealGateRenderer.sprite = sealLockedSprite;
                    sealGateRenderer.color = Color.white;
                    sealGateRenderer.sortingLayerName = "WorldObjects";
                }

                MoonpetalPointLight2D lightComp = sealGateRenderer.GetComponentInChildren<MoonpetalPointLight2D>(true);
                if (lightComp != null)
                {
                    lightComp.gameObject.SetActive(!_isSolved);
                }
            }
        }

        private void ApplyBeamPoints(List<Vector3> pts, bool solvedBeam)
        {
            if (_beamCore == null || _beamGlow == null) return;
            _beamCore.positionCount = pts.Count;
            _beamGlow.positionCount = pts.Count;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector3 p = new Vector3(pts[i].x, pts[i].y, 0f);
                _beamCore.SetPosition(i, p);
                _beamGlow.SetPosition(i, p);
            }

            Color coreCol = solvedBeam ? new Color(1.0f, 0.96f, 0.78f, 0.98f) : new Color(0.84f, 0.97f, 1.0f, 0.95f);
            Color glowCol = solvedBeam ? new Color(0.96f, 0.84f, 0.45f, 0.48f) : new Color(0.45f, 0.84f, 0.98f, 0.42f);
            _beamCore.startColor = coreCol;
            _beamCore.endColor = coreCol;
            _beamGlow.startColor = glowCol;
            _beamGlow.endColor = glowCol;
        }

        private void EnsureBeamRenderers()
        {
            if (_beamCore != null && _beamGlow != null) return;

            Shader fallbackShader = Shader.Find("Sprites/Default");
            Material mat = beamMaterial != null ? beamMaterial : (fallbackShader != null ? new Material(fallbackShader) : null);

            GameObject glowGo = new GameObject("MoonlightBeam_Glow");
            glowGo.transform.SetParent(transform, false);
            _beamGlow = glowGo.AddComponent<LineRenderer>();
            ConfigureLineRenderer(_beamGlow, mat, 0.42f, 5);

            GameObject coreGo = new GameObject("MoonlightBeam_Core");
            coreGo.transform.SetParent(transform, false);
            _beamCore = coreGo.AddComponent<LineRenderer>();
            ConfigureLineRenderer(_beamCore, mat, 0.14f, 6);
        }

        private static void ConfigureLineRenderer(LineRenderer lr, Material mat, float width, int sortOrder)
        {
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.startWidth = width;
            lr.endWidth = width;
            lr.sortingLayerName = "FogOverlay";
            lr.sortingOrder = sortOrder;
            if (mat != null) lr.sharedMaterial = mat;
        }
    }
}
