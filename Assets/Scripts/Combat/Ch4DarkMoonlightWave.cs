using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Combat
{
    /// <summary>
    /// Song Trang Toi (Dark Moonlight Wave) do Bong Vong (HollowEcho) phong ra o tam trung.
    /// Giong chieu Song Anh Trang cua Wen nhung mang sac tim-lam ma mi va gay sat thuong len nguoi choi.
    /// </summary>
    public class Ch4DarkMoonlightWave : MonoBehaviour
    {
        private static Sprite _cachedSprite;

        private Vector2 _direction = Vector2.right;
        private float _speed = 9.4f;
        private float _lifetime = 0.85f;
        private float _elapsed;
        private float _hitRadius = 0.72f;
        private int _damage = 13;
        private bool _hasHitPlayer;
        private SpriteRenderer _sr;

        public static Ch4DarkMoonlightWave Spawn(Vector2 origin, Vector2 dir, int damage = 13, float speed = 9.4f)
        {
            GameObject go = new GameObject("Ch4DarkMoonlightWave");
            go.transform.position = new Vector3(origin.x, origin.y, 0f);
            Ch4DarkMoonlightWave wave = go.AddComponent<Ch4DarkMoonlightWave>();
            wave.Initialize(dir, damage, speed);
            return wave;
        }

        private void Initialize(Vector2 dir, int damage, float speed)
        {
            _direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            _damage = Mathf.Max(6, damage);
            _speed = Mathf.Max(4f, speed);

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(1.15f, 1.35f, 1f);

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = GetOrCreateCrescentSprite();
            _sr.color = new Color(0.68f, 0.56f, 1.0f, 0.96f);
            _sr.sortingLayerName = "WorldObjects";
            _sr.sortingOrder = 195;
        }

        private void Update()
        {
            bool gameplayActive = GameRoot.Instance == null || GameRoot.Instance.State == null || GameRoot.Instance.State.IsGameplayActive;
            if (!gameplayActive) return;

            float dt = Time.deltaTime;
            _elapsed += dt;
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_direction * (_speed * dt));

            float p = _elapsed / _lifetime;
            float scaleBoost = 1f + p * 0.28f;
            transform.localScale = new Vector3(1.15f * scaleBoost, 1.35f * scaleBoost, 1f);
            if (_sr != null)
            {
                _sr.color = Color.Lerp(new Color(0.72f, 0.62f, 1.0f, 0.96f), new Color(0.36f, 0.92f, 1.0f, 0f), p * p);
            }

            if (!_hasHitPlayer)
            {
                CheckPlayerHit();
            }
        }

        private void CheckPlayerHit()
        {
            PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
            if (player == null || player.IsInvulnerable) return;
            float dist = Vector2.Distance(transform.position, player.transform.position);
            if (dist <= _hitRadius)
            {
                _hasHitPlayer = true;
                if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                {
                    GameRoot.Instance.Stats.TakeLightDamage(_damage, false);
                }
                player.ApplySlow();
                if (JuiceEffectsManager.Instance != null)
                {
                    JuiceEffectsManager.Instance.TriggerCameraShake(0.14f, 0.16f);
                }
                Destroy(gameObject);
            }
        }

        private static Sprite GetOrCreateCrescentSprite()
        {
            if (_cachedSprite != null) return _cachedSprite;
            const int w = 24;
            const int h = 32;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] px = new Color[w * h];
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                float ny = (y - cy) / (h * 0.48f);
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - w * 0.42f) / (w * 0.52f);
                    float outer = nx * nx * 1.15f + ny * ny;
                    float inner = (nx + 0.42f) * (nx + 0.42f) * 1.25f + ny * ny * 0.92f;
                    Color c = Color.clear;
                    if (outer <= 1.0f && inner >= 0.60f && nx >= -0.35f)
                    {
                        bool core = outer <= 0.92f && inner >= 0.78f;
                        c = core
                            ? new Color(0.86f, 0.96f, 1.0f, 0.98f)
                            : new Color(0.58f, 0.36f, 0.98f, 0.92f);
                    }
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            _cachedSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);
            return _cachedSprite;
        }
    }
}
