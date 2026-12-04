using UnityEngine;

namespace MoonpetalValley.Lighting
{
    public enum ShadowCategory
    {
        Building,
        Tree,
        Stall,
        Tent,
        ForgeOrCauldron,
        Character,
        FloatingActor,
        Enemy,
        LargeProp,
        SmallProp,
        Fence,
        LanternPost,
        WaterBoat,
        LootDrop
    }

    /// <summary>
    /// Dual-layer grounded realistic shadow for every standing 2D object:
    /// 1. Contact AO Shadow: Soft multi-ring occlusion directly under the exact opaque base footprint.
    /// 2. Dynamic Silhouette Cast Shadow: Real-time sun-driven sheared projection of the owner's live sprite.
    /// </summary>
    [DisallowMultipleComponent]
    public class RealisticObjectShadow : MonoBehaviour
    {
        [Header("Shadow Profile")]
        [SerializeField] private ShadowCategory category = ShadowCategory.LargeProp;
        [SerializeField] private SpriteRenderer ownerRenderer;
        [SerializeField] private Material castShadowMaterial;

        [Header("Measured Footprint (Local Sprite Units)")]
        [SerializeField] private float footLocalY = -0.5f;
        [SerializeField] private float baseWidth = 1.0f;
        [SerializeField] private float spriteHeight = 1.0f;

        [Header("Tuning")]
        [SerializeField] private bool enableContactAO = true;
        [SerializeField] private bool enableCastShadow = true;
        [SerializeField] private float contactWidthMultiplier = 1.02f;
        [SerializeField] private float contactHeightMultiplier = 0.34f;
        [SerializeField] private float contactAlphaMultiplier = 1.0f;
        [SerializeField] private float contactOffsetY = 0.01f;
        [SerializeField] private float castAlphaMultiplier = 1.0f;
        [SerializeField] private float castShearMultiplier = 1.0f;

        [Header("Floating / Flying Actor Options")]
        [SerializeField] private bool isFloating = false;
        [SerializeField] private float floatingGroundOffsetY = -0.42f;
        [SerializeField] private Transform bobbingVisualTransform;

        private static readonly int PropFootY = Shader.PropertyToID("_FootY");
        private static readonly int PropSpriteHeight = Shader.PropertyToID("_SpriteHeight");
        private static readonly int PropFlipSign = Shader.PropertyToID("_FlipSign");
        private static readonly int PropLocalAlpha = Shader.PropertyToID("_LocalAlpha");
        private static readonly int PropMaxShearMultiplier = Shader.PropertyToID("_MaxShearMultiplier");

        private static Sprite _sharedSoftContactSprite;
        private static Material _fallbackCastMaterial;

        private Transform _contactTr;
        private SpriteRenderer _contactSr;
        private Transform _castTr;
        private SpriteRenderer _castSr;
        private MaterialPropertyBlock _castMpb;

        private Sprite _lastSyncedSprite;
        private bool _lastSyncedFlipX;
        private float _lastFlipSign = 999f;
        private float _baseBobY;
        private bool _hasBaseBobY;

        public ShadowCategory Category => category;

        public void Configure(
            ShadowCategory cat,
            SpriteRenderer owner,
            Material castMat,
            float measuredFootY,
            float measuredBaseWidth,
            float measuredSpriteHeight,
            Transform floatingVisual = null)
        {
            category = cat;
            ownerRenderer = owner;
            castShadowMaterial = castMat;
            footLocalY = measuredFootY;
            baseWidth = Mathf.Max(0.18f, measuredBaseWidth);
            spriteHeight = Mathf.Max(0.22f, measuredSpriteHeight);
            bobbingVisualTransform = floatingVisual;

            ApplyCategoryDefaults(cat);
        }

