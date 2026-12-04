using System.Collections.Generic;
using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Dieu phoi khu vuc Bong Vong (HollowEcho) & Re Suong (Mist Roots) o phia Bac Khu 2 Rung Suong.
    /// Hien thi goi y 1 lan khi Bong Vong dau tien thuc giac va cap nhat co khi Re Suong da mo loi.
    /// </summary>
    public class Ch4MistWoodsEncounterController : MonoBehaviour
    {
        public const string FlagMistRootsCleared = "flag_ch4_mist_roots_cleared";
        public const string FlagHollowEchoTipShown = "flag_ch4_hollow_echo_tip_shown";

        [SerializeField] private List<Ch4HollowEchoController> hollowEchoes = new List<Ch4HollowEchoController>();
        [SerializeField] private List<Ch4MistRootObstacle> mistRoots = new List<Ch4MistRootObstacle>();

        private bool _tipShownThisSession;

        private void Start()
        {
            for (int i = 0; i < hollowEchoes.Count; i++)
            {
                if (hollowEchoes[i] != null)
                {
                    hollowEchoes[i].SetCallbacks(HandleEchoAwakened, HandleEchoDefeated);
                }
            }

            for (int i = 0; i < mistRoots.Count; i++)
            {
                if (mistRoots[i] != null)
                {
                    mistRoots[i].SetOnCutCallback(HandleMistRootCut);
                }
            }
        }

        private void HandleEchoAwakened(Ch4HollowEchoController echo)
        {
            if (_tipShownThisSession) return;
            bool alreadyShown = GameRoot.Instance != null &&
                                GameRoot.Instance.Flags != null &&
                                GameRoot.Instance.Flags.HasFlag(FlagHollowEchoTipShown);
            if (alreadyShown) return;

            _tipShownThisSession = true;
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag(FlagHollowEchoTipShown, true);
            }
            GameEventBus.RaiseToastRequested("Bóng Vọng lặp lại đường đi của chị sau 2 giây! Hãy đổi nhịp di chuyển hoặc bấm [Q] Xung Ánh Trăng!");
        }

        private void HandleEchoDefeated(Ch4HollowEchoController echo)
        {
            int remaining = 0;
            for (int i = 0; i < hollowEchoes.Count; i++)
            {
                if (hollowEchoes[i] != null && !hollowEchoes[i].IsDefeated) remaining++;
            }
            if (remaining == 0)
            {
                GameEventBus.RaiseToastRequested("Bóng Vọng trong Rừng Sương Cổ đã tan biến!");
            }
        }

        private void HandleMistRootCut(Ch4MistRootObstacle root)
        {
            if (root != null && root.IsMainGateRoot)
            {
                if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
                {
                    GameRoot.Instance.Flags.SetFlag(FlagMistRootsCleared, true);
                }
            }
        }
    }
}
