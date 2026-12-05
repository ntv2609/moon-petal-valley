using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.Chapter5
{
    public enum Ch5AllyMirrorState
    {
        Hidden = 0,
        Arriving = 1,
        HoldMirror = 2,
        FollowPlayer = 3
    }

    /// <summary>
    /// Ally NPC (Ông Bach, Ông Kael, Bà Mara) who answers Lumi's Moon Pulse during Mist Warden Phase 1,
    /// walks to their assigned Stone Mirror, holds it steady, and on retry follows behind Wen under
    /// player control until re-entering the boss room where they disperse back to their 3 mirrors.
    /// </summary>
    public class Ch5AllyMirrorHolder : MonoBehaviour
    {
        [Header("Identity")]
        [SerializeField] private string allyId = "bach";
        [SerializeField] private string displayName = "Ông Bach";

        [Header("Sprites")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private float animFps = 6f;

        [Header("Navigation & Lighting")]
        [SerializeField] private Vector2 arrivalStartPos = new Vector2(0f, -8.0f);
        [SerializeField] private Vector2 holdMirrorPos = new Vector2(-7.2f, 1.5f);
        [SerializeField] private bool faceRightAtMirror = true;
        [SerializeField] private float walkSpeed = 4.6f;
        [SerializeField] private MoonpetalPointLight2D lanternLight;

        private static readonly List<Vector2> _sharedTrail = new List<Vector2>(96);
        private static int _trailUpdatedFrame = -1;
        private static Transform _trailLeader;
        private const float TrailStepDistance = 0.22f;
        private const int MaxTrailPoints = 90;

        private Ch5AllyMirrorState _state = Ch5AllyMirrorState.Hidden;
        private float _animTimer;
        private int _frameIndex;
        private Coroutine _walkRoutine;
        private Transform _followTarget;
        private int _followSlotIndex;
        private bool _isMovingThisFrame;

        public string AllyId => allyId;
        public string DisplayName => displayName;
        public Ch5AllyMirrorState State => _state;
        public bool IsHoldingMirror => _state == Ch5AllyMirrorState.HoldMirror;
        public bool IsFollowingPlayer => _state == Ch5AllyMirrorState.FollowPlayer;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (lanternLight == null) lanternLight = GetComponent<MoonpetalPointLight2D>();
        }

        public static void ClearSharedTrail()
        {
            _sharedTrail.Clear();
            _trailUpdatedFrame = -1;
            _trailLeader = null;
        }

        public void Configure(string id, string nameLabel, Sprite[] idle, Sprite[] walk, Vector2 startPos, Vector2 targetPos, bool faceRight)
        {
            allyId = id;
            displayName = nameLabel;
            idleFrames = idle;
            walkFrames = (walk != null && walk.Length > 0) ? walk : idle;
            arrivalStartPos = startPos;
            holdMirrorPos = targetPos;
            faceRightAtMirror = faceRight;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && idleFrames != null && idleFrames.Length > 0)
            {
                spriteRenderer.sprite = idleFrames[0];
            }
        }

        public void SetHidden()
        {
            if (_walkRoutine != null) { StopCoroutine(_walkRoutine); _walkRoutine = null; }
            _followTarget = null;
            _isMovingThisFrame = false;
            _state = Ch5AllyMirrorState.Hidden;
            transform.position = new Vector3(arrivalStartPos.x, arrivalStartPos.y, 0f);
            gameObject.SetActive(false);
        }

        public void BeginArrivalToMirror(Ch5StoneMirrorInteractable assignedMirror)
        {
            _followTarget = null;
            gameObject.SetActive(true);
            transform.position = new Vector3(arrivalStartPos.x, arrivalStartPos.y, 0f);
            if (_walkRoutine != null) StopCoroutine(_walkRoutine);
            _walkRoutine = StartCoroutine(WalkToMirrorRoutine(assignedMirror));
        }

        public void DisperseToMirror(Ch5StoneMirrorInteractable assignedMirror)
        {
            _followTarget = null;
            gameObject.SetActive(true);
            if (_walkRoutine != null) StopCoroutine(_walkRoutine);
            _walkRoutine = StartCoroutine(WalkToMirrorRoutine(assignedMirror));
        }

        public void SnapImmediatelyToHoldMirror(Ch5StoneMirrorInteractable assignedMirror)
        {
            if (_walkRoutine != null) { StopCoroutine(_walkRoutine); _walkRoutine = null; }
            _followTarget = null;
            _isMovingThisFrame = false;
            gameObject.SetActive(true);
            transform.position = new Vector3(holdMirrorPos.x, holdMirrorPos.y, 0f);
            EnterHoldMirrorState(assignedMirror);
        }

        public void BeginFollowingPlayer(Transform playerTransform, int slotIndex, Vector2 snapWorldPos)
        {
            if (_walkRoutine != null) { StopCoroutine(_walkRoutine); _walkRoutine = null; }
            _followTarget = playerTransform;
            _followSlotIndex = Mathf.Max(0, slotIndex);
            _state = Ch5AllyMirrorState.FollowPlayer;
            _isMovingThisFrame = false;

            gameObject.SetActive(true);
            transform.position = new Vector3(snapWorldPos.x, snapWorldPos.y, 0f);
            if (lanternLight != null) lanternLight.SetExternalIntensity(0.78f);

            if (playerTransform != null)
            {
                SeedSharedTrailFromLeader(playerTransform);
            }
            UpdateFootYSorting();
        }

        private static void SeedSharedTrailFromLeader(Transform leader)
        {
            if (leader == null) return;
            if (_trailLeader != leader || _sharedTrail.Count == 0)
            {
                _trailLeader = leader;
                _sharedTrail.Clear();
                Vector2 leaderPos = leader.position;
                // Seed points trailing slightly south so allies line up neatly behind Wen
                for (int i = 0; i < 24; i++)
                {
                    _sharedTrail.Add(leaderPos + new Vector2(0f, -i * TrailStepDistance));
                }
                _trailUpdatedFrame = Time.frameCount;
            }
        }

        private static void UpdateSharedTrail(Transform leader)
        {
            if (leader == null) return;
            if (_trailUpdatedFrame == Time.frameCount && _trailLeader == leader) return;
            _trailUpdatedFrame = Time.frameCount;

            if (_trailLeader != leader || _sharedTrail.Count == 0)
            {
                SeedSharedTrailFromLeader(leader);
                return;
            }

            Vector2 head = leader.position;
            float dist = Vector2.Distance(head, _sharedTrail[0]);
            if (dist > 6.0f)
            {
                // Leader teleported: re-seed trail cleanly behind new position
                _sharedTrail.Clear();
                for (int i = 0; i < 24; i++)
                {
                    _sharedTrail.Add(head + new Vector2(0f, -i * TrailStepDistance));
                }
                return;
            }

            if (dist >= TrailStepDistance)
            {
                _sharedTrail.Insert(0, head);
                if (_sharedTrail.Count > MaxTrailPoints)
                {
                    _sharedTrail.RemoveAt(_sharedTrail.Count - 1);
                }
            }
        }

        private IEnumerator WalkToMirrorRoutine(Ch5StoneMirrorInteractable assignedMirror)
        {
            _state = Ch5AllyMirrorState.Arriving;
            _isMovingThisFrame = true;
            if (lanternLight != null) lanternLight.SetExternalIntensity(0.88f);

            float disperseSpeed = Mathf.Max(walkSpeed, 5.4f);
            Vector3 target = new Vector3(holdMirrorPos.x, holdMirrorPos.y, 0f);
            while (Vector3.Distance(transform.position, target) > 0.08f)
            {
                Vector3 dir = (target - transform.position).normalized;
                transform.position = Vector3.MoveTowards(transform.position, target, disperseSpeed * Time.deltaTime);
                if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
                {
                    spriteRenderer.flipX = dir.x < 0f;
                }
                UpdateFootYSorting();
                yield return null;
            }

            transform.position = target;
            _walkRoutine = null;
            _isMovingThisFrame = false;
            EnterHoldMirrorState(assignedMirror);
        }

        private void EnterHoldMirrorState(Ch5StoneMirrorInteractable assignedMirror)
        {
            _state = Ch5AllyMirrorState.HoldMirror;
            _isMovingThisFrame = false;
            if (spriteRenderer != null) spriteRenderer.flipX = !faceRightAtMirror;
            if (lanternLight != null) lanternLight.SetExternalIntensity(1.0f);
            if (assignedMirror != null) assignedMirror.SetHeldByAlly(true);
            UpdateFootYSorting();
        }

        private void Update()
        {
            if (_state == Ch5AllyMirrorState.Hidden || spriteRenderer == null) return;

            if (_state == Ch5AllyMirrorState.FollowPlayer)
            {
                UpdateFollowPlayerMovement();
            }

            bool useWalk = (_state == Ch5AllyMirrorState.Arriving || (_state == Ch5AllyMirrorState.FollowPlayer && _isMovingThisFrame))
                           && walkFrames != null && walkFrames.Length > 0;
            Sprite[] frames = useWalk ? walkFrames : idleFrames;
            if (frames == null || frames.Length == 0) return;

            _animTimer += Time.deltaTime * Mathf.Max(1f, useWalk ? animFps * 1.25f : animFps);
            if (_animTimer >= 1f)
            {
                _animTimer -= 1f;
                _frameIndex = (_frameIndex + 1) % frames.Length;
                if (frames[_frameIndex] != null) spriteRenderer.sprite = frames[_frameIndex];
            }
        }

        private void UpdateFollowPlayerMovement()
        {
            if (_followTarget == null)
            {
                _isMovingThisFrame = false;
                return;
            }

            UpdateSharedTrail(_followTarget);

            // Space allies evenly along Wen's breadcrumb trail with slight lateral stagger
            int trailIndex = Mathf.Clamp((_followSlotIndex + 1) * 5, 0, Mathf.Max(0, _sharedTrail.Count - 1));
            Vector2 anchor = _sharedTrail.Count > 0 ? _sharedTrail[trailIndex] : (Vector2)_followTarget.position;
            float sideSpread = _followSlotIndex == 0 ? -0.45f : (_followSlotIndex == 1 ? 0.45f : 0f);
            Vector2 desiredPos = anchor + new Vector2(sideSpread, -0.18f * _followSlotIndex);

            Vector2 currentPos = transform.position;
            Vector2 delta = desiredPos - currentPos;
            float dist = delta.magnitude;

            if (dist > 5.5f)
            {
                transform.position = new Vector3(desiredPos.x, desiredPos.y, 0f);
                _isMovingThisFrame = false;
            }
            else if (dist > 0.14f)
            {
                float speed = Mathf.Lerp(walkSpeed * 0.92f, walkSpeed * 1.45f, Mathf.Clamp01((dist - 0.14f) / 1.8f));
                Vector2 next = Vector2.MoveTowards(currentPos, desiredPos, speed * Time.deltaTime);
                transform.position = new Vector3(next.x, next.y, 0f);
                if (Mathf.Abs(delta.x) > 0.04f)
                {
                    spriteRenderer.flipX = delta.x < 0f;
                }
                _isMovingThisFrame = true;
            }
            else
            {
                _isMovingThisFrame = false;
            }

            UpdateFootYSorting();
        }

        private void UpdateFootYSorting()
        {
            if (spriteRenderer == null) return;
            spriteRenderer.sortingLayerName = "WorldObjects";
            spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
        }
    }
}
