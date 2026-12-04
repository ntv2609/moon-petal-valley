using UnityEngine;

namespace MoonpetalValley.Lighting
{
    public enum PointLightActivationMode
    {
        DuskToNight,
        AlwaysOn,
        NightOnly,
        ExternalDriven
    }

    public enum PointLightPreset
    {
        WarmLantern,
        ForgeFire,
        CampFire,
        CauldronBrewCyan,
        HouseWindow,
        TentLantern,
        StallLantern,
        LumiSpirit,
        GlowingMushroom,
        PetrifiedCrystal,
        ShrineLantern,
        PortalLantern
    }

    /// <summary>
    /// Realistic multi-layer 2D point light (Hot Core + Wide Soft Halo + Optional Ground Bounce Pool).
    /// Renders on FogOverlay (order 4-10) using Additive Light Shader so it genuinely punches warm/magical
    /// light straight through the Multiplicative Ambient night pass.
    /// </summary>
    public class MoonpetalPointLight2D : MonoBehaviour
    {
        [Header("Light Configuration")]
        [SerializeField] private PointLightPreset preset = PointLightPreset.WarmLantern;
        [SerializeField] private PointLightActivationMode activationMode = PointLightActivationMode.DuskToNight;
        [SerializeField] private Vector2 localOffset = Vector2.zero;
        [SerializeField] private Color outerColor = new Color(1.0f, 0.68f, 0.28f, 1.0f);
        [SerializeField] private Color coreColor = new Color(1.0f, 0.96f, 0.82f, 1.0f);
        [SerializeField] private float radius = 3.2f;
        [SerializeField] private float dayIntensity = 0.14f;
        [SerializeField] private float nightIntensity = 0.82f;
        [SerializeField] private float falloffPower = 2.15f;
        [SerializeField] private float coreBoost = 0.55f;

        [Header("Ground Bounce Pool")]
        [SerializeField] private bool enableGroundPool = true;
        [SerializeField] private Vector2 groundPoolOffset = new Vector2(0f, -0.55f);
        [SerializeField] private Vector2 groundPoolScale = new Vector2(2.6f, 1.35f);
        [SerializeField] private float groundPoolStrength = 0.42f;

        [Header("Organic Flicker")]
        [SerializeField] private float flickerSpeed = 4.5f;
        [SerializeField] private float flickerAmount = 0.08f;
        [SerializeField] private float radiusPulseAmount = 0.04f;

        [Header("Visibility Binding")]
        [SerializeField] private SpriteRenderer visibilityOwner;
        [SerializeField] private Material sharedLightMaterial;

        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropCoreColor = Shader.PropertyToID("_CoreColor");
        private static readonly int PropIntensity = Shader.PropertyToID("_Intensity");
        private static readonly int PropFalloffPower = Shader.PropertyToID("_FalloffPower");
        private static readonly int PropCoreBoost = Shader.PropertyToID("_CoreBoost");
        private static readonly int PropAspectY = Shader.PropertyToID("_AspectY");

        private static Mesh _sharedQuadMesh;
        private static Material _fallbackLightMat;

        private Transform _mainLightTr;
        private MeshRenderer _mainLightMr;
        private Transform _groundPoolTr;
        private MeshRenderer _groundPoolMr;

        private MaterialPropertyBlock _mainMpb;
        private MaterialPropertyBlock _poolMpb;

        private float _phaseSeed;
        private float _staggerThreshold;
        private float _currentIntensity;
        private float _externalFactor = 1f;

        public PointLightPreset Preset => preset;
        public PointLightActivationMode ActivationMode => activationMode;

        public void SetExternalIntensity(float normalized01)
        {
            _externalFactor = Mathf.Clamp01(normalized01);
        }

