using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Player;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.TimeSystem
{
    public class SleepAndKnockoutController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private TMP_Text transitionTitleText;
        [SerializeField] private TMP_Text transitionText;

        public static event Action OnPassOutMaterialPenalty;

        private bool _isTransitioning;

        private void OnEnable()
        {
            TimeOfDayManager.OnLateNightPassOut += HandleLateNightPassOut;
            PlayerStatsController.OnPlayerKnockedOut += HandleStatKnockout;
        }

        private void OnDisable()
        {
            TimeOfDayManager.OnLateNightPassOut -= HandleLateNightPassOut;
            PlayerStatsController.OnPlayerKnockedOut -= HandleStatKnockout;
        }

        private void Start()
        {
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 0f;
                fadeCanvasGroup.blocksRaycasts = false;
            }
        }

        private void HandleLateNightPassOut()
        {
            if (SceneManager.GetActiveScene().name == Chapter4StateManager.FlashbackSceneName) return;
            TriggerKnockout("Đã 02:00 đêm! Bạn thiếp đi vì quá mệt mỏi...\nSáng hôm sau trần Thể lực giảm còn 50% (ăn Bánh Mì Nắng Ấm để hồi phục).");
        }

        private void HandleStatKnockout(string reason)
        {
            TriggerKnockout(reason + "\nSáng hôm sau trần Thể lực giảm còn 50% (ăn Bánh Mì Nắng Ấm để hồi phục).");
        }

        public void TriggerNormalSleep()
        {
            if (_isTransitioning) return;
            string active = SceneManager.GetActiveScene().name;
            bool inCh2 = active == Chapter2StateManager.Chapter2SceneName || active == Chapter2StateManager.WestSwampSceneName;
            bool inCh4 = active == Chapter4StateManager.NorthForestSceneName;
            bool inCh5 = active == Chapter5StateManager.MistPeakSceneName;

            string title;
            string msg;
            if (inCh5)
            {
                title = "NGHỈ NGƠI BÊN LỬA TRẠI ĐỈNH SƯƠNG";
                msg = "Bạn ngả lưng bên đống lửa ấm giữa sân Đỉnh Sương...\nThể lực và Máu Ánh Sáng hồi đầy 100%, sẵn sàng đón ngày mới.";
            }
            else if (inCh4)
            {
                title = "NGHỈ NGƠI TẠI TRẠI BÌA RỪNG BẮC";
                msg = "Bạn nghỉ ngơi bên bếp lửa ấm của Ông Bach và Linh...\nThể lực hồi đầy 100%, sẵn sàng tiếp tục tiến vào Rừng Sương Cổ.";
            }
            else if (inCh2)
            {
                title = "NGHỈ NGƠI TẠI LỀU TẠM BỜ ĐÔNG";
                msg = "Bạn nghỉ ngơi yên bình bên tiếng sông rì rào...\nThể lực hồi đầy 100%, đang đón ánh bình minh ngày mới.";
            }
            else
            {
                title = "NGHỈ NGƠI TRONG NHÀ KÍNH";
                msg = "Bạn nghỉ ngơi yên bình dưới ánh trăng...\nĐang đón ánh bình minh ngày mới.";
            }

            StartCoroutine(DayTransitionRoutine(false, title, msg, false));
        }

        public void TriggerRelaySoftFail()
        {
            if (_isTransitioning) return;
            StartCoroutine(DayTransitionRoutine(false, "ĐÊM CHUYỀN ĐÈN TẠM DỪNG", "Sương sông quá dày, Ông Kael và Bà Mara dìu bạn vào lều nghỉ ngơi.\nKhông mất vật phẩm, tối mai có thể thử lại ngay!", true));
        }

        public void TriggerKnockout(string message)
        {
            if (_isTransitioning) return;
            if (Chapter2StateManager.Instance != null && Chapter2StateManager.Instance.IsRelayEventActive)
            {
                TriggerRelaySoftFail();
                return;
            }
            string activeScene = SceneManager.GetActiveScene().name;
            string finalMsg = message;
            if (activeScene == Chapter2StateManager.WestSwampSceneName)
            {
                finalMsg = "Bà Mara và Ông Kael nghe tiếng gọi của Lumi, kịp đưa bạn từ Đầm Lầy Bờ Tây về Lều Tạm Bờ Đông nghỉ ngơi...\nSáng hôm sau trần Thể lực giảm còn 50% (vật phẩm nhiệm vụ an toàn 100%).";
            }
            else if (activeScene == Chapter2StateManager.Chapter2SceneName)
            {
                finalMsg = "Ông Kael và Bác Otis tìm thấy bạn ngoài Bờ Sông và đưa về Lều Tạm Bờ Đông nghỉ ngơi...\nSáng hôm sau trần Thể lực giảm còn 50% (vật phẩm nhiệm vụ an toàn 100%).";
            }
            else if (activeScene == Chapter4StateManager.NorthForestSceneName)
            {
                finalMsg = "Linh và Ông Bach kịp kéo bạn khỏi màn sương Rừng Bắc về bếp lửa trại an toàn...\nPhòng đấu trường đã trở về trạng thái ban đầu (vật phẩm nhiệm vụ an toàn 100%).";
            }
            else if (activeScene == Chapter5StateManager.MistPeakSceneName)
            {
                bool alliesArrived = GameRoot.Instance != null
                    && GameRoot.Instance.Flags != null
                    && GameRoot.Instance.Flags.HasFlag(Chapter5StateManager.FlagCh5AlliesArrived);
                finalMsg = alliesArrived
                    ? "Ông Bach, Ông Kael và Bà Mara kịp đỡ bạn rút lui an toàn ra ngoài Cổng Đá Đỉnh Sương...\nMọi người đã đứng sẵn sau lưng bạn để cùng tiến vào phòng boss lần nữa!"
                    : "Lumi dùng tia ánh trăng cuối cùng kéo bạn rút lui an toàn ra ngoài Cổng Đá Đỉnh Sương...\nPhòng boss đã được đặt lại hoàn toàn để bạn thử lại.";
            }
            StartCoroutine(DayTransitionRoutine(true, "BẠN ĐÃ KIỆT SỨC...", finalMsg, false));
        }

        private IEnumerator DayTransitionRoutine(bool passedOut, string title, string message, bool isRelaySoftFail)
        {
            _isTransitioning = true;

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.SetState(GameState.DayTransition);

            if (transitionTitleText != null)
            {
                transitionTitleText.text = title;
                transitionTitleText.color = passedOut
                    ? new Color32(255, 168, 112, 255)
                    : new Color32(252, 224, 146, 255);
            }
            if (transitionText != null) transitionText.text = message;
            if (fadeCanvasGroup != null) fadeCanvasGroup.blocksRaycasts = true;

            float t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = Mathf.Clamp01(t / 0.45f);
                yield return null;
            }

            if (passedOut && !isRelaySoftFail)
                OnPassOutMaterialPenalty?.Invoke();

            if (isRelaySoftFail && Chapter2StateManager.Instance != null)
                Chapter2StateManager.Instance.SetRelayEventActive(false);

            if (GameRoot.Instance != null)
            {
                if (GameRoot.Instance.Time != null) GameRoot.Instance.Time.AdvanceToNextDay();
                if (GameRoot.Instance.Stats != null) GameRoot.Instance.Stats.ResetForNewDay(passedOut && !isRelaySoftFail);
            }

            string currentScene = SceneManager.GetActiveScene().name;
            if (currentScene == Chapter2StateManager.WestSwampSceneName)
            {
                if (Chapter2StateManager.Instance != null)
                    Chapter2StateManager.Instance.PendingSceneSpawnId = "Spawn_EastCamp";
                if (GameRoot.Instance != null && GameRoot.Instance.Scenes != null)
                    GameRoot.Instance.Scenes.LoadScene(Chapter2StateManager.Chapter2SceneName);
                else
                    SceneManager.LoadScene(Chapter2StateManager.Chapter2SceneName);
            }
            else if (currentScene == Chapter2StateManager.Chapter2SceneName)
            {
                if (WorldSpawnRegistry.Instance != null)
                    WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_EastCamp");
            }
            else if (currentScene == Chapter4StateManager.NorthForestSceneName)
            {
                if (WorldSpawnRegistry.Instance != null)
                    WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_ForestEntrance");
                if (Ch4MirrorFortressBossArena.Instance != null)
                    Ch4MirrorFortressBossArena.Instance.ResetEncounterToFreshState();
            }
            else if (currentScene == Chapter5StateManager.MistPeakSceneName)
            {
                Vector2 outsidePos = new Vector2(0f, -11.5f);
                if (!passedOut)
                {
                    Ch5BossCampRestInteractable camp = UnityEngine.Object.FindAnyObjectByType<Ch5BossCampRestInteractable>();
                    if (camp != null)
                    {
                        outsidePos = (Vector2)camp.transform.position + new Vector2(0f, -1.55f);
                    }
                }

                PlayerController2D player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (player != null)
                {
                    player.TeleportTo(outsidePos);
                }
                else if (WorldSpawnRegistry.Instance != null)
                {
                    WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_MistPeakSouth");
                }

                if (passedOut && Ch5MistWardenController.Instance != null)
                {
                    Ch5MistWardenController.Instance.ResetBossRoomOnDefeat(outsidePos);
                }
            }
            else if (WorldSpawnRegistry.Instance != null)
            {
                WorldSpawnRegistry.Instance.TeleportPlayerTo("Spawn_Greenhouse");
            }

            yield return new WaitForSecondsRealtime(1.1f);

            t = 0f;
            while (t < 0.45f)
            {
                t += Time.unscaledDeltaTime;
                if (fadeCanvasGroup != null) fadeCanvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.45f);
                yield return null;
            }

            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 0f;
                fadeCanvasGroup.blocksRaycasts = false;
            }

            if (GameRoot.Instance != null && GameRoot.Instance.State != null)
                GameRoot.Instance.State.ReturnToGameplay();

            string toast = isRelaySoftFail
                ? "Sáng hôm sau tại Lều Tạm Bờ Đông. Tối nay bạn có thể bắt đầu lại Đêm Chuyền Đèn!"
                : (passedOut
                    ? "Tỉnh dậy sau khi kiệt sức! Trần Thể lực hôm nay còn 50%."
                    : "Chào buổi sáng! Thể lực và Máu Ánh Sáng đã hồi đầy 100%.");
            GameEventBus.RaiseToastRequested(toast);

            _isTransitioning = false;
        }
    }
}
