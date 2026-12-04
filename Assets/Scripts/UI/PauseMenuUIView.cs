using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using MoonpetalValley.Core;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;

namespace MoonpetalValley.UI
{
    public class PauseMenuUIView : MonoBehaviour
    {
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TMP_Text saveStatusText;
        [SerializeField] private TMP_Text muteButtonText;
        [SerializeField] private Button btnResume;
        [SerializeField] private Button btnSave;
        [SerializeField] private Button btnLoad;
        [SerializeField] private Button btnMute;
        [SerializeField] private Button btnDeleteSave;

        [Header("Step 34 - Tutorial & Tips")]
        [SerializeField] private Button btnToggleTutorial;
        [SerializeField] private TMP_Text tutorialButtonText;
        [SerializeField] private Button btnOpenTips;
        [SerializeField] private GameObject tipsModalRoot;
        [SerializeField] private Button btnCloseTips;

        [Header("Step 36 - Main Menu & Quit")]
        [SerializeField] private Button btnMainMenu;
        [SerializeField] private Button btnQuitGame;

        private GameInputReader _input;
        private bool _isOpen;

        private bool _audioSlidersBuilt;
        private Slider _bgmSlider;
        private Slider _sfxSlider;
        private TMP_Text _bgmValueText;
        private TMP_Text _sfxValueText;
        private float _lastSfxPreviewTime;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);

