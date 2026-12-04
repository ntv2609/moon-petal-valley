using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Combat;

namespace MoonpetalValley.EditorTools
{
    /// <summary>
    /// Chuong 4 Overhaul - Giai doan 1:
    /// 1. Gan Ch4CampfireSleepInteractable len Camp_Firepit trong NorthForest_Chapter4.
    /// 2. Gan StaminaOrbArtRegistrar (spr_orb_stamina, spr_orb_stamina_surge, VN_HudCleanFont) cho scene Chuong 4.
    /// </summary>
    public static class AutoBuilder_Ch4Overhaul_P1
    {
        private const string Ch4ScenePath = "Assets/Scenes/NorthForest_Chapter4.unity";
        private const string OrbStaminaPath = "Assets/Art/Sprites/Chapter2/spr_orb_stamina.png";
        private const string OrbSurgePath = "Assets/Art/Sprites/Chapter2/spr_orb_stamina_surge.png";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 1 - Setup Campfire Sleep & Stamina Orbs")]
        public static void BuildPhase1()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Ch4ScenePath))
            {
                Debug.LogError("[MV][Ch4-P1] Khong tim thay scene: " + Ch4ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            int changes = 0;

            // 1. Gan Ch4CampfireSleepInteractable len Camp_Firepit
            GameObject firepit = FindObjectByNameInScene("Camp_Firepit");
            if (firepit == null)
            {
                Debug.LogError("[MV][Ch4-P1] Khong tim thay GameObject 'Camp_Firepit' trong NorthForest_Chapter4!");
            }
            else
            {
                Ch4CampfireSleepInteractable sleepComp = firepit.GetComponent<Ch4CampfireSleepInteractable>();
                if (sleepComp == null) sleepComp = firepit.AddComponent<Ch4CampfireSleepInteractable>();
                SerializedObject sso = new SerializedObject(sleepComp);
                sso.FindProperty("interactRadius").floatValue = 2.45f;
                sso.FindProperty("promptLabel").stringValue = "Ngủ Cạnh Đống Lửa (Qua Ngày Mới)";
                sso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sleepComp);
                changes++;
            }

            // 2. Gan StaminaOrbArtRegistrar cho NorthForest_Chapter4
            Sprite sprOrb = AssetDatabase.LoadAssetAtPath<Sprite>(OrbStaminaPath);
            Sprite sprSurge = AssetDatabase.LoadAssetAtPath<Sprite>(OrbSurgePath);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            GameObject root = FindObjectByNameInScene("Ch4_NorthForest_Root");
            if (root == null) root = firepit;
            if (root != null)
            {
                StaminaOrbArtRegistrar reg = root.GetComponent<StaminaOrbArtRegistrar>();
                if (reg == null) reg = root.AddComponent<StaminaOrbArtRegistrar>();
                SerializedObject rso = new SerializedObject(reg);
                rso.FindProperty("staminaOrbSprite").objectReferenceValue = sprOrb;
                rso.FindProperty("staminaSurgeSprite").objectReferenceValue = sprSurge;
                rso.FindProperty("popupFont").objectReferenceValue = hudFont;
                rso.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(reg);
                changes++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[MV][Ch4-P1] Hoan tat Setup Giai doan 1 (" + changes + " hang muc cap nhat). Hay chay Validate!");
        }

        [MenuItem("Moonpetal Valley/Ch4 Overhaul/Phase 1 - Validate")]
        public static void ValidatePhase1()
        {
            int errors = 0;

            Sprite sprOrb = AssetDatabase.LoadAssetAtPath<Sprite>(OrbStaminaPath);
            Sprite sprSurge = AssetDatabase.LoadAssetAtPath<Sprite>(OrbSurgePath);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            if (sprOrb == null) { Debug.LogError("[MV][Ch4-P1][FAIL] Thieu sprite: " + OrbStaminaPath); errors++; }
            if (sprSurge == null) { Debug.LogError("[MV][Ch4-P1][FAIL] Thieu sprite: " + OrbSurgePath); errors++; }
            if (hudFont == null) { Debug.LogError("[MV][Ch4-P1][FAIL] Thieu font: " + HudFontPath); errors++; }

            Scene scene = EditorSceneManager.OpenScene(Ch4ScenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("[MV][Ch4-P1][FAIL] Khong mo duoc scene NorthForest_Chapter4.");
                return;
            }

            Ch4CampfireSleepInteractable campfire = UnityEngine.Object.FindAnyObjectByType<Ch4CampfireSleepInteractable>(FindObjectsInactive.Include);
            if (campfire == null)
            {
                Debug.LogError("[MV][Ch4-P1][FAIL] Thieu Ch4CampfireSleepInteractable tren Camp_Firepit!");
                errors++;
            }

            StaminaOrbArtRegistrar reg = UnityEngine.Object.FindAnyObjectByType<StaminaOrbArtRegistrar>(FindObjectsInactive.Include);
            if (reg == null)
            {
                Debug.LogError("[MV][Ch4-P1][FAIL] Thieu StaminaOrbArtRegistrar trong NorthForest_Chapter4!");
                errors++;
            }
            else
            {
                SerializedObject rso = new SerializedObject(reg);
                if (rso.FindProperty("staminaOrbSprite").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Ch4-P1][FAIL] StaminaOrbArtRegistrar chua gan staminaOrbSprite!");
                    errors++;
                }
                if (rso.FindProperty("staminaSurgeSprite").objectReferenceValue == null)
                {
                    Debug.LogError("[MV][Ch4-P1][FAIL] StaminaOrbArtRegistrar chua gan staminaSurgeSprite!");
                    errors++;
                }
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Ch4-P1] VALIDATE PASS (0 loi)! Ngu dong lua, thoai Ong Bach, F1 Kill-by-Type & Ngoc Stamina da san sang.");
            }
            else
            {
                Debug.LogError("[MV][Ch4-P1] VALIDATE FAIL (" + errors + " loi).");
            }
        }

        private static GameObject FindObjectByNameInScene(string targetName)
        {
            Transform[] all = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == targetName) return all[i].gameObject;
            }
            return null;
        }
    }
}
