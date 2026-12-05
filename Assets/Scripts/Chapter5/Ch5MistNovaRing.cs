using System.Collections;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 69.fix1: Expanding Radial Mist Shockwave ("Sóng Sương Toàn Đấu Trường").
    /// Renders on WeatherVFX sorting layer (above Ground/WorldObjects) and supports Phase 1 solo safety floor.
    /// </summary>
    public class Ch5MistNovaRing : MonoBehaviour
    {
        private float _startRadius = 1.05f;
        private float _maxRadius = 8.4f;
        private float _duration = 1.02f;
        private float _bandThickness = 0.76f;
        private int _damage = 20;
        private float _knockbackForce = 7.8f;
        private bool _respectSoloFloor;
        private bool _hasHitPlayer;

        private SpriteRenderer _ringRenderer;
        private static Sprite _novaRingSprite;

        public void Launch(float maxRadius, float duration, int damage, float knockbackForce, bool respectSoloFloor = false)
        {
            _maxRadius = Mathf.Max(3.5f, maxRadius);
            _duration = Mathf.Max(0.45f, duration);
            _damage = Mathf.Max(1, damage);
            _knockbackForce = Mathf.Max(0f, knockbackForce);
            _respectSoloFloor = respectSoloFloor;

            EnsureNovaSprite();

            _ringRenderer = gameObject.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = _novaRingSprite;
            _ringRenderer.color = new Color(0.62f, 0.48f, 0.96f, 0.94f);
            _ringRenderer.sortingLayerName = "WeatherVFX";
            _ringRenderer.sortingOrder = 30;

            StartCoroutine(ExpandRoutine());
        }

        private IEnumerator ExpandRoutine()
        {
            float elapsed = 0f;
            while (elapsed < _duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / _duration);
                float currentRadius = Mathf.Lerp(_startRadius, _maxRadius, t);

                transform.localScale = new Vector3(currentRadius * 2f, currentRadius * 1.48f, 1f);
                if (_ringRenderer != null)
                {
                    Color c = Color.Lerp(
                        new Color(0.60f, 0.92f, 1f, 0.96f),
                        new Color(0.50f, 0.30f, 0.88f, 0.0f),
                        t * t);
                    _ringRenderer.color = c;
                }

                if (!_hasHitPlayer && t < 0.92f)
                {
                    CheckRingCollision(currentRadius);
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        private void CheckRingCollision(float currentRadius)
        {
            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null || player.IsInvulnerable) return;

            Vector2 delta = (Vector2)(player.transform.position - transform.position);
            Vector2 scaledDelta = new Vector2(delta.x, delta.y / 0.74f);
            float dist = scaledDelta.magnitude;

            if (Mathf.Abs(dist - currentRadius) <= _bandThickness)
            {
                _hasHitPlayer = true;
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
                player.ApplyExternalKnockback(pushDir, _knockbackForce, 0.25f);
            }
        }

        private static void EnsureNovaSprite()
        {
            if (_novaRingSprite != null) return;
            const int size = 128;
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
                    float alpha = 0f;
                    if (r >= 0.74f && r <= 1.0f)
                    {
                        float center = 1f - Mathf.Abs(r - 0.88f) / 0.14f;
                        alpha = Mathf.Clamp01(center);
                    }
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            _novaRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