        public void ApplyPreset(PointLightPreset targetPreset, Vector2 offset, float customRadius = -1f, SpriteRenderer owner = null, Material mat = null)
        {
            preset = targetPreset;
            localOffset = offset;
            if (owner != null) visibilityOwner = owner;
            if (mat != null) sharedLightMaterial = mat;

            switch (targetPreset)
            {
                case PointLightPreset.WarmLantern:
                    activationMode = PointLightActivationMode.DuskToNight;
                    outerColor = new Color(1.00f, 0.66f, 0.24f, 1f);
                    coreColor = new Color(1.00f, 0.90f, 0.62f, 1f);
                    radius = 3.2f;
                    dayIntensity = 0.02f;
                    nightIntensity = 0.44f;
                    falloffPower = 2.65f;
                    coreBoost = 0.22f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.78f);
                    groundPoolScale = new Vector2(3.2f, 1.55f);
                    groundPoolStrength = 0.46f;
                    flickerSpeed = 4.0f;
                    flickerAmount = 0.05f;
                    radiusPulseAmount = 0.025f;
                    break;

                case PointLightPreset.ForgeFire:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(1.00f, 0.44f, 0.12f, 1f);
                    coreColor = new Color(1.00f, 0.82f, 0.44f, 1f);
                    radius = 3.9f;
                    dayIntensity = 0.16f;
                    nightIntensity = 0.54f;
                    falloffPower = 2.55f;
                    coreBoost = 0.28f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.55f);
                    groundPoolScale = new Vector2(4.0f, 2.0f);
                    groundPoolStrength = 0.50f;
                    flickerSpeed = 8.8f;
                    flickerAmount = 0.12f;
                    radiusPulseAmount = 0.05f;
                    break;

                case PointLightPreset.CampFire:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(1.00f, 0.48f, 0.14f, 1f);
                    coreColor = new Color(1.00f, 0.84f, 0.48f, 1f);
                    radius = 3.8f;
                    dayIntensity = 0.15f;
                    nightIntensity = 0.48f;
                    falloffPower = 2.60f;
                    coreBoost = 0.24f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.22f);
                    groundPoolScale = new Vector2(3.6f, 1.85f);
                    groundPoolStrength = 0.44f;
                    flickerSpeed = 8.2f;
                    flickerAmount = 0.11f;
                    radiusPulseAmount = 0.045f;
                    break;

                case PointLightPreset.CauldronBrewCyan:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(0.20f, 0.86f, 0.82f, 1f);
                    coreColor = new Color(0.68f, 0.96f, 0.94f, 1f);
                    radius = 2.8f;
                    dayIntensity = 0.12f;
                    nightIntensity = 0.36f;
                    falloffPower = 2.75f;
                    coreBoost = 0.18f;
                    enableGroundPool = false;
                    groundPoolOffset = new Vector2(0f, -0.45f);
                    groundPoolScale = new Vector2(2.4f, 1.25f);
                    groundPoolStrength = 0.25f;
                    flickerSpeed = 3.0f;
                    flickerAmount = 0.08f;
                    radiusPulseAmount = 0.04f;
                    break;