            if (btnResume != null) btnResume.onClick.AddListener(Close);
            if (btnSave != null) btnSave.onClick.AddListener(OnClickSave);
            if (btnLoad != null) btnLoad.onClick.AddListener(OnClickLoad);
            if (btnMute != null) btnMute.onClick.AddListener(OnClickMute);
            if (btnDeleteSave != null) btnDeleteSave.onClick.AddListener(OnClickDeleteSave);
            if (btnToggleTutorial != null) btnToggleTutorial.onClick.AddListener(OnClickToggleTutorial);
            if (btnOpenTips != null) btnOpenTips.onClick.AddListener(OnClickOpenTips);
            if (btnCloseTips != null) btnCloseTips.onClick.AddListener(OnClickCloseTips);
            if (btnMainMenu != null) btnMainMenu.onClick.AddListener(OnClickMainMenu);
            if (btnQuitGame != null) btnQuitGame.onClick.AddListener(OnClickQuitGame);
        }

        private void Update()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.State == null) return;
            if (_input == null)
            {
                var p = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();
                if (p != null) _input = p.GetComponent<GameInputReader>();
            }
            if (_input == null) return;

            if (_input.PausePressed)
            {
                if (_isOpen && tipsModalRoot != null && tipsModalRoot.activeSelf)
                {
                    OnClickCloseTips();
                    return;
                }
                if (!_isOpen && GameRoot.Instance.State.IsGameplayActive) Open();
                else if (_isOpen) Close();
            }
        }

        public void Open()
        {
            _isOpen = true;
            if (panelRoot != null) panelRoot.SetActive(true);
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);
            EnsureAudioSlidersBuilt();
            GameRoot.Instance.State.SetState(GameState.PauseMenu);
            if (GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            RefreshLabels();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !Screen.fullScreen && !_isOpen &&
                GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.IsGameplayActive)
            {
                Open();
            }
        }

        public void Close()
        {
            _isOpen = false;
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            GameSettingsManager.Save();
            GameInputReader.SuppressMouseAction(0.22f);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null &&
                GameRoot.Instance.State.CurrentState == GameState.PauseMenu)
            {
                GameRoot.Instance.State.ReturnToGameplay();
            }
        }

        private void OnClickSave()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null) GameRoot.Instance.SaveLoad.SaveGame(false);
            RefreshLabels();
        }

        private void OnClickLoad()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null && GameRoot.Instance.SaveLoad.LoadGame())
            {
                Close();
            }
        }

        private void OnClickMute()
        {
            GameSettingsManager.IsMuted = !GameSettingsManager.IsMuted;
            GameSettingsManager.Save();
            if (!GameSettingsManager.IsMuted && GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.PlayUIClick();
            }
            RefreshLabels();
        }

        private void OnClickDeleteSave()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null) GameRoot.Instance.SaveLoad.DeleteSaveFile();
            RefreshLabels();
        }

        private void OnClickToggleTutorial()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.ToggleTutorialEnabled();
            }
            else if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                bool currentlySkipped = GameRoot.Instance.Flags.HasFlag(TutorialManager.FLAG_SKIPPED);
                GameRoot.Instance.Flags.SetFlag(TutorialManager.FLAG_SKIPPED, !currentlySkipped);
            }
            RefreshLabels();
        }

        private void OnClickOpenTips()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            if (tipsModalRoot != null) tipsModalRoot.SetActive(true);
        }

        private void OnClickCloseTips()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);
        }

        private void OnClickMainMenu()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            GameSettingsManager.Save();
            _isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (GameRoot.Instance != null && GameRoot.Instance.State != null) GameRoot.Instance.State.ReturnToGameplay();
            if (GameRoot.Instance != null && GameRoot.Instance.Scenes != null)
            {
                GameRoot.Instance.Scenes.LoadScene("MainMenu");
            }
            else
            {
                SceneManager.LoadScene("MainMenu");
            }
        }

        private void OnClickQuitGame()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            GameSettingsManager.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RefreshLabels()
        {
            if (saveStatusText != null && GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null)
            {
                var sl = GameRoot.Instance.SaveLoad;
                saveStatusText.text = sl.HasSaveFile()
                    ? "Bản lưu gần nhất: " + sl.LastSavedTimestamp
                    : "Chưa có bản lưu game (Tự động lưu mỗi khi đi ngủ)";
            }
            if (muteButtonText != null)
            {
                bool muted = GameSettingsManager.IsMuted || (GameRoot.Instance != null && GameRoot.Instance.Audio != null && GameRoot.Instance.Audio.IsMuted);
                muteButtonText.text = muted ? "Âm Thanh: ĐANG TẮT" : "Âm Thanh: ĐANG BẬT";
            }
            if (tutorialButtonText != null)
            {
                bool enabled = TutorialManager.Instance != null
                    ? TutorialManager.Instance.IsTutorialEnabled
                    : (GameRoot.Instance == null || GameRoot.Instance.Flags == null || !GameRoot.Instance.Flags.HasFlag(TutorialManager.FLAG_SKIPPED));
                tutorialButtonText.text = enabled ? "Gợi Ý Hướng Dẫn: ĐANG BẬT" : "Gợi Ý Hướng Dẫn: ĐÃ TẮT";
            }

            if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(GameSettingsManager.BgmVolume);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(GameSettingsManager.SfxVolume);
            UpdateVolumeTexts();
        }

        private void UpdateVolumeTexts()
        {
            if (_bgmValueText != null) _bgmValueText.text = Mathf.RoundToInt(GameSettingsManager.BgmVolume * 100f) + "%";
            if (_sfxValueText != null) _sfxValueText.text = Mathf.RoundToInt(GameSettingsManager.SfxVolume * 100f) + "%";
        }

        private void EnsureAudioSlidersBuilt()
        {
            if (_audioSlidersBuilt || panelRoot == null) return;
            _audioSlidersBuilt = true;

            TMP_FontAsset font = null;
            if (muteButtonText != null) font = muteButtonText.font;
            else if (saveStatusText != null) font = saveStatusText.font;
            else if (JuiceEffectsManager.Instance != null) font = JuiceEffectsManager.Instance.VnFont;

            Transform container = btnMute != null && btnMute.transform.parent != null
                ? btnMute.transform.parent
                : panelRoot.transform;
            bool hasVerticalLayout = container.GetComponent<VerticalLayoutGroup>() != null;

            GameObject box = new GameObject("AudioVolumeSlidersBox");
            if (hasVerticalLayout)
            {
                box.transform.SetParent(container, false);
                if (btnMute != null) box.transform.SetSiblingIndex(btnMute.transform.GetSiblingIndex() + 1);
                RectTransform brt = box.AddComponent<RectTransform>();
                brt.sizeDelta = new Vector2(0f, 84f);
                LayoutElement le = box.AddComponent<LayoutElement>();
                le.minHeight = 84f;
                le.preferredHeight = 84f;
            }
            else
            {
                box.transform.SetParent(panelRoot.transform, false);
                RectTransform brt = box.AddComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 0.0f);
                brt.anchorMax = new Vector2(0.5f, 0.0f);
                brt.pivot = new Vector2(0.5f, 0.0f);
                brt.anchoredPosition = new Vector2(0f, 24f);
                brt.sizeDelta = new Vector2(460f, 92f);
            }

            Image bg = box.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.09f, 0.14f, 0.90f);
            Outline outline = box.AddComponent<Outline>();
            outline.effectColor = new Color(0.76f, 0.62f, 0.36f, 0.75f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            VerticalLayoutGroup vlg = box.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 8, 8);
            vlg.spacing = 6f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            _bgmSlider = BuildSliderRow(box.transform, "Nhạc nền", font, GameSettingsManager.BgmVolume, out _bgmValueText, val =>
            {
                GameSettingsManager.BgmVolume = val;
                UpdateVolumeTexts();
            });

            _sfxSlider = BuildSliderRow(box.transform, "Hiệu ứng SFX", font, GameSettingsManager.SfxVolume, out _sfxValueText, val =>
            {
                GameSettingsManager.SfxVolume = val;
                UpdateVolumeTexts();
                if (Time.unscaledTime - _lastSfxPreviewTime >= 0.18f && GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                {
                    _lastSfxPreviewTime = Time.unscaledTime;
                    GameRoot.Instance.Audio.PlayUIClick();
                }
            });
        }

        private static Slider BuildSliderRow(
            Transform parent, string label, TMP_FontAsset font, float initialVal,
            out TMP_Text valueText, UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject row = new GameObject("Row_" + label);
            row.transform.SetParent(parent, false);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(row.transform, false);
            LayoutElement lblLe = lblGo.AddComponent<LayoutElement>();
            lblLe.minWidth = 128f;
            lblLe.preferredWidth = 128f;
            lblLe.preferredHeight = 28f;
            TextMeshProUGUI lblTmp = lblGo.AddComponent<TextMeshProUGUI>();
            if (font != null) lblTmp.font = font;
            lblTmp.text = label;
            lblTmp.fontSize = 16f;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = new Color(0.95f, 0.90f, 0.78f, 1f);
            lblTmp.alignment = TextAlignmentOptions.MidlineLeft;
            lblTmp.raycastTarget = false;

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            LayoutElement sLe = sliderGo.AddComponent<LayoutElement>();
            sLe.flexibleWidth = 1f;
            sLe.minWidth = 140f;
            sLe.preferredHeight = 24f;
            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            GameObject trackBg = new GameObject("Background");
            trackBg.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = trackBg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.30f);
            bgRt.anchorMax = new Vector2(1f, 0.70f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = trackBg.AddComponent<Image>();
            bgImg.color = new Color(0.24f, 0.22f, 0.28f, 1f);

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.30f);
            faRt.anchorMax = new Vector2(1f, 0.70f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.86f, 0.72f, 0.38f, 1f);

            GameObject handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(16f, 22f);
            Image hImg = handle.AddComponent<Image>();
            hImg.color = new Color(0.98f, 0.94f, 0.82f, 1f);

            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.SetValueWithoutNotify(initialVal);
            slider.onValueChanged.AddListener(onChanged);

            GameObject valGo = new GameObject("Value");
            valGo.transform.SetParent(row.transform, false);
            LayoutElement valLe = valGo.AddComponent<LayoutElement>();
            valLe.minWidth = 48f;
            valLe.preferredWidth = 48f;
            valLe.preferredHeight = 28f;
            TextMeshProUGUI valTmp = valGo.AddComponent<TextMeshProUGUI>();
            if (font != null) valTmp.font = font;
            valTmp.text = Mathf.RoundToInt(initialVal * 100f) + "%";
            valTmp.fontSize = 15f;
            valTmp.color = new Color(0.86f, 0.92f, 0.96f, 1f);
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            valTmp.raycastTarget = false;
            valueText = valTmp;

            return slider;
        }
    }
}
