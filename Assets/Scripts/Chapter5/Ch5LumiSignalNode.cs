using System;
using System.Collections;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Lighting;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 68: Lunar Resonance Signal Node used during Mist Warden Phase 1 Signal Quest.
    /// Wen interacts with 3 nodes around the arena so Lumi can amplify a sky-piercing Moon Pulse
    /// to summon Ông Bach, Ông Kael, and Bà Mara.
    /// </summary>
    public class Ch5LumiSignalNode : MonoBehaviour, IInteractable
    {
        [Header("Identity")]
        [SerializeField] private string nodeId = "signal_west";
        [SerializeField] private string nodeDisplayName = "Điểm Cộng Hưởng Tây";
        [SerializeField] private float interactRadius = 2.25f;

        [Header("Lighting")]
        [SerializeField] private MoonpetalPointLight2D nodeLight;

        private Action<Ch5LumiSignalNode> _onActivated;
        private bool _isActive;
        private bool _isCharged;
        private float _animTime;
        private int _chargedCountDisplay;
        private int _totalCountDisplay = 3;

        private SpriteRenderer _runeRingSr;
        private SpriteRenderer _orbSr;
        private SpriteRenderer _pillarSr;
        private Texture2D _ringTex;
        private Sprite _ringSprite;
        private Texture2D _orbTex;
        private Sprite _orbSprite;
        private Texture2D _pillarTex;
        private Sprite _pillarSprite;

        public string NodeId => nodeId;
        public string NodeDisplayName => nodeDisplayName;
        public bool IsActive => _isActive;
        public bool IsCharged => _isCharged;

        public bool CanInteract => _isActive && !_isCharged;
        public float InteractRadius => interactRadius;
        public Vector2 InteractionWorldPosition => (Vector2)transform.position;
        public Vector3 PointerAnchorPosition => transform.position + new Vector3(0f, 1.35f, 0f);
        public string InteractionPromptLabel => "[E] Truyền ánh trăng vào " + nodeDisplayName + " (" + _chargedCountDisplay + "/" + _totalCountDisplay + ")";

        private void Awake()
        {
            if (nodeLight == null) nodeLight = GetComponent<MoonpetalPointLight2D>();
            BuildVisuals();
        }

        private void OnEnable()
        {
            InteractionManager.Register(this);
        }

        private void OnDisable()
        {
            InteractionManager.Unregister(this);
        }

        private void OnDestroy()
        {
            InteractionManager.Unregister(this);
            if (_ringSprite != null) { Destroy(_ringSprite); _ringSprite = null; }
            if (_ringTex != null) { Destroy(_ringTex); _ringTex = null; }
            if (_orbSprite != null) { Destroy(_orbSprite); _orbSprite = null; }
            if (_orbTex != null) { Destroy(_orbTex); _orbTex = null; }
            if (_pillarSprite != null) { Destroy(_pillarSprite); _pillarSprite = null; }
            if (_pillarTex != null) { Destroy(_pillarTex); _pillarTex = null; }
        }

        public void Configure(string id, string displayName, float radius = 2.25f)
        {
            nodeId = id;
            nodeDisplayName = displayName;
            interactRadius = radius;
        }

        public void SetProgressDisplay(int chargedCount, int totalCount)
        {
            _chargedCountDisplay = chargedCount;
            _totalCountDisplay = Mathf.Max(1, totalCount);
        }

        public void HideInactive()
        {
            _isActive = false;
            _isCharged = false;
            if (nodeLight != null) nodeLight.SetExternalIntensity(0f);
            gameObject.SetActive(false);
        }

        public void ActivateForQuest(Action<Ch5LumiSignalNode> onActivated, int totalCount)
        {
            _onActivated = onActivated;
            _isActive = true;
            _isCharged = false;
            _chargedCountDisplay = 0;
            _totalCountDisplay = Mathf.Max(1, totalCount);
            gameObject.SetActive(true);
            BuildVisuals();

            InteractionManager.Register(this);
            if (nodeLight != null) nodeLight.SetExternalIntensity(0.95f);

            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerHealVfx(transform.position + new Vector3(0f, 0.35f, 0f), new Color(0.84f, 0.94f, 1f, 0.95f), false);
            }
        }

        public void DissolveAfterPulse()
        {
            _isActive = false;
            _isCharged = false;
            if (nodeLight != null) nodeLight.SetExternalIntensity(0f);
            gameObject.SetActive(false);
        }

        public void Interact()
        {
            if (!CanInteract) return;
            _isCharged = true;

            LumiCompanionController lumi = FindAnyObjectByType<LumiCompanionController>();
            if (lumi != null)
            {
                lumi.PlayMoonPulseAnimation(0.55f);
                StartCoroutine(FlyLunarStreamToLumiRoutine(lumi.transform));
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MirrorChimeOpenSfx();
            }

            if (nodeLight != null) nodeLight.SetExternalIntensity(1.55f);

            CombatFeedbackVfxController vfx = CombatFeedbackVfxController.GetOrCreate();
            if (vfx != null)
            {
                vfx.TriggerBuffBurstVfx(transform.position + new Vector3(0f, 0.55f, 0f), new Color(0.92f, 0.97f, 1f, 1f));
            }

            _onActivated?.Invoke(this);
        }

        public void HideLegacyPrompt() { }

        private void Update()
        {
            if (!_isActive) return;

            _animTime += Time.deltaTime;
            float pulse = 0.5f + 0.5f * Mathf.Sin(_animTime * (_isCharged ? 5.2f : 2.8f));

            if (_runeRingSr != null)
            {
                _runeRingSr.transform.Rotate(0f, 0f, (_isCharged ? 58f : 26f) * Time.deltaTime);
                float ringScale = (_isCharged ? 2.15f : 1.75f) + 0.12f * pulse;
                _runeRingSr.transform.localScale = new Vector3(ringScale, ringScale * 0.62f, 1f);
                _runeRingSr.color = _isCharged
                    ? new Color(1.0f, 0.96f, 0.72f, 0.92f)
                    : new Color(0.70f, 0.90f, 1.0f, 0.62f + 0.24f * pulse);
            }

            if (_orbSr != null)
            {
                float bob = Mathf.Sin(_animTime * 3.1f) * 0.14f;
                _orbSr.transform.localPosition = new Vector3(0f, 0.68f + bob, 0f);
                float orbScale = (_isCharged ? 0.95f : 0.68f) + 0.10f * pulse;
                _orbSr.transform.localScale = new Vector3(orbScale, orbScale, 1f);
                _orbSr.color = _isCharged
                    ? new Color(1.0f, 0.98f, 0.80f, 1f)
                    : new Color(0.80f, 0.95f, 1.0f, 0.86f + 0.14f * pulse);
                _orbSr.sortingLayerName = "WeatherVFX";
                _orbSr.sortingOrder = 18;
            }

            if (_pillarSr != null)
            {
                float pillarW = _isCharged ? (0.78f + 0.14f * pulse) : (0.42f + 0.08f * pulse);
                float pillarH = _isCharged ? 6.8f : 3.2f;
                _pillarSr.transform.localScale = new Vector3(pillarW, pillarH, 1f);
                _pillarSr.color = _isCharged
                    ? new Color(0.95f, 0.97f, 1.0f, 0.56f + 0.16f * pulse)
                    : new Color(0.68f, 0.88f, 1.0f, 0.26f + 0.12f * pulse);
            }
        }

        private IEnumerator FlyLunarStreamToLumiRoutine(Transform lumiTransform)
        {
            if (_orbSprite == null || lumiTransform == null) yield break;

            GameObject moteGo = new GameObject("Ch5_SignalMoteToLumi");
            Vector3 startPos = transform.position + new Vector3(0f, 0.68f, 0f);
            moteGo.transform.position = startPos;
            SpriteRenderer sr = moteGo.AddComponent<SpriteRenderer>();
            sr.sprite = _orbSprite;
            sr.sortingLayerName = "WeatherVFX";
            sr.sortingOrder = 26;
            sr.color = new Color(1.0f, 0.96f, 0.78f, 1f);

            float duration = 0.55f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = t * t * (3f - 2f * t);
                Vector3 endPos = lumiTransform != null ? lumiTransform.position + new Vector3(0f, 0.25f, 0f) : startPos + Vector3.up * 2f;
                Vector3 pos = Vector3.Lerp(startPos, endPos, ease);
                pos.y += Mathf.Sin(t * Mathf.PI) * 1.15f;
                moteGo.transform.position = pos;
                float s = Mathf.Lerp(0.55f, 0.24f, t);
                moteGo.transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }

            Destroy(moteGo);
        }

        private void BuildVisuals()
        {
            if (_runeRingSr != null) return;

            const int ringSize = 64;
            _ringTex = new Texture2D(ringSize, ringSize, TextureFormat.RGBA32, false);
            _ringTex.filterMode = FilterMode.Bilinear;
            float half = (ringSize - 1) * 0.5f;
            for (int y = 0; y < ringSize; y++)
            {
                for (int x = 0; x < ringSize; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.84f) / 0.08f, 2f));
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.52f) / 0.07f, 2f)) * 0.65f;
                    float runeTicks = (0.55f + 0.45f * Mathf.Cos(angle * 6f)) * outerRing;
                    float glow = Mathf.Clamp01(1f - r) * 0.24f;
                    float alpha = Mathf.Clamp01(runeTicks + innerRing + glow);
                    _ringTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            _ringTex.Apply();
            _ringSprite = Sprite.Create(_ringTex, new Rect(0, 0, ringSize, ringSize), new Vector2(0.5f, 0.5f), 32f);

            GameObject ringGo = new GameObject("SignalRuneRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            _runeRingSr = ringGo.AddComponent<SpriteRenderer>();
            _runeRingSr.sprite = _ringSprite;
            _runeRingSr.sortingLayerName = "FloorDecal";
            _runeRingSr.sortingOrder = 10;

            const int orbSize = 32;
            _orbTex = new Texture2D(orbSize, orbSize, TextureFormat.RGBA32, false);
            _orbTex.filterMode = FilterMode.Bilinear;
            float oh = (orbSize - 1) * 0.5f;
            for (int y = 0; y < orbSize; y++)
            {
                for (int x = 0; x < orbSize; x++)
                {
                    float dx = (x - oh) / oh;
                    float dy = (y - oh) / oh;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float core = Mathf.Clamp01(1f - r * 1.35f);
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - r), 2.1f);
                    float a = Mathf.Clamp01(core * 0.95f + halo * 0.65f);
                    _orbTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _orbTex.Apply();
            _orbSprite = Sprite.Create(_orbTex, new Rect(0, 0, orbSize, orbSize), new Vector2(0.5f, 0.5f), 32f);

            GameObject orbGo = new GameObject("SignalCrystalOrb");
            orbGo.transform.SetParent(transform, false);
            orbGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            _orbSr = orbGo.AddComponent<SpriteRenderer>();
            _orbSr.sprite = _orbSprite;
            _orbSr.sortingLayerName = "WeatherVFX";
            _orbSr.sortingOrder = 18;

            const int pW = 24;
            const int pH = 48;
            _pillarTex = new Texture2D(pW, pH, TextureFormat.RGBA32, false);
            _pillarTex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < pH; y++)
            {
                float ny = (float)y / (pH - 1);
                float vFade = Mathf.Sin(ny * Mathf.PI) * (1f - ny * 0.35f);
                for (int x = 0; x < pW; x++)
                {
                    float nx = Mathf.Abs(((float)x / (pW - 1)) * 2f - 1f);
                    float hFade = Mathf.Pow(Mathf.Clamp01(1f - nx), 2.0f);
                    _pillarTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(vFade * hFade)));
                }
            }
            _pillarTex.Apply();
            _pillarSprite = Sprite.Create(_pillarTex, new Rect(0, 0, pW, pH), new Vector2(0.5f, 0f), 24f);

            GameObject pillarGo = new GameObject("SignalLightPillar");
            pillarGo.transform.SetParent(transform, false);
            pillarGo.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _pillarSr = pillarGo.AddComponent<SpriteRenderer>();
            _pillarSr.sprite = _pillarSprite;
            _pillarSr.sortingLayerName = "WeatherVFX";
            _pillarSr.sortingOrder = 16;
        }
    }
}
