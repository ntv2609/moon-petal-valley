using TMPro;
using UnityEngine;

namespace MoonpetalValley.UI
{
    public enum UIPanelStyle
    {
        DarkObsidian,
        Parchment,
        Dialogue,
        Nameplate,
        PortraitFrame,
        CardRow,
        BannerOrnate,
        ChatBubble,
        CutsceneFrame
    }

    public enum UIButtonStyle
    {
        Wood,
        Primary,
        Danger,
        Parchment,
        Close
    }

    public enum UISlotStyle
    {
        Normal,
        Selected,
        Quick
    }

    public enum UIBarStyle
    {
        HP,
        Stamina,
        Boss,
        Standard
    }

    /// <summary>
    /// Single Source of Truth for Moonpetal Valley Cozy Pixel-Art UI.
    /// Stored at Assets/Resources/UI/MoonpetalUITheme.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "MoonpetalUITheme", menuName = "Moonpetal Valley/UI Theme")]
    public class MoonpetalUITheme : ScriptableObject
    {
        public const string ResourcesPath = "UI/MoonpetalUITheme";

        private static MoonpetalUITheme _cached;

        public static MoonpetalUITheme Current
        {
            get
            {
                if (_cached == null)
                {
                    _cached = Resources.Load<MoonpetalUITheme>(ResourcesPath);
                }
                return _cached;
            }
        }

        public static void ClearCache()
        {
            _cached = null;
        }

        [Header("Panels & Frames (9-Slice)")]
        public Sprite panelDarkObsidian;
        public Sprite panelParchment;
        public Sprite panelDialogue;
        public Sprite panelNameplate;
        public Sprite panelPortraitFrame;
        public Sprite panelCardRow;
        public Sprite panelBannerOrnate;
        public Sprite panelChatBubble;
        public Sprite panelCutsceneFrame;

        [Header("Buttons (9-Slice)")]
        public Sprite buttonWood;
        public Sprite buttonPrimary;
        public Sprite buttonDanger;
        public Sprite buttonParchment;
        public Sprite buttonClose;

        [Header("Slots & Badges")]
        public Sprite slotNormal;
        public Sprite slotSelected;
        public Sprite slotQuick;
        public Sprite badgeCombo;

        [Header("Bars, Sliders & Scrollbars")]
        public Sprite barFrame;
        public Sprite barFillHp;
        public Sprite barFillStamina;
        public Sprite barFillBoss;
        public Sprite barBossFrame;
        public Sprite sliderTrack;
        public Sprite sliderKnob;

        [Header("Icons & Ornaments")]
        public Sprite iconLightHp;
        public Sprite iconStamina;
        public Sprite dividerGold;
        public Sprite iconMusicOn;
        public Sprite iconMusicOff;
        public Sprite iconSfxOn;
        public Sprite iconSfxOff;

        [Header("Unified Vietnamese Fonts")]
        public TMP_FontAsset menuFont;
        public TMP_FontAsset storyFont;
        public TMP_FontAsset hudCleanFont;
        public TMP_FontAsset dynamicFont;

        [Header("Unified Cozy Moonlit Color Palette")]
        public Color titleGold = new Color(0.96f, 0.86f, 0.60f, 1f);
        public Color bodyLight = new Color(0.98f, 0.95f, 0.87f, 1f);
        public Color bodyInkParchment = new Color(0.18f, 0.12f, 0.08f, 1f);
        public Color subtitleMuted = new Color(0.84f, 0.80f, 0.72f, 1f);
        public Color accentMoonlight = new Color(0.56f, 0.91f, 0.97f, 1f);
        public Color accentAmber = new Color(0.96f, 0.78f, 0.36f, 1f);
        public Color accentCrimson = new Color(0.88f, 0.42f, 0.38f, 1f);
        public Color accentEmerald = new Color(0.52f, 0.78f, 0.38f, 1f);
        public Color modalDimmer = new Color(0.05f, 0.04f, 0.08f, 0.74f);

        public Sprite GetPanelSprite(UIPanelStyle style)
        {
            switch (style)
            {
                case UIPanelStyle.DarkObsidian: return panelDarkObsidian;
                case UIPanelStyle.Parchment: return panelParchment;
                case UIPanelStyle.Dialogue: return panelDialogue != null ? panelDialogue : panelParchment;
                case UIPanelStyle.Nameplate: return panelNameplate != null ? panelNameplate : panelDarkObsidian;
                case UIPanelStyle.PortraitFrame: return panelPortraitFrame != null ? panelPortraitFrame : slotSelected;
                case UIPanelStyle.CardRow: return panelCardRow != null ? panelCardRow : panelDarkObsidian;
                case UIPanelStyle.BannerOrnate: return panelBannerOrnate != null ? panelBannerOrnate : panelDarkObsidian;
                case UIPanelStyle.ChatBubble: return panelChatBubble != null ? panelChatBubble : panelParchment;
                case UIPanelStyle.CutsceneFrame: return panelCutsceneFrame != null ? panelCutsceneFrame : panelDarkObsidian;
                default: return panelDarkObsidian;
            }
        }

        public Sprite GetButtonSprite(UIButtonStyle style)
        {
            switch (style)
            {
                case UIButtonStyle.Primary: return buttonPrimary != null ? buttonPrimary : buttonWood;
                case UIButtonStyle.Danger: return buttonDanger != null ? buttonDanger : buttonWood;
                case UIButtonStyle.Parchment: return buttonParchment != null ? buttonParchment : buttonWood;
                case UIButtonStyle.Close: return buttonClose != null ? buttonClose : buttonDanger;
                default: return buttonWood;
            }
        }

        public Sprite GetSlotSprite(UISlotStyle style)
        {
            switch (style)
            {
                case UISlotStyle.Selected: return slotSelected != null ? slotSelected : slotNormal;
                case UISlotStyle.Quick: return slotQuick != null ? slotQuick : slotNormal;
                default: return slotNormal;
            }
        }

        public Sprite GetBarFrameSprite(UIBarStyle style)
        {
            if (style == UIBarStyle.Boss && barBossFrame != null) return barBossFrame;
            return barFrame;
        }

        public Sprite GetBarFillSprite(UIBarStyle style)
        {
            switch (style)
            {
                case UIBarStyle.Stamina: return barFillStamina != null ? barFillStamina : barFillHp;
                case UIBarStyle.Boss: return barFillBoss != null ? barFillBoss : barFillHp;
                default: return barFillHp;
            }
        }
    }
}
