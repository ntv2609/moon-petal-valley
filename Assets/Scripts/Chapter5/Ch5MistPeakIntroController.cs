using System.Collections;
using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.Chapter5
{
    public class Ch5MistPeakIntroController : MonoBehaviour
    {
        [SerializeField] private float introDelaySeconds = 0.65f;

        private bool _triggered;

        private void Start()
        {
            StartCoroutine(TryPlayArrivalIntro());
        }

        private IEnumerator TryPlayArrivalIntro()
        {
            yield return new WaitForSeconds(introDelaySeconds);

            if (_triggered) yield break;
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null || GameRoot.Instance.Dialogue == null)
                yield break;

            StoryFlagManager flags = GameRoot.Instance.Flags;
            if (flags.HasFlag(Chapter5StateManager.FlagCh5SoloIntroDone))
                yield break;

            _triggered = true;
            flags.SetFlag(Chapter5StateManager.FlagCh5Started, true);

            var lines = new (string speaker, string body)[]
            {
                ("Lumi", "Wen ơi... mình thật sự không báo cho Ông Bach hay mọi người ở trại trước khi lên đây sao?"),
                ("Wen", "Sương trên Đỉnh Sương Mù lạnh và đặc hơn hẳn Rừng Bắc. Mình không muốn kéo thêm ai vào nguy hiểm nữa."),
                ("Wen", "Bà đã từng gánh cả thung lũng này một mình... Mình đã mang đủ Cánh Hoa và Kỷ Vật, mình tự giải quyết được."),
                ("Lumi", "Nhưng Wen vừa mới thấy trong hồi tưởng của Bà mà... Thôi được, em sẽ luôn bay sát bên Wen. Phía Bắc kia là Tàn Tích Gốc Rễ!")
            };

            GameRoot.Instance.Dialogue.StartQuickLines(lines, OnIntroFinished);
        }

        private void OnIntroFinished()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(Chapter5StateManager.FlagCh5SoloIntroDone, true);
            }
            GameEventBus.RaiseToastRequested("Chương 5: Gốc Rễ - Tiến về phía Bắc Đỉnh Sương Mù.");
        }
    }
}
