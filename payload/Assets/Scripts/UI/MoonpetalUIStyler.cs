using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MoonpetalValley.UI
{
    /// <summary>
    /// Static helper to apply the unified High-Fantasy Classic UI language consistently
    /// across both runtime-built UIs and Editor AutoBuilder passes.
    /// Zero allocation, Unity 6.6 safe (no ?? or ?. on UnityEngine.Object).
    /// </summary>
    public static class MoonpetalUIStyler
    {
        public static MoonpetalUITheme Theme
        {
            get { return MoonpetalUITheme.Current; }
        }

        public static void RemoveProceduralOutline(GameObject go)
        {
            if (go == null) return;
            Outline ol = go.GetComponent<Outline>();
            if (ol != null)
            {
                ol.enabled = false;
            }
        }

        public static void ApplyDimmer(Image img, MoonpetalUITheme themeOverride = null)
        {
            if (img == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            img.sprite = null;
            img.color = theme != null ? theme.modalDimmer : new Color(0.03f, 0.03f, 0.06f, 0.76f);
        }

        public static void ApplyPanel(Image img, UIPanelStyle style, MoonpetalUITheme themeOverride = null, bool stripOutline = true)
        {
            if (img == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Sprite sp = theme.GetPanelSprite(style);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = Color.white;
                if (stripOutline) RemoveProceduralOutline(img.gameObject);
            }
        }

        public static void ApplyButton(Button btn, UIButtonStyle style, TMP_Text label = null, MoonpetalUITheme themeOverride = null)
        {
            if (btn == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                Sprite sp = theme.GetButtonSprite(style);
                if (sp != null)
                {
                    img.sprite = sp;
                    img.type = style == UIButtonStyle.Close ? Image.Type.Simple : Image.Type.Sliced;
                    img.preserveAspect = style == UIButtonStyle.Close;
                    img.pixelsPerUnitMultiplier = 1f;
                    img.color = Color.white;
                    RemoveProceduralOutline(img.gameObject);
                }
            }

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.04f, 0.94f, 1f);
            cb.pressedColor = new Color(0.82f, 0.78f, 0.72f, 1f);
            cb.selectedColor = new Color(1.04f, 1.00f, 0.90f, 1f);
            cb.disabledColor = new Color(0.55f, 0.54f, 0.56f, 0.78f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            if (label == null)
            {
                label = btn.GetComponentInChildren<TMP_Text>(true);
            }
            if (label != null)
            {
                label.color = style == UIButtonStyle.Parchment ? theme.bodyInkParchment : theme.bodyLight;
            }
        }

        public static void ApplyButtonImage(Image img, UIButtonStyle style, MoonpetalUITheme themeOverride = null)
        {
            if (img == null) return;
            Button btn = img.GetComponent<Button>();
            if (btn != null)
            {
                ApplyButton(btn, style, null, themeOverride);
                return;
            }
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;
            Sprite sp = theme.GetButtonSprite(style);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = style == UIButtonStyle.Close ? Image.Type.Simple : Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = Color.white;
                RemoveProceduralOutline(img.gameObject);
            }
        }

        public static void ApplySlot(Image img, UISlotStyle style, MoonpetalUITheme themeOverride = null)
        {
            if (img == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Sprite sp = theme.GetSlotSprite(style);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = Color.white;
                RemoveProceduralOutline(img.gameObject);
            }
        }

        public static void ApplyBadge(Image img, MoonpetalUITheme themeOverride = null)
        {
            if (img == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null || theme.badgeCombo == null) return;

            img.sprite = theme.badgeCombo;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Color.white;
            RemoveProceduralOutline(img.gameObject);
        }

        public static void ApplyBarFrame(Image frameImg, UIBarStyle style, MoonpetalUITheme themeOverride = null)
        {
            if (frameImg == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Sprite sp = theme.GetBarFrameSprite(style);
            if (sp != null)
            {
                frameImg.sprite = sp;
                frameImg.type = Image.Type.Sliced;
                frameImg.pixelsPerUnitMultiplier = 1f;
                frameImg.color = Color.white;
                RemoveProceduralOutline(frameImg.gameObject);
            }
        }

        public static void ApplyBarFill(Image fillImg, UIBarStyle style, bool useFilledMode = false, MoonpetalUITheme themeOverride = null)
        {
            if (fillImg == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Sprite sp = theme.GetBarFillSprite(style);
            if (sp != null)
            {
                fillImg.sprite = sp;
                if (useFilledMode)
                {
                    fillImg.type = Image.Type.Filled;
                    fillImg.fillMethod = Image.FillMethod.Horizontal;
                    fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
                }
                else
                {
                    fillImg.type = Image.Type.Sliced;
                    fillImg.pixelsPerUnitMultiplier = 1f;
                }
                fillImg.color = Color.white;
            }
        }

        public static void ApplySlider(Slider slider, UIBarStyle fillStyle = UIBarStyle.Stamina, MoonpetalUITheme themeOverride = null)
        {
            if (slider == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Transform bgT = slider.transform.Find("Background");
            if (bgT == null) bgT = slider.transform.Find("TrackBg");
            if (bgT != null)
            {
                Image bgImg = bgT.GetComponent<Image>();
                if (bgImg != null && theme.sliderTrack != null)
                {
                    bgImg.sprite = theme.sliderTrack;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.pixelsPerUnitMultiplier = 1f;
                    bgImg.color = Color.white;
                }
            }

            if (slider.fillRect != null)
            {
                Image fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    ApplyBarFill(fillImg, fillStyle, false, theme);
                }
            }

            if (slider.handleRect != null)
            {
                Image handleImg = slider.handleRect.GetComponent<Image>();
                if (handleImg != null && theme.sliderKnob != null)
                {
                    handleImg.sprite = theme.sliderKnob;
                    handleImg.type = Image.Type.Simple;
                    handleImg.preserveAspect = true;
                    handleImg.color = Color.white;
                }
            }
        }

        public static void ApplyScrollbar(Scrollbar sb, MoonpetalUITheme themeOverride = null)
        {
            if (sb == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null) return;

            Image trackImg = sb.GetComponent<Image>();
            if (trackImg != null && theme.sliderTrack != null)
            {
                trackImg.sprite = theme.sliderTrack;
                trackImg.type = Image.Type.Sliced;
                trackImg.pixelsPerUnitMultiplier = 1f;
                trackImg.color = Color.white;
            }

            if (sb.handleRect != null)
            {
                Image handleImg = sb.handleRect.GetComponent<Image>();
                if (handleImg != null && theme.buttonWood != null)
                {
                    handleImg.sprite = theme.buttonWood;
                    handleImg.type = Image.Type.Sliced;
                    handleImg.pixelsPerUnitMultiplier = 1f;
                    handleImg.color = Color.white;
                }
            }
        }

        public static void ApplyDivider(Image img, MoonpetalUITheme themeOverride = null)
        {
            if (img == null) return;
            MoonpetalUITheme theme = themeOverride != null ? themeOverride : Theme;
            if (theme == null || theme.dividerGold == null) return;

            img.sprite = theme.dividerGold;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
        }
    }
}
