using System.Collections;
using TMPro;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter5
{
    /// <summary>
    /// Step 69.fix1: Unified Final Boss Skill Kit for Mist Warden (Phase 1 & Phase 2).
    /// Adds spectral Phantom Glide & Enraged Double Blink Strike, fixes all VFX sorting layers
    /// (FloorDecal / WorldObjects / WeatherVFX), and accelerates snare & AoE cadence.
    /// </summary>
    public class Ch5MistWardenSkillKit : MonoBehaviour
    {
        [Header("Pixel-Art VFX Frames (Wired by AutoBuilder Step 69)")]
        [SerializeField] private Sprite[] rootEruptionFrames;
        [SerializeField] private Sprite[] rootSnareFrames;
        [SerializeField] private Sprite[] mistBlinkFrames;
        [SerializeField] private Sprite[] tendrilProjectileFrames;
        [SerializeField] private TMP_FontAsset snarePromptFont;

        [Header("Arena Clamp Bounds")]
        [SerializeField] private Vector2 arenaMin = new Vector2(-7.8f, -4.4f);
        [SerializeField] private Vector2 arenaMax = new Vector2(7.8f, 6.8f);

        [Header("Anti-Stunlock & Balance")]
        [SerializeField] private float snareCooldownSeconds = 4.6f;
        [SerializeField] private int snareRequiredSlashes = 4;
        [SerializeField] private float snareMaxDuration = 6.0f;

        private float _lastSnareTime = -20f;
        private static Sprite _telegraphDiscSprite;
        private static Sprite _fallbackTendrilSprite;

        public bool CanCastSnare =>
            Ch5MistRootSnareTrap.ActiveTrap == null && (Time.time - _lastSnareTime) >= snareCooldownSeconds;

        public void MarkSnareTriggered()
        {
            _lastSnareTime = Time.time;
        }

        public void ClearAllActiveHazards()
        {
            Ch5MistRootSnareTrap.ReleaseActiveTrap();
        }

        /// <summary>
        /// Agile Mobility: Spectral Mist Phantom Glide with afterimage trails to flank/reposition around Wen.
        /// </summary>
        public IEnumerator ExecuteMistPhantomGlide(
            Ch5MistWardenAnimator bossAnimator,
            PlayerController2D player,
            bool flankTowardPlayer,
            System.Func<bool> isCombatStillActive)
        {
            if (player == null) yield break;

            SpriteRenderer bossSr = bossAnimator != null ? bossAnimator.Renderer : null;
            Vector2 startPos = transform.position;
            Vector2 toPlayer = (Vector2)player.transform.position - startPos;
            float dist = toPlayer.magnitude;
            Vector2 dirToPlayer = dist > 0.05f ? toPlayer / dist : Vector2.down;
            Vector2 perp = new Vector2(-dirToPlayer.y, dirToPlayer.x) * (Random.value > 0.5f ? 1f : -1f);

            Vector2 glideTarget;
            if (flankTowardPlayer && dist > 3.6f)
            {
                glideTarget = (Vector2)player.transform.position + perp * Random.Range(2.2f, 3.2f) - dirToPlayer * 1.1f;
            }
            else
            {
                glideTarget = startPos + perp * Random.Range(3.4f, 4.8f) + dirToPlayer * Random.Range(-0.8f, 1.4f);
            }

            glideTarget.x = Mathf.Clamp(glideTarget.x, arenaMin.x, arenaMax.x);
            glideTarget.y = Mathf.Clamp(glideTarget.y, arenaMin.y, arenaMax.y);

            if (bossAnimator != null)
            {
                bossAnimator.SetFacing(glideTarget - startPos);
                bossAnimator.PlayLoop(MistWardenAnimState.Move, 11f);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4HollowEchoWhisperSfx();
            }

            const float duration = 0.28f;
            float elapsed = 0f;
            float ghostTimer = 0f;

            while (elapsed < duration)
            {
                if (isCombatStillActive != null && !isCombatStillActive())
                {
                    RestoreBossAlpha(bossSr);
                    yield break;
                }

                elapsed += Time.deltaTime;
                ghostTimer += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t * (3f - 2f * t);
                Vector2 pos = Vector2.Lerp(startPos, glideTarget, smooth);
                transform.position = new Vector3(pos.x, pos.y, 0f);

                if (bossSr != null)
                {
                    Color c = bossSr.color;
                    c.a = Mathf.Lerp(0.42f, 0.95f, Mathf.Abs(t - 0.5f) * 2f);
                    bossSr.color = c;
                }

                if (ghostTimer >= 0.06f && bossSr != null && bossSr.sprite != null)
                {
                    ghostTimer = 0f;
                    SpawnAfterimage(bossSr, transform.position);
                }

                yield return null;
            }

            transform.position = new Vector3(glideTarget.x, glideTarget.y, 0f);
            RestoreBossAlpha(bossSr);
            if (bossAnimator != null && player != null)
            {
                bossAnimator.SetFacing((Vector2)(player.transform.position - transform.position));
            }
        }

        /// <summary>
        /// Skill 1: Thoắt Ẩn Thoắt Hiện — Mist Blink behind/beside Wen -> Wide Mist Cleave.
        /// </summary>
        public IEnumerator ExecuteMistBlinkStrike(
            Ch5MistWardenAnimator bossAnimator,
            PlayerController2D player,
            float cleaveRadius,
            int cleaveDamage,
            bool respectSoloFloor,
            System.Func<bool> isCombatStillActive,
            float telegraphWindow = 0.36f)
        {
            if (player == null) yield break;

            SpriteRenderer bossSr = bossAnimator != null ? bossAnimator.Renderer : null;

            SpawnBlinkVfx(transform.position + new Vector3(0f, 0.55f, 0f));
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4HollowEchoWhisperSfx();
            }

            float fadeOut = 0f;
            while (fadeOut < 0.18f)
            {
                fadeOut += Time.deltaTime;
                if (bossSr != null)
                {
                    Color c = bossSr.color;
                    c.a = Mathf.Lerp(1f, 0.06f, fadeOut / 0.18f);
                    bossSr.color = c;
                }
                yield return null;
            }

            if (isCombatStillActive != null && !isCombatStillActive())
            {
                RestoreBossAlpha(bossSr);
                yield break;
            }

            Vector2 playerPos = player.transform.position;
            Vector2 behindDir = -player.FacingDirection;
            if (behindDir.sqrMagnitude < 0.01f) behindDir = Vector2.up;
            float sideSign = Random.value > 0.5f ? 1f : -1f;
            Vector2 flankDir = (Quaternion.Euler(0f, 0f, sideSign * 30f) * behindDir).normalized;
            Vector2 blinkTarget = playerPos + flankDir * 2.45f;
            blinkTarget.x = Mathf.Clamp(blinkTarget.x, arenaMin.x, arenaMax.x);
            blinkTarget.y = Mathf.Clamp(blinkTarget.y, arenaMin.y, arenaMax.y);

            GameObject teleGo = SpawnBlinkTelegraph(blinkTarget, cleaveRadius);
            yield return new WaitForSeconds(Mathf.Max(0.28f, telegraphWindow));
            if (teleGo != null) Destroy(teleGo);

            if (isCombatStillActive != null && !isCombatStillActive())
            {
                RestoreBossAlpha(bossSr);
                yield break;
            }

            transform.position = new Vector3(blinkTarget.x, blinkTarget.y, 0f);
            SpawnBlinkVfx(transform.position + new Vector3(0f, 0.55f, 0f));
            RestoreBossAlpha(bossSr);

            Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
            if (bossAnimator != null)
            {
                bossAnimator.SetFacing(toPlayer);
                bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistSweep, 12f);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistWardenAwakenSfx();
            }

            yield return new WaitForSeconds(0.14f);

            if (player != null && !player.IsInvulnerable &&
                Vector2.Distance(transform.position, player.transform.position) <= cleaveRadius + 0.35f)
            {
                DealDamageWithFloor(cleaveDamage, respectSoloFloor);
                Vector2 pushDir = ((Vector2)(player.transform.position - transform.position)).normalized;
                player.ApplyExternalKnockback(pushDir, 7.8f, 0.24f);
                CameraFollow2D cam = Object.FindAnyObjectByType<CameraFollow2D>();
                if (cam != null) cam.TriggerShake(0.20f, 0.20f);
            }

            yield return new WaitForSeconds(0.24f);
        }

        /// <summary>
        /// Skill 1B (Phase 2 Enraged): Double Mist Blink Strike — 2 rapid flanking teleports in succession.
        /// </summary>
        public IEnumerator ExecuteDoubleBlinkStrike(
            Ch5MistWardenAnimator bossAnimator,
            PlayerController2D player,
            float cleaveRadius,
            int cleaveDamage,
            bool respectSoloFloor,
            System.Func<bool> isCombatStillActive)
        {
            yield return ExecuteMistBlinkStrike(bossAnimator, player, cleaveRadius, cleaveDamage, respectSoloFloor, isCombatStillActive, 0.34f);
            if (isCombatStillActive != null && !isCombatStillActive()) yield break;
            yield return new WaitForSeconds(0.12f);
            yield return ExecuteMistBlinkStrike(bossAnimator, player, cleaveRadius + 0.2f, cleaveDamage + 2, respectSoloFloor, isCombatStillActive, 0.30f);
        }

        /// <summary>
        /// Skill 2: Rễ Sương Đột Khởi — Spawns staggered erupting mist root pillars around Wen.
        /// </summary>
        public IEnumerator ExecuteRootEruptionBarrage(
            Ch5MistWardenAnimator bossAnimator,
            PlayerController2D player,
            int pillarCount,
            int pillarDamage,
            float pillarRadius,
            float telegraphDuration,
            bool respectSoloFloor,
            System.Func<bool> isCombatStillActive)
        {
            if (player == null) yield break;

            Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
            if (bossAnimator != null)
            {
                bossAnimator.SetFacing(toPlayer);
                bossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 10.5f, true);
            }
            yield return new WaitForSeconds(0.26f);

            if (isCombatStillActive != null && !isCombatStillActive()) yield break;

            if (bossAnimator != null)
            {
                bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistCast, 12f);
            }

            int count = Mathf.Clamp(pillarCount, 2, 7);
            for (int i = 0; i < count; i++)
            {
                if (isCombatStillActive != null && !isCombatStillActive()) yield break;
                if (player == null) break;

                Vector2 spawnPos;
                if (i == 0)
                {
                    spawnPos = (Vector2)player.transform.position;
                }
                else
                {
                    float ang = (360f / Mathf.Max(1, count - 1)) * (i - 1) + Random.Range(-16f, 16f);
                    float dist = Random.Range(1.75f, 3.25f);
                    spawnPos = (Vector2)player.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, ang) * Vector2.right * dist);
                }

                spawnPos.x = Mathf.Clamp(spawnPos.x, arenaMin.x, arenaMax.x);
                spawnPos.y = Mathf.Clamp(spawnPos.y, arenaMin.y, arenaMax.y);

                GameObject go = new GameObject($"Ch5_MistRootEruption_{i}");
                go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
                Ch5MistRootEruption pillar = go.AddComponent<Ch5MistRootEruption>();
                pillar.Launch(rootEruptionFrames, pillarDamage, pillarRadius, telegraphDuration, 8.6f, respectSoloFloor);

                yield return new WaitForSeconds(0.11f);
            }

            yield return new WaitForSeconds(0.24f);
        }

        /// <summary>
        /// Skill 3: Rễ Sương Trói Buộc — Launches fast slithering root tendril(s) that trap Wen until slashed 4x.
        /// Optionally chains follow-up root eruptions when Phase 2 is enraged.
        /// </summary>
        public IEnumerator ExecuteRootSnareCast(
            Ch5MistWardenAnimator bossAnimator,
            PlayerController2D player,
            int tendrilCount,
            int impactDamage,
            bool respectSoloFloor,
            System.Func<bool> isCombatStillActive,
            int followUpEruptions = 0,
            int followUpDamage = 18)
        {
            if (player == null) yield break;

            MarkSnareTriggered();
            Vector2 toPlayer = (Vector2)(player.transform.position - transform.position);
            if (bossAnimator != null)
            {
                bossAnimator.SetFacing(toPlayer);
                bossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 10.5f, true);
            }
            yield return new WaitForSeconds(0.32f);

            if (isCombatStillActive != null && !isCombatStillActive()) yield break;

            if (bossAnimator != null)
            {
                bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistCast, 12f);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistRootDeflectSfx();
            }

            yield return new WaitForSeconds(0.10f);

            if (player != null)
            {
                Vector2 baseDir = ((Vector2)(player.transform.position - transform.position)).normalized;
                float[] angles;
                if (tendrilCount >= 3) angles = new[] { -22f, 0f, 22f };
                else if (tendrilCount == 2) angles = new[] { -14f, 14f };
                else angles = new[] { 0f };

                EnsureFallbackTendrilSprite();
                Sprite[] activeProjFrames = (tendrilProjectileFrames != null && tendrilProjectileFrames.Length > 0)
                    ? tendrilProjectileFrames
                    : new[] { _fallbackTendrilSprite };

                for (int i = 0; i < angles.Length; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, angles[i]) * baseDir;
                    GameObject go = new GameObject("Ch5_MistTendrilProjectile");
                    go.transform.position = transform.position + new Vector3(0f, 0.25f, 0f);
                    Ch5MistTendrilProjectile proj = go.AddComponent<Ch5MistTendrilProjectile>();
                    proj.Launch(
                        dir,
                        9.2f,
                        impactDamage,
                        2.6f,
                        respectSoloFloor,
                        activeProjFrames,
                        rootSnareFrames,
                        snarePromptFont,
                        snareRequiredSlashes,
                        snareMaxDuration);
                }
            }

            if (followUpEruptions > 0 && player != null && (isCombatStillActive == null || isCombatStillActive()))
            {
                yield return new WaitForSeconds(0.28f);
                for (int i = 0; i < followUpEruptions; i++)
                {
                    if (player == null || (isCombatStillActive != null && !isCombatStillActive())) break;
                    float ang = (360f / followUpEruptions) * i + Random.Range(-15f, 15f);
                    Vector2 pos = (Vector2)player.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, ang) * Vector2.right * Random.Range(1.5f, 2.7f));
                    pos.x = Mathf.Clamp(pos.x, arenaMin.x, arenaMax.x);
                    pos.y = Mathf.Clamp(pos.y, arenaMin.y, arenaMax.y);

                    GameObject eruptGo = new GameObject($"Ch5_SnareFollowUpEruption_{i}");
                    eruptGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                    Ch5MistRootEruption pillar = eruptGo.AddComponent<Ch5MistRootEruption>();
                    pillar.Launch(rootEruptionFrames, followUpDamage, 1.55f, 0.62f, 8.2f, respectSoloFloor);
                    yield return new WaitForSeconds(0.10f);
                }
            }

            yield return new WaitForSeconds(0.26f);
        }

        /// <summary>
        /// Skill 4: Sóng Sương Toàn Đấu Trường — Expanding radial mist shockwave (supports Phase 1 floor & Enraged double pulse).
        /// </summary>
        public IEnumerator ExecuteMistNovaPulse(
            Ch5MistWardenAnimator bossAnimator,
            float maxRadius,
            int novaDamage,
            System.Func<bool> isCombatStillActive,
            bool respectSoloFloor = false,
            bool doublePulse = false)
        {
            if (bossAnimator != null)
            {
                bossAnimator.PlayOneShot(MistWardenAnimState.Telegraph, 10f, true);
            }

            GameObject teleGo = SpawnBlinkTelegraph(transform.position, 2.6f);
            yield return new WaitForSeconds(0.52f);
            if (teleGo != null) Destroy(teleGo);

            if (isCombatStillActive != null && !isCombatStillActive()) yield break;

            if (bossAnimator != null)
            {
                bossAnimator.PlayOneShot(MistWardenAnimState.Attack_MistCast, 12f);
            }

            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayCh4MistWardenAwakenSfx();
            }

            CameraFollow2D cam = Object.FindAnyObjectByType<CameraFollow2D>();
            if (cam != null) cam.TriggerShake(0.24f, 0.26f);

            SpawnNovaRing(maxRadius, 1.0f, novaDamage, respectSoloFloor);

            if (doublePulse)
            {
                yield return new WaitForSeconds(0.42f);
                if (isCombatStillActive == null || isCombatStillActive())
                {
                    if (cam != null) cam.TriggerShake(0.20f, 0.22f);
                    SpawnNovaRing(maxRadius + 0.6f, 0.94f, novaDamage, respectSoloFloor);
                }
            }

            yield return new WaitForSeconds(0.32f);
        }

        private void SpawnNovaRing(float maxRadius, float duration, int novaDamage, bool respectSoloFloor)
        {
            GameObject novaGo = new GameObject("Ch5_MistNovaRing");
            novaGo.transform.position = transform.position;
            Ch5MistNovaRing nova = novaGo.AddComponent<Ch5MistNovaRing>();
            nova.Launch(maxRadius, duration, novaDamage, 7.8f, respectSoloFloor);
        }

        private void SpawnBlinkVfx(Vector3 worldPos)
        {
            if (mistBlinkFrames == null || mistBlinkFrames.Length == 0) return;
            GameObject go = new GameObject("Ch5_MistBlinkVfx");
            go.transform.position = worldPos;
            Ch5OneShotSpriteVfx vfx = go.AddComponent<Ch5OneShotSpriteVfx>();
            vfx.Play(mistBlinkFrames, 15f, 1.38f, 32);
        }

        private GameObject SpawnBlinkTelegraph(Vector2 pos, float radius)
        {
            EnsureTelegraphSprite();
            GameObject go = new GameObject("Ch5_BlinkTelegraph");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _telegraphDiscSprite;
            sr.color = new Color(0.58f, 0.90f, 1f, 0.56f);
            sr.sortingLayerName = "FloorDecal";
            sr.sortingOrder = 23;
            go.transform.localScale = new Vector3(radius * 1.95f, radius * 1.32f, 1f);
            return go;
        }

        private static void SpawnAfterimage(SpriteRenderer sourceSr, Vector3 worldPos)
        {
            GameObject ghostGo = new GameObject("Ch5_MistWarden_Afterimage");
            ghostGo.transform.position = worldPos;
            ghostGo.transform.localScale = sourceSr.transform.lossyScale;
            Ch5AfterimageFade fade = ghostGo.AddComponent<Ch5AfterimageFade>();
            fade.Init(sourceSr.sprite, sourceSr.flipX, Mathf.RoundToInt(-worldPos.y * 100f) - 2);
        }

        private static void RestoreBossAlpha(SpriteRenderer sr)
        {
            if (sr == null) return;
            Color c = sr.color;
            c.a = 1f;
            sr.color = c;
        }

        private static void DealDamageWithFloor(int amount, bool respectSoloFloor)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Stats == null) return;
            int dmg = amount;
            if (respectSoloFloor)
            {
                int maxAllowed = Mathf.Max(0, GameRoot.Instance.Stats.CurrentLightHP - 20);
                dmg = Mathf.Min(dmg, maxAllowed);
            }
            if (dmg > 0)
            {
                GameRoot.Instance.Stats.TakeLightDamage(dmg);
            }
        }

        private static void EnsureTelegraphSprite()
        {
            if (_telegraphDiscSprite != null) return;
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
                    float a = r <= 1f ? (r >= 0.84f ? 0.96f : 0.30f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _telegraphDiscSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void EnsureFallbackTendrilSprite()
        {
            if (_fallbackTendrilSprite != null) return;
            const int w = 32;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < h; y++)
            {
                float ny = Mathf.Abs(((float)y / (h - 1)) * 2f - 1f);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    float thickness = Mathf.Lerp(0.28f, 0.72f, nx);
                    if (ny <= thickness)
                    {
                        Color c = ny >= thickness - 0.18f
                            ? new Color(0.58f, 0.92f, 1f, 0.96f)
                            : new Color(0.38f, 0.18f, 0.64f, 0.96f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            _fallbackTendrilSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
        }
    }

    public class Ch5AfterimageFade : MonoBehaviour
    {
        private SpriteRenderer _sr;
        private float _elapsed;
        private const float Duration = 0.28f;

        public void Init(Sprite sprite, bool flipX, int sortingOrder)
        {
            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sprite = sprite;
            _sr.flipX = flipX;
            _sr.sortingLayerName = "WorldObjects";
            _sr.sortingOrder = sortingOrder;
            _sr.color = new Color(0.56f, 0.88f, 1f, 0.52f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            if (_elapsed >= Duration)
            {
                Destroy(gameObject);
                return;
            }
            if (_sr != null)
            {
                float t = _elapsed / Duration;
                _sr.color = new Color(0.56f, 0.88f, 1f, Mathf.Lerp(0.52f, 0f, t));
            }
        }
    }

    public class Ch5OneShotSpriteVfx : MonoBehaviour
    {
        public void Play(Sprite[] frames, float fps, float scale, int sortingOrder)
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "WeatherVFX";
            sr.sortingOrder = sortingOrder;
            transform.localScale = new Vector3(scale, scale, 1f);
            StartCoroutine(RunRoutine(sr, frames, fps));
        }

        private IEnumerator RunRoutine(SpriteRenderer sr, Sprite[] frames, float fps)
        {
            float wait = 1f / Mathf.Max(1f, fps);
            for (int i = 0; i < frames.Length; i++)
            {
                if (sr != null) sr.sprite = frames[i];
                yield return new WaitForSeconds(wait);
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Slithering Mist-Root Tendril projectile that spawns Ch5MistRootSnareTrap on hitting Wen.
    /// </summary>
    public class Ch5MistTendrilProjectile : MonoBehaviour
    {
        private Vector2 _dir;
        private float _speed;
        private int _damage;
        private float _life;
        private bool _respectSoloFloor;
        private Sprite[] _projFrames;
        private Sprite[] _snareFrames;
        private TMP_FontAsset _font;
        private int _requiredSlashes;
        private float _maxBindDuration;

        private SpriteRenderer _sr;
        private float _animTimer;
        private int _frameIdx;

        public void Launch(
            Vector2 dir,
            float speed,
            int damage,
            float lifetime,
            bool respectSoloFloor,
            Sprite[] projFrames,
            Sprite[] snareFrames,
            TMP_FontAsset font,
            int requiredSlashes,
            float maxBindDuration)
        {
            _dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.down;
            _speed = speed;
            _damage = damage;
            _life = lifetime;
            _respectSoloFloor = respectSoloFloor;
            _projFrames = projFrames;
            _snareFrames = snareFrames;
            _font = font;
            _requiredSlashes = requiredSlashes;
            _maxBindDuration = maxBindDuration;

            _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingLayerName = "WeatherVFX";
            _sr.sortingOrder = 28;
            if (_projFrames != null && _projFrames.Length > 0)
            {
                _sr.sprite = _projFrames[0];
            }
            float angle = Mathf.Atan2(_dir.y, _dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            transform.localScale = new Vector3(1.22f, 1.22f, 1f);
        }

        private void Update()
        {
            _life -= Time.deltaTime;
            if (_life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_dir * (_speed * Time.deltaTime));

            if (_projFrames != null && _projFrames.Length > 1 && _sr != null)
            {
                _animTimer += Time.deltaTime;
                if (_animTimer >= 0.08f)
                {
                    _animTimer = 0f;
                    _frameIdx = (_frameIdx + 1) % _projFrames.Length;
                    _sr.sprite = _projFrames[_frameIdx];
                }
            }

            PlayerController2D player = Object.FindAnyObjectByType<PlayerController2D>();
            if (player != null && !player.IsInvulnerable)
            {
                float d = Vector2.Distance(transform.position, player.transform.position);
                if (d <= 0.85f)
                {
                    if (GameRoot.Instance != null && GameRoot.Instance.Stats != null)
                    {
                        int dmg = _damage;
                        if (_respectSoloFloor)
                        {
                            int maxAllowed = Mathf.Max(0, GameRoot.Instance.Stats.CurrentLightHP - 20);
                            dmg = Mathf.Min(dmg, maxAllowed);
                        }
                        if (dmg > 0) GameRoot.Instance.Stats.TakeLightDamage(dmg);
                    }

                    Ch5MistRootSnareTrap.SpawnOnPlayer(player, _snareFrames, _font, _requiredSlashes, _maxBindDuration);
                    Destroy(gameObject);
                }
            }
        }
    }
}
