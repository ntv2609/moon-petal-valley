using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MoonpetalValley.Core
{
    public static class GameSettingsManager
    {
        public const string KEY_BGM = "mv_bgm_vol";
        public const string KEY_SFX = "mv_sfx_vol";
        public const string KEY_MUTE = "mv_muted";
        public const string KEY_FULLSCREEN = "mv_fullscreen";
        public const string KEY_RES_INDEX = "mv_res_index";
        public const string KEY_TUTORIAL = "mv_tutorial_enabled";

        public static readonly Vector2Int[] SupportedResolutions = new[]
        {
            new Vector2Int(1920, 1080),
            new Vector2Int(1600, 900),
            new Vector2Int(1440, 900),
            new Vector2Int(1366, 768),
            new Vector2Int(1280, 800),
            new Vector2Int(1280, 720)
        };

        private static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitOnLoad()
        {
            if (!_initialized)
            {
                _initialized = true;
                SceneManager.sceneLoaded += (_, __) => ApplyAudioAndFlags();
            }

            bool shouldApplyDisplay = !Application.isEditor && PlayerPrefs.HasKey(KEY_FULLSCREEN);
            ApplyAllSettings(shouldApplyDisplay);
        }

        public static Vector2Int GetNativeResolution()
        {
            if (Display.main != null && Display.main.systemWidth > 0 && Display.main.systemHeight > 0)
            {
                return new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            }

            Resolution current = Screen.currentResolution;
            if (current.width > 0 && current.height > 0)
            {
                return new Vector2Int(current.width, current.height);
            }

            return new Vector2Int(1920, 1080);
        }

        public static Vector2Int[] GetWindowedResolutions()
        {
            Vector2Int native = GetNativeResolution();
            List<Vector2Int> valid = new List<Vector2Int>(SupportedResolutions.Length);

            for (int i = 0; i < SupportedResolutions.Length; i++)
            {
                Vector2Int r = SupportedResolutions[i];
                if (r.x < native.x && r.y < native.y)
                {
                    valid.Add(r);
                }
            }

            if (valid.Count == 0)
            {
                int fallbackW = Mathf.Max(640, native.x - 160);
                int fallbackH = Mathf.Max(360, native.y - 120);
                valid.Add(new Vector2Int(fallbackW, fallbackH));
            }

            return valid.ToArray();
        }

        public static Vector2Int GetCurrentWindowedResolution()
        {
            Vector2Int[] list = GetWindowedResolutions();
            int idx = Mathf.Clamp(ResolutionIndex, 0, list.Length - 1);
            return list[idx];
        }

        public static float BgmVolume
        {
            get => PlayerPrefs.GetFloat(KEY_BGM, 0.70f);
            set
            {
                PlayerPrefs.SetFloat(KEY_BGM, Mathf.Clamp01(value));
                ApplyAudioAndFlags();
            }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(KEY_SFX, 1.00f);
            set
            {
                PlayerPrefs.SetFloat(KEY_SFX, Mathf.Clamp01(value));
                ApplyAudioAndFlags();
            }
        }

        public static bool IsMuted
        {
            get => PlayerPrefs.GetInt(KEY_MUTE, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KEY_MUTE, value ? 1 : 0);
                ApplyAudioAndFlags();
            }
        }

        public static bool IsFullscreen
        {
            get => PlayerPrefs.GetInt(KEY_FULLSCREEN, Screen.fullScreen ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(KEY_FULLSCREEN, value ? 1 : 0);
                ApplyDisplaySettings();
            }
        }

        public static int ResolutionIndex
        {
            get
            {
                Vector2Int[] list = GetWindowedResolutions();
                return Mathf.Clamp(PlayerPrefs.GetInt(KEY_RES_INDEX, 0), 0, list.Length - 1);
            }
            set
            {
                Vector2Int[] list = GetWindowedResolutions();
                int len = list.Length;
                int clamped = ((value % len) + len) % len;
                PlayerPrefs.SetInt(KEY_RES_INDEX, clamped);
                ApplyDisplaySettings();
            }
        }

        public static bool TutorialHintsEnabled
        {
            get => PlayerPrefs.GetInt(KEY_TUTORIAL, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(KEY_TUTORIAL, value ? 1 : 0);
                ApplyTutorialFlag();
            }
        }

        public static void ApplyAllSettings(bool applyDisplay)
        {
            ApplyAudioAndFlags();
            if (applyDisplay) ApplyDisplaySettings();
        }

        public static void ApplyAudioAndFlags()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Audio != null)
            {
                GameRoot.Instance.Audio.SetBgmVolume(BgmVolume);
                GameRoot.Instance.Audio.SetSfxVolume(SfxVolume);
                GameRoot.Instance.Audio.SetMuted(IsMuted);
            }
        }

        private static void ApplyTutorialFlag()
        {
            if (GameRoot.Instance != null && GameRoot.Instance.Flags != null)
            {
                GameRoot.Instance.Flags.SetFlag("flag_tutorial_skipped", !TutorialHintsEnabled);
            }
        }

        public static void ApplyDisplaySettings()
        {
            if (IsFullscreen)
            {
                Vector2Int native = GetNativeResolution();
                Screen.SetResolution(native.x, native.y, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Vector2Int winRes = GetCurrentWindowedResolution();
                Screen.SetResolution(winRes.x, winRes.y, FullScreenMode.Windowed);
            }
        }

        public static void Save()
        {
            PlayerPrefs.Save();
        }
    }
}
