using System;
using UnityEngine;

namespace MoonpetalValley.Chapter5
{
    public enum MistWardenAnimState
    {
        Idle = 0,
        Move = 1,
        Awaken = 2,
        Telegraph = 3,
        Attack_MistCast = 4,
        Attack_MistSweep = 5,
        Hit = 6,
        Stagger = 7,
        Purify = 8
    }

    [Serializable]
    public struct MistWardenDirectionalClip
    {
        public Sprite[] north;
        public Sprite[] south;
        public Sprite[] east;
        public Sprite[] west;

        public Sprite[] GetForDirection(Vector2 dir)
        {
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            {
                return dir.x >= 0f ? east : west;
            }
            return dir.y >= 0f ? north : south;
        }
    }

    /// <summary>
    /// 4-directional frame-swapped sprite animator for Mist Warden using all 9 real animation sets
    /// in Assets/Art/Characters/mist_warden/ plus a clean procedural Root Armor aura ring.
    /// </summary>
    public class Ch5MistWardenAnimator : MonoBehaviour
    {
        [Header("Renderer")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("9 Real 4-Directional Animation Clips")]
        [SerializeField] private MistWardenDirectionalClip idleClip;
        [SerializeField] private MistWardenDirectionalClip moveClip;
        [SerializeField] private MistWardenDirectionalClip awakenClip;
        [SerializeField] private MistWardenDirectionalClip telegraphClip;
        [SerializeField] private MistWardenDirectionalClip attackMistCastClip;
        [SerializeField] private MistWardenDirectionalClip attackMistSweepClip;
        [SerializeField] private MistWardenDirectionalClip hitClip;
        [SerializeField] private MistWardenDirectionalClip staggerClip;
        [SerializeField] private MistWardenDirectionalClip purifyClip;

        private MistWardenAnimState _state = MistWardenAnimState.Idle;
        private Vector2 _facing = Vector2.down;
        private float _frameTimer;
        private int _frameIndex;
        private float _fps = 7f;
        private bool _loop = true;
        private bool _holdLastFrame;
        private Action _onOneShotComplete;
        private float _hitFlashTimer;
        private bool _rootArmorVisible = true;

        private SpriteRenderer _armorRingSr;
        private Texture2D _armorRingTex;
        private Sprite _armorRingSprite;
        private float _auraPhase;

        public MistWardenAnimState CurrentState => _state;
        public SpriteRenderer Renderer => spriteRenderer;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            BuildRootArmorAura();
            ApplyFrame();
        }

        private void OnDestroy()
        {
            if (_armorRingSprite != null) { Destroy(_armorRingSprite); _armorRingSprite = null; }
            if (_armorRingTex != null) { Destroy(_armorRingTex); _armorRingTex = null; }
        }

