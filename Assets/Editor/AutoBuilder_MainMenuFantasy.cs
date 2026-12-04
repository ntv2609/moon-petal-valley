using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using MoonpetalValley.UI;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Idempotent Editor Builder & Validator for the Fantasy Animated Main Menu
    /// (1376x768 Moonpetal Valley Twilight + Wen backdrop, crisp transparent MOONPETAL VALLEY logo,
    ///  custom seamless UI shaders, and 60fps dreamy particle layer).
    /// Preserves existing uniform brown wooden MenuCard button styling.
    /// </summary>
    public static class AutoBuilder_MainMenuFantasy
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string BgSpritePath = "Assets/Art/Sprites/UI/ui_mainmenu_bg.png";
        private const string LogoSpritePath = "Assets/Art/Sprites/UI/ui_mainmenu_logo.png";
        private const string BgMatPath = "Assets/Art/Materials/Mat_MainMenuBG.mat";
        private const string LogoMatPath = "Assets/Art/Materials/Mat_MainMenuLogo.mat";
        private const string BgShaderName = "UI/MoonpetalMainMenuBG";
        private const string LogoShaderName = "UI/MoonpetalMainMenuLogo";

        [MenuItem("Moonpetal/UI/1. Apply Fantasy Animated Main Menu")]
        public static void ApplyFantasyMainMenu()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV] Không thể chạy AutoBuilder khi đang Play Mode hoặc đang biên dịch.");
                return;
            }

            Debug.Log("[MV] === BẮT ĐẦU ÁP DỤNG MAIN MENU FANTASY ĐỘNG (LOOP VÔ CỰC 60FPS) ===");
            AssetDatabase.Refresh();

            ConfigureSpriteImporter(BgSpritePath, false);
            ConfigureSpriteImporter(LogoSpritePath, true);

            Material bgMat = EnsureMaterial(BgMatPath, BgShaderName);
            Material logoMat = EnsureMaterial(LogoMatPath, LogoShaderName);

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BgSpritePath);
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath);

            if (bgSprite == null || logoSprite == null)
            {
                Debug.LogError("[MV] Thiếu sprite nền hoặc logo. Hãy kiểm tra lại bước chạy deploy_mainmenu_fantasy_animated.py.");
                return;
            }

            if (!File.Exists(MainMenuScenePath))
            {
                Debug.LogError("[MV] Không tìm thấy scene: " + MainMenuScenePath);
                return;
            }

            var scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            GameObject canvasGo = GameObject.Find("MainMenuCanvas");
            if (canvasGo == null)
            {
                Debug.LogError("[MV] Không tìm thấy MainMenuCanvas trong MainMenu.unity.");
                return;
            }

            // 1. Update Backdrop with new 1376x768 Fantasy Twilight + Wen artwork & living shader
            Transform bgTf = canvasGo.transform.Find("Backdrop");
            if (bgTf == null)
            {
                GameObject bgObj = new GameObject("Backdrop");
                bgObj.transform.SetParent(canvasGo.transform, false);
                bgTf = bgObj.transform;
                RectTransform r = bgObj.AddComponent<RectTransform>();
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = Vector2.zero;
                r.offsetMax = Vector2.zero;
            }

            bgTf.SetAsFirstSibling();
            RectTransform bgRect = bgTf.GetComponent<RectTransform>();
            if (bgRect != null)
            {
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;
                bgRect.localScale = new Vector3(1.04f, 1.04f, 1f);
            }

            Image bgImg = bgTf.GetComponent<Image>();
            if (bgImg == null) bgImg = bgTf.gameObject.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.preserveAspect = false;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            bgImg.material = bgMat;

            // 2. Clean/Ensure LivingFXLayer sits right above Backdrop
            Transform fxTf = canvasGo.transform.Find("LivingFXLayer");
            if (fxTf == null)
            {
                GameObject fxGo = new GameObject("LivingFXLayer");
                fxGo.transform.SetParent(canvasGo.transform, false);
                RectTransform fxRect = fxGo.AddComponent<RectTransform>();
                fxRect.anchorMin = Vector2.zero;
                fxRect.anchorMax = Vector2.one;
                fxRect.offsetMin = Vector2.zero;
                fxRect.offsetMax = Vector2.zero;
                fxTf = fxGo.transform;
            }
            for (int i = fxTf.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(fxTf.GetChild(i).gameObject);
            }
            fxTf.SetSiblingIndex(bgTf.GetSiblingIndex() + 1);

            // 3. Update MainMenuLogo with crisp transparent logo & glowing moonlight shader
            Transform logoTf = canvasGo.transform.Find("MainMenuLogo");
            if (logoTf == null)
            {
                GameObject logoObj = new GameObject("MainMenuLogo");
                logoObj.transform.SetParent(canvasGo.transform, false);
                logoTf = logoObj.transform;
                logoObj.AddComponent<RectTransform>();
            }

            RectTransform logoRect = logoTf.GetComponent<RectTransform>();
            if (logoRect != null)
            {
                logoRect.anchorMin = new Vector2(0.5f, 0.5f);
                logoRect.anchorMax = new Vector2(0.5f, 0.5f);
                logoRect.pivot = new Vector2(0.5f, 0.5f);
                logoRect.anchoredPosition = new Vector2(40f, 285f);
                logoRect.sizeDelta = new Vector2(800f, 362f);
                logoRect.localScale = Vector3.one;
            }

            // Clear any saved LogoFXLayer children
            Transform oldLogoFx = logoTf.Find("LogoFXLayer");
            if (oldLogoFx != null) Object.DestroyImmediate(oldLogoFx.gameObject);

            Image logoImg = logoTf.GetComponent<Image>();
            if (logoImg == null) logoImg = logoTf.gameObject.AddComponent<Image>();
            logoImg.sprite = logoSprite;
            logoImg.type = Image.Type.Simple;
            logoImg.preserveAspect = true;
            logoImg.color = Color.white;
            logoImg.raycastTarget = false;
            logoImg.material = logoMat;
            logoTf.SetSiblingIndex(fxTf.GetSiblingIndex() + 1);

            // 4. Keep MenuCard (and SettingsPanel if present) on top without altering brown button styling
            Transform cardTf = canvasGo.transform.Find("MenuCard");
            if (cardTf != null)
            {
                cardTf.SetSiblingIndex(logoTf.GetSiblingIndex() + 1);
            }

            // Disable legacy world-space spawner if present
            GameObject oldSpawner = GameObject.Find("MenuPetalSpawner");
            if (oldSpawner != null) oldSpawner.SetActive(false);

            // 5. Wire MainMenuLivingBackdrop component
            MainMenuLivingBackdrop living = canvasGo.GetComponent<MainMenuLivingBackdrop>();
            if (living == null) living = canvasGo.AddComponent<MainMenuLivingBackdrop>();

            SerializedObject so = new SerializedObject(living);
            SerializedProperty propBg = so.FindProperty("backdropRect");
            SerializedProperty propLogo = so.FindProperty("logoRect");
            SerializedProperty propFx = so.FindProperty("fxContainer");
            if (propBg != null) propBg.objectReferenceValue = bgRect;
            if (propLogo != null) propLogo.objectReferenceValue = logoRect;
            if (propFx != null) propFx.objectReferenceValue = fxTf.GetComponent<RectTransform>();
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvasGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[MV] === HOÀN TẤT ÁP DỤNG MAIN MENU FANTASY ĐỘNG! Hãy chạy Validate rồi bấm Play để kiểm tra nhé! ===");
        }

        [MenuItem("Moonpetal/UI/2. Validate Fantasy Animated Main Menu")]
        public static void ValidateFantasyMainMenu()
        {
            int errors = 0;

            if (AssetDatabase.LoadAssetAtPath<Sprite>(BgSpritePath) == null)
            {
                Debug.LogError("[MV Validate] Thiếu Sprite nền: " + BgSpritePath);
                errors++;
            }
            if (AssetDatabase.LoadAssetAtPath<Sprite>(LogoSpritePath) == null)
            {
                Debug.LogError("[MV Validate] Thiếu Sprite logo: " + LogoSpritePath);
                errors++;
            }
            if (Shader.Find(BgShaderName) == null)
            {
                Debug.LogError("[MV Validate] Không tìm thấy Shader: " + BgShaderName);
                errors++;
            }
            if (Shader.Find(LogoShaderName) == null)
            {
                Debug.LogError("[MV Validate] Không tìm thấy Shader: " + LogoShaderName);
                errors++;
            }

            Material bgMat = AssetDatabase.LoadAssetAtPath<Material>(BgMatPath);
            Material logoMat = AssetDatabase.LoadAssetAtPath<Material>(LogoMatPath);
            if (bgMat == null || bgMat.shader == null || bgMat.shader.name != BgShaderName)
            {
                Debug.LogError("[MV Validate] Material nền chưa đúng shader: " + BgMatPath);
                errors++;
            }
            if (logoMat == null || logoMat.shader == null || logoMat.shader.name != LogoShaderName)
            {
                Debug.LogError("[MV Validate] Material logo chưa đúng shader: " + LogoMatPath);
                errors++;
            }

            if (!File.Exists(MainMenuScenePath))
            {
                Debug.LogError("[MV Validate] Không tìm thấy scene: " + MainMenuScenePath);
                errors++;
            }
            else
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
                GameObject canvasGo = GameObject.Find("MainMenuCanvas");
                if (canvasGo == null)
                {
                    Debug.LogError("[MV Validate] Không tìm thấy MainMenuCanvas.");
                    errors++;
                }
                else
                {
                    Transform bgTf = canvasGo.transform.Find("Backdrop");
                    Transform logoTf = canvasGo.transform.Find("MainMenuLogo");
                    MainMenuLivingBackdrop living = canvasGo.GetComponent<MainMenuLivingBackdrop>();

                    if (bgTf == null || bgTf.GetComponent<Image>() == null || bgTf.GetComponent<Image>().material != bgMat)
                    {
                        Debug.LogError("[MV Validate] Backdrop chưa gắn Mat_MainMenuBG.");
                        errors++;
                    }
                    if (logoTf == null || logoTf.GetComponent<Image>() == null || logoTf.GetComponent<Image>().material != logoMat)
                    {
                        Debug.LogError("[MV Validate] MainMenuLogo chưa gắn Mat_MainMenuLogo.");
                        errors++;
                    }
                    if (living == null)
                    {
                        Debug.LogError("[MV Validate] Thiếu MainMenuLivingBackdrop trên MainMenuCanvas.");
                        errors++;
                    }
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV Validate] PASS 100% (0 errors): Main Menu Fantasy động đã sẵn sàng!");
            }
            else
            {
                Debug.LogError("[MV Validate] FAIL với " + errors + " lỗi. Hãy chạy 'Moonpetal/UI/1. Apply Fantasy Animated Main Menu' lại.");
            }
        }

        private static void ConfigureSpriteImporter(string path, bool alphaIsTransparency)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError("[MV] Không tìm thấy TextureImporter tại: " + path);
                return;
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = alphaIsTransparency;
            imp.spritePixelsPerUnit = 100f;
            imp.maxTextureSize = 2048;

            TextureImporterSettings st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            st.spritePivot = new Vector2(0.5f, 0.5f);
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }

        private static Material EnsureMaterial(string matPath, string shaderName)
        {
            string dir = Path.GetDirectoryName(matPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Shader sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogError("[MV] Không tìm thấy shader: " + shaderName);
                return null;
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
