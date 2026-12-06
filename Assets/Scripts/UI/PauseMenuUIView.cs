using System.Collections.Generic;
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

        // Dedicated Audio Settings Popup (replaces inline sliders & old mute toggle)
        private GameObject _audioModalRoot;
        private Slider _bgmSlider;
        private Slider _sfxSlider;
        private TMP_Text _bgmValueText;
        private TMP_Text _sfxValueText;
        private Image _bgmIconImage;
        private Image _sfxIconImage;
        private float _savedBgmBeforeMute = 0.7f;
        private float _savedSfxBeforeMute = 1.0f;
        private float _lastSfxPreviewTime;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);

            if (btnResume != null) btnResume.onClick.AddListener(Close);
            if (btnSave != null) btnSave.onClick.AddListener(OnClickSave);
            if (btnLoad != null) btnLoad.onClick.AddListener(OnClickLoad);
            if (btnMute != null) btnMute.onClick.AddListener(OnClickOpenAudioModal);
            if (btnDeleteSave != null) btnDeleteSave.onClick.AddListener(OnClickDeleteSave);
            if (btnToggleTutorial != null) btnToggleTutorial.onClick.AddListener(OnClickToggleTutorial);
            if (btnOpenTips != null) btnOpenTips.onClick.AddListener(OnClickOpenTips);
            if (btnCloseTips != null) btnCloseTips.onClick.AddListener(OnClickCloseTips);
            if (btnMainMenu != null) btnMainMenu.onClick.AddListener(OnClickMainMenu);
            if (btnQuitGame != null) btnQuitGame.onClick.AddListener(OnClickQuitGame);

            EnsurePauseMenuCleanLayout();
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
                if (_isOpen && _audioModalRoot != null && _audioModalRoot.activeSelf)
                {
                    CloseAudioModal();
                    return;
                }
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
            if (_audioModalRoot != null) _audioModalRoot.SetActive(false);
            EnsurePauseMenuCleanLayout();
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
            if (_audioModalRoot != null) _audioModalRoot.SetActive(false);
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

        private void OnClickOpenAudioModal()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            EnsureAudioModalBuilt();
            if (_audioModalRoot != null)
            {
                _audioModalRoot.SetActive(true);
                _audioModalRoot.transform.SetAsLastSibling();
                SyncAudioModalControls();
            }
        }

        private void CloseAudioModal()
        {
            GameSettingsManager.Save();
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null) GameRoot.Instance.Audio.PlayUIClick();
            if (_audioModalRoot != null) _audioModalRoot.SetActive(false);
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
            if (_audioModalRoot != null) _audioModalRoot.SetActive(false);
            if (tipsModalRoot != null) tipsModalRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            Time.timeScale = 1f;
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
            if (GameRoot.Instance != null && GameRoot.Instance.SaveLoad != null) GameRoot.Instance.SaveLoad.SaveGame(true);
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
                    ? $"Bản lưu gần nhất: {sl.LastSavedTimestamp}"
                    : "Chưa có bản lưu JSON nào";
            }

            if (muteButtonText != null)
            {
                muteButtonText.text = "Âm Thanh";
            }

            if (tutorialButtonText != null)
            {
                bool enabled = TutorialManager.Instance != null
                    ? TutorialManager.Instance.IsTutorialEnabled
                    : (GameRoot.Instance == null || GameRoot.Instance.Flags == null || !GameRoot.Instance.Flags.HasFlag(TutorialManager.FLAG_SKIPPED));
                tutorialButtonText.text = enabled ? "Gợi Ý Hướng Dẫn: ĐANG BẬT" : "Gợi Ý Hướng Dẫn: ĐÃ TẮT";
            }

            SyncAudioModalControls();
        }

        private void EnsurePauseMenuCleanLayout()
        {
            if (panelRoot == null) return;

            // Remove legacy inline AudioVolumeSlidersBox if present
            Transform oldInline = FindChildRecursive(panelRoot.transform, "AudioVolumeSlidersBox");
            if (oldInline != null)
            {
                oldInline.gameObject.SetActive(false);
                Destroy(oldInline.gameObject);
            }

            // Ensure Pause Menu card wraps all buttons cleanly with zero duplicates or overflow
            Transform container = btnResume != null ? btnResume.transform.parent : null;
            if (container != null)
            {
                // Strip any orphaned/duplicate Button children not in the 9 wired Pause Menu buttons
                HashSet<GameObject> validButtons = new HashSet<GameObject>();
                if (btnResume != null) validButtons.Add(btnResume.gameObject);
                if (btnSave != null) validButtons.Add(btnSave.gameObject);
                if (btnLoad != null) validButtons.Add(btnLoad.gameObject);
                if (btnMute != null) validButtons.Add(btnMute.gameObject);
                if (btnDeleteSave != null) validButtons.Add(btnDeleteSave.gameObject);
                if (btnOpenTips != null) validButtons.Add(btnOpenTips.gameObject);
                if (btnToggleTutorial != null) validButtons.Add(btnToggleTutorial.gameObject);
                if (btnMainMenu != null) validButtons.Add(btnMainMenu.gameObject);
                if (btnQuitGame != null) validButtons.Add(btnQuitGame.gameObject);

                for (int i = container.childCount - 1; i >= 0; i--)
                {
                    Transform child = container.GetChild(i);
                    if (child == null) continue;
                    Button childBtn = child.GetComponent<Button>();
                    if (childBtn != null && !validButtons.Contains(child.gameObject))
                    {
                        child.gameObject.SetActive(false);
                        Destroy(child.gameObject);
                    }
                }

                VerticalLayoutGroup vlg = container.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.padding = new RectOffset(22, 22, 18, 18);
                    vlg.spacing = 7f;
                    vlg.childForceExpandHeight = false;
                }
                ContentSizeFitter csf = container.GetComponent<ContentSizeFitter>();
                if (csf == null) csf = container.gameObject.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                Image cardImg = container.GetComponent<Image>();
                if (cardImg != null) MoonpetalUIStyler.ApplyPanel(cardImg, UIPanelStyle.DarkObsidian);

                RectTransform containerRt = container as RectTransform;
                if (containerRt != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(containerRt);
                }
            }

            // Unify every Pause Menu button cleanly (no muddy dark tints)
            if (btnResume != null) MoonpetalUIStyler.ApplyButton(btnResume, UIButtonStyle.Primary);
            if (btnSave != null) MoonpetalUIStyler.ApplyButton(btnSave, UIButtonStyle.Wood);
            if (btnLoad != null) MoonpetalUIStyler.ApplyButton(btnLoad, UIButtonStyle.Wood);
            if (btnMute != null) MoonpetalUIStyler.ApplyButton(btnMute, UIButtonStyle.Wood, muteButtonText);
            if (btnDeleteSave != null) MoonpetalUIStyler.ApplyButton(btnDeleteSave, UIButtonStyle.Wood);
            if (btnOpenTips != null) MoonpetalUIStyler.ApplyButton(btnOpenTips, UIButtonStyle.Wood);
            if (btnToggleTutorial != null) MoonpetalUIStyler.ApplyButton(btnToggleTutorial, UIButtonStyle.Wood, tutorialButtonText);
            if (btnMainMenu != null) MoonpetalUIStyler.ApplyButton(btnMainMenu, UIButtonStyle.Wood);
            if (btnQuitGame != null) MoonpetalUIStyler.ApplyButton(btnQuitGame, UIButtonStyle.Danger);
        }

        private void EnsureAudioModalBuilt()
        {
            if (_audioModalRoot != null || panelRoot == null) return;

            TMP_FontAsset font = saveStatusText != null ? saveStatusText.font : (muteButtonText != null ? muteButtonText.font : null);
            if (font == null && MoonpetalUITheme.Current != null) font = MoonpetalUITheme.Current.hudCleanFont;

            _audioModalRoot = new GameObject("AudioSettingsModal");
            _audioModalRoot.transform.SetParent(panelRoot.transform, false);
            RectTransform dimRt = _audioModalRoot.AddComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;
            Image dimImg = _audioModalRoot.AddComponent<Image>();
            MoonpetalUIStyler.ApplyDimmer(dimImg);

            GameObject card = new GameObject("AudioCard");
            card.transform.SetParent(_audioModalRoot.transform, false);
            RectTransform crt = card.AddComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(520f, 256f);
            Image cardImg = card.AddComponent<Image>();
            MoonpetalUIStyler.ApplyPanel(cardImg, UIPanelStyle.DarkObsidian);

            VerticalLayoutGroup vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 20, 20);
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Title
            GameObject titleGo = new GameObject("Title");
            titleGo.transform.SetParent(card.transform, false);
            LayoutElement titleLe = titleGo.AddComponent<LayoutElement>();
            titleLe.preferredHeight = 32f;
            TMP_Text titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "CÀI ĐẶT ÂM THANH";
            titleTmp.fontSize = 22f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = new Color(0.96f, 0.86f, 0.60f, 1f);
            if (font != null) titleTmp.font = font;

            // Gold divider
            GameObject divGo = new GameObject("Divider");
            divGo.transform.SetParent(card.transform, false);
            LayoutElement divLe = divGo.AddComponent<LayoutElement>();
            divLe.preferredHeight = 10f;
            Image divImg = divGo.AddComponent<Image>();
            MoonpetalUIStyler.ApplyDivider(divImg);

            // Row 1: BGM with clickable Music icon
            _bgmSlider = BuildAudioSliderRow(
                card.transform, "Nhạc nền", font, UIBarStyle.Stamina,
                out _bgmIconImage, out _bgmValueText,
                OnToggleBgmMuteIcon,
                val =>
                {
                    if (val > 0.001f)
                    {
                        _savedBgmBeforeMute = val;
                        if (GameSettingsManager.IsMuted) GameSettingsManager.IsMuted = false;
                    }
                    GameSettingsManager.BgmVolume = val;
                    SyncAudioModalControls();
                });

            // Row 2: SFX with clickable Speaker icon
            _sfxSlider = BuildAudioSliderRow(
                card.transform, "Hiệu ứng SFX", font, UIBarStyle.HP,
                out _sfxIconImage, out _sfxValueText,
                OnToggleSfxMuteIcon,
                val =>
                {
                    if (val > 0.001f)
                    {
                        _savedSfxBeforeMute = val;
                        if (GameSettingsManager.IsMuted) GameSettingsManager.IsMuted = false;
                    }
                    GameSettingsManager.SfxVolume = val;
                    SyncAudioModalControls();
                    if (val > 0.001f && Time.unscaledTime - _lastSfxPreviewTime >= 0.18f &&
                        GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                    {
                        _lastSfxPreviewTime = Time.unscaledTime;
                        GameRoot.Instance.Audio.PlayUIClick();
                    }
                });

            // Close button
            GameObject closeGo = new GameObject("BtnCloseAudio");
            closeGo.transform.SetParent(card.transform, false);
            LayoutElement closeLe = closeGo.AddComponent<LayoutElement>();
            closeLe.preferredHeight = 40f;
            Image closeImg = closeGo.AddComponent<Image>();
            Button closeBtn = closeGo.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            closeBtn.onClick.AddListener(CloseAudioModal);

            GameObject closeLblGo = new GameObject("Label");
            closeLblGo.transform.SetParent(closeGo.transform, false);
            RectTransform clRt = closeLblGo.AddComponent<RectTransform>();
            clRt.anchorMin = Vector2.zero;
            clRt.anchorMax = Vector2.one;
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;
            TMP_Text closeTmp = closeLblGo.AddComponent<TextMeshProUGUI>();
            closeTmp.text = "Đóng [Esc]";
            closeTmp.fontSize = 17f;
            closeTmp.fontStyle = FontStyles.Bold;
            closeTmp.alignment = TextAlignmentOptions.Center;
            if (font != null) closeTmp.font = font;
            MoonpetalUIStyler.ApplyButton(closeBtn, UIButtonStyle.Primary, closeTmp);

            _audioModalRoot.SetActive(false);
        }

        private void OnToggleBgmMuteIcon()
        {
            float cur = GameSettingsManager.IsMuted ? 0f : GameSettingsManager.BgmVolume;
            if (cur > 0.001f)
            {
                _savedBgmBeforeMute = cur;
                GameSettingsManager.BgmVolume = 0f;
            }
            else
            {
                if (GameSettingsManager.IsMuted) GameSettingsManager.IsMuted = false;
                GameSettingsManager.BgmVolume = _savedBgmBeforeMute > 0.05f ? _savedBgmBeforeMute : 0.7f;
            }
            GameSettingsManager.Save();
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null && GameSettingsManager.SfxVolume > 0.001f)
            {
                GameRoot.Instance.Audio.PlayUIClick();
            }
            SyncAudioModalControls();
        }

        private void OnToggleSfxMuteIcon()
        {
            float cur = GameSettingsManager.IsMuted ? 0f : GameSettingsManager.SfxVolume;
            if (cur > 0.001f)
            {
                _savedSfxBeforeMute = cur;
                GameSettingsManager.SfxVolume = 0f;
            }
            else
            {
                if (GameSettingsManager.IsMuted) GameSettingsManager.IsMuted = false;
                GameSettingsManager.SfxVolume = _savedSfxBeforeMute > 0.05f ? _savedSfxBeforeMute : 1.0f;
                if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
                {
                    GameRoot.Instance.Audio.PlayUIClick();
                }
            }
            GameSettingsManager.Save();
            SyncAudioModalControls();
        }

        private void SyncAudioModalControls()
        {
            float bgm = GameSettingsManager.IsMuted ? 0f : GameSettingsManager.BgmVolume;
            float sfx = GameSettingsManager.IsMuted ? 0f : GameSettingsManager.SfxVolume;
            if (bgm > 0.01f) _savedBgmBeforeMute = bgm;
            if (sfx > 0.01f) _savedSfxBeforeMute = sfx;

            if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(bgm);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfx);
            if (_bgmValueText != null) _bgmValueText.text = bgm <= 0.001f ? "Tắt" : $"{Mathf.RoundToInt(bgm * 100f)}%";
            if (_sfxValueText != null) _sfxValueText.text = sfx <= 0.001f ? "Tắt" : $"{Mathf.RoundToInt(sfx * 100f)}%";

            MoonpetalUITheme theme = MoonpetalUITheme.Current;
            if (theme != null)
            {
                if (_bgmIconImage != null)
                {
                    _bgmIconImage.sprite = bgm > 0.001f ? theme.iconMusicOn : theme.iconMusicOff;
                    _bgmIconImage.color = Color.white;
                }
                if (_sfxIconImage != null)
                {
                    _sfxIconImage.sprite = sfx > 0.001f ? theme.iconSfxOn : theme.iconSfxOff;
                    _sfxIconImage.color = Color.white;
                }
            }
        }

        private static Slider BuildAudioSliderRow(
            Transform parent, string label, TMP_FontAsset font, UIBarStyle barStyle,
            out Image iconImage, out TMP_Text valueText,
            UnityEngine.Events.UnityAction onIconClick,
            UnityEngine.Events.UnityAction<float> onChanged)
        {
            GameObject row = new GameObject("Row_" + label);
            row.transform.SetParent(parent, false);
            LayoutElement rowLe = row.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 40f;
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Clickable Icon Toggle Button
            GameObject iconBtnGo = new GameObject("BtnIcon_" + label);
            iconBtnGo.transform.SetParent(row.transform, false);
            LayoutElement iconLe = iconBtnGo.AddComponent<LayoutElement>();
            iconLe.minWidth = 36f;
            iconLe.preferredWidth = 36f;
            iconLe.preferredHeight = 36f;
            iconImage = iconBtnGo.AddComponent<Image>();
            iconImage.preserveAspect = true;
            Button iconBtn = iconBtnGo.AddComponent<Button>();
            iconBtn.targetGraphic = iconImage;
            iconBtn.onClick.AddListener(onIconClick);

            // Label
            GameObject lblGo = new GameObject("Label");
            lblGo.transform.SetParent(row.transform, false);
            LayoutElement lblLe = lblGo.AddComponent<LayoutElement>();
            lblLe.minWidth = 112f;
            lblLe.preferredWidth = 112f;
            lblLe.preferredHeight = 28f;
            TMP_Text lblTmp = lblGo.AddComponent<TextMeshProUGUI>();
            lblTmp.text = label;
            lblTmp.fontSize = 16f;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.color = new Color(0.98f, 0.94f, 0.84f, 1f);
            lblTmp.alignment = TextAlignmentOptions.MidlineLeft;
            if (font != null) lblTmp.font = font;

            // Slider
            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            LayoutElement sLe = sliderGo.AddComponent<LayoutElement>();
            sLe.flexibleWidth = 1f;
            sLe.minWidth = 140f;
            sLe.preferredHeight = 26f;
            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            GameObject trackBg = new GameObject("Background");
            trackBg.transform.SetParent(sliderGo.transform, false);
            RectTransform bgRt = trackBg.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            trackBg.AddComponent<Image>();

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.28f);
            faRt.anchorMax = new Vector2(1f, 0.72f);
            faRt.offsetMin = new Vector2(3f, 0f);
            faRt.offsetMax = new Vector2(-3f, 0f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.AddComponent<Image>();

            GameObject handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(10f, 0f);
            haRt.offsetMax = new Vector2(-10f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(22f, 22f);
            Image hImg = handle.AddComponent<Image>();

            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            MoonpetalUIStyler.ApplySlider(slider, barStyle);
            slider.onValueChanged.AddListener(onChanged);

            // Percentage / Muted label
            GameObject valGo = new GameObject("Value");
            valGo.transform.SetParent(row.transform, false);
            LayoutElement valLe = valGo.AddComponent<LayoutElement>();
            valLe.minWidth = 50f;
            valLe.preferredWidth = 50f;
            valLe.preferredHeight = 28f;
            TMP_Text valTmp = valGo.AddComponent<TextMeshProUGUI>();
            valTmp.fontSize = 15f;
            valTmp.fontStyle = FontStyles.Bold;
            valTmp.color = new Color(0.92f, 0.94f, 0.96f, 1f);
            valTmp.alignment = TextAlignmentOptions.MidlineRight;
            if (font != null) valTmp.font = font;
            valueText = valTmp;

            return slider;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == targetName) return c;
                Transform found = FindChildRecursive(c, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
