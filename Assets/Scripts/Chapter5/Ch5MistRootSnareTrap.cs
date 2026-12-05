using System.Collections;
using TMPro;
using UnityEngine;
using MoonpetalValley.Combat;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 69.fix1: Snaring Mist Root Cage ("Rễ Sương Trói Buộc").
    /// Renders root cage on WorldObjects (Y-sorted) with procedural fallback sprite and floating prompt on UI layer.
    /// </summary>
    public class Ch5MistRootSnareTrap : MonoBehaviour, IDamageable
    {
        public static Ch5MistRootSnareTrap ActiveTrap { get; private set; }

        private PlayerController2D _player;
        private Sprite[] _stageFrames;
        private TMP_FontAsset _labelFont;
        private int _requiredSlashes = 4;
        private int _currentSlashes;
        private float _maxDuration = 6.0f;
        private float _elapsed;
        private float _hitCooldown;
        private float _shakeTimer;
        private bool _isBroken;

        private SpriteRenderer _cageRenderer;
        private TextMeshPro _promptText;
        private CircleCollider2D _hitCollider;
        private static Sprite _fallbackCageSprite;

        public bool IsDefeated => _isBroken;

        public static Ch5MistRootSnareTrap SpawnOnPlayer(
            PlayerController2D player,
            Sprite[] stageFrames,
            TMP_FontAsset labelFont,
            int requiredSlashes = 4,
            float maxDuration = 6.0f)
        {
            if (player == null) return null;
            if (ActiveTrap != null)
            {
                ActiveTrap.ForceRelease();
            }

            GameObject go = new GameObject("Ch5_MistRootSnareTrap");
            go.transform.position = player.transform.position;
            Ch5MistRootSnareTrap trap = go.AddComponent<Ch5MistRootSnareTrap>();
            trap.Initialize(player, stageFrames, labelFont, requiredSlashes, maxDuration);
            return trap;
        }

        public static void ReleaseActiveTrap()
        {
            if (ActiveTrap != null)
            {
                ActiveTrap.ForceRelease();
            }
        }

        private void Initialize(
            PlayerController2D player,
            Sprite[] stageFrames,
            TMP_FontAsset labelFont,
            int requiredSlashes,
            float maxDuration)
        {
            ActiveTrap = this;
            _player = player;
            _stageFrames = stageFrames;
            _labelFont = labelFont;
            _requiredSlashes = Mathf.Max(2, requiredSlashes);
            _maxDuration = Mathf.Max(2.5f, maxDuration);
            _currentSlashes = 0;
            _elapsed = 0f;
            _isBroken = false;

            EnsureFallbackCageSprite();

            _hitCollider = gameObject.AddComponent<CircleCollider2D>();
            _hitCollider.isTrigger = true;
            _hitCollider.radius = 0.68f;

            GameObject visualGo = new GameObject("RootCageVisual");
            visualGo.transform.SetParent(transform, false);
            visualGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            visualGo.transform.localScale = new Vector3(1.22f, 1.22f, 1f);
            _cageRenderer = visualGo.AddComponent<SpriteRenderer>();
            _cageRenderer.sortingLayerName = "WorldObjects";
            _cageRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 45;
            if (_stageFrames != null && _stageFrames.Length > 0 && _stageFrames[0] != null)
            {
                _cageRenderer.sprite = _stageFrames[0];
            }
            else
            {
                _cageRenderer.sprite = _fallbackCageSprite;
            }

            BuildFloatingPrompt();

            _player.ApplyRootBind(_maxDuration + 0.25f);

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
            }

            CameraFollow2D cam = Object.FindAnyObjectByType<CameraFollow2D>();
            if (cam != null)
            {
                cam.TriggerShake(0.14f, 0.16f);
            }
        }

        private void BuildFloatingPrompt()
        {
            GameObject txtGo = new GameObject("SnarePromptText");
            txtGo.transform.SetParent(transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 1.52f, 0f);

            _promptText = txtGo.AddComponent<TextMeshPro>();
            if (_labelFont != null)
            {
                _promptText.font = _labelFont;
            }
            _promptText.fontSize = 3.3f;
            _promptText.alignment = TextAlignmentOptions.Center;
            _promptText.color = new Color(0.86f, 0.98f, 1f, 1f);
            _promptText.outlineWidth = 0.24f;
            _promptText.outlineColor = new Color(0.08f, 0.06f, 0.16f, 0.95f);
            _promptText.sortingLayerID = SortingLayer.NameToID("UI");
            _promptText.sortingOrder = 120;
            RefreshPromptText();
        }

        private void RefreshPromptText()
        {
            if (_promptText == null) return;
            if (_isBroken)
            {
                _promptText.text = "ĐỨT RỄ!";
                _promptText.color = new Color(0.68f, 1f, 0.86f, 1f);
            }
            else
            {
                _promptText.text = $"[!] CHÉM PHÁ RỄ ({_currentSlashes}/{_requiredSlashes})";
            }
        }

        private void Update()
        {
            if (_isBroken) return;

            if (_player == null)
            {
                ForceRelease();
                return;
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null && !GameRoot.Instance.State.IsGameplayActive)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            if (_hitCooldown > 0f) _hitCooldown -= Time.deltaTime;

            transform.position = _player.transform.position;
            _player.ApplyRootBind(0.25f);

            if (_cageRenderer != null)
            {
                _cageRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 45;
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= Time.deltaTime;
                    float jx = Mathf.Sin(Time.time * 65f) * 0.09f;
                    _cageRenderer.transform.localPosition = new Vector3(jx, 0.28f, 0f);
                }
                else
                {
                    _cageRenderer.transform.localPosition = new Vector3(0f, 0.28f, 0f);
                }
            }

            if (_promptText != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 9f) * 0.06f;
                _promptText.transform.localScale = new Vector3(pulse, pulse, 1f);
            }

            if (_elapsed >= _maxDuration)
            {
                BreakRootsAndRelease();
            }
        }

        public void TakePurifyDamage(int amount, Vector2 knockbackDir, float knockbackForce)
        {
            if (_isBroken || _hitCooldown > 0f) return;

            _hitCooldown = 0.12f;
            int slashCredit = amount >= 34 ? 2 : 1;
            _currentSlashes = Mathf.Min(_requiredSlashes, _currentSlashes + slashCredit);
            _shakeTimer = 0.14f;

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistRootCutSfx();
            }

            UpdateStageSprite();
            RefreshPromptText();

            if (_currentSlashes >= _requiredSlashes)
            {
                BreakRootsAndRelease();
            }
        }

        private void UpdateStageSprite()
        {
            if (_cageRenderer == null || _stageFrames == null || _stageFrames.Length < 3) return;
            float progress = (float)_currentSlashes / Mathf.Max(1, _requiredSlashes);
            Sprite next = _stageFrames[0];
            if (progress >= 0.72f) next = _stageFrames[2];
            else if (progress >= 0.25f) next = _stageFrames[1];
            if (next != null) _cageRenderer.sprite = next;
        }

        private void BreakRootsAndRelease()
        {
            if (_isBroken) return;
            _isBroken = true;
            if (ActiveTrap == this) ActiveTrap = null;

            if (_hitCollider != null) _hitCollider.enabled = false;
            if (_player != null)
            {
                _player.ClearRootBind();
                _player.GrantInvulnerability(0.35f);
            }

            RefreshPromptText();
            StartCoroutine(ShatterRoutine());
        }

        private IEnumerator ShatterRoutine()
        {
            if (_cageRenderer != null && _stageFrames != null && _stageFrames.Length >= 4 && _stageFrames[3] != null)
            {
                _cageRenderer.sprite = _stageFrames[3];
            }

            float t = 0f;
            const float dur = 0.28f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float ratio = Mathf.Clamp01(t / dur);
                if (_cageRenderer != null)
                {
                    float sc = Mathf.Lerp(1.22f, 1.58f, ratio);
                    _cageRenderer.transform.localScale = new Vector3(sc, sc, 1f);
                    _cageRenderer.color = new Color(1f, 1f, 1f, 1f - ratio);
                }
                if (_promptText != null)
                {
                    _promptText.transform.localPosition = new Vector3(0f, 1.52f + ratio * 0.45f, 0f);
                    Color c = _promptText.color;
                    c.a = 1f - ratio;
                    _promptText.color = c;
                }
                yield return null;
            }

            Destroy(gameObject);
        }

        public void ForceRelease()
        {
            if (_player != null)
            {
                _player.ClearRootBind();
            }
            if (ActiveTrap == this) ActiveTrap = null;
            _isBroken = true;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_player != null && !_isBroken)
            {
                _player.ClearRootBind();
            }
            if (ActiveTrap == this) ActiveTrap = null;
        }

        private static void EnsureFallbackCageSprite()
        {
            if (_fallbackCageSprite != null) return;
            const int size = 36;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool ring = r >= 0.72f && r <= 0.96f;
                    bool vine = r <= 0.85f && (Mathf.Abs(dx - dy) < 0.14f || Mathf.Abs(dx + dy) < 0.14f);
                    if (ring || vine)
                    {
                        Color c = ring ? new Color(0.54f, 0.88f, 1f, 0.95f) : new Color(0.36f, 0.18f, 0.58f, 0.92f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            _fallbackCageSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 20f);
        }
    }
}
