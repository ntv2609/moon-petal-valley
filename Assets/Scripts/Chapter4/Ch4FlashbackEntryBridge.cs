using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Chapter2;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Cau noi trong NorthForest_Chapter4: lang nghe su kien doc xong Phu Dieu 4
    /// (Co Gai Tre Cam Hop Go) de chuyen sang scene Hoi Tuong Flashback_TenNights.
    /// </summary>
    public class Ch4FlashbackEntryBridge : MonoBehaviour
    {
        private bool _launching;

        private void OnEnable()
        {
            Ch4AncientReliefInteractable.OnRelief4FlashbackRequested += HandleFlashbackRequested;
        }

        private void OnDisable()
        {
            Ch4AncientReliefInteractable.OnRelief4FlashbackRequested -= HandleFlashbackRequested;
        }

        private void HandleFlashbackRequested()
        {
            if (_launching) return;
            _launching = true;

            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.SetFlashbackRunning(true);
            }
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayUIClick();
            }

            SceneRoadFadeOverlay.TransitionToScene(Chapter4StateManager.FlashbackSceneName);
        }
    }
}
