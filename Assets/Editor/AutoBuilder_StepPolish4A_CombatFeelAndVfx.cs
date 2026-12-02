#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Combat;
using MoonpetalValley.Narrative;
using MoonpetalValley.Player;
using MoonpetalValley.VFX;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepPolish4A_CombatFeelAndVfx
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";

        [MenuItem("Moonpetal/Fixes/Step Polish-4A: Combat Feel, Heal-Buff-Hurt VFX-SFX & Character Shadows")]
        public static void Run()
        {
            int addedShadows = 0;
            int scenesTouched = 0;
            bool gameRootWired = WireGameRootPrefab();

            string activeScenePath = SceneManager.GetActiveScene().path;
            string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });

            foreach (string guid in sceneGuids)
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath)) continue;

                Scene sc = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                int sceneAdded = WireShadowsInActiveScene();
                if (sceneAdded > 0)
                {
                    EditorSceneManager.MarkSceneDirty(sc);
                    EditorSceneManager.SaveScene(sc);
                    scenesTouched++;
                    addedShadows += sceneAdded;
                }
            }

            if (!string.IsNullOrEmpty(activeScenePath) && File.Exists(activeScenePath)) { EditorSceneManager.OpenScene(activeScenePath, OpenSceneMode.Single); }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (gameRootWired) { Debug.Log($"[Step Polish-4A][VALIDATE] PASS 100% - GameRoot wired with CombatFeedbackVfxController; added CharacterGroundShadow to {addedShadows} characters across {scenesTouched} scenes."); }
            else { Debug.LogError("[Step Polish-4A][VALIDATE] FAIL - Could not wire CombatFeedbackVfxController on GameRoot.prefab."); }
        }

        private static bool WireGameRootPrefab()
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                Debug.LogWarning("[Step Polish-4A] Missing GameRoot.prefab at " + GameRootPrefabPath);
                return false;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null) return false;
            try
            {
                if (root.GetComponent<CombatFeedbackVfxController>() == null) { root.AddComponent<CombatFeedbackVfxController>(); }
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private const string GroundShadowSpritePath = "Assets/Art/Sprites/Environment/Shadows/spr_ground_shadow.png";

        private static int WireShadowsInActiveScene()
        {
            int count = 0;
            Sprite shadowSpr = AssetDatabase.LoadAssetAtPath<Sprite>(GroundShadowSpritePath);

            // 1. Player (Wen) & Lumi
            var players = Object.FindObjectsByType<PlayerController2D>(FindObjectsInactive.Include);
            for (int i = 0; i < players.Length; i++)
                if (EnsureGroundShadow(players[i].gameObject, shadowSpr, new Vector2(1.10f, 0.90f), -0.46f)) count++;

            var lumis = Object.FindObjectsByType<LumiCompanionController>(FindObjectsInactive.Include);
            for (int i = 0; i < lumis.Length; i++)
                if (EnsureGroundShadow(lumis[i].gameObject, shadowSpr, new Vector2(0.68f, 0.56f), -0.44f)) count++;

            // 2. All NPCs (including Ch3 NPCs like NPC_Linh)
            var npcs = Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include);
            for (int i = 0; i < npcs.Length; i++)
                if (EnsureGroundShadow(npcs[i].gameObject, shadowSpr, new Vector2(1.10f, 0.90f), -0.46f)) count++;

            // 3. Any enemies missing GroundShadow
            var slimes = Object.FindObjectsByType<GloomSlimeController>(FindObjectsInactive.Include);
            for (int i = 0; i < slimes.Length; i++)
                if (EnsureGroundShadow(slimes[i].gameObject, shadowSpr, new Vector2(1.05f, 0.85f), -0.34f)) count++;

            var crawlers = Object.FindObjectsByType<ThornCrawlerController>(FindObjectsInactive.Include);
            for (int i = 0; i < crawlers.Length; i++)
                if (EnsureGroundShadow(crawlers[i].gameObject, shadowSpr, new Vector2(1.08f, 0.86f), -0.34f)) count++;

            var moths = Object.FindObjectsByType<LanternMothController>(FindObjectsInactive.Include);
            for (int i = 0; i < moths.Length; i++)
                if (EnsureGroundShadow(moths[i].gameObject, shadowSpr, new Vector2(0.76f, 0.62f), -0.52f)) count++;

            var bigSlimes = Object.FindObjectsByType<BigGloomSlimeController>(FindObjectsInactive.Include);
            for (int i = 0; i < bigSlimes.Length; i++)
                if (EnsureGroundShadow(bigSlimes[i].gameObject, shadowSpr, new Vector2(1.55f, 1.15f), -0.52f)) count++;

            return count;
        }

        private static bool EnsureGroundShadow(GameObject go, Sprite shadowSpr, Vector2 scale, float offsetY)
        {
            if (go == null) return false;
            bool changed = false;

            // Bake real spr_ground_shadow.png child directly in Scene (matching Step16 art standard)
            Transform existing = go.transform.Find("GroundShadow");
            SpriteRenderer existingSr = existing != null ? existing.GetComponent<SpriteRenderer>() : null;
            if (existing == null || existingSr == null || existingSr.sprite == null) {
                GameObject shGo = existing != null ? existing.gameObject : new GameObject("GroundShadow");
                shGo.transform.SetParent(go.transform, false);
                shGo.transform.localPosition = new Vector3(0f, offsetY, 0f);
                shGo.transform.localScale = new Vector3(scale.x, scale.y, 1f);
                SpriteRenderer sr = shGo.GetComponent<SpriteRenderer>(); if (sr == null) sr = shGo.AddComponent<SpriteRenderer>();
                if (shadowSpr != null) { sr.sprite = shadowSpr; sr.color = new Color(1f, 1f, 1f, 0.85f); }
                sr.sortingLayerName = "Shadows";
                sr.sortingOrder = 0;
                EditorUtility.SetDirty(shGo);
                changed = true;
            }
            var comp = go.GetComponent<CharacterGroundShadow>();
            if (comp == null) { comp = go.AddComponent<CharacterGroundShadow>(); comp.Configure(scale, offsetY, 0.55f); changed = true; }

            if (changed) EditorUtility.SetDirty(go);
            return changed;
        }
    }
}
#endif
