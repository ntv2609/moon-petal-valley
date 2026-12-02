using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace MoonpetalValley.UI
{
    public class FloatingDamageText : MonoBehaviour {
        private struct RecentSpawn {
            public Vector3 Pos;
            public float Time;
        }

        private static readonly List<RecentSpawn> RecentSpawns = new List<RecentSpawn>();

        private TMP_Text _tmp;
        private float _lifeTimer;
        private float _maxLife = 0.56f;
        private Vector3 _velocity;
        private Vector3 _baseScale = new Vector3(0.0145f, 0.0145f, 1f);

        public void Initialize(string text, Color color, TMP_FontAsset font, bool isHeavy = false) {
            // Stagger slightly if another floating text just spawned nearby
            float now = Time.unscaledTime;
            for (int i = RecentSpawns.Count - 1; i >= 0; i--)
            {
                if (now - RecentSpawns[i].Time > 0.28f) { RecentSpawns.RemoveAt(i); }
            }

            Vector3 pos = transform.position;
            int nearby = 0;
            for (int i = 0; i < RecentSpawns.Count; i++)
            {
                if ((RecentSpawns[i].Pos - pos).sqrMagnitude < 0.36f)
                    nearby++;
            }
            if (nearby > 0) {
                float side = (nearby % 2 == 1) ? 1f : -1f;
                pos.x += side * (0.24f + 0.12f * ((nearby - 1) / 2));
                pos.y += 0.18f * Mathf.Min(nearby, 3);
                transform.position = pos;
            }
            RecentSpawns.Add(new RecentSpawn { Pos = pos, Time = now });

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingLayerName = "UI";
            canvas.sortingOrder = isHeavy ? 86 : 80;

            var rect = gameObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(180f, 48f);
            float scaleMult = isHeavy ? 1.18f : 1.0f;
            _baseScale = new Vector3(0.014f * scaleMult, 0.014f * scaleMult, 1f);
            transform.localScale = _baseScale * 0.65f;

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(transform, false);
            var tr = txtGo.AddComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;

            _tmp = txtGo.AddComponent<TextMeshProUGUI>();
            _tmp.text = text;
            _tmp.fontSize = isHeavy ? 32f : 26f;
            _tmp.fontStyle = FontStyles.Bold;
            _tmp.alignment = TextAlignmentOptions.Center;
            _tmp.color = color;
            _tmp.raycastTarget = false;
            if (font != null) _tmp.font = font;

            // Crisp dark outline so numbers stay readable over bright combat sparks
            _tmp.outlineWidth = 0.24f;
            _tmp.outlineColor = new Color32(16, 12, 24, 245);

            _maxLife = isHeavy ? 0.64f : 0.54f;
            _lifeTimer = _maxLife;
            _velocity = new Vector3(Random.Range(-0.22f, 0.22f), isHeavy ? 1.65f : 1.35f, 0f);
        }

        private void Update() {
            float dt = Time.deltaTime;
            _lifeTimer -= dt;
            float elapsed = _maxLife - _lifeTimer;

            transform.position += _velocity * dt;
            _velocity.y = Mathf.Lerp(_velocity.y, 0.12f, dt * 6.5f);
            _velocity.x = Mathf.Lerp(_velocity.x, 0f, dt * 5f);

            // Crisp pop-in then settle
            if (elapsed < 0.10f) {
                float t = elapsed / 0.10f;
                float s = Mathf.Lerp(0.65f, 1.18f, t);
                transform.localScale = _baseScale * s;
            }
            else if (elapsed < 0.20f) {
                float t = (elapsed - 0.10f) / 0.10f;
                float s = Mathf.Lerp(1.18f, 1.0f, t);
                transform.localScale = _baseScale * s;
            }
            else { transform.localScale = _baseScale; }

            if (_tmp != null) {
                Color c = _tmp.color;
                float fadeWindow = _maxLife * 0.38f;
                c.a = Mathf.Clamp01(_lifeTimer / Mathf.Max(0.05f, fadeWindow));
                _tmp.color = c;
            }

            if (_lifeTimer <= 0f) { Destroy(gameObject); }
        }
    }
}
