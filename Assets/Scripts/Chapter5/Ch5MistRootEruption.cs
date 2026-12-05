using System.Collections;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 69.fix1: Erupting Mist Root Pillar AoE ("Rễ Sương Đột Khởi").
    /// Ground telegraphs render on FloorDecal; erupting root pillar renders on WorldObjects (Y-sorted)
    /// with procedural fallback sprite if Inspector frames are missing.
    /// </summary>
    public class Ch5MistRootEruption : MonoBehaviour
    {
        private Sprite[] _frames;
        private int _damage;
        private float _radius;
        private float _telegraphDuration;
        private float _knockbackForce;
        private bool _respectSoloFloor;

        private SpriteRenderer _ringRenderer;
        private SpriteRenderer _fillRenderer;
        private SpriteRenderer _rootRenderer;
        private static Sprite _circleSprite;
        private static Sprite _fallbackPillarSprite;

        public void Launch(
            Sprite[] frames,
            int damage,
            float radius,
            float telegraphDuration,
            float knockbackForce,
            bool respectSoloFloor)
        {
            _frames = frames;
            _damage = Mathf.Max(1, damage);
            _radius = Mathf.Max(0.85f, radius);
            _telegraphDuration = Mathf.Max(0.32f, telegraphDuration);
            _knockbackForce = Mathf.Max(0f, knockbackForce);
            _respectSoloFloor = respectSoloFloor;

            BuildVisuals();
            StartCoroutine(EruptRoutine());
        }

        private void BuildVisuals()
        {
            EnsureCircleSprite();
            EnsureFallbackPillarSprite();

            GameObject ringGo = new GameObject("TelegraphRing");
            ringGo.transform.SetParent(transform, false);
            _ringRenderer = ringGo.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = _circleSprite;
            _ringRenderer.color = new Color(0.76f, 0.44f, 1.0f, 0.58f);
            _ringRenderer.sortingLayerName = "FloorDecal";
            _ringRenderer.sortingOrder = 21;
            ringGo.transform.localScale = new Vector3(_radius * 2f, _radius * 1.35f, 1f);

            GameObject fillGo = new GameObject("TelegraphFill");
            fillGo.transform.SetParent(transform, false);
            _fillRenderer = fillGo.AddComponent<SpriteRenderer>();
            _fillRenderer.sprite = _circleSprite;
            _fillRenderer.color = new Color(0.52f, 0.90f, 1.0f, 0.42f);
            _fillRenderer.sortingLayerName = "FloorDecal";
            _fillRenderer.sortingOrder = 22;
            fillGo.transform.localScale = Vector3.zero;

            GameObject rootGo = new GameObject("MistRootPillar");
            rootGo.transform.SetParent(transform, false);
            rootGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _rootRenderer = rootGo.AddComponent<SpriteRenderer>();
            _rootRenderer.sortingLayerName = "WorldObjects";
            _rootRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 25;
            _rootRenderer.enabled = false;
            rootGo.transform.localScale = new Vector3(1.32f, 1.32f, 1f);
        }

        private IEnumerator EruptRoutine()
        {
            float elapsed = 0f;
            while (elapsed < _telegraphDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _telegraphDuration);
                if (_fillRenderer != null)
                {
                    float s = Mathf.Lerp(0.18f, _radius * 1.98f, t);
                    _fillRenderer.transform.localScale = new Vector3(s, s * 0.675f, 1f);
                    Color c = Color.Lerp(new Color(0.45f, 0.85f, 1f, 0.36f), new Color(0.98f, 0.36f, 0.64f, 0.68f), t);
                    _fillRenderer.color = c;
                }
                yield return null;
            }

            if (_ringRenderer != null) _ringRenderer.enabled = false;
            if (_fillRenderer != null) _fillRenderer.enabled = false;

            if (_rootRenderer != null) _rootRenderer.enabled = true;

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
            }

            CameraFollow2D cam = Object.FindAnyObjectByType<CameraFollow2D>();
            if (cam != null)
            {
                cam.TriggerShake(0.20f, 0.22f);
            }

            int frameCount = _frames != null ? _frames.Length : 0;
            bool damageApplied = false;

            if (frameCount > 0)
            {
                float[] durations = { 0.05f, 0.06f, 0.11f, 0.13f, 0.09f, 0.08f };
                for (int i = 0; i < frameCount; i++)
                {
                    if (_rootRenderer != null)
                    {
                        _rootRenderer.sprite = _frames[i] != null ? _frames[i] : _fallbackPillarSprite;
                    }

                    if (!damageApplied && i >= 1)
                    {
                        damageApplied = true;
                        ApplyEruptionImpact();
                    }

                    float wait = i < durations.Length ? durations[i] : 0.08f;
                    yield return new WaitForSeconds(wait);
                }
            }
            else
            {
                if (_rootRenderer != null)
                {
                    _rootRenderer.sprite = _fallbackPillarSprite;
                }
                ApplyEruptionImpact();
                yield return new WaitForSeconds(0.36f);
            }

            Destroy(gameObject);
        }

        private void ApplyEruptionImpact()
        {
            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null || player.IsInvulnerable) return;

            Vector2 delta = (Vector2)(player.transform.position - transform.position);
            float normDist = Mathf.Sqrt((delta.x / _radius) * (delta.x / _radius) + (delta.y / (_radius * 0.78f)) * (delta.y / (_radius * 0.78f)));
            if (normDist > 1.06f) return;

            if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
            {
                int dmg = _damage;
                if (_respectSoloFloor)
                {
                    int maxAllowed = Mathf.Max(0, GameRoot.Instance.Stats.CurrentLightHP - 20);
                    dmg = Mathf.Min(dmg, maxAllowed);
                }

                if (dmg > 0)
                {
                    GameRoot.Instance.Stats.TakeLightDamage(dmg);
                }
            }

            Vector2 pushDir = delta.sqrMagnitude > 0.001f ? delta.normalized : Vector2.down;
            player.ApplyExternalKnockback(pushDir, _knockbackForce, 0.28f);
        }

        private static void EnsureCircleSprite()
        {
            if (_circleSprite != null) return;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = r <= 1f ? (r >= 0.82f ? 0.96f : 0.36f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void EnsureFallbackPillarSprite()
        {
            if (_fallbackPillarSprite != null) return;
            const int w = 32;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                float halfWidth = Mathf.Lerp(0.45f, 0.08f, ny);
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(((float)x / (w - 1)) * 2f - 1f);
                    if (nx <= halfWidth)
                    {
                        bool rim = nx >= halfWidth - 0.12f;
                        Color c = rim ? new Color(0.58f, 0.90f, 1f, 0.95f) : new Color(0.32f, 0.16f, 0.54f, 0.96f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            _fallbackPillarSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 16f);
        }
    }
}
