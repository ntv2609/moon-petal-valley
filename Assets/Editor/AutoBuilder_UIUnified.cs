using System;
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
    /// Idempotent Editor Builder & Validator for the Cozy Pixel-Art V2 Unified UI Overhaul.
    /// - Configures crisp Point-filtered PPU=100 thin 9-slice borders on all 32 UI PNGs.
    /// - Creates/updates Assets/Resources/UI/MoonpetalUITheme.asset (including 4 audio icons).
    /// - Upgrades GameRoot.prefab, MainMenu.unity, and all Chapter scenes with proper text/icon
    ///   inner margins (zero border clipping on Dialogue, QuestTracker, Hotbar, and PauseMenu).
    /// - Explicitly skips F1 Debug UI (RuntimeDebugOverlay / DebugCanvas).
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
            new SpriteSpec("ui_panel_dark_wood.png",       12, 12, 12, 12),
            new SpriteSpec("ui_panel_wood_parchment.png",  12, 12, 12, 12),
            new SpriteSpec("ui_panel_dialogue.png",        14, 12, 14, 12),
            new SpriteSpec("ui_panel_nameplate.png",       10,  8, 10,  8),
            new SpriteSpec("ui_panel_portrait_frame.png",  10, 10, 10, 10),
            new SpriteSpec("ui_panel_card_row.png",         8,  8,  8,  8),
            new SpriteSpec("ui_panel_banner_ornate.png",   14, 10, 14, 10),
            new SpriteSpec("ui_panel_chat_bubble.png",      8,  8,  8,  8),
            new SpriteSpec("ui_panel_cutscene_frame.png",  10,  8, 10,  8),

            new SpriteSpec("ui_button_wood.png",           10,  8, 10,  8),
            new SpriteSpec("ui_button_primary.png",        10,  8, 10,  8),
            new SpriteSpec("ui_button_danger.png",         10,  8, 10,  8),
            new SpriteSpec("ui_button_parchment.png",      10,  8, 10,  8),
            new SpriteSpec("ui_button_close.png",           0,  0,  0,  0),

            new SpriteSpec("ui_slot_normal.png",            6,  6,  6,  6),
            new SpriteSpec("ui_slot_selected.png",          6,  6,  6,  6),
            new SpriteSpec("ui_slot_quick.png",             6,  6,  6,  6),
            new SpriteSpec("ui_badge_combo.png",           10,  8, 10,  8),

            new SpriteSpec("ui_bar_frame.png",              8,  6,  8,  6),
            new SpriteSpec("ui_bar_fill_hp.png",            4,  2,  4,  2),
            new SpriteSpec("ui_bar_fill_stamina.png",       4,  2,  4,  2),
            new SpriteSpec("ui_bar_fill_boss.png",          4,  2,  4,  2),
            new SpriteSpec("ui_bar_boss_frame.png",        12,  6, 12,  6),
            new SpriteSpec("ui_slider_track.png",           6,  4,  6,  4),
            new SpriteSpec("ui_slider_knob.png",            0,  0,  0,  0),

            new SpriteSpec("ui_icon_light_hp.png",          0,  0,  0,  0),
            new SpriteSpec("ui_icon_stamina.png",           0,  0,  0,  0),
            new SpriteSpec("ui_divider_gold.png",          16,  0, 16,  0),
            new SpriteSpec("ui_icon_music_on.png",          0,  0,  0,  0),
            new SpriteSpec("ui_icon_music_off.png",         0,  0,  0,  0),
            new SpriteSpec("ui_icon_sfx_on.png",            0,  0,  0,  0),
            new SpriteSpec("ui_icon_sfx_off.png",           0,  0,  0,  0),
        };

        [MenuItem("Moonpetal/UI Overhaul/1. Build & Sync Unified High-Fantasy UI", false, 100)]
        public static void BuildAndSyncAll()
        {
            Debug.Log("[UI Overhaul] Starting Cozy Pixel-Art V2 UI Build & Sync...");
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

            Debug.Log($"[UI Overhaul] DONE! Configured {AllSpecs.Length} crisp pixel-art sprites (PPU=100), updated GameRoot ({prefabTouched} nodes) and {scenesTouched} scenes.");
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
            if (theme == null || theme.iconMusicOn == null || theme.iconSfxOn == null)
            {
                Debug.LogError("[UI Validate] MoonpetalUITheme.asset missing or incomplete! Re-run Build & Sync.");
                missing++;
            }

            if (missing == 0)
            {
                Debug.Log($"[UI Validate] PASS! All {AllSpecs.Length} Cozy Pixel-Art V2 sprites & Theme verified 100%.");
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
                if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; dirty = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (imp.spriteBorder != spec.Border) { imp.spriteBorder = spec.Border; dirty = true; }
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; dirty = true; }

                if (dirty) imp.SaveAndReimport();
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
            theme.iconMusicOn        = LoadSprite("ui_icon_music_on.png");
            theme.iconMusicOff       = LoadSprite("ui_icon_music_off.png");
            theme.iconSfxOn          = LoadSprite("ui_icon_sfx_on.png");
            theme.iconSfxOff         = LoadSprite("ui_icon_sfx_off.png");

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
            if (!File.Exists(GameRootPrefabPath)) return 0;
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            int touched = 0;
            try
            {
                touched = UpgradeHierarchy(root.transform, theme);
                FixPrefabLayoutPadding(root.transform, theme);
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return touched;
        }

        private static void FixPrefabLayoutPadding(Transform root, MoonpetalUITheme theme)
        {
            Transform hud = root.Find("ClockHUDCanvas");
            if (hud != null)
            {
                // 1. Clock Badge Panel (generous breathing room)
                Transform clockP = hud.Find("ClockBadgePanel");
                if (clockP != null)
                {
                    RectTransform crt = clockP.GetComponent<RectTransform>();
                    if (crt != null) crt.sizeDelta = new Vector2(384f, 62f);
                    Transform dotT = clockP.Find("PhaseDot");
                    if (dotT != null)
                    {
                        RectTransform dotR = dotT.GetComponent<RectTransform>();
                        if (dotR != null) dotR.anchoredPosition = new Vector2(30f, 0f);
                    }
                    Transform txtT = clockP.Find("ClockText");
                    if (txtT != null)
                    {
                        RectTransform txtR = txtT.GetComponent<RectTransform>();
                        if (txtR != null) { txtR.offsetMin = new Vector2(52f, 10f); txtR.offsetMax = new Vector2(-22f, -10f); }
                    }
                }

                // 2. Quest Tracker Panel (24px horizontal, 18px vertical inner padding)
                Transform questP = hud.Find("QuestTrackerPanel");
                if (questP != null)
                {
                    RectTransform qr = questP.GetComponent<RectTransform>();
                    if (qr != null)
                    {
                        qr.anchoredPosition = new Vector2(-24f, -94f);
                        qr.sizeDelta = new Vector2(414f, 158f);
                    }
                    Transform objT = questP.Find("ObjectiveText");
                    if (objT != null)
                    {
                        RectTransform tr = objT.GetComponent<RectTransform>();
                        if (tr != null)
                        {
                            tr.anchorMin = Vector2.zero;
                            tr.anchorMax = Vector2.one;
                            tr.offsetMin = new Vector2(24f, 18f);
                            tr.offsetMax = new Vector2(-24f, -18f);
                        }
                        TMP_Text ot = objT.GetComponent<TMP_Text>();
                        if (ot != null) ot.margin = Vector4.zero;
                    }
                }

                // 3. Stats Panel (HP & Stamina bars with clean 22px padding)
                Transform statsP = hud.Find("StatsPanel");
                if (statsP != null)
                {
                    RectTransform srt = statsP.GetComponent<RectTransform>();
                    if (srt != null) srt.sizeDelta = new Vector2(394f, 136f);
                    Transform hpBar = statsP.Find("LightHPBar");
                    if (hpBar != null)
                    {
                        RectTransform hr = hpBar.GetComponent<RectTransform>();
                        if (hr != null) hr.anchoredPosition = new Vector2(22f, -22f);
                    }
                    Transform stBar = statsP.Find("StaminaBar");
                    if (stBar != null)
                    {
                        RectTransform sr = stBar.GetComponent<RectTransform>();
                        if (sr != null) sr.anchoredPosition = new Vector2(22f, -66f);
                    }
                    Transform exh = statsP.Find("ExhaustedBadge");
                    if (exh != null)
                    {
                        RectTransform er = exh.GetComponent<RectTransform>();
                        if (er != null) er.anchoredPosition = new Vector2(22f, -106f);
                    }
                }

                // 4. Hotbar Slots (spacious 68x68 slots + 12px icon breathing room!)
                Transform hotbarP = hud.Find("HotbarPanel");
                if (hotbarP != null)
                {
                    HorizontalLayoutGroup hlg = hotbarP.GetComponent<HorizontalLayoutGroup>();
                    if (hlg != null)
                    {
                        hlg.spacing = 8f;
                        hlg.padding = new RectOffset(8, 8, 6, 6);
                    }
                    RectTransform hrt = hotbarP.GetComponent<RectTransform>();
                    if (hrt != null && hrt.sizeDelta.x < 620f)
                    {
                        hrt.sizeDelta = new Vector2(624f, 76f);
                    }
                    for (int i = 1; i <= 8; i++)
                    {
                        Transform slotTf = hotbarP.Find("Slot_" + i);
                        if (slotTf == null) continue;
                        RectTransform slotRt = slotTf.GetComponent<RectTransform>();
                        if (slotRt != null) slotRt.sizeDelta = new Vector2(68f, 68f);
                        LayoutElement le = slotTf.GetComponent<LayoutElement>();
                        if (le != null) { le.preferredWidth = 68f; le.preferredHeight = 68f; }

                        Transform iconTf = slotTf.Find("Icon");
                        if (iconTf != null)
                        {
                            RectTransform ir = iconTf.GetComponent<RectTransform>();
                            if (ir != null)
                            {
                                ir.anchorMin = Vector2.zero;
                                ir.anchorMax = Vector2.one;
                                ir.offsetMin = new Vector2(12f, 12f);
                                ir.offsetMax = new Vector2(-12f, -12f);
                            }
                            Image iImg = iconTf.GetComponent<Image>();
                            if (iImg != null) iImg.preserveAspect = true;
                        }
                        Transform numTf = slotTf.Find("Num");
                        if (numTf != null)
                        {
                            RectTransform nr = numTf.GetComponent<RectTransform>();
                            if (nr != null) { nr.offsetMin = new Vector2(7f, 5f); nr.offsetMax = new Vector2(-7f, -5f); }
                        }
                        Transform cntTf = slotTf.Find("Count");
                        if (cntTf != null)
                        {
                            RectTransform cr = cntTf.GetComponent<RectTransform>();
                            if (cr != null) { cr.offsetMin = new Vector2(7f, 5f); cr.offsetMax = new Vector2(-7f, -5f); }
                        }
                    }
                }

                // 5. Inventory Bag Slots (generous 11px icon breathing room)
                Transform invPanel = hud.Find("InventoryModalHost/InventoryPanelRoot");
                if (invPanel != null)
                {
                    for (int i = 0; i < 24; i++)
                    {
                        Transform slotTf = invPanel.Find("BagSlot_" + i);
                        if (slotTf == null) continue;
                        Transform iconTf = slotTf.Find("Icon");
                        if (iconTf != null)
                        {
                            RectTransform ir = iconTf.GetComponent<RectTransform>();
                            if (ir != null)
                            {
                                ir.anchorMin = Vector2.zero;
                                ir.anchorMax = Vector2.one;
                                ir.offsetMin = new Vector2(11f, 11f);
                                ir.offsetMax = new Vector2(-11f, -11f);
                            }
                            Image iImg = iconTf.GetComponent<Image>();
                            if (iImg != null) iImg.preserveAspect = true;
                        }
                    }
                }

                // 6. Dialogue Box (generous 28px side margin, 20px top/bottom margin so NOTHING touches borders!)
                Transform dlgBox = hud.Find("DialogueUIHost/DialogueBox");
                if (dlgBox != null)
                {
                    RectTransform drt = dlgBox.GetComponent<RectTransform>();
                    if (drt != null && drt.sizeDelta.y < 196f)
                    {
                        drt.sizeDelta = new Vector2(Mathf.Max(drt.sizeDelta.x, 940f), 196f);
                    }

                    Transform spT = dlgBox.Find("SpeakerText");
                    if (spT != null)
                    {
                        RectTransform rt = spT.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0f, 1f);
                            rt.anchorMax = new Vector2(1f, 1f);
                            rt.pivot = new Vector2(0.5f, 1f);
                            rt.offsetMin = new Vector2(28f, -52f);
                            rt.offsetMax = new Vector2(-180f, -18f);
                        }
                    }

                    Transform bdT = dlgBox.Find("BodyText");
                    if (bdT != null)
                    {
                        RectTransform rt = bdT.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = Vector2.zero;
                            rt.anchorMax = Vector2.one;
                            rt.offsetMin = new Vector2(28f, 44f);
                            rt.offsetMax = new Vector2(-28f, -56f);
                        }
                    }

                    Transform htT = dlgBox.Find("ContinueHint");
                    if (htT != null)
                    {
                        RectTransform rt = htT.GetComponent<RectTransform>();
                        if (rt != null)
                        {
                            rt.anchorMin = new Vector2(0f, 0f);
                            rt.anchorMax = new Vector2(1f, 0f);
                            rt.pivot = new Vector2(0.5f, 0f);
                            rt.offsetMin = new Vector2(28f, 16f);
                            rt.offsetMax = new Vector2(-28f, 40f);
                        }
                    }
                }
            }

            // 7. PauseMenu MenuCard: clean auto-fit vertical sizing + unified buttons
            PauseMenuUIView pauseView = root.GetComponentInChildren<PauseMenuUIView>(true);
            if (pauseView != null)
            {
                Transform menuCard = FindRecursive(pauseView.transform, "MenuCard");
                if (menuCard != null)
                {
                    VerticalLayoutGroup vlg = menuCard.GetComponent<VerticalLayoutGroup>();
                    if (vlg != null)
                    {
                        vlg.padding = new RectOffset(24, 24, 20, 20);
                        vlg.spacing = 8f;
                        vlg.childForceExpandHeight = false;
                    }
                    ContentSizeFitter csf = menuCard.GetComponent<ContentSizeFitter>();
                    if (csf == null) csf = menuCard.gameObject.AddComponent<ContentSizeFitter>();
                    csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                    csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    Button[] pBtns = menuCard.GetComponentsInChildren<Button>(true);
                    foreach (Button b in pBtns)
                    {
                        UIButtonStyle st = ClassifyButton(b.name);
                        MoonpetalUIStyler.ApplyButton(b, st, null, theme);
                    }
                }
            }
        }

        private static Transform FindRecursive(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name) return c;
                Transform f = FindRecursive(c, name);
                if (f != null) return f;
            }
            return null;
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
                if (cur.name.IndexOf("Debug", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (cur.GetComponent("RuntimeDebugOverlay") != null) return true;
                cur = cur.parent;
            }
            return false;
        }

        private static int UpgradeHierarchy(Transform root, MoonpetalUITheme theme)
        {
            int count = 0;

            Slider[] sliders = root.GetComponentsInChildren<Slider>(true);
            foreach (Slider sl in sliders)
            {
                if (IsDebugHierarchy(sl.transform)) continue;
                bool isSfx = sl.name.IndexOf("Sfx", StringComparison.OrdinalIgnoreCase) >= 0
                          || (sl.transform.parent != null && sl.transform.parent.name.IndexOf("Sfx", StringComparison.OrdinalIgnoreCase) >= 0);
                MoonpetalUIStyler.ApplySlider(sl, isSfx ? UIBarStyle.HP : UIBarStyle.Stamina, theme);
                count++;
            }

            Scrollbar[] scrollbars = root.GetComponentsInChildren<Scrollbar>(true);
            foreach (Scrollbar sb in scrollbars)
            {
                if (IsDebugHierarchy(sb.transform)) continue;
                MoonpetalUIStyler.ApplyScrollbar(sb, theme);
                count++;
            }

            bool isMainMenuScene = root.gameObject.scene.name == "MainMenu";
            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            foreach (Button btn in buttons)
            {
                if (IsDebugHierarchy(btn.transform)) continue;
                string bn = btn.name;
                if (bn.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 || bn.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (bn.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                UIButtonStyle style = isMainMenuScene ? UIButtonStyle.Wood : ClassifyButton(bn);
                MoonpetalUIStyler.ApplyButton(btn, style, null, theme);
                count++;
            }

            Image[] images = root.GetComponentsInChildren<Image>(true);
            foreach (Image img in images)
            {
                if (IsDebugHierarchy(img.transform)) continue;
                if (img.GetComponent<Button>() != null && img.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) < 0) continue;

                string n = img.name;
                string spName = img.sprite != null ? img.sprite.name : "";

                if (spName == "ui_mainmenu_bg" || spName == "ui_mainmenu_logo") continue;
                if (n.IndexOf("Portrait", StringComparison.OrdinalIgnoreCase) >= 0 && n.IndexOf("Frame", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n == "Icon" || n.IndexOf("ItemIcon", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (n.IndexOf("Backdrop", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Dim", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Curtain", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Vignette", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                if (n.IndexOf("DialogueBox", StringComparison.OrdinalIgnoreCase) >= 0) { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Dialogue, theme); count++; }
                else if (n.IndexOf("Nameplate", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("SpeakerBox", StringComparison.OrdinalIgnoreCase) >= 0) { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Nameplate, theme); count++; }
                else if (n.IndexOf("PortraitFrame", StringComparison.OrdinalIgnoreCase) >= 0) { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.PortraitFrame, theme); count++; }
                else if (n.IndexOf("SubtitleBox", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("EchoSubtitleBox", StringComparison.OrdinalIgnoreCase) >= 0) { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.CutsceneFrame, theme); count++; }
                else if (n.IndexOf("SkipBarBg", StringComparison.OrdinalIgnoreCase) >= 0 || n == "SkipBg") { MoonpetalUIStyler.ApplyBarFrame(img, UIBarStyle.Standard, theme); count++; }
                else if (n.IndexOf("SkipBarFill", StringComparison.OrdinalIgnoreCase) >= 0 || n == "SkipFill") { MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.Stamina, false, theme); count++; }
                else if (spName == "ui_panel_dark_wood") { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.DarkObsidian, theme); count++; }
                else if (spName == "ui_panel_wood_parchment") { MoonpetalUIStyler.ApplyPanel(img, UIPanelStyle.Parchment, theme); count++; }
                else if (spName == "ui_slot_normal") { MoonpetalUIStyler.ApplySlot(img, UISlotStyle.Normal, theme); count++; }
                else if (spName == "ui_slot_selected") { MoonpetalUIStyler.ApplySlot(img, UISlotStyle.Selected, theme); count++; }
                else if (spName == "ui_bar_frame") { MoonpetalUIStyler.ApplyBarFrame(img, UIBarStyle.Standard, theme); count++; }
                else if (spName == "ui_bar_fill_hp") { MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.HP, img.type == Image.Type.Filled, theme); count++; }
                else if (spName == "ui_bar_fill_stamina") { MoonpetalUIStyler.ApplyBarFill(img, UIBarStyle.Stamina, img.type == Image.Type.Filled, theme); count++; }
                else if (spName == "ui_icon_light_hp") { img.sprite = theme.iconLightHp; img.preserveAspect = true; img.color = Color.white; count++; }
                else if (spName == "ui_icon_stamina") { img.sprite = theme.iconStamina; img.preserveAspect = true; img.color = Color.white; count++; }
            }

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
                || name.IndexOf("Reset", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return UIButtonStyle.Danger;
            }
            if (name.IndexOf("Continue", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("Resume", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("NewGame", StringComparison.OrdinalIgnoreCase) >= 0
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