                case PointLightPreset.HouseWindow:
                    activationMode = PointLightActivationMode.DuskToNight;
                    outerColor = new Color(1.00f, 0.70f, 0.28f, 1f);
                    coreColor = new Color(1.00f, 0.90f, 0.62f, 1f);
                    radius = 2.6f;
                    dayIntensity = 0.0f;
                    nightIntensity = 0.38f;
                    falloffPower = 2.75f;
                    coreBoost = 0.18f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.88f);
                    groundPoolScale = new Vector2(3.0f, 1.35f);
                    groundPoolStrength = 0.42f;
                    flickerSpeed = 2.2f;
                    flickerAmount = 0.025f;
                    radiusPulseAmount = 0.01f;
                    break;

                case PointLightPreset.TentLantern:
                    activationMode = PointLightActivationMode.DuskToNight;
                    outerColor = new Color(1.00f, 0.66f, 0.24f, 1f);
                    coreColor = new Color(1.00f, 0.88f, 0.58f, 1f);
                    radius = 2.8f;
                    dayIntensity = 0.02f;
                    nightIntensity = 0.40f;
                    falloffPower = 2.70f;
                    coreBoost = 0.18f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.58f);
                    groundPoolScale = new Vector2(2.9f, 1.45f);
                    groundPoolStrength = 0.44f;
                    flickerSpeed = 3.6f;
                    flickerAmount = 0.05f;
                    radiusPulseAmount = 0.02f;
                    break;

                case PointLightPreset.StallLantern:
                    activationMode = PointLightActivationMode.DuskToNight;
                    outerColor = new Color(1.00f, 0.68f, 0.26f, 1f);
                    coreColor = new Color(1.00f, 0.90f, 0.62f, 1f);
                    radius = 3.0f;
                    dayIntensity = 0.02f;
                    nightIntensity = 0.40f;
                    falloffPower = 2.65f;
                    coreBoost = 0.18f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.72f);
                    groundPoolScale = new Vector2(3.0f, 1.45f);
                    groundPoolStrength = 0.40f;
                    flickerSpeed = 3.8f;
                    flickerAmount = 0.04f;
                    radiusPulseAmount = 0.02f;
                    break;

                case PointLightPreset.LumiSpirit:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(0.38f, 0.86f, 0.98f, 1f);
                    coreColor = new Color(0.80f, 0.96f, 1.00f, 1f);
                    radius = 3.6f;
                    dayIntensity = 0.12f;
                    nightIntensity = 0.46f;
                    falloffPower = 2.60f;
                    coreBoost = 0.22f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.48f);
                    groundPoolScale = new Vector2(2.6f, 1.35f);
                    groundPoolStrength = 0.36f;
                    flickerSpeed = 2.6f;
                    flickerAmount = 0.06f;
                    radiusPulseAmount = 0.04f;
                    break;

                case PointLightPreset.GlowingMushroom:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(0.28f, 0.88f, 0.78f, 1f);
                    coreColor = new Color(0.72f, 0.96f, 0.92f, 1f);
                    radius = 2.2f;
                    dayIntensity = 0.10f;
                    nightIntensity = 0.38f;
                    falloffPower = 2.75f;
                    coreBoost = 0.20f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.16f);
                    groundPoolScale = new Vector2(2.0f, 1.05f);
                    groundPoolStrength = 0.36f;
                    flickerSpeed = 2.0f;
                    flickerAmount = 0.08f;
                    radiusPulseAmount = 0.035f;
                    break;

                case PointLightPreset.PetrifiedCrystal:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(0.42f, 0.84f, 0.98f, 1f);
                    coreColor = new Color(0.82f, 0.96f, 1.00f, 1f);
                    radius = 4.6f;
                    dayIntensity = 0.14f;
                    nightIntensity = 0.52f;
                    falloffPower = 2.55f;
                    coreBoost = 0.24f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -1.10f);
                    groundPoolScale = new Vector2(4.2f, 2.0f);
                    groundPoolStrength = 0.42f;
                    flickerSpeed = 1.8f;
                    flickerAmount = 0.07f;
                    radiusPulseAmount = 0.04f;
                    break;

                case PointLightPreset.ShrineLantern:
                    activationMode = PointLightActivationMode.AlwaysOn;
                    outerColor = new Color(0.56f, 0.88f, 0.98f, 1f);
                    coreColor = new Color(0.86f, 0.96f, 1.00f, 1f);
                    radius = 3.8f;
                    dayIntensity = 0.12f;
                    nightIntensity = 0.48f;
                    falloffPower = 2.60f;
                    coreBoost = 0.22f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.60f);
                    groundPoolScale = new Vector2(3.4f, 1.70f);
                    groundPoolStrength = 0.40f;
                    flickerSpeed = 2.4f;
                    flickerAmount = 0.06f;
                    radiusPulseAmount = 0.03f;
                    break;

                case PointLightPreset.PortalLantern:
                    activationMode = PointLightActivationMode.DuskToNight;
                    outerColor = new Color(1.00f, 0.70f, 0.28f, 1f);
                    coreColor = new Color(1.00f, 0.90f, 0.64f, 1f);
                    radius = 2.4f;
                    dayIntensity = 0.02f;
                    nightIntensity = 0.38f;
                    falloffPower = 2.75f;
                    coreBoost = 0.18f;
                    enableGroundPool = true;
                    groundPoolOffset = new Vector2(0f, -0.52f);
                    groundPoolScale = new Vector2(2.2f, 1.15f);
                    groundPoolStrength = 0.40f;
                    flickerSpeed = 4.2f;
                    flickerAmount = 0.05f;
                    radiusPulseAmount = 0.02f;
                    break;
            }

            if (customRadius > 0.1f)
                radius = customRadius;
        }

        private void Awake()
        {
            Vector3 p = transform.position;
            float hash = Mathf.Abs(Mathf.Sin(p.x * 12.9898f + p.y * 78.233f) * 43758.5453f);
            _phaseSeed = (hash - Mathf.Floor(hash)) * 62.83f;
            _staggerThreshold = (hash - Mathf.Floor(hash)) * 0.22f;

            if (visibilityOwner == null)
                visibilityOwner = GetComponent<SpriteRenderer>();

            EnsureLightNodes();
        }

        private void EnsureLightNodes()
        {
            if (_sharedQuadMesh == null)
            {
                _sharedQuadMesh = new Mesh();
                _sharedQuadMesh.name = "Moonpetal_PointLightQuad";
                _sharedQuadMesh.vertices = new Vector3[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3( 0.5f, -0.5f, 0f),
                    new Vector3(-0.5f,  0.5f, 0f),
                    new Vector3( 0.5f,  0.5f, 0f)
                };
                _sharedQuadMesh.uv = new Vector2[]
                {
                    new Vector2(0f, 0f),
                    new Vector2(1f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(1f, 1f)
                };
                _sharedQuadMesh.triangles = new int[] { 0, 2, 1, 2, 3, 1 };
                _sharedQuadMesh.RecalculateBounds();
            }

            Material mat = sharedLightMaterial;
            if (mat == null)
            {
                if (_fallbackLightMat == null)
                {
                    Shader s = Shader.Find("Moonpetal/AdditiveLight");
                    if (s != null)
                    {
                        _fallbackLightMat = new Material(s);
                        _fallbackLightMat.name = "Runtime_MoonpetalAdditiveLight";
                    }
                }
                mat = _fallbackLightMat;
            }

            string nodeKey = "MP_Light_" + preset.ToString();
            Transform existingMain = transform.Find(nodeKey);
            GameObject mainGo = existingMain != null ? existingMain.gameObject : new GameObject(nodeKey);
            mainGo.transform.SetParent(transform, false);
            _mainLightTr = mainGo.transform;
            _mainLightMr = EnsureQuadRenderer(mainGo, mat, "FogOverlay", 8);

            if (enableGroundPool)
            {
                string poolKey = "MP_LightPool_" + preset.ToString();
                Transform existingPool = transform.Find(poolKey);
                GameObject poolGo = existingPool != null ? existingPool.gameObject : new GameObject(poolKey);
                poolGo.transform.SetParent(transform, false);
                _groundPoolTr = poolGo.transform;
                _groundPoolMr = EnsureQuadRenderer(poolGo, mat, "FogOverlay", 4);
            }

            if (_mainMpb == null) _mainMpb = new MaterialPropertyBlock();
            if (_poolMpb == null) _poolMpb = new MaterialPropertyBlock();
        }

        private static MeshRenderer EnsureQuadRenderer(GameObject go, Material mat, string sortingLayer, int sortingOrder)
        {
            MeshFilter mf = go.GetComponent<MeshFilter>();
            if (mf == null) mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _sharedQuadMesh;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (mat != null) mr.sharedMaterial = mat;
            mr.sortingLayerName = sortingLayer;
            mr.sortingOrder = sortingOrder;
            return mr;
        }

        private void LateUpdate()
        {
            if (_mainLightMr == null) EnsureLightNodes();
            if (_mainLightMr == null) return;

            bool ownerVisible = true;
            if (visibilityOwner != null)
                ownerVisible = visibilityOwner.enabled && visibilityOwner.gameObject.activeInHierarchy && visibilityOwner.color.a > 0.05f;

            if (!ownerVisible)
            {
                if (_mainLightMr.enabled) _mainLightMr.enabled = false;
                if (_groundPoolMr != null && _groundPoolMr.enabled) _groundPoolMr.enabled = false;
                return;
            }

            float nightFactor = MoonpetalLightingManager.Instance != null
                ? MoonpetalLightingManager.Instance.CurrentNightLightFactor
                : 0.25f;

            float targetIntensity = 0f;
            switch (activationMode)
            {
                case PointLightActivationMode.AlwaysOn:
                    targetIntensity = Mathf.Lerp(dayIntensity, nightIntensity, nightFactor);
                    break;
                case PointLightActivationMode.DuskToNight:
                {
                    float staggered = Mathf.Clamp01((nightFactor - _staggerThreshold) / Mathf.Max(0.15f, 1f - _staggerThreshold));
                    targetIntensity = Mathf.Lerp(dayIntensity, nightIntensity, staggered);
                    break;
                }
                case PointLightActivationMode.NightOnly:
                {
                    float staggered = Mathf.Clamp01((nightFactor - 0.35f - _staggerThreshold) / 0.45f);
                    targetIntensity = nightIntensity * staggered;
                    break;
                }
                case PointLightActivationMode.ExternalDriven:
                    targetIntensity = Mathf.Lerp(dayIntensity, nightIntensity, Mathf.Max(0.35f, nightFactor)) * _externalFactor;
                    break;
            }

            _currentIntensity = Mathf.Lerp(_currentIntensity, targetIntensity, Mathf.Clamp01(Time.deltaTime * 5.5f));
            bool active = _currentIntensity > 0.01f;

            _mainLightMr.enabled = active;
            if (_groundPoolMr != null) _groundPoolMr.enabled = active && enableGroundPool;
            if (!active) return;

            float t = Time.time * flickerSpeed + _phaseSeed;
            float wave = Mathf.Sin(t) * 0.62f + Mathf.Sin(t * 2.37f + 1.1f) * 0.38f;
            float glint = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * (flickerSpeed * 0.72f + 1.4f) + _phaseSeed * 1.3f), 2f);
            float nightShimmer = 1f + nightFactor * (0.28f + 0.16f * glint);
            float intensityMul = (1f + wave * flickerAmount) * nightShimmer;
            float radiusMul = (1f + wave * radiusPulseAmount) * (1f + nightFactor * (0.12f + 0.04f * glint));
            float boostedCore = coreBoost + nightFactor * (0.22f + 0.10f * glint);

            Vector3 pScale = transform.lossyScale;
            float invX = Mathf.Abs(pScale.x) > 0.001f ? 1f / Mathf.Abs(pScale.x) : 1f;
            float invY = Mathf.Abs(pScale.y) > 0.001f ? 1f / Mathf.Abs(pScale.y) : 1f;

            float finalRadius = radius * radiusMul;
            _mainLightTr.localPosition = new Vector3(localOffset.x, localOffset.y, 0f);
            _mainLightTr.localScale = new Vector3(finalRadius * invX, finalRadius * invY, 1f);

            _mainLightMr.GetPropertyBlock(_mainMpb);
            _mainMpb.SetColor(PropColor, outerColor);
            _mainMpb.SetColor(PropCoreColor, coreColor);
            _mainMpb.SetFloat(PropIntensity, _currentIntensity * intensityMul);
            _mainMpb.SetFloat(PropFalloffPower, Mathf.Max(1.85f, falloffPower - nightFactor * 0.25f));
            _mainMpb.SetFloat(PropCoreBoost, boostedCore);
            _mainMpb.SetFloat(PropAspectY, 1.0f);
            _mainLightMr.SetPropertyBlock(_mainMpb);

            if (enableGroundPool && _groundPoolMr != null && _groundPoolTr != null)
            {
                _groundPoolTr.localPosition = new Vector3(localOffset.x + groundPoolOffset.x, localOffset.y + groundPoolOffset.y, 0f);
                _groundPoolTr.localScale = new Vector3(groundPoolScale.x * radiusMul * invX, groundPoolScale.y * radiusMul * invY, 1f);

                _groundPoolMr.GetPropertyBlock(_poolMpb);
                _poolMpb.SetColor(PropColor, outerColor);
                _poolMpb.SetColor(PropCoreColor, outerColor);
                _poolMpb.SetFloat(PropIntensity, _currentIntensity * groundPoolStrength * intensityMul);
                _poolMpb.SetFloat(PropFalloffPower, 1.85f);
                _poolMpb.SetFloat(PropCoreBoost, 0.12f);
                _poolMpb.SetFloat(PropAspectY, 1.0f);
                _groundPoolMr.SetPropertyBlock(_poolMpb);
            }
        }
    }
}
