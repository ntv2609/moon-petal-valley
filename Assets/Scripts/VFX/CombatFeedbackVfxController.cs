using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.VFX
{
    public class CombatFeedbackVfxController : MonoBehaviour {
        public static CombatFeedbackVfxController Instance { get; private set; }

        private const float LowHpThreshold = 0.30f;

        private Canvas _overlayCanvas;
        private Image _vignetteImage;
        private float _hurtFlashAlpha;
        private float _lowHpRatio = 1f;
        private float _heartbeatTimer;
        private float _lastHealVfxTime = -10f;
        private float _playerRedFlashTimer;

        private SpriteRenderer _buffAuraRenderer;
        private Transform _buffAuraOwner;

        private static Sprite _vignetteSprite;
        private static Sprite _ringSprite;
        private static Sprite _sparkSprite;
        private static Sprite _plusSprite;

        private sealed class ActiveParticle {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector3 Vel;
            public float Drag;
            public float Age;
            public float Life;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public Color BaseColor;
            public bool AlignVelocity;
        }

        private readonly List<ActiveParticle> _particles = new List<ActiveParticle>();

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(this);
                return;
            }
            Instance = this;
            EnsureOverlayUI();
        }

        private void OnEnable() {
            GameEventBus.OnLightHPChanged += HandleLightHPChanged;
        }

        private void OnDisable() {
            GameEventBus.OnLightHPChanged -= HandleLightHPChanged;
        }

        private void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        public static CombatFeedbackVfxController GetOrCreate() {
            if (Instance != null) return Instance;
            if (GameRoot.Instance != null) {
                var existing = GameRoot.Instance.GetComponent<CombatFeedbackVfxController>();
                if (existing != null) {
                    Instance = existing;
                    return existing;
                }
                Instance = GameRoot.Instance.gameObject.AddComponent<CombatFeedbackVfxController>();
                return Instance;
            }
            return null;
        }

        private void HandleLightHPChanged(int current, int max) {
            _lowHpRatio = max > 0 ? Mathf.Clamp01((float)current / max) : 1f;
        }

        public void TriggerPlayerHurtVfx(int damage, float hpRatio) {
            _lowHpRatio = Mathf.Clamp01(hpRatio);
            _hurtFlashAlpha = Mathf.Clamp(0.42f + damage * 0.012f, 0.45f, 0.68f);
            _playerRedFlashTimer = 0.20f;

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                GameRoot.Instance.Audio.PlayPlayerHurtSfx();

            if (JuiceEffectsManager.Instance != null) {
                JuiceEffectsManager.Instance.TriggerCameraShake(0.14f, 0.16f);
                var player = Object.FindAnyObjectByType<PlayerController2D>();
                if (player != null) {
                    Vector3 pos = player.transform.position + new Vector3(0f, 0.72f, 0f);
                    JuiceEffectsManager.Instance.SpawnFloatingNumber(pos, "-" + damage, new Color(1f, 0.32f, 0.28f));
                    SpawnHitSpark(player.transform.position + Vector3.up * 0.2f, Vector2.up, false, new Color(1f, 0.36f, 0.32f));
                }
            }
        }

        public void TriggerHealVfx(Vector3 worldPos, Color tint, bool isMajor = false) {
            if (Time.unscaledTime - _lastHealVfxTime < 0.12f) return;
            _lastHealVfxTime = Time.unscaledTime;

            SpawnRingBurst(worldPos + new Vector3(0f, -0.22f, 0f), tint, 0.35f, isMajor ? 1.35f : 1.05f, 0.38f);

            int count = isMajor ? 9 : 6;
            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                float radius = Random.Range(0.18f, 0.48f);
                Vector3 pos = worldPos + new Vector3(Mathf.Cos(angle) * radius, Random.Range(-0.18f, 0.22f), 0f);
                Vector3 vel = new Vector3(Mathf.Cos(angle) * 0.28f, Random.Range(1.05f, 1.75f), 0f);
                SpawnParticle(
                    GetOrCreatePlusSprite(),
                    pos,
                    vel,
                    1.6f,
                    Random.Range(0.45f, 0.68f),
                    Vector3.one * (isMajor ? 0.34f : 0.28f),
                    Vector3.one * 0.14f,
                    tint,
                    false
                );
            }
        }

        public void TriggerBuffBurstVfx(Vector3 worldPos, Color tint) {
            SpawnRingBurst(worldPos + new Vector3(0f, -0.18f, 0f), tint, 0.40f, 1.50f, 0.42f);
            for (int i = 0; i < 10; i++)
            {
                float angle = (i / 10f) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Vector3 pos = worldPos + new Vector3(Mathf.Cos(angle) * 0.25f, Random.Range(-0.15f, 0.18f), 0f);
                Vector3 vel = new Vector3(Mathf.Cos(angle) * 1.15f, Random.Range(1.1f, 2.2f), 0f);
                SpawnParticle(
                    GetOrCreateSparkSprite(),
                    pos,
                    vel,
                    3.2f,
                    Random.Range(0.32f, 0.52f),
                    new Vector3(0.42f, 0.20f, 1f),
                    new Vector3(0.10f, 0.08f, 1f),
                    tint,
                    true
                );
            }
        }

        public void SpawnHitSpark(Vector3 hitPos, Vector2 hitDir, bool isHeavy, Color? customColor = null) {
            Vector2 dir = hitDir.sqrMagnitude > 0.001f ? hitDir.normalized : Vector2.right;
            Color coreColor = customColor.HasValue
                ? customColor.Value
                : (isHeavy ? new Color(1f, 0.90f, 0.48f, 1f) : new Color(0.84f, 0.98f, 1f, 1f));
            Color sparkColor = customColor.HasValue
                ? customColor.Value
                : (isHeavy ? new Color(1f, 0.72f, 0.26f, 1f) : new Color(0.52f, 0.94f, 1f, 1f));

            // Compact center flash (never covers the enemy silhouette)
            SpawnParticle(
                GetOrCreateRingSprite(),
                hitPos,
                Vector3.zero,
                0f,
                isHeavy ? 0.14f : 0.11f,
                Vector3.one * (isHeavy ? 0.26f : 0.20f),
                Vector3.one * (isHeavy ? 0.72f : 0.52f),
                coreColor,
                false
            );

            // Crisp directional streaks spraying along the slash vector
            int sparkCount = isHeavy ? 8 : 6;
            float baseAngle = Mathf.Atan2(dir.y, dir.x);
            for (int i = 0; i < sparkCount; i++)
            {
                float spread = (i == 0 || i == sparkCount - 1)
                    ? Random.Range(-1.15f, 1.15f)
                    : Random.Range(-0.58f, 0.58f);
                float a = baseAngle + spread;
                float speed = Random.Range(isHeavy ? 3.8f : 2.8f, isHeavy ? 6.4f : 4.9f);
                Vector3 vel = new Vector3(Mathf.Cos(a) * speed, Mathf.Sin(a) * speed, 0f);
                float len = Random.Range(isHeavy ? 0.34f : 0.25f, isHeavy ? 0.48f : 0.36f);
                float thick = isHeavy ? 0.14f : 0.11f;

                SpawnParticle(
                    GetOrCreateSparkSprite(),
                    hitPos + new Vector3(Mathf.Cos(a) * 0.08f, Mathf.Sin(a) * 0.08f, 0f),
                    vel,
                    9.5f,
                    Random.Range(0.12f, isHeavy ? 0.22f : 0.18f),
                    new Vector3(len, thick, 1f),
                    new Vector3(len * 0.28f, thick * 0.35f, 1f),
                    (i % 2 == 0) ? coreColor : sparkColor,
                    true
                );
            }
        }

        private void SpawnRingBurst(Vector3 pos, Color color, float startScale, float endScale, float life) {
            SpawnParticle(
                GetOrCreateRingSprite(),
                pos,
                Vector3.zero,
                0f,
                life,
                new Vector3(startScale, startScale * 0.52f, 1f),
                new Vector3(endScale, endScale * 0.52f, 1f),
                color,
                false
            );
        }

        private void SpawnParticle(Sprite sprite, Vector3 pos, Vector3 vel, float drag, float life,
            Vector3 startScale, Vector3 endScale, Color color, bool alignVelocity) {
            GameObject go = new GameObject("CombatVfxSpark");
            go.transform.position = pos;
            go.transform.localScale = startScale;
            if (alignVelocity && vel.sqrMagnitude > 0.001f) {
                float deg = Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
                go.transform.rotation = Quaternion.Euler(0f, 0f, deg);
            }

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerName = "WorldObjects";
            sr.sortingOrder = 950;

            _particles.Add(new ActiveParticle {
                Go = go,
                Sr = sr,
                Vel = vel,
                Drag = drag,
                Age = 0f,
                Life = Mathf.Max(0.05f, life),
                StartScale = startScale,
                EndScale = endScale,
                BaseColor = color,
                AlignVelocity = alignVelocity
            });
        }

        private void Update() {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;

            UpdateParticles(dt);
            UpdateVignetteAndHeartbeat(udt);
            UpdatePlayerHurtTint(dt);
            UpdateNightfireAura();
        }

        private void UpdateParticles(float dt) {
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                ActiveParticle p = _particles[i];
                if (p.Go == null) {
                    _particles.RemoveAt(i);
                    continue;
                }
                p.Age += dt;
                float t = Mathf.Clamp01(p.Age / p.Life);
                p.Go.transform.position += p.Vel * dt;
                if (p.Drag > 0f) { p.Vel = Vector3.Lerp(p.Vel, Vector3.zero, Mathf.Clamp01(p.Drag * dt)); }
                p.Go.transform.localScale = Vector3.Lerp(p.StartScale, p.EndScale, t);
                if (p.Sr != null) {
                    Color c = p.BaseColor;
                    c.a = p.BaseColor.a * (1f - t * t);
                    p.Sr.color = c;
                }
                if (p.Age >= p.Life) {
                    Destroy(p.Go);
                    _particles.RemoveAt(i);
                }
            }
        }

        private void UpdateVignetteAndHeartbeat(float udt) {
            if (_vignetteImage == null) EnsureOverlayUI();
            if (_vignetteImage == null) return;

            bool gameplay = GameRoot.Instance != null && GameRoot.Instance.State != null &&
                            GameRoot.Instance.State.IsGameplayActive;

            if (_hurtFlashAlpha > 0f) { _hurtFlashAlpha = Mathf.Max(0f, _hurtFlashAlpha - udt * 1.65f); }

            float lowHpAlpha = 0f;
            if (gameplay && _lowHpRatio > 0.001f && _lowHpRatio <= LowHpThreshold) {
                float severity = 1f - (_lowHpRatio / LowHpThreshold);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f);
                lowHpAlpha = Mathf.Lerp(0.10f, 0.24f + severity * 0.14f, pulse);

                _heartbeatTimer -= udt;
                if (_heartbeatTimer <= 0f) {
                    _heartbeatTimer = Mathf.Lerp(1.35f, 0.95f, severity);
                    if (GameRoot.Instance.Audio != null)
                        GameRoot.Instance.Audio.PlayLowHpHeartbeatSfx();
                }
            }
            else { _heartbeatTimer = 0.25f; }

            float finalAlpha = gameplay ? Mathf.Max(_hurtFlashAlpha, lowHpAlpha) : (_hurtFlashAlpha * 0.5f);
            Color vc = _vignetteImage.color;
            vc.r = 0.78f;
            vc.g = 0.08f;
            vc.b = 0.10f;
            vc.a = Mathf.Clamp01(finalAlpha);
            _vignetteImage.color = vc;
        }

        private void UpdatePlayerHurtTint(float dt) {
            if (_playerRedFlashTimer <= 0f) return;
            _playerRedFlashTimer -= dt;
            var player = Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) return;
            var sr = player.GetComponent<SpriteRenderer>();
            if (sr == null) return;
            if (_playerRedFlashTimer > 0f) { sr.color = new Color(1f, 0.42f, 0.42f, 1f); }
            else { sr.color = Color.white; }
        }

        private void UpdateNightfireAura() {
            bool active = PlayerCombatBuffController.Instance != null &&
                          PlayerCombatBuffController.Instance.IsNightfireActive;
            if (!active) {
                if (_buffAuraRenderer != null) _buffAuraRenderer.enabled = false;
                return;
            }

            var player = Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null) return;

            if (_buffAuraRenderer == null || _buffAuraOwner != player.transform) {
                _buffAuraOwner = player.transform;
                Transform existing = player.transform.Find("NightfireBuffAura");
                GameObject go = existing != null ? existing.gameObject : new GameObject("NightfireBuffAura");
                go.transform.SetParent(player.transform, false);
                go.transform.localPosition = new Vector3(0f, -0.30f, 0f);
                _buffAuraRenderer = go.GetComponent<SpriteRenderer>();
                if (_buffAuraRenderer == null) _buffAuraRenderer = go.AddComponent<SpriteRenderer>();
                _buffAuraRenderer.sprite = GetOrCreateRingSprite();
                _buffAuraRenderer.sortingLayerName = "Shadows";
                _buffAuraRenderer.sortingOrder = 4;
            }

            _buffAuraRenderer.enabled = true;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.0f);
            float s = Mathf.Lerp(0.86f, 0.98f, pulse);
            _buffAuraRenderer.transform.localScale = new Vector3(s, s * 0.48f, 1f);
            _buffAuraRenderer.color = new Color(1f, 0.58f, 0.22f, Mathf.Lerp(0.28f, 0.52f, pulse));
        }

        private void EnsureOverlayUI() {
            if (_vignetteImage != null) return;
            GameObject canvasGo = new GameObject("DamageVignetteCanvas");
            canvasGo.transform.SetParent(transform, false);
            _overlayCanvas = canvasGo.AddComponent<Canvas>();
            _overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _overlayCanvas.sortingOrder = 190;

            GameObject imgGo = new GameObject("VignetteOverlay");
            imgGo.transform.SetParent(canvasGo.transform, false);
            _vignetteImage = imgGo.AddComponent<Image>();
            _vignetteImage.sprite = GetOrCreateVignetteSprite();
            _vignetteImage.color = new Color(0.78f, 0.08f, 0.10f, 0f);
            _vignetteImage.raycastTarget = false;

            RectTransform rt = _vignetteImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite GetOrCreateVignetteSprite() {
            if (_vignetteSprite != null) return _vignetteSprite;
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((dist - 0.62f) / 0.72f);
                    float alpha = edge * edge;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _vignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _vignetteSprite;
        }

        private static Sprite GetOrCreateRingSprite() {
            if (_ringSprite != null) return _ringSprite;
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = new Color[size * size];
            float c = (size - 1) * 0.5f;
            float rOuter = size * 0.46f;
            float rInner = size * 0.30f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    float a = (d <= rOuter && d >= rInner) ? 1f : 0f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            return _ringSprite;
        }

        private static Sprite GetOrCreateSparkSprite() {
            if (_sparkSprite != null) return _sparkSprite;
            const int w = 16;
            const int h = 6;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = new Color[w * h];
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx) / (w * 0.5f);
                    float dy = Mathf.Abs(y - cy) / (h * 0.5f);
                    float a = (dx + dy <= 1.0f) ? 1f : 0f;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _sparkSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return _sparkSprite;
        }

        private static Sprite GetOrCreatePlusSprite() {
            if (_plusSprite != null) return _plusSprite;
            const int size = 9;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool bar = (x >= 3 && x <= 5 && y >= 1 && y <= 7) || (y >= 3 && y <= 5 && x >= 1 && x <= 7);
                    pixels[y * size + x] = bar ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            _plusSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return _plusSprite;
        }
    }
}
