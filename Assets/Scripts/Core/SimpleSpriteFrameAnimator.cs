using UnityEngine;

namespace MoonpetalValley.Core
{
    [DisallowMultipleComponent]
    public class SimpleSpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 5.5f;
        [SerializeField] private bool randomizeStartPhase = true;
        [SerializeField] private bool enableSubtleBreath = true;
        [SerializeField] private float breathAmplitude = 0.015f;
        [SerializeField] private float breathSpeed = 2.6f;

        private float _timer;
        private int _index;
        private Vector3 _baseScale = Vector3.one;
        private float _phaseOffset;

        public void Configure(SpriteRenderer sr, Sprite[] spriteFrames, float framesPerSecond = 5.5f, bool subtleBreath = true)
        {
            targetRenderer = sr;
            frames = spriteFrames;
            fps = Mathf.Max(0.5f, framesPerSecond);
            enableSubtleBreath = subtleBreath;
            if (targetRenderer != null && frames != null && frames.Length > 0 && frames[0] != null)
            {
                targetRenderer.sprite = frames[0];
            }
        }

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
            _baseScale = transform.localScale;
            if (randomizeStartPhase)
            {
                _phaseOffset = Random.Range(0f, 6.2831853f);
                if (frames != null && frames.Length > 0)
                {
                    _index = Random.Range(0, frames.Length);
                    if (targetRenderer != null && frames[_index] != null)
                    {
                        targetRenderer.sprite = frames[_index];
                    }
                }
            }
        }

        private void Update()
        {
            if (targetRenderer != null && frames != null && frames.Length > 1)
            {
                float step = 1f / Mathf.Max(0.5f, fps);
                _timer += Time.deltaTime;
                if (_timer >= step)
                {
                    _timer -= step;
                    _index = (_index + 1) % frames.Length;
                    Sprite next = frames[_index];
                    if (next != null)
                    {
                        targetRenderer.sprite = next;
                    }
                }
            }

            if (enableSubtleBreath)
            {
                float s = 1f + Mathf.Sin(Time.time * breathSpeed + _phaseOffset) * breathAmplitude;
                transform.localScale = new Vector3(_baseScale.x * (2f - s), _baseScale.y * s, _baseScale.z);
            }
        }
    }
}
