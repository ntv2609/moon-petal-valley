using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Lighting
{
    public enum BiomeLightingProfile
    {
        Village,
        Riverbank,
        WestSwamp,
        NorthForest,
        MainMenu
    }

    /// <summary>
    /// Master 2D Lighting & Sun-Driven Shadow Controller for Moonpetal Valley.
    /// Replaces flat alpha UI tinting with true Multiplicative Ambient Grading,
    /// directional Sunbeams, and global Sun-Driven Silhouette Cast Shadow uniforms.
    /// </summary>
    [DisallowMultipleComponent]
    public class MoonpetalLightingManager : MonoBehaviour
    {
        public static MoonpetalLightingManager Instance { get; private set; }

        [Header("Shader Materials (Auto-Assigned by AutoBuilder)")]
        [SerializeField] private Material ambientMultiplyMaterial;
        [SerializeField] private Material sunbeamMaterial;

        [Header("Smoothing")]
        [SerializeField] private float blendSpeed = 3.5f;

        private static readonly int PropShadowShearX = Shader.PropertyToID("_MoonpetalShadowShearX");
        private static readonly int PropShadowScaleY = Shader.PropertyToID("_MoonpetalShadowScaleY");
        private static readonly int PropShadowAlpha = Shader.PropertyToID("_MoonpetalShadowAlpha");
        private static readonly int PropShadowColor = Shader.PropertyToID("_MoonpetalShadowColor");

        private static readonly int PropTopColor = Shader.PropertyToID("_TopColor");
        private static readonly int PropBottomColor = Shader.PropertyToID("_BottomColor");
        private static readonly int PropSunBiasColor = Shader.PropertyToID("_SunBiasColor");
        private static readonly int PropSunCorner = Shader.PropertyToID("_SunCorner");
        private static readonly int PropVignetteStrength = Shader.PropertyToID("_VignetteStrength");

        private static readonly int PropBeamColor = Shader.PropertyToID("_BeamColor");
        private static readonly int PropBeamIntensity = Shader.PropertyToID("_BeamIntensity");
        private static readonly int PropBeamSlope = Shader.PropertyToID("_BeamSlope");

        private Transform _ambientQuadTransform;
        private MeshRenderer _ambientRenderer;
        private Material _runtimeAmbientMat;

        private Transform _sunbeamQuadTransform;
        private MeshRenderer _sunbeamRenderer;
        private Material _runtimeSunbeamMat;

        private Camera _cachedCam;
        private BiomeLightingProfile _currentBiome = BiomeLightingProfile.Village;

        private Color _curTopColor = Color.white;
        private Color _curBottomColor = Color.white;
        private Color _curSunBias = Color.white;
        private Vector4 _curSunCorner = new Vector4(0.15f, 0.92f, 0.25f, 0f);
        private float _curVignette = 0.08f;

        private Color _curBeamColor = new Color(1f, 0.90f, 0.68f, 1f);
        private float _curBeamIntensity = 0f;
        private float _curBeamSlope = 0.55f;

        private float _curShadowShearX = 0.35f;
        private float _curShadowScaleY = 0.25f;
        private float _curShadowAlpha = 0.34f;
        private Color _curShadowColor = new Color(0.08f, 0.09f, 0.17f, 1f);
        private float _curContactAOAlpha = 0.38f;
        private float _curNightLightFactor = 0f;

        private float _lastLumiCheckTime = -10f;
        private LumiCompanionController _cachedLumi;

        public BiomeLightingProfile CurrentBiome => _currentBiome;
        public float CurrentNightLightFactor => _curNightLightFactor;
        public float CurrentContactAOAlpha => _curContactAOAlpha;
        public float CurrentShadowShearX => _curShadowShearX;
        public float CurrentShadowScaleY => _curShadowScaleY;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureOverlaysBuilt();
            DetectBiome(SceneManager.GetActiveScene().name);
            EvaluateAndApplyImmediate();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_runtimeAmbientMat != null) Destroy(_runtimeAmbientMat);
            if (_runtimeSunbeamMat != null) Destroy(_runtimeSunbeamMat);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _cachedCam = null;
            _cachedLumi = null;
            DetectBiome(scene.name);
            EnsureOverlaysBuilt();
            EvaluateAndApplyImmediate();
        }

        private void DetectBiome(string sceneName)
        {
            if (sceneName == "WestSwamp_Chapter2")
                _currentBiome = BiomeLightingProfile.WestSwamp;
            else if (sceneName == "NorthForest_Chapter4")
                _currentBiome = BiomeLightingProfile.NorthForest;
            else if (sceneName == "Riverbank_Chapter2")
                _currentBiome = BiomeLightingProfile.Riverbank;
            else if (sceneName == "MainMenu" || sceneName == "Bootstrap")
                _currentBiome = BiomeLightingProfile.MainMenu;
            else
                _currentBiome = BiomeLightingProfile.Village;
        }

        private void EnsureOverlaysBuilt()
        {
            if (_runtimeAmbientMat == null)
            {
                Shader ambShader = ambientMultiplyMaterial != null
                    ? ambientMultiplyMaterial.shader
                    : Shader.Find("Moonpetal/MultiplyAmbient");
                if (ambShader != null)
                {
                    _runtimeAmbientMat = new Material(ambShader);
                    _runtimeAmbientMat.name = "Runtime_MoonpetalAmbientMultiply";
                }
            }

            if (_runtimeSunbeamMat == null)
            {
                Shader beamShader = sunbeamMaterial != null
                    ? sunbeamMaterial.shader
                    : Shader.Find("Moonpetal/Sunbeam");
                if (beamShader != null)
                {
                    _runtimeSunbeamMat = new Material(beamShader);
                    _runtimeSunbeamMat.name = "Runtime_MoonpetalSunbeam";
                }
            }

            if (_ambientQuadTransform == null)
            {
                Transform existing = transform.Find("Moonpetal_AmbientMultiplyQuad");
                GameObject go = existing != null ? existing.gameObject : CreateFullscreenQuad("Moonpetal_AmbientMultiplyQuad");
                go.transform.SetParent(transform, false);
                _ambientQuadTransform = go.transform;
                _ambientRenderer = go.GetComponent<MeshRenderer>();
                if (_ambientRenderer != null)
                {
                    if (_runtimeAmbientMat != null) _ambientRenderer.sharedMaterial = _runtimeAmbientMat;
                    _ambientRenderer.sortingLayerName = "FogOverlay";
                    _ambientRenderer.sortingOrder = -50;
                }
            }

            if (_sunbeamQuadTransform == null)
            {
                Transform existing = transform.Find("Moonpetal_SunbeamQuad");
                GameObject go = existing != null ? existing.gameObject : CreateFullscreenQuad("Moonpetal_SunbeamQuad");
                go.transform.SetParent(transform, false);
                _sunbeamQuadTransform = go.transform;
                _sunbeamRenderer = go.GetComponent<MeshRenderer>();
                if (_sunbeamRenderer != null)
                {
                    if (_runtimeSunbeamMat != null) _sunbeamRenderer.sharedMaterial = _runtimeSunbeamMat;
                    _sunbeamRenderer.sortingLayerName = "FogOverlay";
                    _sunbeamRenderer.sortingOrder = -40;
                }
            }
        }

        private static GameObject CreateFullscreenQuad(string name)
        {
            GameObject go = new GameObject(name);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Mesh mesh = new Mesh();
            mesh.name = name + "_Mesh";
            mesh.vertices = new Vector3[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            mesh.uv = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;

            return go;
        }

        private float GetCurrentHour()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Time != null)
                return GameRoot.Instance.Time.CurrentHourFloat;
            return 10.5f;
        }

        private void EvaluateAndApplyImmediate()
        {
            float hour = GetCurrentHour();
            ComputeTargets(hour,
                out _curTopColor, out _curBottomColor, out _curSunBias, out _curSunCorner, out _curVignette,
                out _curBeamColor, out _curBeamIntensity, out _curBeamSlope,
                out _curShadowShearX, out _curShadowScaleY, out _curShadowAlpha, out _curShadowColor,
                out _curContactAOAlpha, out _curNightLightFactor);
            PushToShaders();
        }

        private void LateUpdate()
        {
            if (_currentBiome == BiomeLightingProfile.MainMenu)
            {
                if (_ambientRenderer != null) _ambientRenderer.enabled = false;
                if (_sunbeamRenderer != null) _sunbeamRenderer.enabled = false;
                return;
            }

            if (_ambientRenderer != null) _ambientRenderer.enabled = true;

            float hour = GetCurrentHour();
            ComputeTargets(hour,
                out Color tTop, out Color tBot, out Color tBias, out Vector4 tCorner, out float tVig,
                out Color tBeamCol, out float tBeamInt, out float tBeamSlope,
                out float tShear, out float tScaleY, out float tShAlpha, out Color tShCol,
                out float tAO, out float tNightFactor);

            float dt = Mathf.Clamp(Time.unscaledDeltaTime * blendSpeed, 0.01f, 1f);
            _curTopColor = Color.Lerp(_curTopColor, tTop, dt);
            _curBottomColor = Color.Lerp(_curBottomColor, tBot, dt);
            _curSunBias = Color.Lerp(_curSunBias, tBias, dt);
            _curSunCorner = Vector4.Lerp(_curSunCorner, tCorner, dt);
            _curVignette = Mathf.Lerp(_curVignette, tVig, dt);

            _curBeamColor = Color.Lerp(_curBeamColor, tBeamCol, dt);
            _curBeamIntensity = Mathf.Lerp(_curBeamIntensity, tBeamInt, dt);
            _curBeamSlope = Mathf.Lerp(_curBeamSlope, tBeamSlope, dt);

            _curShadowShearX = Mathf.Lerp(_curShadowShearX, tShear, dt);
            _curShadowScaleY = Mathf.Lerp(_curShadowScaleY, tScaleY, dt);
            _curShadowAlpha = Mathf.Lerp(_curShadowAlpha, tShAlpha, dt);
            _curShadowColor = Color.Lerp(_curShadowColor, tShCol, dt);
            _curContactAOAlpha = Mathf.Lerp(_curContactAOAlpha, tAO, dt);
            _curNightLightFactor = Mathf.Lerp(_curNightLightFactor, tNightFactor, dt);

            PushToShaders();
            AlignQuadsToCamera();
            SyncLumiHalo(hour);
        }

        private void ComputeTargets(
            float hour,
            out Color topCol, out Color botCol, out Color sunBias, out Vector4 sunCorner, out float vignette,
            out Color beamCol, out float beamInt, out float beamSlope,
            out float shearX, out float scaleY, out float shadowAlpha, out Color shadowCol,
            out float contactAO, out float nightLightFactor)
        {
            Color dawnTop = new Color(1.00f, 0.92f, 0.80f, 1f);
            Color dawnBot = new Color(0.86f, 0.85f, 0.92f, 1f);

            Color noonTop = new Color(1.00f, 0.99f, 0.96f, 1f);
            Color noonBot = new Color(0.96f, 0.97f, 0.99f, 1f);

            Color goldenTop = new Color(1.00f, 0.78f, 0.56f, 1f);
            Color goldenBot = new Color(0.74f, 0.62f, 0.72f, 1f);

            Color duskTop = new Color(0.72f, 0.50f, 0.62f, 1f);
            Color duskBot = new Color(0.42f, 0.40f, 0.60f, 1f);

            Color nightTop = new Color(0.46f, 0.56f, 0.78f, 1f);
            Color nightBot = new Color(0.35f, 0.44f, 0.66f, 1f);

            if (hour < 10.5f)
            {
                float t = Mathf.InverseLerp(6.0f, 10.5f, hour);
                topCol = Color.Lerp(dawnTop, noonTop, t);
                botCol = Color.Lerp(dawnBot, noonBot, t);
                sunBias = new Color(1.05f, 0.96f, 0.82f, 1f);
                sunCorner = new Vector4(Mathf.Lerp(0.08f, 0.35f, t), 0.94f, Mathf.Lerp(0.30f, 0.10f, t), 0f);
                vignette = Mathf.Lerp(0.11f, 0.05f, t);

                float beamFade = Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(6.0f, 10.2f, hour)) * Mathf.PI);
                beamCol = new Color(1.00f, 0.93f, 0.72f, 1f);
                beamInt = beamFade * 0.075f;
                beamSlope = 0.58f;

                shearX = Mathf.Lerp(-0.62f, -0.06f, t);
                scaleY = Mathf.Lerp(0.34f, 0.20f, t);
                shadowAlpha = Mathf.Lerp(0.32f, 0.38f, t);
                shadowCol = Color.Lerp(new Color(0.10f, 0.11f, 0.22f, 1f), new Color(0.08f, 0.09f, 0.16f, 1f), t);
                contactAO = 0.38f;
                nightLightFactor = 0f;
            }
            else if (hour < 15.5f)
            {
                float t = Mathf.InverseLerp(10.5f, 15.5f, hour);
                topCol = noonTop;
                botCol = noonBot;
                sunBias = new Color(1.02f, 1.00f, 0.95f, 1f);
                sunCorner = new Vector4(Mathf.Lerp(0.35f, 0.65f, t), 0.96f, 0.08f, 0f);
                vignette = 0.05f;

                beamCol = new Color(1f, 0.95f, 0.80f, 1f);
                beamInt = 0f;
                beamSlope = 0.25f;

                shearX = Mathf.Lerp(-0.06f, 0.32f, t);
                scaleY = Mathf.Lerp(0.18f, 0.24f, t);
                shadowAlpha = 0.39f;
                shadowCol = new Color(0.07f, 0.09f, 0.16f, 1f);
                contactAO = 0.40f;
                nightLightFactor = 0f;
            }
            else if (hour < 18.0f)
            {
                float t = Mathf.InverseLerp(15.5f, 18.0f, hour);
                topCol = Color.Lerp(noonTop, goldenTop, t);
                botCol = Color.Lerp(noonBot, goldenBot, t);
                sunBias = new Color(1.08f, 0.84f, 0.60f, 1f);
                sunCorner = new Vector4(Mathf.Lerp(0.65f, 0.92f, t), Mathf.Lerp(0.92f, 0.72f, t), Mathf.Lerp(0.12f, 0.36f, t), 0f);
                vignette = Mathf.Lerp(0.05f, 0.14f, t);

                float beamFade = Mathf.Sin(t * Mathf.PI);
                beamCol = new Color(1.00f, 0.74f, 0.44f, 1f);
                beamInt = beamFade * 0.085f;
                beamSlope = -0.52f;

                shearX = Mathf.Lerp(0.32f, 0.82f, t);
                scaleY = Mathf.Lerp(0.24f, 0.38f, t);
                shadowAlpha = Mathf.Lerp(0.39f, 0.32f, t);
                shadowCol = Color.Lerp(new Color(0.07f, 0.09f, 0.16f, 1f), new Color(0.14f, 0.09f, 0.20f, 1f), t);
                contactAO = Mathf.Lerp(0.40f, 0.36f, t);
                nightLightFactor = Mathf.SmoothStep(0f, 0.45f, Mathf.InverseLerp(17.1f, 18.0f, hour));
            }
            else if (hour < 20.0f)
            {
                float t = Mathf.InverseLerp(18.0f, 20.0f, hour);
                topCol = t < 0.5f
                    ? Color.Lerp(goldenTop, duskTop, t * 2f)
                    : Color.Lerp(duskTop, nightTop, (t - 0.5f) * 2f);
                botCol = t < 0.5f
                    ? Color.Lerp(goldenBot, duskBot, t * 2f)
                    : Color.Lerp(duskBot, nightBot, (t - 0.5f) * 2f);
                sunBias = new Color(0.86f, 0.88f, 1.05f, 1f);
                sunCorner = new Vector4(0.85f, 0.88f, 0.15f, 0f);
                vignette = Mathf.Lerp(0.12f, 0.13f, t);

                beamCol = new Color(0.85f, 0.65f, 0.82f, 1f);
                beamInt = 0f;
                beamSlope = -0.52f;

                shearX = Mathf.Lerp(0.82f, 0.38f, t);
                scaleY = Mathf.Lerp(0.38f, 0.26f, t);
                shadowAlpha = Mathf.Lerp(0.32f, 0.19f, t);
                shadowCol = Color.Lerp(new Color(0.14f, 0.09f, 0.20f, 1f), new Color(0.05f, 0.07f, 0.16f, 1f), t);
                contactAO = Mathf.Lerp(0.36f, 0.30f, t);
                nightLightFactor = Mathf.SmoothStep(0.45f, 1.0f, t);
            }
            else
            {
                topCol = nightTop;
                botCol = nightBot;
                sunBias = new Color(0.82f, 0.92f, 1.08f, 1f);
                sunCorner = new Vector4(0.22f, 0.90f, 0.14f, 0f);
                vignette = 0.13f;

                beamCol = new Color(0.65f, 0.80f, 1.0f, 1f);
                beamInt = 0f;
                beamSlope = 0.45f;

                shearX = 0.38f;
                scaleY = 0.26f;
                shadowAlpha = 0.19f;
                shadowCol = new Color(0.05f, 0.07f, 0.16f, 1f);
                contactAO = 0.30f;
                nightLightFactor = 1.0f;
            }

            if (_currentBiome == BiomeLightingProfile.Riverbank)
            {
                topCol = Color.Lerp(topCol, topCol * new Color(0.98f, 1.00f, 1.03f, 1f), 0.5f);
            }
            else if (_currentBiome == BiomeLightingProfile.WestSwamp)
            {
                float nightT = Mathf.InverseLerp(17.5f, 20.0f, hour);
                topCol = Color.Lerp(new Color(0.76f, 0.88f, 0.86f, 1f), new Color(0.46f, 0.60f, 0.68f, 1f), nightT);
                botCol = Color.Lerp(new Color(0.66f, 0.80f, 0.80f, 1f), new Color(0.36f, 0.50f, 0.60f, 1f), nightT);
                vignette = Mathf.Lerp(0.14f, 0.18f, nightT);
                beamInt *= 0.35f;
                shadowAlpha *= 0.68f;
                shadowCol = new Color(0.04f, 0.10f, 0.13f, 1f);
                contactAO = Mathf.Max(contactAO, 0.36f);
                nightLightFactor = Mathf.Max(nightLightFactor, 0.65f);
            }
            else if (_currentBiome == BiomeLightingProfile.NorthForest)
            {
                float nightT = Mathf.InverseLerp(17.5f, 20.0f, hour);
                topCol = Color.Lerp(new Color(0.84f, 0.92f, 0.96f, 1f), new Color(0.48f, 0.60f, 0.80f, 1f), nightT);
                botCol = Color.Lerp(new Color(0.74f, 0.84f, 0.90f, 1f), new Color(0.38f, 0.48f, 0.70f, 1f), nightT);
                vignette = Mathf.Lerp(0.10f, 0.12f, nightT);
                beamCol = new Color(0.84f, 0.95f, 1.00f, 1f);
                beamInt = Mathf.Max(beamInt * 0.8f, (1f - nightT) * 0.045f);
                shadowAlpha *= 0.78f;
                shadowCol = new Color(0.06f, 0.09f, 0.18f, 1f);
                contactAO = Mathf.Max(contactAO, 0.37f);
                nightLightFactor = Mathf.Max(nightLightFactor, 0.55f);
            }
        }

        private void PushToShaders()
        {
            Shader.SetGlobalFloat(PropShadowShearX, _curShadowShearX);
            Shader.SetGlobalFloat(PropShadowScaleY, _curShadowScaleY);
            Shader.SetGlobalFloat(PropShadowAlpha, _curShadowAlpha);
            Shader.SetGlobalColor(PropShadowColor, _curShadowColor);

            if (_runtimeAmbientMat != null)
            {
                _runtimeAmbientMat.SetColor(PropTopColor, _curTopColor);
                _runtimeAmbientMat.SetColor(PropBottomColor, _curBottomColor);
                _runtimeAmbientMat.SetColor(PropSunBiasColor, _curSunBias);
                _runtimeAmbientMat.SetVector(PropSunCorner, _curSunCorner);
                _runtimeAmbientMat.SetFloat(PropVignetteStrength, _curVignette);
            }

            if (_runtimeSunbeamMat != null)
            {
                _runtimeSunbeamMat.SetColor(PropBeamColor, _curBeamColor);
                _runtimeSunbeamMat.SetFloat(PropBeamIntensity, _curBeamIntensity);
                _runtimeSunbeamMat.SetFloat(PropBeamSlope, _curBeamSlope);
                if (_sunbeamRenderer != null)
                    _sunbeamRenderer.enabled = _curBeamIntensity > 0.002f;
            }
        }

        private void AlignQuadsToCamera()
        {
            if (_cachedCam == null || !_cachedCam.isActiveAndEnabled)
                _cachedCam = Camera.main;
            if (_cachedCam == null) return;

            float height = _cachedCam.orthographicSize * 2.08f;
            float width = height * _cachedCam.aspect * 1.04f;
            Vector3 pos = _cachedCam.transform.position;
            pos.z = 0f;

            if (_ambientQuadTransform != null)
            {
                _ambientQuadTransform.position = pos;
                _ambientQuadTransform.localScale = new Vector3(width, height, 1f);
            }

            if (_sunbeamQuadTransform != null)
            {
                _sunbeamQuadTransform.position = pos;
                _sunbeamQuadTransform.localScale = new Vector3(width, height, 1f);
            }
        }

        private void SyncLumiHalo(float hour)
        {
            if (Time.unscaledTime - _lastLumiCheckTime < 0.35f) return;
            _lastLumiCheckTime = Time.unscaledTime;

            if (_cachedLumi == null)
                _cachedLumi = Object.FindAnyObjectByType<LumiCompanionController>();
            if (_cachedLumi == null) return;

            bool upgraded = GameRoot.Instance != null && GameRoot.Instance.Flags != null &&
                            GameRoot.Instance.Flags.HasFlag("flag_nv1_completed");
            float scale = 1.0f;
            if (_currentBiome == BiomeLightingProfile.WestSwamp || _currentBiome == BiomeLightingProfile.NorthForest)
                scale = upgraded ? 2.6f : 2.1f;
            else if (hour >= 18f)
                scale = upgraded ? 3.0f : 2.1f;
            else if (hour >= 16.5f)
                scale = 1.35f;

            _cachedLumi.SetHaloRadiusScale(scale);
        }
    }
}
