using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MoonpetalValley.UI;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Idempotent Editor Builder & Validator for the High-Fantasy Classic Unified UI Overhaul.
    /// - Configures exact 9-slice borders & high-res Bilinear settings on all 28 UI PNGs.
    /// - Creates/updates Assets/Resources/UI/MoonpetalUITheme.asset.
    /// - Upgrades GameRoot.prefab, MainMenu.unity, and all Chapter scenes' player-facing UIs.
    /// - Explicitly skips F1 Debug UI (RuntimeDebugOverlay / DebugCanvas) per user decision.
    /// </summary>
    public static class AutoBuilder_UIUnified
    {
        private const string UiSpriteRoot = "Assets/Art/Sprites/UI";
        private const string ThemeAssetPath = "Assets/Resources/UI/MoonpetalUITheme.asset";
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";

        private static readonly string[] ScenePaths = new[]
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/MoonpetalValley_MVP.unity",
            "Assets/Scenes/Riverbank_Chapter2.unity",
            "Assets/Scenes/WestSwamp_Chapter2.unity",
            "Assets/Scenes/NorthForest_Chapter4.unity",
            "Assets/Scenes/Flashback_TenNights.unity"
        };

        private struct SpriteSpec
        {
            public string FileName;
            public Vector4 Border; // (L, B, R, T)
            public SpriteSpec(string file, float l, float b, float r, float t)
            {
                FileName = file;
                Border = new Vector4(l, b, r, t);
            }
        }

        private static readonly SpriteSpec[] AllSpecs = new[]
        {
            new SpriteSpec("ui_panel_dark_wood.png",       44, 44, 44, 44),
            new SpriteSpec("ui_panel_wood_parchment.png",  44, 44, 44, 44),
            new SpriteSpec("ui_panel_dialogue.png",        52, 44, 52, 44),
            new SpriteSpec("ui_panel_nameplate.png",       32, 16, 32, 16),
            new SpriteSpec("ui_panel_portrait_frame.png",  28, 28, 28, 28),
            new SpriteSpec("ui_panel_card_row.png",        24, 20, 24, 20),
            new SpriteSpec("ui_panel_banner_ornate.png",   48, 20, 48, 20),
            new SpriteSpec("ui_panel_chat_bubble.png",     28, 24, 28, 24),
            new SpriteSpec("ui_panel_cutscene_frame.png",  36, 16, 36, 16),

            new SpriteSpec("ui_button_wood.png",           24, 18, 24, 18),
            new SpriteSpec("ui_button_primary.png",        24, 18, 24, 18),
            new SpriteSpec("ui_button_danger.png",         24, 18, 24, 18),
            new SpriteSpec("ui_button_parchment.png",      24, 18, 24, 18),
            new SpriteSpec("ui_button_close.png",           0,  0,  0,  0),

            new SpriteSpec("ui_slot_normal.png",           18, 18, 18, 18),
            new SpriteSpec("ui_slot_selected.png",         18, 18, 18, 18),
            new SpriteSpec("ui_slot_quick.png",            18, 18, 18, 18),
            new SpriteSpec("ui_badge_combo.png",           28, 18, 28, 18),

            new SpriteSpec("ui_bar_frame.png",             24, 12, 24, 12),
            new SpriteSpec("ui_bar_fill_hp.png",            8,  6,  8,  6),
            new SpriteSpec("ui_bar_fill_stamina.png",       8,  6,  8,  6),
            new SpriteSpec("ui_bar_fill_boss.png",          8,  6,  8,  6),
            new SpriteSpec("ui_bar_boss_frame.png",        44, 16, 44, 16),
            new SpriteSpec("ui_slider_track.png",          12,  8, 12,  8),
            new SpriteSpec("ui_slider_knob.png",            0,  0,  0,  0),

            new SpriteSpec("ui_icon_light_hp.png",          0,  0,  0,  0),
            new SpriteSpec("ui_icon_stamina.png",           0,  0,  0,  0),
            new SpriteSpec("ui_divider_gold.png",          48,  0, 48,  0),
        };

        [MenuItem("Moonpetal/UI Overhaul/1. Build & Sync Unified High-Fantasy UI", false, 100)]
        public static void BuildAndSyncAll()
        {
            Debug.Log("[UI Overhaul] Starting Unified High-Fantasy Classic UI Build & Sync...");
            ConfigureAllSpriteImporters();
            MoonpetalUITheme theme = CreateOrUpdateThemeAsset();
            if (theme == null)
            {
                Debug.LogError("[UI Overhaul] Failed to create/load MoonpetalUITheme.asset!");
                return;
            }

            int prefabTouched = UpgradeGameRootPrefab(theme);
            int scenesTouched = UpgradeAllScenes(theme);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            MoonpetalUITheme.ClearCache();

            Debug.Log($"[UI Overhaul] DONE! Configured {AllSpecs.Length} sprites, updated GameRoot ({prefabTouched} UI nodes) and {scenesTouched} scenes.");
        }

        [MenuItem("Moonpetal/UI Overhaul/2. Validate Unified UI", false, 101)]
        public static void ValidateAll()
        {
            int missing = 0;
            foreach (SpriteSpec spec in AllSpecs)
            {
                string path = $"{UiSpriteRoot}/{spec.FileName}";
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp == null)
                {
                    Debug.LogError($"[UI Validate] MISSING sprite: {path}");
                    missing++;
                }
                else if (spec.Border != Vector4.zero && sp.border != spec.Border)
                {
                    Debug.LogWarning($"[UI Validate] Border mismatch on {spec.FileName}: actual={sp.border}, expected={spec.Border}");
                }
            }

            MoonpetalUITheme theme = AssetDatabase.LoadAssetAtPath<MoonpetalUITheme>(ThemeAssetPath);
            if (theme == null)
            {
                Debug.LogError($"[UI Validate] MISSING theme asset: {ThemeAssetPath}");
                missing++;
            }
            else if (theme.panelDarkObsidian == null || theme.panelDialogue == null || theme.buttonPrimary == null || theme.barBossFrame == null || theme.sliderKnob == null)
            {
                Debug.LogError("[UI Validate] MoonpetalUITheme.asset has unassigned sprite slots! Re-run Build & Sync.");
                missing++;
            }

            if (missing == 0)
            {
                Debug.Log($"[UI Validate] PASS! All {AllSpecs.Length} High-Fantasy UI sprites & MoonpetalUITheme.asset verified 100%.");
            }
            else
            {
                Debug.LogError($"[UI Validate] FAILED with {missing} issue(s).");
            }
        }

        private static void ConfigureAllSpriteImporters()
        {
            foreach (SpriteSpec spec in AllSpecs)
            {
                string path = $"{UiSpriteRoot}/{spec.FileName}";
                TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null)
                {
                    Debug.LogWarning($"[UI Overhaul] Sprite not found at {path}");
                    continue;
                }

                bool dirty = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; dirty = true; }
                if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; dirty = true; }
                if (Mathf.Abs(imp.spritePixelsPerUnit - 100f) > 0.01f) { imp.spritePixelsPerUnit = 100f; dirty = true; }
                if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (imp.spriteBorder != spec.Border) { imp.spriteBorder = spec.Border; dirty = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }

                if (dirty)
                {
                    imp.SaveAndReimport();
                }
            }
        }

        private static MoonpetalUITheme CreateOrUpdateThemeAsset()
        {
            string dir = Path.GetDirectoryName(ThemeAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
                AssetDatabase.Refresh();
            }

            MoonpetalUITheme theme = AssetDatabase.LoadAssetAtPath<MoonpetalUITheme>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<MoonpetalUITheme>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            theme.panelDarkObsidian  = LoadSprite("ui_panel_dark_wood.png");
            theme.panelParchment     = LoadSprite("ui_panel_wood_parchment.png");
            theme.panelDialogue      = LoadSprite("ui_panel_dialogue.png");
            theme.panelNameplate     = LoadSprite("ui_panel_nameplate.png");
            theme.panelPortraitFrame = LoadSprite("ui_panel_portrait_frame.png");
            theme.panelCardRow       = LoadSprite("ui_panel_card_row.png");
            theme.panelBannerOrnate  = LoadSprite("ui_panel_banner_ornate.png");
            theme.panelChatBubble    = LoadSprite("ui_panel_chat_bubble.png");
            theme.panelCutsceneFrame = LoadSprite("ui_panel_cutscene_frame.png");

            theme.buttonWood         = LoadSprite("ui_button_wood.png");
            theme.buttonPrimary      = LoadSprite("ui_button_primary.png");
            theme.buttonDanger       = LoadSprite("ui_button_danger.png");
            theme.buttonParchment    = LoadSprite("ui_button_parchment.png");
            theme.buttonClose        = LoadSprite("ui_button_close.png");

            theme.slotNormal         = LoadSprite("ui_slot_normal.png");
            theme.slotSelected       = LoadSprite("ui_slot_selected.png");
            theme.slotQuick          = LoadSprite("ui_slot_quick.png");
            theme.badgeCombo         = LoadSprite("ui_badge_combo.png");

            theme.barFrame           = LoadSprite("ui_bar_frame.png");
            theme.barFillHp          = LoadSprite("ui_bar_fill_hp.png");
            theme.barFillStamina     = LoadSprite("ui_bar_fill_stamina.png");
            theme.barFillBoss        = LoadSprite("ui_bar_fill_boss.png");
            theme.barBossFrame       = LoadSprite("ui_bar_boss_frame.png");
            theme.sliderTrack        = LoadSprite("ui_slider_track.png");
            theme.sliderKnob         = LoadSprite("ui_slider_knob.png");

            theme.iconLightHp        = LoadSprite("ui_icon_light_hp.png");
            theme.iconStamina        = LoadSprite("ui_icon_stamina.png");
            theme.dividerGold        = LoadSprite("ui_divider_gold.png");

            theme.menuFont     = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/VN_MenuWarmFont.asset");
            if (theme.menuFont == null) theme.menuFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/VN_MenuFont.asset");
            theme.storyFont    = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/VN_StoryFont.asset");
            theme.hudCleanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/VN_HudCleanFont.asset");
            theme.dynamicFont  = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Fonts/VN_DynamicFont.asset");

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            return theme;
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{UiSpriteRoot}/{fileName}");
        }

        private static int UpgradeGameRootPrefab(MoonpetalUITheme theme)
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                Debug.LogWarning($"[UI Overhaul] GameRoot prefab not found at {GameRootPrefabPath}");
                return 0;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            int touched = 0;
            try
            {
                touched = UpgradeHierarchy(root.transform, theme);
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return touched;
        }

        private static int UpgradeAllScenes(MoonpetalUITheme theme)
        {
            Scene activeBefore = SceneManager.GetActiveScene();
            string prevPath = activeBefore.path;
            int updatedCount = 0;

            foreach (string spath in ScenePaths)
            {
                if (!File.Exists(spath)) continue;
                Scene sc = EditorSceneManager.OpenScene(spath, OpenSceneMode.Single);
                int touched = 0;
                GameObject[] roots = sc.GetRootGameObjects();
                foreach (GameObject r in roots)
                {
                    touched += UpgradeHierarchy(r.transform, theme);
                }
                if (touched > 0)
                {
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc);
                    updatedCount++;
                    Debug.Log($"[UI Overhaul] Updated scene {spath} ({touched} UI nodes).");
                }
            }

            if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
            {
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }
            return updatedCount;
        }

        private static bool IsDebugHierarchy(Transform t)
        {
            Transform cur = t;
            while (cur != null)
            {
                string n = cur.name;
                if (n.IndexOf("Debug", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (cur.GetComponent("RuntimeDebugOverlay") != null) return true;
                cur = cur.parent;
            }
            return false;
        }

        private static int UpgradeHierarchy(Transform root, MoonpetalUITheme theme)
        {
            int count = 0;

            // 1. Sliders (BGM / SFX in MainMenu SettingsModal_Step35 & PauseMenu)
            Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
            foreach (Slider sl in sliders)
            {
                if (IsDebugHierarchy(sl.transform)) continue;
                bool isSfx = sl.name.IndexOf("Sfx", StringComparison.OrdinalIgnoreCase) >= 0
                          || (sl.transform.parent != null && sl.transform.parent.name.IndexOf("Sfx", StringComparison.OrdinalIgnoreCase) >= 0);
                MoonpetalUIStyler.ApplySlider(sl, isSfx ? UIBarStyle.HP : UIBarStyle.Stamina, theme);
                count++;
            }

            // 2. Scrollbars
            Scrollbar[] scrollbars = root.GetComponentsInChildren<Scrollbar>(true);
            foreach (Scrollbar sb in scrollbars)
            {
                if (IsDebugHierarchy(sb.transform)) continue;
                MoonpetalUIStyler.ApplyScrollbar(sb, theme);
                count++;
            }

            // 3. Buttons (unify all mismatched tints in PauseMenu, MainMenu, Settings, Tips, Dialogue, Diary, Bundle)
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            foreach (Button btn in buttons)
            {
                if (IsDebugHierarchy(btn.transform)) continue;
                string bn = btn.name;
                // Skip invisible hit-catchers or full-screen backdrops
                if (bn.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 || bn.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                // Skip inventory/hotbar slots (handled as slots below)
                if (bn.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                UIButtonStyle style = ClassifyButton(bn);
                MoonpetalUIStyler.ApplyButton(btn, style, null, theme);
                count++;
            }

            // 4. Panels, Bars, Dialogue, Cutscene, Prompt, Toast, Slots
            Image[] images = root.GetComponentsInChildren<Image>(true);
            foreach (Image img in images)
            {
                if (IsDebugHierarchy(img.transform)) continue;
                if (img.GetComponent<Button>() != null && img.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) < 0) continue;

                string n = img.name;
                string spName = img.sprite != null ? img.sprite.name : "";

                // Never touch MainMenu BG, MainMenu Logo, Portraits, Item Icons, or Vignettes/Curtains
                if (spName == "ui_mainmenu_bg" || spName == "ui_mainmenu_logo") continue;
                if (n.IndexOf("Portrait", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("Frame", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n == "Icon" || n.IndexOf("ItemIcon", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Dim", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Curtain", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Vignette", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                // Dedicated semantic matches
                if (n.IndexOf("DialogueBox", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Dialogue, theme);
                    count++;
                }
                else if (n.IndexOf("Nameplate", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("SpeakerBox", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Nameplate, theme);
                    count++;
                }
                else if (n.IndexOf("PortraitFrame", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.PortraitFrame, theme);
                    count++;
                }
                else if (n.IndexOf("SubtitleBox", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("EchoSubtitleBox", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.CutsceneFrame, theme);
                    count++;
                }
                else if (n.IndexOf("SkipBarBg", StringComparison.OrdinalIgnoreCase) >= 0 || n == "SkipBg")
                {
                    MoonpetalUIStyler.ApplyBarFrame(img, UIBarStyle.Standard, theme);
                    count++;
                }
                else if (n.IndexOf("SkipBarFill", StringComparison.OrdinalIgnoreCase) >= 0 || n == "SkipFill")
                {
                    MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.Stamina, false, theme);
                    count++;
                }
                else if (spName == "ui_panel_dark_wood")
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.DarkObsidian, theme);
                    count++;
                }
                else if (spName == "ui_panel_wood_parchment")
                {
                    MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Parchment, theme);
                    count++;
                }
                else if (spName == "ui_slot_normal")
                {
                    MoonpetalUIStyler.ApplySlot(img, UISlotStyle.Normal, theme);
                    count++;
                }
                else if (spName == "ui_slot_selected")
                {
                    MoonpetalUIStyler.ApplySlot(img, UISlotStyle.Selected, theme);
                    count++;
                }
                else if (spName == "ui_bar_frame")
                {
                    MoonpetalUIStyler.ApplyBarFrame(img, UIBarStyle.Standard, theme);
                    count++;
                }
                else if (spName == "ui_bar_fill_hp")
                {
                    bool filled = img.type == Image.Type.Filled;
                    MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.HP, filled, theme);
                    count++;
                }
                else if (spName == "ui_bar_fill_stamina")
                {
                    bool filled = img.type == Image.Type.Filled;
                    MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.Stamina, filled, theme);
                    count++;
                }
                else if (spName == "ui_icon_light_hp")
                {
                    img.sprite = theme.iconLightHp;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    count++;
                }
                else if (spName == "ui_icon_stamina")
                {
                    img.sprite = theme.iconStamina;
                    img.preserveAspect = true;
                    img.color = Color.white;
                    count++;
                }
            }

            // 5. Refresh serialized sprite references on known UI views so Inspector matches new assets
            MonoBehaviour[] mbs = root.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour mb in mbs)
            {
                if (mb == null || IsDebugHierarchy(mb.transform)) continue;
                SerializedObject so = new SerializedObject(mb);
                bool dirty = false;
                dirty |= TryAssignSpriteProp(so, "panelDarkWoodSprite", theme.panelDarkObsidian);
                dirty |= TryAssignSpriteProp(so, "panelWoodSprite", theme.panelDarkObsidian);
                dirty |= TryAssignSpriteProp(so, "buttonWoodSprite", theme.buttonWood);
                dirty |= TryAssignSpriteProp(so, "barFrameSprite", theme.barFrame);
                dirty |= TryAssignSpriteProp(so, "normalSlotSprite", theme.slotNormal);
                dirty |= TryAssignSpriteProp(so, "selectedSlotSprite", theme.slotSelected);
                if (dirty)
                {
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(mb);
                    count++;
                }
            }

            return count;
        }

        private static bool TryAssignSpriteProp(SerializedObject so, string propName, Sprite sp)
        {
            if (sp == null) return false;
            SerializedProperty p = so.FindProperty(propName);
            if (p != null && p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != sp)
            {
                p.objectReferenceValue = sp;
                return true;
            }
            return false;
        }

        private static UIButtonStyle ClassifyButton(string name)
        {
            if (string.IsNullOrEmpty(name)) return UIButtonStyle.Wood;
            if (name.IndexOf("Quit", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Exit", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Drop", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Reset", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Delete", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UIButtonStyle.Danger;
            }
            if (name.IndexOf("Continue", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Resume", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("NewGame", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Save", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Bloom", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Confirm", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Claim", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Craft", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UIButtonStyle.Primary;
            }
            if (name.IndexOf("Choice", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UIButtonStyle.Parchment;
            }
            return UIButtonStyle.Wood;
        }
    }
}