        public void SetClips(
            MistWardenDirectionalClip idle,
            MistWardenDirectionalClip move,
            MistWardenDirectionalClip awaken,
            MistWardenDirectionalClip telegraph,
            MistWardenDirectionalClip mistCast,
            MistWardenDirectionalClip mistSweep,
            MistWardenDirectionalClip hit,
            MistWardenDirectionalClip stagger,
            MistWardenDirectionalClip purify)
        {
            idleClip = idle;
            moveClip = move;
            awakenClip = awaken;
            telegraphClip = telegraph;
            attackMistCastClip = mistCast;
            attackMistSweepClip = mistSweep;
            hitClip = hit;
            staggerClip = stagger;
            purifyClip = purify;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && idleClip.south != null && idleClip.south.Length > 0)
            {
                spriteRenderer.sprite = idleClip.south[0];
            }
        }

        public void SetFacing(Vector2 dir)
        {
            if (dir.sqrMagnitude > 0.001f)
            {
                _facing = dir.normalized;
            }
        }

        public void SetRootArmorVisible(bool visible)
        {
            _rootArmorVisible = visible;
            if (_armorRingSr != null) _armorRingSr.enabled = visible;
        }

        public void TriggerHitFlash(Color tint, float duration = 0.14f)
        {
            _hitFlashTimer = Mathf.Max(_hitFlashTimer, duration);
            if (spriteRenderer != null) spriteRenderer.color = tint;
        }

        public void PlayLoop(MistWardenAnimState state, float fps = 7f)
        {
            if (_state == state && _loop) return;
            _state = state;
            _fps = Mathf.Max(1f, fps);
            _loop = true;
            _holdLastFrame = false;
            _onOneShotComplete = null;
            _frameIndex = 0;
            _frameTimer = 0f;
            ApplyFrame();
        }

        public void PlayOneShot(MistWardenAnimState state, float fps = 9f, bool holdLastFrame = false, Action onComplete = null)
        {
            _state = state;
            _fps = Mathf.Max(1f, fps);
            _loop = false;
            _holdLastFrame = holdLastFrame;
            _onOneShotComplete = onComplete;
            _frameIndex = 0;
            _frameTimer = 0f;
            ApplyFrame();
        }

        private void Update()
        {
            UpdateHitFlash();
            UpdateArmorAura();
            UpdateFootYSorting();

            Sprite[] frames = GetActiveFrames();
            if (frames == null || frames.Length == 0) return;

            _frameTimer += Time.deltaTime * _fps;
            if (_frameTimer < 1f) return;
            _frameTimer -= 1f;

            if (_frameIndex + 1 < frames.Length)
            {
                _frameIndex++;
                ApplyFrame();
            }
            else if (_loop)
            {
                _frameIndex = 0;
                ApplyFrame();
            }
            else
            {
                Action cb = _onOneShotComplete;
                _onOneShotComplete = null;
                if (!_holdLastFrame)
                {
                    _state = MistWardenAnimState.Idle;
                    _loop = true;
                    _frameIndex = 0;
                    ApplyFrame();
                }
                cb?.Invoke();
            }
        }

        private void UpdateHitFlash()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f && spriteRenderer != null)
                {
                    spriteRenderer.color = Color.white;
                }
            }
        }

        private void UpdateArmorAura()
        {
            if (_armorRingSr == null || !_rootArmorVisible) return;
            _auraPhase += Time.deltaTime * 3.2f;
            float s = 1f + Mathf.Sin(_auraPhase) * 0.06f;
            _armorRingSr.transform.localScale = new Vector3(s * 2.55f, s * 1.65f, 1f);
            float a = 0.42f + 0.16f * Mathf.Sin(_auraPhase * 1.4f);
            _armorRingSr.color = new Color(0.62f, 0.34f, 0.96f, a);
        }

        private void UpdateFootYSorting()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingLayerName = "WorldObjects";
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }

        private void ApplyFrame()
        {
            if (spriteRenderer == null) return;
            Sprite[] frames = GetActiveFrames();
            if (frames == null || frames.Length == 0) return;
            int idx = Mathf.Clamp(_frameIndex, 0, frames.Length - 1);
            if (frames[idx] != null) spriteRenderer.sprite = frames[idx];
        }

        private Sprite[] GetActiveFrames()
        {
            MistWardenDirectionalClip clip;
            switch (_state)
            {
                case MistWardenAnimState.Move: clip = moveClip; break;
                case MistWardenAnimState.Awaken: clip = awakenClip; break;
                case MistWardenAnimState.Telegraph: clip = telegraphClip; break;
                case MistWardenAnimState.Attack_MistCast: clip = attackMistCastClip; break;
                case MistWardenAnimState.Attack_MistSweep: clip = attackMistSweepClip; break;
                case MistWardenAnimState.Hit: clip = hitClip; break;
                case MistWardenAnimState.Stagger: clip = staggerClip; break;
                case MistWardenAnimState.Purify: clip = purifyClip; break;
                default: clip = idleClip; break;
            }

            Sprite[] dirFrames = clip.GetForDirection(_facing);
            if (dirFrames != null && dirFrames.Length > 0) return dirFrames;
            if (clip.south != null && clip.south.Length > 0) return clip.south;
            return idleClip.south;
        }

        private void BuildRootArmorAura()
        {
            if (_armorRingSr != null) return;
            const int size = 64;
            _armorRingTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _armorRingTex.filterMode = FilterMode.Bilinear;
            _armorRingTex.wrapMode = TextureWrapMode.Clamp;

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.14f, 2f));
                    float core = Mathf.Clamp01(1f - r) * 0.18f;
                    float a = Mathf.Clamp01(ring * 0.85f + core);
                    _armorRingTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            _armorRingTex.Apply();
            _armorRingSprite = Sprite.Create(_armorRingTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);

            GameObject ringGo = new GameObject("RootArmorAura");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            _armorRingSr = ringGo.AddComponent<SpriteRenderer>();
            _armorRingSr.sprite = _armorRingSprite;
            _armorRingSr.sortingLayerName = "FloorDecal";
            _armorRingSr.sortingOrder = 6;
            _armorRingSr.enabled = _rootArmorVisible;
        }
    }
}
