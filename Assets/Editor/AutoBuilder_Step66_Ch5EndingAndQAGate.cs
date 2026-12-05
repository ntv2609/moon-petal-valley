using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TMPro;
using MoonpetalValley.Audio;
using MoonpetalValley.Chapter5;
using MoonpetalValley.Data;
using MoonpetalValley.Lighting;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_Step66_Ch5EndingAndQAGate
    {
        private const string MistPeakScenePath = "Assets/Scenes/MistPeak_Chapter5.unity";
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string HudFontPath = "Assets/Art/Fonts/VN_HudCleanFont.asset";
        private const string ItemDatabasePath = "Assets/Data/Config/ItemDatabase.asset";
        private const string RulesPath = "Assets/Resources/Moonpetal/Audio/MusicRules.asset";
        private const string TracksDir = "Assets/Resources/Moonpetal/Audio/Tracks";
        private const string GloomSlimePrefabPath = "Assets/Prefabs/Enemies/GloomSlime.prefab";
        private const string HollowEchoPrefabPath = "Assets/Prefabs/Enemies/Enemy_HollowEcho.prefab";

        [MenuItem("Moonpetal/Step 66/Build Ch5 Spring Ending & Run Master QA Gate", false, 660)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MV][Step66] Khong the chay khi dang Play hoac Compile.");
                return;
            }

            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[MV][Step66] Khong tim thay MistPeak_Chapter5.unity. Hay chay Step 62-65 truoc.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);
            TMP_FontAsset hudFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HudFontPath);

            GameObject motherTreeGo = GameObject.Find("Ch5_MotherTree_Petrified");
            if (motherTreeGo != null)
            {
                BoxCollider2D col = motherTreeGo.GetComponent<BoxCollider2D>();
                if (col == null) col = motherTreeGo.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(4.2f, 3.0f);
                col.offset = new Vector2(0f, -2.4f);

                Ch5MotherTreeEndingInteractable ending = motherTreeGo.GetComponent<Ch5MotherTreeEndingInteractable>();
                if (ending == null) ending = motherTreeGo.AddComponent<Ch5MotherTreeEndingInteractable>();
                ending.Configure(hudFont);
            }
            else
            {
                Debug.LogError("[MV][Step66] Khong tim thay Ch5_MotherTree_Petrified trong scene!");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MistPeakScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunMasterQAGate();
        }

        [MenuItem("Moonpetal/Step 66/Run Ch5 Master QA Gate (Steps 62-66)", false, 661)]
        public static void RunMasterQAGate()
        {
            if (EditorApplication.isPlaying || EditorApplication.isCompiling) return;

            int errors = 0;
            int warnings = 0;

            Debug.Log("[MV][Step66][QA GATE] === BAT DAU KIEM DINH 10 TRU COT CHUONG 5 (STEPS 62-66) ===");

            // Pillar 1: Scene exists
            if (!File.Exists(MistPeakScenePath))
            {
                Debug.LogError("[QA][1/10][FAIL] Thieu scene MistPeak_Chapter5.unity.");
                return;
            }
            EditorSceneManager.OpenScene(MistPeakScenePath, OpenSceneMode.Single);

            // Pillar 2: Mother Tree + Animator + Ending + Shadow
            GameObject tree = GameObject.Find("Ch5_MotherTree_Petrified");
            if (tree == null || tree.GetComponent<Ch5MotherTreeAnimator>() == null ||
                tree.GetComponent<Ch5MotherTreeEndingInteractable>() == null ||
                tree.GetComponent<RealisticObjectShadow>() == null)
            {
                Debug.LogError("[QA][2/10][FAIL] Ch5_MotherTree_Petrified thieu Animator, EndingInteractable hoac RealisticObjectShadow.");
                errors++;
            }

            // Pillar 3: Mist Warden Boss (Phase 1 + Phase 2 + Layer 9 + Tag Enemy)
            Ch5MistWardenController boss = Object.FindAnyObjectByType<Ch5MistWardenController>();
            if (boss == null || boss.gameObject.layer != 9 || !boss.CompareTag("Enemy") ||
                boss.GetComponent<Ch5MistWardenAnimator>() == null ||
                boss.GetComponent<Ch5MistWardenPhase2Controller>() == null)
            {
                Debug.LogError("[QA][3/10][FAIL] Ch5_MistWarden_Boss thieu component hoac sai Layer/Tag.");
                errors++;
            }

            // Pillar 4: 3 Stone Mirrors + 3 HoldMirror Allies
            Ch5StoneMirrorInteractable[] mirrors = Object.FindObjectsByType<Ch5StoneMirrorInteractable>(FindObjectsInactive.Include);
            Ch5AllyMirrorHolder[] allies = Object.FindObjectsByType<Ch5AllyMirrorHolder>(FindObjectsInactive.Include);
            if (mirrors.Length != 3 || allies.Length != 3)
            {
                Debug.LogError("[QA][4/10][FAIL] Can 3 Guong Da & 3 Dong Minh, hien co: " + mirrors.Length + " guong, " + allies.Length + " dong minh.");
                errors++;
            }

            // Pillar 5: 3 Loneliness Echoes + Summon Prefabs
            Ch5LonelinessEchoNode[] echoes = Object.FindObjectsByType<Ch5LonelinessEchoNode>(FindObjectsInactive.Include);
            if (echoes.Length != 3 ||
                AssetDatabase.LoadAssetAtPath<GameObject>(GloomSlimePrefabPath) == null ||
                AssetDatabase.LoadAssetAtPath<GameObject>(HollowEchoPrefabPath) == null)
            {
                Debug.LogError("[QA][5/10][FAIL] Can 3 Manh Du Am Co Doc & 2 prefab quai GloomSlime/HollowEcho.");
                errors++;
            }

            // Pillar 6: Double Stone Chair + Grandma Echo
            Ch5DoubleChairInteractable chair = Object.FindAnyObjectByType<Ch5DoubleChairInteractable>();
            if (chair == null || chair.transform.Find("Ch5_EchoGrandma_Chair") == null)
            {
                Debug.LogError("[QA][6/10][FAIL] Ch5_DoubleStoneChair thieu Ch5DoubleChairInteractable hoac Ch5_EchoGrandma_Chair.");
                errors++;
            }

            // Pillar 7: Origin Flowerbed + Item_PetalOfSharing registered in ItemDatabase
            Ch5OriginFlowerbedInteractable bed = Object.FindAnyObjectByType<Ch5OriginFlowerbedInteractable>();
            ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(ItemDatabasePath);
            if (bed == null || db == null || db.GetById(Ch5OriginFlowerbedInteractable.PetalOfSharingItemId) == null)
            {
                Debug.LogError("[QA][7/10][FAIL] Ch5_OriginFlowerbed hoac item_petal_of_sharing trong ItemDatabase bi thieu.");
                errors++;
            }

            // Pillar 8: Audio T12 & T13 + MusicRules
            MusicRulesSO rules = AssetDatabase.LoadAssetAtPath<MusicRulesSO>(RulesPath);
            MusicTrackSO t12 = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(TracksDir + "/MV_Music_T12_MistWarden.asset");
            MusicTrackSO t13 = AssetDatabase.LoadAssetAtPath<MusicTrackSO>(TracksDir + "/MV_Music_T13_TheChair.asset");
            if (rules == null || rules.mistPeakSceneNames == null || !rules.mistPeakSceneNames.Contains("MistPeak_Chapter5") || t12 == null || t13 == null)
            {
                Debug.LogError("[QA][8/10][FAIL] Thieu cau hinh MusicRules hoac MusicTrackSO T12/T13.");
                errors++;
            }
            else if (t12.clip == null || t13.clip == null)
            {
                Debug.LogWarning("[QA][8/10][WARN] T12 hoac T13 chua co AudioClip (hay chep T12.wav & T13.wav vao Assets/Audio/Music/Ch5/ roi chay lai Step 63).");
                warnings++;
            }

            // Pillar 9: GameRoot.prefab has Chapter5StateManager
            GameObject gameRoot = AssetDatabase.LoadAssetAtPath<GameObject>(GameRootPrefabPath);
            if (gameRoot == null || gameRoot.GetComponentInChildren<Chapter5StateManager>(true) == null)
            {
                Debug.LogError("[QA][9/10][FAIL] GameRoot.prefab thieu Chapter5StateManager.");
                errors++;
            }

            // Pillar 10: Intro & Atmosphere controllers
            if (Object.FindAnyObjectByType<Ch5MistPeakIntroController>() == null ||
                Object.FindAnyObjectByType<MistPeakAtmosphereController>() == null)
            {
                Debug.LogError("[QA][10/10][FAIL] Thieu Ch5MistPeakIntroController hoac MistPeakAtmosphereController.");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[MV][Step66][QA GATE] === PASS 10/10 TRU COT CHUONG 5 (0 errors, " + warnings + " warnings)! ===");
            }
            else
            {
                Debug.LogError("[MV][Step66][QA GATE] === FAIL voi " + errors + " loi, " + warnings + " canh bao. ===");
            }
        }
    }
}
