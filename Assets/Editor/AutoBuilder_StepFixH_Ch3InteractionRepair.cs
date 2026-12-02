using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MoonpetalValley.Core;
using MoonpetalValley.Data;
using MoonpetalValley.Narrative;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.UI;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepFixH_Ch3InteractionRepair
    {
        private const string VillageScenePath = "Assets/Scenes/MoonpetalValley_MVP.unity";
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string LinhNpcAssetPath = "Assets/ScriptableObjects/Chapter3/NPCs/NPC_Linh.asset";
        private const string EchoHanaAssetPath = "Assets/ScriptableObjects/Chapter3/Echoes/Echo_Ch3_HanaOven.asset";
        private const string PostHanaDlgPath = "Assets/ScriptableObjects/Chapter3/Dialogues/Dlg_Ch3_PostHanaEcho.asset";

        [MenuItem("Moonpetal/Fixes/Step Fix-H: Repair Ch3 Interactions, NPC_Linh & PromptUI", false, 542)]
        public static void ApplyFixH()
        {
            RepairGameRootInteractionManager();
            RepairVillageCh3Interactables();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MV][Fix-H] Hoan tat sua toan bo lien ket tuong tac [E] Chuong 3 & GameRoot InteractionManager!");
        }

        private static void RepairGameRootInteractionManager()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null)
            {
                Debug.LogError("[MV][Fix-H] Khong tim thay " + GameRootPrefabPath);
                return;
            }
            try
            {
                InteractionManager mgr = root.GetComponent<InteractionManager>();
                if (mgr == null) mgr = root.AddComponent<InteractionManager>();
                mgr.enabled = true;

                InteractionPromptUIView view = root.GetComponentInChildren<InteractionPromptUIView>(true);
                if (view != null)
                {
                    SerializedObject so = new SerializedObject(mgr);
                    so.FindProperty("promptUI").objectReferenceValue = view;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log("[MV][Fix-H] GameRoot.InteractionManager.promptUI -> OK (" + view.gameObject.name + ")");
                }
                else
                {
                    Debug.LogError("[MV][Fix-H] GameRoot.prefab thieu InteractionPromptUIView! Hay chay lai Step 25.");
                }
                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RepairVillageCh3Interactables()
        {
            Scene scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var issues = new List<string>();

            // 1. Repair NPC_Linh
            GameObject linhGo = GameObject.Find("NPC_Linh");
            NPCData linhData = AssetDatabase.LoadAssetAtPath<NPCData>(LinhNpcAssetPath);
            if (linhGo == null)
            {
                issues.Add("Khong tim thay NPC_Linh trong MoonpetalValley_MVP (hay chay Step 50 -> 1 truoc).");
            }
            else
            {
                linhGo.SetActive(true);
                linhGo.tag = "NPC";
                linhGo.layer = 11;

                SpriteRenderer sr = linhGo.GetComponent<SpriteRenderer>();
                if (sr != null) sr.sortingLayerName = "WorldObjects";

                NPCController npc = linhGo.GetComponent<NPCController>();
                if (npc == null) npc = linhGo.AddComponent<NPCController>();
                npc.enabled = true;

                SerializedObject soNpc = new SerializedObject(npc);
                if (linhData != null)
                    soNpc.FindProperty("npcData").objectReferenceValue = linhData;
                else
                    issues.Add("Khong tim thay " + LinhNpcAssetPath);

                if (sr != null) soNpc.FindProperty("spriteRenderer").objectReferenceValue = sr;
                SerializedProperty radProp = soNpc.FindProperty("interactRadius");
                if (radProp != null && radProp.floatValue < 2.0f) radProp.floatValue = 2.4f;
                soNpc.ApplyModifiedPropertiesWithoutUndo();

                Ch3ConditionalVisibility vis = linhGo.GetComponent<Ch3ConditionalVisibility>();
                if (vis == null) vis = linhGo.AddComponent<Ch3ConditionalVisibility>();
                SerializedObject soVis = new SerializedObject(vis);
                soVis.FindProperty("requiredFlag").stringValue = Chapter3StateManager.FlagCh2Completed;
                soVis.FindProperty("blockedFlag").stringValue = "";
                soVis.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log("[MV][Fix-H] NPC_Linh -> active=true, npcData=" + (linhData != null ? linhData.name : "NULL") + ", radius=" + (radProp != null ? radProp.floatValue : 0f));
            }

            // 2. Repair EchoSpot_HanaOven
            GameObject echoGo = GameObject.Find("EchoSpot_HanaOven");
            EchoData echoData = AssetDatabase.LoadAssetAtPath<EchoData>(EchoHanaAssetPath);
            DialogueData postDlg = AssetDatabase.LoadAssetAtPath<DialogueData>(PostHanaDlgPath);
            if (echoGo == null)
            {
                issues.Add("Khong tim thay EchoSpot_HanaOven trong MoonpetalValley_MVP.");
            }
            else
            {
                echoGo.SetActive(true);
                SpriteRenderer esr = echoGo.GetComponent<SpriteRenderer>();
                if (esr != null) esr.sortingLayerName = "WorldObjects";

                EchoSpotInteractable spot = echoGo.GetComponent<EchoSpotInteractable>();
                if (spot == null) spot = echoGo.AddComponent<EchoSpotInteractable>();
                spot.enabled = true;

                SerializedObject soSpot = new SerializedObject(spot);
                if (echoData != null) soSpot.FindProperty("echoData").objectReferenceValue = echoData;
                else issues.Add("Khong tim thay " + EchoHanaAssetPath);
                if (postDlg != null) soSpot.FindProperty("postEchoDialogue").objectReferenceValue = postDlg;
                if (esr != null) soSpot.FindProperty("shimmerRenderer").objectReferenceValue = esr;
                soSpot.FindProperty("interactRadius").floatValue = 2.6f;
                soSpot.ApplyModifiedPropertiesWithoutUndo();

                Ch3ConditionalVisibility vis = echoGo.GetComponent<Ch3ConditionalVisibility>();
                if (vis == null) vis = echoGo.AddComponent<Ch3ConditionalVisibility>();
                SerializedObject soVis = new SerializedObject(vis);
                soVis.FindProperty("requiredFlag").stringValue = Chapter3StateManager.FlagCh2Completed;
                soVis.FindProperty("blockedFlag").stringValue = "";
                soVis.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log("[MV][Fix-H] EchoSpot_HanaOven -> active=true, echoData=" + (echoData != null ? echoData.name : "NULL"));
            }

            // 3. Repair Ch3PrepWorkbench (move cleanly off garden fence to open grass at (4.6, 0.2))
            GameObject wbGo = GameObject.Find("Ch3PrepWorkbench");
            if (wbGo == null)
            {
                issues.Add("Khong tim thay Ch3PrepWorkbench trong MoonpetalValley_MVP.");
            }
            else
            {
                wbGo.SetActive(true);
                wbGo.transform.position = new Vector3(4.6f, 0.2f, 0f);
                SpriteRenderer wsr = wbGo.GetComponent<SpriteRenderer>();
                if (wsr != null) wsr.sortingLayerName = "WorldObjects";

                Ch3PrepWorkbenchInteractable wb = wbGo.GetComponent<Ch3PrepWorkbenchInteractable>();
                if (wb == null) wb = wbGo.AddComponent<Ch3PrepWorkbenchInteractable>();
                wb.enabled = true;
                SerializedObject soWb = new SerializedObject(wb);
                soWb.FindProperty("interactRadius").floatValue = 2.2f;
                soWb.FindProperty("requiredFlag").stringValue = Chapter3StateManager.FlagCh2Completed;
                soWb.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log("[MV][Fix-H] Ch3PrepWorkbench -> pos=(4.6, 0.2), radius=2.2, requiredFlag=flag_ch2_completed");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            if (issues.Count == 0)
                Debug.Log("[MV][Fix-H][VALIDATE] PASS 100% - NPC_Linh, EchoSpot_HanaOven, Ch3PrepWorkbench & InteractionManager san sang!");
            else
                Debug.LogError("[MV][Fix-H][VALIDATE] Co " + issues.Count + " van de:\n- " + string.Join("\n- ", issues));
        }
    }
}
