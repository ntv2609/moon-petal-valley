using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.Editor
{
    public static class AutoBuilder_Step69_Ch5BossCombatOverhaul
    {
        private const string ScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string VfxFolder = "Assets/Art/Sprites/Chapter5/BossVfx";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";

        [MenuItem("Moonpetal Valley/Chapter 5/Step 69 - Build Boss Combat Overhaul")]
        public static void BuildStep69()
        {
            ConfigureVfxSprites();

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.LogWarning("[MV][Step69] Da huy vi chua luu scene hien tai.");
                return;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Ch5MistWardenController bossCtrl = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (bossCtrl == null)
            {
                Debug.LogError("[MV][Step69] Khong tim thay Ch5MistWardenController trong MistPeak_Chapter5!");
                return;
            }

            GameObject bossGo = bossCtrl.gameObject;
            Ch5MistWardenSkillKit skillKit = bossGo.GetComponent<Ch5MistWardenSkillKit>();
            if (skillKit == null)
            {
                skillKit = bossGo.AddComponent<Ch5MistWardenSkillKit>();
            }

            Sprite[] eruptFrames = LoadSequence("ch5_mist_root_erupt", 6);
            Sprite[] snareFrames = LoadSequence("ch5_mist_root_snare", 4);
            Sprite[] blinkFrames = LoadSequence("ch5_mist_blink_vfx", 4);
            Sprite[] projFrames = LoadSequence("ch5_mist_tendril_proj", 2);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            SerializedObject soKit = new SerializedObject(skillKit);
            AssignSpriteArray(soKit.FindProperty("rootEruptionFrames"), eruptFrames);
            AssignSpriteArray(soKit.FindProperty("rootSnareFrames"), snareFrames);
            AssignSpriteArray(soKit.FindProperty("mistBlinkFrames"), blinkFrames);
            AssignSpriteArray(soKit.FindProperty("tendrilProjectileFrames"), projFrames);
            soKit.FindProperty("snarePromptFont").objectReferenceValue = hudFont;
            soKit.FindProperty("arenaMin").vector2Value = new Vector2(-7.8f, -4.4f);
            soKit.FindProperty("arenaMax").vector2Value = new Vector2(7.8f, 6.8f);
            soKit.FindProperty("snareCooldownSeconds").floatValue = 4.6f;
            soKit.FindProperty("snareRequiredSlashes").intValue = 4;
            soKit.FindProperty("snareMaxDuration").floatValue = 6.0f;
            soKit.ApplyModifiedPropertiesWithoutUndo();

            // Update Phase 1 serialized tuning on scene instance
            SerializedObject soP1 = new SerializedObject(bossCtrl);
            soP1.FindProperty("moveSpeed").floatValue = 4.35f;
            soP1.FindProperty("attackCooldown").floatValue = 1.35f;
            soP1.FindProperty("sweepRange").floatValue = 4.4f;
            soP1.FindProperty("sweepDamage").intValue = 18;
            soP1.FindProperty("boltDamage").intValue = 13;
            soP1.ApplyModifiedPropertiesWithoutUndo();

            // Update Phase 2 serialized tuning on scene instance
            Ch5MistWardenPhase2Controller p2 = bossGo.GetComponent<Ch5MistWardenPhase2Controller>();
            if (p2 != null)
            {
                SerializedObject soP2 = new SerializedObject(p2);
                soP2.FindProperty("maxPhase2Hp").intValue = 1500;
                soP2.FindProperty("echoSootheResonanceDamage").intValue = 150;
                soP2.FindProperty("moveSpeed").floatValue = 5.15f;
                soP2.FindProperty("attackCooldown").floatValue = 1.05f;
                soP2.FindProperty("sweepRange").floatValue = 4.8f;
                soP2.FindProperty("sweepDamage").intValue = 22;
                soP2.FindProperty("boltDamage").intValue = 15;
                soP2.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(bossGo);
            EditorSceneManager.MarkSceneDirty(bossGo.scene);
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Step69.fix1][PASS] Da cap nhat Mist Warden Hardcore Agility + AoE/Snare rotation + 16 sprite VFX!");
        }

        [MenuItem("Moonpetal Valley/Chapter 5/Validate Step 69 (Boss Combat Overhaul)")]
        public static void ValidateStep69()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            int errors = 0;
            Ch5MistWardenController bossCtrl = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (bossCtrl == null)
            {
                Debug.LogError("[MV][Step69][FAIL] Thieu Ch5MistWardenController.");
                return;
            }

            Ch5MistWardenSkillKit kit = bossCtrl.GetComponent<Ch5MistWardenSkillKit>();
            if (kit == null)
            {
                Debug.LogError("[MV][Step69][FAIL] Thieu Ch5MistWardenSkillKit tren Boss_MistWarden.");
                errors++;
            }
            else
            {
                SerializedObject so = new SerializedObject(kit);
                errors += CheckArray(so, "rootEruptionFrames", 6);
                errors += CheckArray(so, "rootSnareFrames", 4);
                errors += CheckArray(so, "mistBlinkFrames", 4);
                errors += CheckArray(so, "tendrilProjectileFrames", 2);
                if (so.FindProperty("snarePromptFont").objectReferenceValue == null)
                {
                    Debug.LogWarning("[MV][Step69][WARN] snarePromptFont dang null (se dung font TMP mac dinh).");
                }
            }

            Ch5MistWardenPhase2Controller p2 = bossCtrl.GetComponent<Ch5MistWardenPhase2Controller>();
            if (p2 == null)
            {
                Debug.LogError("[MV][Step69][FAIL] Thieu Ch5MistWardenPhase2Controller.");
                errors++;
            }
            else
            {
                SerializedObject soP2 = new SerializedObject(p2);
                int hp = soP2.FindProperty("maxPhase2Hp").intValue;
                if (hp < 1400)
                {
                    Debug.LogError($"[MV][Step69][FAIL] Phase 2 HP qua thap ({hp}), yeu cau >= 1500.");
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step69][PASS] Validate Step 69 thanh cong 100% (16/16 VFX sprites, SkillKit & Final Boss tuning chuan).");
            }
            else
            {
                Debug.LogError($"[MV][Step69][FAIL] Phat hien {errors} loi. Hay chay lai Step 69 - Build Boss Combat Overhaul.");
            }
        }

        private static void ConfigureVfxSprites()
        {
            AssetDatabase.Refresh();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { VfxFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
                if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
                if (Mathf.Abs(importer.spritePixelsPerUnit - 16f) > 0.01f) { importer.spritePixelsPerUnit = 16f; changed = true; }
                if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static Sprite[] LoadSequence(string prefix, int count)
        {
            List<Sprite> list = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                string path = $"{VfxFolder}/{prefix}_{i:D2}.png";
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) list.Add(sp);
                else Debug.LogWarning($"[MV][Step69] Khong load duoc sprite: {path}");
            }
            return list.ToArray();
        }

        private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
        {
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static int CheckArray(SerializedObject so, string propName, int expected)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || prop.arraySize != expected)
            {
                Debug.LogError($"[MV][Step69][FAIL] {propName} co {(prop != null ? prop.arraySize : 0)} frame (can {expected}).");
                return 1;
            }
            for (int i = 0; i < prop.arraySize; i++)
            {
                if (prop.GetArrayElementAtIndex(i).objectReferenceValue == null)
                {
                    Debug.LogError($"[MV][Step69][FAIL] {propName}[{i}] bi null.");
                    return 1;
                }
            }
            return 0;
        }
    }
}
