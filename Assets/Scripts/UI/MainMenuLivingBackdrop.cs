using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MoonpetalValley.UI
{
    /// <summary>
    /// Seamless, dreamy 60fps animated backdrop & logo particle system for the Fantasy Main Menu.
    /// Pairs with UI/MoonpetalMainMenuBG (lake ripple, blossom breeze, Wen scarf wave, window & moonpetal glow)
    /// and UI/MoonpetalMainMenuLogo (crescent OO pulse & periodic shimmer).
    /// </summary>
    public class MainMenuLivingBackdrop : MonoBehaviour
    {
        [SerializeField] private RectTransform backdropRect;
        [SerializeField] private RectTransform logoRect;
        [SerializeField] private RectTransform fxContainer;

        private class ParticleItem
        {
            public RectTransform rect;
            public Image img;
            public Vector2 pos;
            public Vector2 anchorPos;
            public Vector2 vel;
            public float phase;
            public float speed;
            public float ampX;
            public float ampY;
            public float baseAlpha;
            public float baseScale;
            public int kind; // 0=petal, 1=mote(firefly/spore/wisp), 2=star, 3=smoke, 4=lakeGlint, 5=logoSparkle
        }

        private readonly List<ParticleItem> _items = new List<ParticleItem>(128);
        private Sprite _softCircleSprite;
        private Sprite _petalSprite;
        private Sprite _starCrossSprite;

        private RectTransform _logoFxContainer;
        private RectTransform _shootingStarRect;
        private Image _shootingStarImg;

        private Vector2 _logoBasePos;
        private Vector2 _parallaxCurrent;
        private Vector2 _chimneyAnchor = new Vector2(752f, 103f);
        private float _elapsed;

        private void Start()
        {
            if (backdropRect == null)
            {
                Transform b = transform.Find("Backdrop");
                if (b != null) backdropRect = b.GetComponent<RectTransform>();
            }
            if (logoRect == null)
            {
                Transform l = transform.Find("MainMenuLogo");
                if (l != null) logoRect = l.GetComponent<RectTransform>();
            }
            if (logoRect != null) _logoBasePos = logoRect.anchoredPosition;

            ComputeChimneyAnchor();
            EnsureFxContainers();
            BuildProceduralSprites();
            SpawnAllDreamyFX();
        }

        private void ComputeChimneyAnchor()
        {
            // Brick chimney top on right-hand cottage sits at UV (0.892, 0.595) in the 1376x768 artwork.
            Vector2 size = new Vector2(1920f, 1080f);
            if (backdropRect != null)
            {
                Rect r = backdropRect.rect;
                if (r.width > 100f && r.height > 100f)
                {
                    size = new Vector2(r.width, r.height);
                }
            }
            _chimneyAnchor = new Vector2((0.892f - 0.5f) * size.x, (0.595f - 0.5f) * size.y);
        }

        private void EnsureFxContainers()
        {
            if (fxContainer == null)
            {
                Transform existing = transform.Find("LivingFXLayer");
                if (existing != null)
                {
                    fxContainer = existing.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject go = new GameObject("LivingFXLayer");
                    go.transform.SetParent(transform, false);
                    fxContainer = go.AddComponent<RectTransform>();
                    fxContainer.anchorMin = Vector2.zero;
                    fxContainer.anchorMax = Vector2.one;
                    fxContainer.offsetMin = Vector2.zero;
                    fxContainer.offsetMax = Vector2.zero;
                }
            }

            // Clear any stale children if scene was saved mid-test
            for (int i = fxContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(fxContainer.GetChild(i).gameObject);
            }

            if (backdropRect != null)
            {
                fxContainer.SetSiblingIndex(backdropRect.GetSiblingIndex() + 1);
            }

            // Dedicated floating sparkle layer parented to MainMenuLogo so sparkles bob gently with the logo
            if (logoRect != null)
            {
                Transform existingLogoFx = logoRect.Find("LogoFXLayer");
                if (existingLogoFx != null)
                {
                    _logoFxContainer = existingLogoFx.GetComponent<RectTransform>();
                    for (int i = _logoFxContainer.childCount - 1; i >= 0; i--)
                    {
                        Destroy(_logoFxContainer.GetChild(i).gameObject);
                    }
                }
                else
                {
                    GameObject lfx = new GameObject("LogoFXLayer");
                    lfx.transform.SetParent(logoRect, false);
                    _logoFxContainer = lfx.AddComponent<RectTransform>();
                    _logoFxContainer.anchorMin = Vector2.zero;
                    _logoFxContainer.anchorMax = Vector2.one;
                    _logoFxContainer.offsetMin = Vector2.zero;
                    _logoFxContainer.offsetMax = Vector2.zero;
                }
            }
        }

        private void BuildProceduralSprites()
        {
            // 1. Soft radial glow sprite (32x32)
            Texture2D glowTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            glowTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                    float a = Mathf.Clamp01(1f - d);
                    glowTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            glowTex.Apply();
            _softCircleSprite = Sprite.Create(glowTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 100f);

            // 2. Curved delicate cherry blossom petal sprite (12x8)
            Texture2D petalTex = new Texture2D(12, 8, TextureFormat.RGBA32, false);
            petalTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 12; x++)
                {
                    float nx = (x - 5.5f) / 5.5f;
                    float ny = (y - 3.5f) / 3.5f;
                    float dist = nx * nx + ny * ny;
                    // Subtle petal notch on right edge
                    float notch = (nx > 0.45f && Mathf.Abs(ny) < 0.28f) ? 0.35f : 0f;
                    float alpha = Mathf.Clamp01((1.0f - dist - notch) * 2.8f);
                    petalTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            petalTex.Apply();
            _petalSprite = Sprite.Create(petalTex, new Rect(0, 0, 12, 8), new Vector2(0.5f, 0.5f), 100f);

            // 3. Crisp 4-point twilight star sparkle sprite (11x11)
            Texture2D starTex = new Texture2D(11, 11, TextureFormat.RGBA32, false);
            starTex.filterMode = FilterMode.Point;
            for (int y = 0; y < 11; y++)
            {
                for (int x = 0; x < 11; x++)
                {
                    int dx = Mathf.Abs(x - 5);
                    int dy = Mathf.Abs(y - 5);
                    float a = 0f;
                    if (dx == 0 && dy == 0) a = 1.0f;
                    else if (dx == 0 || dy == 0) a = Mathf.Clamp01(1f - Mathf.Max(dx, dy) / 5.5f);
                    else if (dx == 1 && dy == 1) a = 0.45f;
                    starTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            starTex.Apply();
            _starCrossSprite = Sprite.Create(starTex, new Rect(0, 0, 11, 11), new Vector2(0.5f, 0.5f), 100f);
        }

        private ParticleItem CreateFX(Transform parent, string name, Sprite spr, Vector2 size, Color col, Vector2 pos, Vector2 vel, int kind, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform r = go.AddComponent<RectTransform>();
            r.anchorMin = new Vector2(0.5f, 0.5f);
            r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;

            Image img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = col;
            img.raycastTarget = false;

            ParticleItem item = new ParticleItem
            {
                rect = r,
                img = img,
                pos = pos,
                anchorPos = pos,
                vel = vel,
                phase = Random.Range(0f, Mathf.PI * 2f),
                speed = speed,
                ampX = Random.Range(10f, 24f),
                ampY = Random.Range(6f, 15f),
                baseAlpha = col.a,
                baseScale = 1f,
                kind = kind
            };
            _items.Add(item);
            return item;
        }

        private void SpawnAllDreamyFX()
        {
            // 1. 26 Twinkling Twilight Stars in upper dark-blue sky
            for (int i = 0; i < 26; i++)
            {
                Vector2 p = new Vector2(Random.Range(-910f, 910f), Random.Range(155f, 515f));
                float sz = Random.Range(7f, 14f);
                CreateFX(fxContainer, "Star_" + i, _starCrossSprite, new Vector2(sz, sz),
                    new Color(0.90f, 0.96f, 1.0f, Random.Range(0.45f, 0.92f)),
                    p, Vector2.zero, 2, Random.Range(1.1f, 2.4f));
            }

            // 2. Delicate periodic shooting star in upper-right twilight sky
            GameObject ss = new GameObject("ShootingStar");
            ss.transform.SetParent(fxContainer, false);
            _shootingStarRect = ss.AddComponent<RectTransform>();
            _shootingStarRect.anchorMin = new Vector2(0.5f, 0.5f);
            _shootingStarRect.anchorMax = new Vector2(0.5f, 0.5f);
            _shootingStarRect.sizeDelta = new Vector2(68f, 4f);
            _shootingStarRect.localRotation = Quaternion.Euler(0f, 0f, -24f);
            _shootingStarImg = ss.AddComponent<Image>();
            _shootingStarImg.sprite = _softCircleSprite;
            _shootingStarImg.color = new Color(1f, 0.98f, 0.90f, 0f);
            _shootingStarImg.raycastTarget = false;

            // 3. 14 Slow Silky Chimney Smoke Puffs (exact right cottage chimney top)
            for (int i = 0; i < 14; i++)
            {
                float progress = i / 14f;
                ParticleItem puff = CreateFX(fxContainer, "ChimneySmoke_" + i, _softCircleSprite,
                    new Vector2(24f, 18f),
                    new Color(0.86f, 0.85f, 0.94f, 0.28f),
                    _chimneyAnchor, Vector2.zero, 3, 0.16f);
                puff.phase = progress;
            }

            // 4. 16 Shimmering Starlight Glints on the lake surface
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = new Vector2(Random.Range(-155f, 575f), Random.Range(-465f, -265f));
                float w = Random.Range(14f, 30f);
                CreateFX(fxContainer, "LakeGlint_" + i, _softCircleSprite, new Vector2(w, 3.5f),
                    new Color(0.88f, 0.97f, 1.0f, 0.78f), p, Vector2.zero, 4, Random.Range(1.3f, 2.6f));
            }

            // 5. 28 Lazy Drifting Golden Fireflies, Pale-Blue Moonpetal Spores & Soft Lavender Wisps
            for (int i = 0; i < 28; i++)
            {
                int sub = i % 3;
                Vector2 p;
                Color col;
                float sz;
                if (sub == 0) // Golden firefly
                {
                    p = new Vector2(Random.Range(-880f, 880f), Random.Range(-390f, 130f));
                    col = new Color(1.0f, 0.93f, 0.56f, 0.74f);
                    sz = Random.Range(13f, 21f);
                }
                else if (sub == 1) // Moonpetal cyan spore
                {
                    p = new Vector2(Random.Range(-900f, 900f), Random.Range(-470f, -60f));
                    col = new Color(0.60f, 0.92f, 1.0f, 0.72f);
                    sz = Random.Range(11f, 18f);
                }
                else // Soft lavender valley wisp
                {
                    p = new Vector2(Random.Range(-820f, 820f), Random.Range(-190f, 210f));
                    col = new Color(0.88f, 0.76f, 1.0f, 0.62f);
                    sz = Random.Range(12f, 19f);
                }

                ParticleItem mote = CreateFX(fxContainer, "Mote_" + i, _softCircleSprite,
                    new Vector2(sz, sz), col, p, Vector2.zero, 1, Random.Range(0.55f, 1.05f));
                mote.ampX = Random.Range(16f, 44f);
                mote.ampY = Random.Range(12f, 30f);
            }

            // 6. 26 Ultra-Slow, Weightless Cherry Blossom Petals (3 depth layers, drifting gently right-downward)
            for (int i = 0; i < 26; i++)
            {
                int depth = i % 3; // 0=far tiny, 1=mid graceful, 2=near soft
                float speedScale = depth == 0 ? 0.68f : (depth == 1 ? 1.0f : 1.30f);
                float sz = depth == 0 ? 9f : (depth == 1 ? 12.5f : 16f);
                float alpha = depth == 0 ? 0.66f : (depth == 1 ? 0.84f : 0.92f);

                Vector2 p = new Vector2(Random.Range(-1000f, 1000f), Random.Range(-560f, 560f));
                Color col = (i % 2 == 0)
                    ? new Color(1.0f, 0.82f, 0.90f, alpha)
                    : new Color(0.96f, 0.64f, 0.79f, alpha);

                // Gentle, slow-motion breeze drift (~32..68 px/sec) — never fast or harsh
                Vector2 vel = new Vector2(46f * speedScale, -28f * speedScale);
                ParticleItem petal = CreateFX(fxContainer, "Petal_" + i, _petalSprite,
                    new Vector2(sz, sz * 0.68f), col, p, vel, 0, Random.Range(0.95f, 1.65f));
                petal.ampX = Random.Range(12f, 24f);
                petal.ampY = Random.Range(6f, 14f);
            }

            // 7. 12 Subtle Orbiting Moonlight Sparkles & Mini Petals around MainMenuLogo
            if (_logoFxContainer != null)
            {
                for (int i = 0; i < 12; i++)
                {
                    bool isMiniPetal = (i % 3 == 0);
                    Vector2 p = new Vector2(Random.Range(-360f, 360f), Random.Range(-150f, 150f));
                    Sprite sp = isMiniPetal ? _petalSprite : _starCrossSprite;
                    Vector2 sz = isMiniPetal ? new Vector2(10f, 7f) : new Vector2(11f, 11f);
                    Color col = isMiniPetal
                        ? new Color(1.0f, 0.82f, 0.90f, 0.80f)
                        : new Color(0.74f, 0.94f, 1.0f, 0.85f);

                    ParticleItem spk = CreateFX(_logoFxContainer, "LogoSpark_" + i, sp, sz, col, p, Vector2.zero, 5, Random.Range(0.75f, 1.45f));
                    spk.ampX = Random.Range(10f, 22f);
                    spk.ampY = Random.Range(8f, 16f);
                }
            }
        }

        private Vector2 ReadNormalizedMouse()
        {
            Vector2 pos = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null)
            {
                pos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            pos = Input.mousePosition;
#endif
            float nx = Screen.width > 0 ? Mathf.Clamp((pos.x / Screen.width) * 2f - 1f, -1f, 1f) : 0f;
            float ny = Screen.height > 0 ? Mathf.Clamp((pos.y / Screen.height) * 2f - 1f, -1f, 1f) : 0f;
            return new Vector2(nx, ny);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.1f) dt = 0.1f;
            _elapsed += dt;

            // 1. Subtle breathing Ken Burns zoom + smooth mouse parallax on Backdrop
            Vector2 targetParallax = ReadNormalizedMouse() * -14f;
            _parallaxCurrent = Vector2.Lerp(_parallaxCurrent, targetParallax, dt * 2.8f);

            if (backdropRect != null)
            {
                float zoom = 1.040f + Mathf.Sin(_elapsed * 0.24f) * 0.012f;
                backdropRect.localScale = new Vector3(zoom, zoom, 1f);
                backdropRect.anchoredPosition = _parallaxCurrent + new Vector2(
                    Mathf.Sin(_elapsed * 0.16f) * 6f,
                    Mathf.Cos(_elapsed * 0.14f) * 3f);
            }

            // 2. Gentle floating Stardew-style bob on MainMenuLogo
            if (logoRect != null)
            {
                float bobY = Mathf.Sin(_elapsed * 1.35f) * 7f;
                float sc = 1.0f + Mathf.Sin(_elapsed * 0.85f) * 0.010f;
                logoRect.anchoredPosition = _logoBasePos + new Vector2(_parallaxCurrent.x * 0.22f, bobY + _parallaxCurrent.y * 0.22f);
                logoRect.localScale = new Vector3(sc, sc, 1f);
            }

            // 3. Delicate shooting star gliding across upper sky every 6.0 seconds
            if (_shootingStarRect != null && _shootingStarImg != null)
            {
                float cycle = Mathf.Repeat(_elapsed / 6.0f, 1.0f);
                if (cycle >= 0.18f && cycle <= 0.40f)
                {
                    float u = (cycle - 0.18f) / 0.22f;
                    float alpha = Mathf.Sin(u * Mathf.PI) * 0.88f;
                    float sx = Mathf.Lerp(-40f, 440f, u);
                    float sy = Mathf.Lerp(470f, 345f, u);
                    _shootingStarRect.anchoredPosition = new Vector2(sx, sy);
                    Color c = _shootingStarImg.color;
                    c.a = alpha;
                    _shootingStarImg.color = c;
                }
                else
                {
                    Color c = _shootingStarImg.color;
                    c.a = 0f;
                    _shootingStarImg.color = c;
                }
            }

            // 4. Animate all seamless particle layers
            for (int i = 0; i < _items.Count; i++)
            {
                ParticleItem it = _items[i];
                if (it.rect == null || it.img == null) continue;

                if (it.kind == 0) // Ultra-slow weightless cherry blossom petals
                {
                    it.phase += dt * it.speed;
                    it.pos.x += (it.vel.x + Mathf.Sin(it.phase) * it.ampX) * dt;
                    it.pos.y += (it.vel.y + Mathf.Cos(it.phase * 0.85f) * it.ampY) * dt;

                    // Seamless toroidal wrap across screen bounds
                    if (it.pos.x > 1020f) it.pos.x -= 2040f;
                    if (it.pos.y < -580f) it.pos.y += 1160f;

                    it.rect.anchoredPosition = it.pos;
                    it.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(it.phase * 1.15f) * 32f);
                }
                else if (it.kind == 1) // Lazy drifting fireflies, moonpetal spores & wisps
                {
                    it.phase += dt * it.speed;
                    float mx = it.anchorPos.x + Mathf.Cos(it.phase) * it.ampX;
                    float my = it.anchorPos.y + Mathf.Sin(it.phase * 1.6f) * it.ampY;
                    it.rect.anchoredPosition = new Vector2(mx, my);

                    float br = 0.28f + 0.72f * (0.5f + 0.5f * Mathf.Sin(it.phase * 1.8f));
                    Color c = it.img.color;
                    c.a = it.baseAlpha * br;
                    it.img.color = c;
                }
                else if (it.kind == 2) // Twinkling twilight stars
                {
                    it.phase += dt * it.speed;
                    float tw = 0.22f + 0.78f * (0.5f + 0.5f * Mathf.Sin(it.phase));
                    Color c = it.img.color;
                    c.a = it.baseAlpha * tw;
                    it.img.color = c;
                    float s = 0.72f + tw * 0.42f;
                    it.rect.localScale = new Vector3(s, s, 1f);
                }
                else if (it.kind == 3) // Slow silky chimney smoke rising continuously
                {
                    it.phase += dt * it.speed;
                    if (it.phase >= 1f) it.phase -= 1f;
                    float p = it.phase;
                    float sx = _chimneyAnchor.x + p * 104f + Mathf.Sin(p * 6.28318f + _elapsed * 0.8f) * 11f;
                    float sy = _chimneyAnchor.y + p * 195f;
                    it.rect.anchoredPosition = new Vector2(sx, sy);

                    float sz = Mathf.Lerp(16f, 58f, p);
                    it.rect.sizeDelta = new Vector2(sz, sz * 0.76f);
                    Color c = it.img.color;
                    c.a = Mathf.Pow(Mathf.Sin(p * Mathf.PI), 1.15f) * (1f - 0.30f * p) * it.baseAlpha;
                    it.img.color = c;
                }
                else if (it.kind == 4) // Shimmering starlight glints on the lake
                {
                    it.phase += dt * it.speed;
                    float raw = 0.5f + 0.5f * Mathf.Sin(it.phase);
                    float gl = raw > 0.52f ? (raw - 0.52f) / 0.48f : 0f;
                    Color c = it.img.color;
                    c.a = it.baseAlpha * gl;
                    it.img.color = c;
                    it.rect.anchoredPosition = it.anchorPos + new Vector2(Mathf.Sin(it.phase * 0.6f) * 5f, 0f);
                }
                else if (it.kind == 5) // Subtle orbiting sparkles & mini petals around MainMenuLogo
                {
                    it.phase += dt * it.speed;
                    float lx = it.anchorPos.x + Mathf.Cos(it.phase) * it.ampX;
                    float ly = it.anchorPos.y + Mathf.Sin(it.phase * 1.4f) * it.ampY;
                    it.rect.anchoredPosition = new Vector2(lx, ly);
                    float tw = 0.20f + 0.80f * (0.5f + 0.5f * Mathf.Sin(it.phase * 1.7f));
                    Color c = it.img.color;
                    c.a = it.baseAlpha * tw;
                    it.img.color = c;
                    it.rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(it.phase) * 28f);
                }
            }
        }
    }
}
