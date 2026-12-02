using UnityEngine;
using UnityEngine.Tilemaps;

namespace MoonpetalValley.Player
{
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.16f;
        [SerializeField] private Vector2 minBounds = new Vector2(-14f, -11f);
        [SerializeField] private Vector2 maxBounds = new Vector2(14f, 11f);
        [SerializeField] private bool autoClampToGroundTilemap = true;
        [SerializeField] private float mapEdgeMargin = 0.18f;

        private Vector3 _velocity;
        private float _shakeTimer;
        private float _shakeIntensity;

        private bool _cutsceneOverride;
        private Vector3 _cutsceneTargetPos;
        private float _cutsceneTargetOrtho = 5f;
        private float _cutsceneSmoothSpeed = 2.4f;
        private float _defaultOrthoSize = 5f;
        private Camera _cam;

        private bool _hasWorldMapBounds;
        private Vector2 _worldMin;
        private Vector2 _worldMax;

        public float DefaultOrthoSize => _defaultOrthoSize;
        public bool IsCutsceneOverride => _cutsceneOverride;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            if (_cam != null && _cam.orthographic)
            {
                _defaultOrthoSize = _cam.orthographicSize;
                _cutsceneTargetOrtho = _defaultOrthoSize;
            }
        }

        private void Start()
        {
            RefreshWorldMapBounds();
        }

        public void RefreshWorldMapBounds()
        {
            _hasWorldMapBounds = false;
            if (!autoClampToGroundTilemap) return;

            Tilemap[] maps = UnityEngine.Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude);
            Tilemap groundMap = null;
            float bestArea = 0f;
            for (int i = 0; i < maps.Length; i++)
            {
                Tilemap tm = maps[i];
                if (tm == null) continue;
                string n = tm.gameObject.name.ToLowerInvariant();
                if (n.Contains("ground"))
                {
                    groundMap = tm;
                    break;
                }
                tm.CompressBounds();
                Bounds lb = tm.localBounds;
                float area = lb.size.x * lb.size.y;
                if (area > bestArea) { bestArea = area; groundMap = tm; }
            }

            if (groundMap == null) return;
            groundMap.CompressBounds();
            Bounds b = groundMap.localBounds;
            if (b.size.x < 4f || b.size.y < 4f) return;

            Vector3 wMin = groundMap.transform.TransformPoint(b.min);
            Vector3 wMax = groundMap.transform.TransformPoint(b.max);
            _worldMin = new Vector2(Mathf.Min(wMin.x, wMax.x) + mapEdgeMargin, Mathf.Min(wMin.y, wMax.y) + mapEdgeMargin);
            _worldMax = new Vector2(Mathf.Max(wMin.x, wMax.x) - mapEdgeMargin, Mathf.Max(wMin.y, wMax.y) - mapEdgeMargin);
            _hasWorldMapBounds = (_worldMax.x > _worldMin.x + 2f) && (_worldMax.y > _worldMin.y + 2f);
        }

        private Vector2 ClampToVisibleMap(Vector2 desiredPos, float orthoSizeOverride = -1f)
        {
            if (_hasWorldMapBounds && _cam != null && _cam.orthographic)
            {
                float halfH = orthoSizeOverride > 0.1f ? orthoSizeOverride : _cam.orthographicSize;
                float halfW = halfH * Mathf.Max(0.5f, _cam.aspect);

                float minX = _worldMin.x + halfW;
                float maxX = _worldMax.x - halfW;
                float minY = _worldMin.y + halfH;
                float maxY = _worldMax.y - halfH;

                float cx = minX <= maxX ? Mathf.Clamp(desiredPos.x, minX, maxX) : (_worldMin.x + _worldMax.x) * 0.5f;
                float cy = minY <= maxY ? Mathf.Clamp(desiredPos.y, minY, maxY) : (_worldMin.y + _worldMax.y) * 0.5f;
                return new Vector2(cx, cy);
            }

            return new Vector2(
                Mathf.Clamp(desiredPos.x, minBounds.x, maxBounds.x),
                Mathf.Clamp(desiredPos.y, minBounds.y, maxBounds.y));
        }

        public void TriggerShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void BeginCutsceneOverride(Vector3 startPos, float startOrthoSize)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            _cutsceneOverride = true;
            _velocity = Vector3.zero;
            Vector2 clamped = ClampToVisibleMap(startPos, startOrthoSize);
            startPos = new Vector3(clamped.x, clamped.y, -10f);
            _cutsceneTargetPos = startPos;
            _cutsceneTargetOrtho = startOrthoSize;
            transform.position = startPos;
            if (_cam != null && _cam.orthographic)
                _cam.orthographicSize = startOrthoSize;
        }

        public void SetCutsceneTarget(Vector3 worldPos, float orthoSize, float smoothSpeed = 2.2f)
        {
            _cutsceneOverride = true;
            Vector2 clamped = ClampToVisibleMap(worldPos, orthoSize);
            _cutsceneTargetPos = new Vector3(clamped.x, clamped.y, -10f);
            _cutsceneTargetOrtho = orthoSize;
            _cutsceneSmoothSpeed = Mathf.Max(0.25f, smoothSpeed);
        }

        public void EndCutsceneOverride(bool snapToPlayer = false)
        {
            _cutsceneOverride = false;
            _velocity = Vector3.zero;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam != null && _cam.orthographic)
                _cam.orthographicSize = _defaultOrthoSize;

            if (snapToPlayer)
            {
                if (target == null)
                {
                    var player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                    if (player != null) target = player.transform;
                }
                if (target != null)
                {
                    Vector2 c = ClampToVisibleMap(target.position, _defaultOrthoSize);
                    transform.position = new Vector3(c.x, c.y, -10f);
                }
            }
        }

        private void LateUpdate()
        {
            if (!_hasWorldMapBounds && autoClampToGroundTilemap) RefreshWorldMapBounds();

            if (_cutsceneOverride)
            {
                float t = 1f - Mathf.Exp(-_cutsceneSmoothSpeed * Time.unscaledDeltaTime);
                float nextOrtho = _cam != null && _cam.orthographic
                    ? Mathf.Lerp(_cam.orthographicSize, _cutsceneTargetOrtho, t)
                    : _defaultOrthoSize;
                if (_cam != null && _cam.orthographic) _cam.orthographicSize = nextOrtho;

                Vector3 nextPos = Vector3.Lerp(transform.position, _cutsceneTargetPos, t);
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= Time.unscaledDeltaTime;
                    Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                    nextPos.x += offset.x;
                    nextPos.y += offset.y;
                    if (_shakeTimer <= 0f) _shakeIntensity = 0f;
                }
                Vector2 cPos = ClampToVisibleMap(nextPos, nextOrtho);
                transform.position = new Vector3(cPos.x, cPos.y, -10f);
                return;
            }

            if (target == null)
            {
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (player != null) target = player.transform;
                else return;
            }

            Vector2 clampedTarget = ClampToVisibleMap(target.position);
            Vector3 desired = new Vector3(clampedTarget.x, clampedTarget.y, -10f);
            Vector3 smoothed = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector2 offset = Random.insideUnitCircle * _shakeIntensity;
                smoothed.x += offset.x;
                smoothed.y += offset.y;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            Vector2 finalClamped = ClampToVisibleMap(smoothed);
            transform.position = new Vector3(finalClamped.x, finalClamped.y, -10f);
        }
    }
}
