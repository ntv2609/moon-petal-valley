using UnityEngine;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.VFX
{
    [DisallowMultipleComponent]
    public class CharacterGroundShadow : MonoBehaviour
    {
        [SerializeField] private Vector2 shadowScale = new Vector2(1.10f, 0.90f);
        [SerializeField] private float footOffsetY = -0.46f;
        [SerializeField] private float shadowAlpha = 0.55f;
        [SerializeField] private bool autoMeasureFootOffset = false;

        private static Sprite _sharedOvalSprite;
        private SpriteRenderer _ownerRenderer;
        private SpriteRenderer _shadowRenderer;
        private Transform _shadowTransform;
        private bool _supersededByRealisticShadow;

        private void Awake()
        {
            _supersededByRealisticShadow = GetComponent<RealisticObjectShadow>() != null;
            if (_supersededByRealisticShadow)
            {
                Transform existing = transform.Find("GroundShadow");
                if (existing != null)
                {
                    SpriteRenderer sr = existing.GetComponent<SpriteRenderer>();
                    if (sr != null) sr.enabled = false;
                }
                return;
            }

            _ownerRenderer = GetComponent<SpriteRenderer>();
            if (_ownerRenderer == null)
                _ownerRenderer = GetComponentInChildren<SpriteRenderer>();
            EnsureShadowObject();
        }

        private void LateUpdate()
        {
            if (_supersededByRealisticShadow) return;

            if (_shadowRenderer == null) EnsureShadowObject();
            if (_shadowRenderer == null) return;

            bool visible = true;
            if (_ownerRenderer != null)
            {
                visible = _ownerRenderer.enabled && _ownerRenderer.gameObject.activeInHierarchy && _ownerRenderer.color.a > 0.05f;
            }
            if (_shadowRenderer.enabled != visible)
                _shadowRenderer.enabled = visible;
        }

        public void Configure(Vector2 scale, float offsetY, float alpha = 0.34f)
        {
            shadowScale = scale;
            footOffsetY = offsetY;
            shadowAlpha = alpha;
            autoMeasureFootOffset = false;
            if (!_supersededByRealisticShadow)
                ApplyShadowTransform();
        }

        private void EnsureShadowObject()
        {
            Transform existing = transform.Find("GroundShadow");
            if (existing != null)
            {
                _shadowTransform = existing;
                _shadowRenderer = existing.GetComponent<SpriteRenderer>();
                if (_shadowRenderer != null && _shadowRenderer.sprite != null)
                {
                    _shadowRenderer.sortingLayerName = "Shadows";
                    return;
                }
            }

            if (_shadowTransform == null)
            {
                GameObject go = new GameObject("GroundShadow");
                go.transform.SetParent(transform, false);
                _shadowTransform = go.transform;
            }

            _shadowRenderer = _shadowTransform.GetComponent<SpriteRenderer>();
            if (_shadowRenderer == null)
                _shadowRenderer = _shadowTransform.gameObject.AddComponent<SpriteRenderer>();

            _shadowRenderer.sprite = GetOrCreateOvalSprite();
            _shadowRenderer.color = new Color(0.05f, 0.04f, 0.09f, shadowAlpha);
            _shadowRenderer.sortingLayerName = "Shadows";
            _shadowRenderer.sortingOrder = 2;

            ApplyShadowTransform();
        }

        private void ApplyShadowTransform()
        {
            if (_shadowTransform == null) return;
            float y = footOffsetY;
            if (autoMeasureFootOffset && _ownerRenderer != null && _ownerRenderer.sprite != null)
            {
                float localMinY = _ownerRenderer.sprite.bounds.min.y * _ownerRenderer.transform.localScale.y;
                y = Mathf.Clamp(localMinY + 0.04f, -0.95f, -0.08f);
            }
            _shadowTransform.localPosition = new Vector3(0f, y, 0f);
            _shadowTransform.localScale = new Vector3(shadowScale.x, shadowScale.y, 1f);
        }

        private static Sprite GetOrCreateOvalSprite()
        {
            if (_sharedOvalSprite != null) return _sharedOvalSprite;
            const int w = 32;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = w * 0.46f;
            float ry = h * 0.44f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - cx) / rx;
                    float dy = (y - cy) / ry;
                    float d2 = dx * dx + dy * dy;
                    float a = 0f;
                    if (d2 <= 1f)
                    {
                        a = d2 <= 0.62f ? 1f : Mathf.Lerp(1f, 0.25f, (d2 - 0.62f) / 0.38f);
                    }
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            _sharedOvalSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return _sharedOvalSprite;
        }
    }
}