        private void ApplyCategoryDefaults(ShadowCategory cat)
        {
            isFloating = false;
            enableContactAO = true;
            enableCastShadow = true;
            contactOffsetY = 0.01f;

            switch (cat)
            {
                case ShadowCategory.Building:
                    contactWidthMultiplier = 1.04f;
                    contactHeightMultiplier = 0.24f;
                    contactAlphaMultiplier = 1.18f;
                    castAlphaMultiplier = 0.88f;
                    castShearMultiplier = 0.72f;
                    break;

                case ShadowCategory.Tree:
                    contactWidthMultiplier = 1.28f;
                    contactHeightMultiplier = 0.44f;
                    contactAlphaMultiplier = 1.08f;
                    castAlphaMultiplier = 1.02f;
                    castShearMultiplier = 1.00f;
                    break;

                case ShadowCategory.Stall:
                    contactWidthMultiplier = 1.04f;
                    contactHeightMultiplier = 0.28f;
                    contactAlphaMultiplier = 1.12f;
                    castAlphaMultiplier = 0.90f;
                    castShearMultiplier = 0.80f;
                    break;

                case ShadowCategory.Tent:
                    contactWidthMultiplier = 1.05f;
                    contactHeightMultiplier = 0.30f;
                    contactAlphaMultiplier = 1.10f;
                    castAlphaMultiplier = 0.92f;
                    castShearMultiplier = 0.85f;
                    break;

                case ShadowCategory.ForgeOrCauldron:
                    contactWidthMultiplier = 1.08f;
                    contactHeightMultiplier = 0.36f;
                    contactAlphaMultiplier = 1.12f;
                    castAlphaMultiplier = 0.88f;
                    castShearMultiplier = 0.88f;
                    break;

                case ShadowCategory.Character:
                    contactWidthMultiplier = 1.18f;
                    contactHeightMultiplier = 0.46f;
                    contactAlphaMultiplier = 1.05f;
                    castAlphaMultiplier = 0.96f;
                    castShearMultiplier = 0.95f;
                    break;

                case ShadowCategory.FloatingActor:
                    isFloating = true;
                    floatingGroundOffsetY = -0.46f;
                    contactWidthMultiplier = 0.92f;
                    contactHeightMultiplier = 0.44f;
                    contactAlphaMultiplier = 0.78f;
                    enableCastShadow = false;
                    break;

                case ShadowCategory.Enemy:
                    contactWidthMultiplier = 1.15f;
                    contactHeightMultiplier = 0.44f;
                    contactAlphaMultiplier = 1.06f;
                    castAlphaMultiplier = 0.94f;
                    castShearMultiplier = 0.92f;
                    break;

                case ShadowCategory.LargeProp:
                    contactWidthMultiplier = 1.06f;
                    contactHeightMultiplier = 0.34f;
                    contactAlphaMultiplier = 1.06f;
                    castAlphaMultiplier = 0.92f;
                    castShearMultiplier = 0.90f;
                    break;

                case ShadowCategory.SmallProp:
                    contactWidthMultiplier = 1.08f;
                    contactHeightMultiplier = 0.38f;
                    contactAlphaMultiplier = 0.98f;
                    castAlphaMultiplier = 0.84f;
                    castShearMultiplier = 0.82f;
                    break;

                case ShadowCategory.Fence:
                    contactWidthMultiplier = 1.04f;
                    contactHeightMultiplier = 0.28f;
                    contactAlphaMultiplier = 0.92f;
                    castAlphaMultiplier = 0.80f;
                    castShearMultiplier = 0.78f;
                    break;

                case ShadowCategory.LanternPost:
                    contactWidthMultiplier = 1.35f;
                    contactHeightMultiplier = 0.55f;
                    contactAlphaMultiplier = 1.00f;
                    castAlphaMultiplier = 0.92f;
                    castShearMultiplier = 1.00f;
                    break;

                case ShadowCategory.WaterBoat:
                    enableContactAO = true;
                    enableCastShadow = false;
                    contactWidthMultiplier = 1.06f;
                    contactHeightMultiplier = 0.38f;
                    contactAlphaMultiplier = 0.85f;
                    contactOffsetY = -0.04f;
                    break;

                case ShadowCategory.LootDrop:
                    contactWidthMultiplier = 1.05f;
                    contactHeightMultiplier = 0.44f;
                    contactAlphaMultiplier = 0.82f;
                    enableCastShadow = false;
                    break;
            }
        }

