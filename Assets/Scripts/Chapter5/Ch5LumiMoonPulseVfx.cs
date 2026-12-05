using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 68: Dramatic self-cleaning Moon Pulse VFX emitted by Lumi to summon
    /// Ông Bach, Ông Kael, and Bà Mara across the Mist Peak sky.
    /// Renders a sky-piercing lunar pillar, 3 expanding shockwave rings, 14 ascending star motes,
    /// and a soft moonlight screen flash (all on WeatherVFX / high UI Canvas).
    /// </summary>
    public class Ch5LumiMoonPulseVfx : MonoBehaviour
    {
        private Texture2D _ringTex;
        private Sprite _ringSprite;
        private Texture2D _pillarTex;
        private Sprite _pillarSprite;
        private Texture2D _moteTex;
        private Sprite _moteSprite;

        private GameObject _flashCanvasGo;
        private Image _flashImage;

        public static Ch5LumiMoonPulseVfx Spawn(Vector3 worldOrigin)
        {
            GameObject go = new GameObject("Ch5_LumiMoonPulseVfx");
            go.transform.position = new Vector3(worldOrigin.x, worldOrigin.y, 0f);
            Ch5LumiMoonPulseVfx vfx = go.AddComponent<Ch5LumiMoonPulseVfx>();
            vfx.Play();
            return vfx;
        }

        private void Awake()
        {
            BuildTextures();
        }

        private void OnDestroy()
        {
            if (_flashCanvasGo != null) { Destroy(_flashCanvasGo); _flashCanvasGo = null; }
            if (_ringSprite != null) { Destroy(_ringSprite); _ringSprite = null; }
            if (_ringTex != null) { Destroy(_ringTex); _ringTex = null; }
            if (_pillarSprite != null) { Destroy(_pillarSprite); _pillarSprite = null; }
            if (_pillarTex != null) { Destroy(_pillarTex); _pillarTex = null; }
            if (_moteSprite != null) { Destroy(_moteSprite); _moteSprite = null; }
            if (_moteTex != null) { Destroy(_moteTex); _moteTex = null; }
        }

        public void Play()
        {
            StartCoroutine(PulseSequenceRoutine());
        }

        private IEnumerator PulseSequenceRoutine()
        {
            CreateScreenFlash();

            // 1. Sky-piercing Lunar Pillar
            GameObject pillarGo = new GameObject("LunarSkyPillar");
            pillarGo.transform.SetParent(transform, false);
            pillarGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            SpriteRenderer pillarSr = pillarGo.AddComponent<SpriteRenderer>();
            pillarSr.sprite = _pillarSprite;
            pillarSr.sortingLayerName = "WeatherVFX";
            pillarSr.sortingOrder = 34;

            // 2. Three staggered Expanding Shockwave Rings
            const int ringCount = 3;
            SpriteRenderer[] rings = new SpriteRenderer[ringCount];
            float[] ringDelays = { 0.0f, 0.28f, 0.58f };
            Color[] ringColors =
            {
                new Color(0.92f, 0.98f, 1.0f, 1.0f),
                new Color(0.68f, 0.88f, 1.0f, 0.95f),
                new Color(1.0f, 0.95f, 0.72f, 0.90f)
            };

            for (int i = 0; i < ringCount; i++)
            {
                GameObject rGo = new GameObject("LunarShockwaveRing_" + i);
                rGo.transform.SetParent(transform, false);
                rGo.transform.localPosition = Vector3.zero;
                SpriteRenderer rSr = rGo.AddComponent<SpriteRenderer>();
                rSr.sprite = _ringSprite;
                rSr.sortingLayerName = "WeatherVFX";
                rSr.sortingOrder = 32 - i;
                rSr.color = new Color(ringColors[i].r, ringColors[i].g, ringColors[i].b, 0f);
                rings[i] = rSr;
            }

            // 3. Fourteen Ascending Lunar Star Motes spiraling toward the sky
            const int moteCount = 14;
            Transform[] motes = new Transform[moteCount];
            SpriteRenderer[] moteSrs = new SpriteRenderer[moteCount];
            float[] moteAngles = new float[moteCount];
            float[] moteSpeeds = new float[moteCount];
            float[] moteRadii = new float[moteCount];

            for (int i = 0; i < moteCount; i++)
            {
                GameObject mGo = new GameObject("LunarStarMote_" + i);
                mGo.transform.SetParent(transform, false);
                SpriteRenderer mSr = mGo.AddComponent<SpriteRenderer>();
                mSr.sprite = _moteSprite;
                mSr.sortingLayerName = "WeatherVFX";
                mSr.sortingOrder = 35;
                mSr.color = (i % 2 == 0)
                    ? new Color(0.95f, 0.99f, 1.0f, 1f)
                    : new Color(1.0f, 0.95f, 0.75f, 1f);
                motes[i] = mGo.transform;
                moteSrs[i] = mSr;
                moteAngles[i] = (i / (float)moteCount) * Mathf.PI * 2f;
                moteSpeeds[i] = 4.2f + (i % 4) * 1.15f;
                moteRadii[i] = 0.65f + (i % 3) * 0.45f;
            }

            float totalDuration = 2.35f;
            float elapsed = 0f;

            while (elapsed < totalDuration)
            {
                elapsed += Time.deltaTime;
                float tAll = Mathf.Clamp01(elapsed / totalDuration);

                // Animate sky pillar: rapid surge then graceful fade
                float pillarIn = Mathf.Clamp01(elapsed / 0.24f);
                float pillarOut = 1f - Mathf.Clamp01((elapsed - 1.05f) / 1.15f);
                float pillarAlpha = pillarIn * pillarOut * 0.88f;
                float pillarWidth = Mathf.Lerp(0.35f, 2.35f, pillarIn) * (0.75f + 0.25f * pillarOut);
                pillarGo.transform.localScale = new Vector3(pillarWidth, 18.0f, 1f);
                pillarSr.color = new Color(0.86f, 0.96f, 1.0f, pillarAlpha);

                // Animate shockwave rings
                for (int i = 0; i < ringCount; i++)
                {
                    float localT = (elapsed - ringDelays[i]) / 1.45f;
                    if (localT <= 0f || localT >= 1f)
                    {
                        rings[i].color = new Color(ringColors[i].r, ringColors[i].g, ringColors[i].b, 0f);
                        continue;
                    }
                    float easeOut = 1f - Mathf.Pow(1f - localT, 2.4f);
                    float scale = Mathf.Lerp(0.55f, 18.5f, easeOut);
                    rings[i].transform.localScale = new Vector3(scale, scale * 0.78f, 1f);
                    float alpha = Mathf.Sin(localT * Mathf.PI) * (1f - localT * 0.35f) * 0.92f;
                    rings[i].color = new Color(ringColors[i].r, ringColors[i].g, ringColors[i].b, alpha);
                }

                // Animate ascending star motes
                for (int i = 0; i < moteCount; i++)
                {
                    float angle = moteAngles[i] + elapsed * 3.2f;
                    float radius = moteRadii[i] * (1f + elapsed * 0.65f);
                    float x = Mathf.Cos(angle) * radius;
                    float y = elapsed * moteSpeeds[i];
                    motes[i].localPosition = new Vector3(x, y, 0f);
                    float mScale = Mathf.Lerp(0.48f, 0.14f, tAll);
                    motes[i].localScale = new Vector3(mScale, mScale, 1f);
                    Color c = moteSrs[i].color;
                    c.a = Mathf.Clamp01(1f - tAll * 0.95f);
                    moteSrs[i].color = c;
                }

                // Animate screen flash (soft lunar bloom)
                if (_flashImage != null)
                {
                    float flashAlpha = 0f;
                    if (elapsed < 0.22f)
                        flashAlpha = Mathf.Lerp(0f, 0.36f, elapsed / 0.22f);
                    else if (elapsed < 1.35f)
                        flashAlpha = Mathf.Lerp(0.36f, 0f, (elapsed - 0.22f) / 1.13f);
                    _flashImage.color = new Color(0.84f, 0.95f, 1.0f, flashAlpha);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private void CreateScreenFlash()
        {
            _flashCanvasGo = new GameObject("Ch5_LumiPulseScreenFlash", typeof(Canvas), typeof(CanvasScaler));
            Canvas c = _flashCanvasGo.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 210;

            GameObject imgGo = new GameObject("FlashOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imgGo.transform.SetParent(_flashCanvasGo.transform, false);
            RectTransform rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _flashImage = imgGo.GetComponent<Image>();
            _flashImage.color = new Color(0.84f, 0.95f, 1.0f, 0f);
            _flashImage.raycastTarget = false;
        }

        private void BuildTextures()
        {
            const int rSize = 96;
            _ringTex = new Texture2D(rSize, rSize, TextureFormat.RGBA32, false);
            _ringTex.filterMode = FilterMode.Bilinear;
            float rh = (rSize - 1) * 0.5f;
            for (int y = 0; y < rSize; y++)
            {
                for (int x = 0; x < rSize; x++)
                {
                    float dx = (x - rh) / rh;
                    float dy = (y - rh) / rh;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outer = Mathf.Exp(-Mathf.Pow((r - 0.88f) / 0.065f, 2f));
                    float innerGlow = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.14f, 2f)) * 0.45f;
                    _ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(outer + innerGlow)));
                }
            }
            _ringTex.Apply();
            _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, rSize, rSize), new Vector2(0.5f, 0.5f), 48f);

            const int pW = 32;
            const int pH = 64;
            _pillarTex = new Texture2D(pW, pH, TextureFormat.RGBA32, false);
            _pillarTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < pH; y++)
            {
                float ny = (float)y / (pH - 1);
                float vFade = Mathf.Clamp01(ny * 6f) * (1f - ny * 0.25f);
                for (int x = 0; x < pW; x++)
                {
                    float nx = Mathf.Abs(((float)x / (pW - 1)) * 2f - 1f);
                    float core = Mathf.Pow(Mathf.Clamp01(1f - nx * 1.45f), 1.6f);
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - nx), 2.2f) * 0.65f;
                    _pillarTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((core + glow) * vFade)));
                }
            }
            _pillarTex.Apply();
            _pillarSprite = Sprite.Create(_pillarTex, new Rect(0, 0, pW, pH), new Vector2(0.5f, 0f), 32f);

            const int mSize = 24;
            _moteTex = new Texture2D(mSize, mSize, TextureFormat.RGBA32, false);
            _moteTex.filterMode = FilterMode.Bilinear;
            float mh = (mSize - 1) * 0.5f;
            for (int y = 0; y < mSize; y++)
            {
                for (int x = 0; x < mSize; x++)
                {
                    float dx = (x - mh) / mh;
                    float dy = (y - mh) / mh;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.9f);
                    _moteTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _moteTex.Apply();
            _moteSprite = Sprite.Create(_moteTex, new Rect(0, 0, mSize, mSize), new Vector2(0.5f, 0.5f), 24f);
        }
    }
}
