using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Chapter4;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Ch4BossPortrait
    {
        private const string Ch4ScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string BossPortraitPath = "Assets/Art/Sprites/Portraits/portrait_hollow_echo_wen.png";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Setup Boss Portrait & Validate")]
        public static void BuildAndValidateBossPortrait()
        {
            TextureImporter ti = AssetImporter.GetAtPath(BossPortraitPath) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError("[MV][Ch4-Portrait][FAIL] Khong tim thay file: " + BossPortraitPath);
                return;
            }

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsToUnits - 100f) > 0.01f) { ti.spritePixelsToUnits = 100f; dirty = true; }
            if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(settings);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();

            Sprite portraitSpr = AssetDatabase.LoadAssetAtPath<Sprite>(BossPortraitPath);
            if (portraitSpr == null)
            {
                Debug.LogError("[MV][Ch4-Portrait][FAIL] Khong load duoc Sprite tu: " + BossPortraitPath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            Ch4MirrorFortressBossArena arena = UnityEngine.Object.FindAnyObjectByType<Ch4MirrorFortressBossArena>(FindObjectsInactive.Include);
            if (arena == null)
            {
                Debug.LogError("[MV][Ch4-Portrait][FAIL] Khong tim thay Ch4MirrorFortressBossArena trong NorthForest_Chapter4!");
                return;
            }

            SerializedObject aso = new SerializedObject(arena);
            aso.FindProperty("hollowEchoBossPortrait").objectReferenceValue = portraitSpr;
            aso.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(arena);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-Portrait] VALIDATE PASS (0 loi)! Da gan portrait_hollow_echo_wen.png (100 PPU, Bilinear) vao hoi thoai Boss Bong Vong Wen.");
        }
    }
}