        private void Awake()
        {
            if (ownerRenderer == null)
                ownerRenderer = GetComponent<SpriteRenderer>();
            if (ownerRenderer == null)
                ownerRenderer = GetComponentInChildren<SpriteRenderer>();

            if (bobbingVisualTransform != null)
            {
                _baseBobY = bobbingVisualTransform.localPosition.y;
                _hasBaseBobY = true;
            }

            DisableLegacyDuplicates();
            EnsureShadowNodes();
            SyncCastProperties(true);
        }

        private void DisableLegacyDuplicates()
        {
            string[] legacyNames = { "GroundShadow", "Shadow", "TreeShadow", "OvalShadow" };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                Transform legacy = transform.Find(legacyNames[i]);
                if (legacy != null)
                {
                    SpriteRenderer sr = legacy.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.enabled = false;
                }
            }
        }

        private void EnsureShadowNodes()
        {
            Transform parentForShadows = ownerRenderer != null ? ownerRenderer.transform : transform;

            if (enableContactAO && _contactSr == null)
            {
                Transform existing = parentForShadows.Find("MP_ContactAO");
                GameObject go = existing != null ? existing.gameObject : new GameObject("MP_ContactAO");
                go.transform.SetParent(parentForShadows, false);
                _contactTr = go.transform;
                _contactSr = go.GetComponent<SpriteRenderer>();
                if (_contactSr == null) _contactSr = go.AddComponent<SpriteRenderer>();
                _contactSr.sprite = GetOrCreateSoftContactSprite();
                _contactSr.sortingLayerName = "Shadows";
                _contactSr.sortingOrder = category == ShadowCategory.WaterBoat ? 0 : 1;
            }

            if (enableCastShadow && _castSr == null)
            {
                Transform existing = parentForShadows.Find("MP_CastShadow");
                GameObject go = existing != null ? existing.gameObject : new GameObject("MP_CastShadow");
                go.transform.SetParent(parentForShadows, false);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                _castTr = go.transform;
                _castSr = go.GetComponent<SpriteRenderer>();
                if (_castSr == null) _castSr = go.AddComponent<SpriteRenderer>();

                Material mat = castShadowMaterial;
                if (mat == null)
                {
                    if (_fallbackCastMaterial == null)
                    {
                        Shader s = Shader.Find("Moonpetal/DynamicCastShadow");
                        if (s != null)
                        {
                            _fallbackCastMaterial = new Material(s);
                            _fallbackCastMaterial.name = "Runtime_MoonpetalCastShadow";
                        }
                    }
                    mat = _fallbackCastMaterial;
                }

                if (mat != null) _castSr.sharedMaterial = mat;
                _castSr.sortingLayerName = "Shadows";
                _castSr.sortingOrder = 2;
                _castSr.color = Color.white;
            }

            if (_castMpb == null) _castMpb = new MaterialPropertyBlock();
            UpdateContactTransform(0f);
        }

        private void UpdateContactTransform(float extraFloatHeight)
        {
            if (_contactTr == null) return;

            float w = Mathf.Max(0.24f, baseWidth * contactWidthMultiplier);
            float h = Mathf.Clamp(baseWidth * contactHeightMultiplier, 0.14f, 0.95f);

            if (isFloating)
            {
                float heightShrink = Mathf.Clamp(1f - extraFloatHeight * 0.45f, 0.62f, 1.10f);
                _contactTr.localPosition = new Vector3(0f, floatingGroundOffsetY - extraFloatHeight, 0f);
                _contactTr.localScale = new Vector3(w * heightShrink, h * heightShrink, 1f);
            }
            else
            {
                _contactTr.localPosition = new Vector3(0f, footLocalY + contactOffsetY, 0f);
                _contactTr.localScale = new Vector3(w, h, 1f);
            }
        }

        private void LateUpdate()
        {
            if (ownerRenderer == null) return;
            if ((enableContactAO && _contactSr == null) || (enableCastShadow && _castSr == null))
                EnsureShadowNodes();

            bool visible = ownerRenderer.enabled &&
                           ownerRenderer.gameObject.activeInHierarchy &&
                           ownerRenderer.color.a > 0.05f &&
                           ownerRenderer.sprite != null;

            if (_contactSr != null)
            {
                _contactSr.enabled = visible && enableContactAO;
                if (_contactSr.enabled)
                {
                    float baseAO = MoonpetalLightingManager.Instance != null
                        ? MoonpetalLightingManager.Instance.CurrentContactAOAlpha
                        : 0.36f;

                    float extraFloat = 0f;
                    if (isFloating && bobbingVisualTransform != null && _hasBaseBobY)
                    {
                        extraFloat = bobbingVisualTransform.localPosition.y - _baseBobY;
                        UpdateContactTransform(extraFloat);
                    }

                    float floatAlphaScale = isFloating ? Mathf.Clamp(1f - extraFloat * 0.55f, 0.55f, 1.15f) : 1f;
                    Color c = category == ShadowCategory.WaterBoat
                        ? new Color(0.03f, 0.10f, 0.18f, Mathf.Clamp01(baseAO * contactAlphaMultiplier * ownerRenderer.color.a))
                        : new Color(0.05f, 0.06f, 0.12f, Mathf.Clamp01(baseAO * contactAlphaMultiplier * floatAlphaScale * ownerRenderer.color.a));
                    _contactSr.color = c;
                }
            }

            if (_castSr != null)
            {
                _castSr.enabled = visible && enableCastShadow;
                if (_castSr.enabled)
                {
                    SyncCastProperties(false);
                }
            }
        }

        private void SyncCastProperties(bool force)
        {
            if (_castSr == null || ownerRenderer == null) return;

            if (force || _lastSyncedSprite != ownerRenderer.sprite)
            {
                _lastSyncedSprite = ownerRenderer.sprite;
                _castSr.sprite = _lastSyncedSprite;
            }

            if (force || _lastSyncedFlipX != ownerRenderer.flipX)
            {
                _lastSyncedFlipX = ownerRenderer.flipX;
                _castSr.flipX = _lastSyncedFlipX;
            }

            float flipSign = (ownerRenderer.transform.lossyScale.x < 0f) ? -1f : 1f;
            if (force || Mathf.Abs(flipSign - _lastFlipSign) > 0.01f)
            {
                _lastFlipSign = flipSign;
                _castSr.GetPropertyBlock(_castMpb);
                _castMpb.SetFloat(PropFootY, footLocalY);
                _castMpb.SetFloat(PropSpriteHeight, spriteHeight);
                _castMpb.SetFloat(PropFlipSign, flipSign);
                _castMpb.SetFloat(PropLocalAlpha, castAlphaMultiplier);
                _castMpb.SetFloat(PropMaxShearMultiplier, castShearMultiplier);
                _castSr.SetPropertyBlock(_castMpb);
            }

            Color castCol = _castSr.color;
            if (Mathf.Abs(castCol.a - ownerRenderer.color.a) > 0.01f)
            {
                castCol.a = ownerRenderer.color.a;
                _castSr.color = castCol;
            }
        }

        private static Sprite GetOrCreateSoftContactSprite()
        {
            if (_sharedSoftContactSprite != null) return _sharedSoftContactSprite;

            const int w = 64;
            const int h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Moonpetal_SoftContactAO_Tex";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = w * 0.47f;
            float ry = h * 0.45f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = 0f;
                    if (d < 1.0f)
                    {
                        float smooth = Mathf.SmoothStep(1.0f, 0.0f, d);
                        a = Mathf.Pow(smooth, 1.45f);
                    }
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            _sharedSoftContactSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            _sharedSoftContactSprite.name = "Moonpetal_SoftContactAO_Sprite";
            return _sharedSoftContactSprite;
        }
    }
}
