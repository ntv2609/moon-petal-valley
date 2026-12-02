#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MoonpetalValley.Data;
using MoonpetalValley.Inventory;
using MoonpetalValley.UI;

namespace MoonpetalValley.EditorTools
{
    public static class AutoBuilder_StepPolish4B_QoLInventoryUiAndCh3
    {
        private const string GameRootPrefabPath = "Assets/Prefabs/Core/GameRoot.prefab";
        private const string DlgLinhIntroPath = "Assets/ScriptableObjects/Chapter3/Dialogues/Dlg_Linh_Stage1_Intro.asset";
        private const string DlgLinhPrepPath = "Assets/ScriptableObjects/Chapter3/Dialogues/Dlg_Linh_Stage2_Prep.asset";

        [MenuItem("Moonpetal/Fixes/Step Polish-4B: 32-Slot Bag, Drop Items, Prep Scroll, Auto-Pause, Skip & Ch3 Linh Guide")]
        public static void Run()
        {
            var errors = new List<string>();
            bool bagOk = ExpandInventoryPanelTo32Slots(errors);
            bool dlgOk = UpgradeLinhChapter3GuideDialogues(errors);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (bagOk && dlgOk && errors.Count == 0)
            {
                Debug.Log("[Step Polish-4B][VALIDATE] PASS 100% - Expanded Inventory to 32 slots (4x8) on GameRoot.prefab & updated Linh Chapter 3 walkthrough dialogues!");
            }
            else
            {
                Debug.LogError("[Step Polish-4B][VALIDATE] FAIL - " + string.Join(" | ", errors));
            }
        }

        private static bool ExpandInventoryPanelTo32Slots(List<string> errors)
        {
            if (!File.Exists(GameRootPrefabPath))
            {
                errors.Add("Missing " + GameRootPrefabPath);
                return false;
            }
            GameObject root = PrefabUtility.LoadPrefabContents(GameRootPrefabPath);
            if (root == null) { errors.Add("Could not load GameRoot.prefab"); return false; }

            try
            {
                var invView = root.GetComponentInChildren<InventoryUIView>(true);
                if (invView == null) { errors.Add("Missing InventoryUIView on GameRoot.prefab"); return false; }

                Transform modalTf = invView.transform.Find("InventoryPanelRoot");
                if (modalTf == null) { errors.Add("Missing InventoryPanelRoot under InventoryModalHost"); return false; }

                RectTransform mRect = modalTf.GetComponent<RectTransform>();
                if (mRect != null) mRect.sizeDelta = new Vector2(640f, 540f);

                Transform titleTf = modalTf.Find("Title");
                if (titleTf != null)
                {
                    var titleTmp = titleTf.GetComponent<TMP_Text>();
                    if (titleTmp != null) titleTmp.text = "TÚI ĐỒ CỦA WEN - 32 Ô (Tab / Esc để đóng)";
                }

                Transform templateSlot = modalTf.Find("BagSlot_0");
                if (templateSlot == null) { errors.Add("Missing BagSlot_0 template"); return false; }

                var invBtns = new Button[InventoryManager.TotalSlots];
                var invIcons = new Image[InventoryManager.TotalSlots];
                var invCounts = new TMP_Text[InventoryManager.TotalSlots];

                for (int i = 0; i < InventoryManager.TotalSlots; i++)
                {
                    int row = i / 8;
                    int col = i % 8;
                    string slotName = "BagSlot_" + i;
                    Transform slotTf = modalTf.Find(slotName);
                    GameObject sGo;
                    if (slotTf != null)
                    {
                        sGo = slotTf.gameObject;
                    }
                    else
                    {
                        sGo = Object.Instantiate(templateSlot.gameObject, modalTf, false);
                        sGo.name = slotName;
                    }

                    RectTransform r = sGo.GetComponent<RectTransform>();
                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = new Vector2(0f, 1f);
                    r.pivot = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(60f, 60f);
                    r.anchoredPosition = new Vector2(64f + col * 72f, -84f - row * 68f);

                    invBtns[i] = sGo.GetComponent<Button>();
                    Transform iconTf = sGo.transform.Find("Icon");
                    invIcons[i] = iconTf != null ? iconTf.GetComponent<Image>() : null;
                    Transform countTf = sGo.transform.Find("Count");
                    invCounts[i] = countTf != null ? countTf.GetComponent<TMP_Text>() : null;
                    if (invCounts[i] != null) invCounts[i].text = "";
                }

                // Reposition DetailName & DetailDesc cleanly below the 4x8 grid (leaving space for Drop buttons on bottom-right)
                Transform dNameTf = modalTf.Find("DetailName");
                if (dNameTf != null)
                {
                    RectTransform rt = dNameTf.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -342f);
                    rt.sizeDelta = new Vector2(580f, 32f);
                }

                Transform dDescTf = modalTf.Find("DetailDesc");
                if (dDescTf != null)
                {
                    RectTransform rt = dDescTf.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -378f);
                    rt.sizeDelta = new Vector2(580f, 92f);
                }

                var ivSO = new SerializedObject(invView);
                AssignArray(ivSO.FindProperty("slotButtons"), invBtns);
                AssignArray(ivSO.FindProperty("slotIcons"), invIcons);
                AssignArray(ivSO.FindProperty("slotCounts"), invCounts);
                ivSO.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(invView);

                PrefabUtility.SaveAsPrefabAsset(root, GameRootPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool UpgradeLinhChapter3GuideDialogues(List<string> errors)
        {
            var dlgIntro = AssetDatabase.LoadAssetAtPath<DialogueData>(DlgLinhIntroPath);
            if (dlgIntro == null) { errors.Add("Missing " + DlgLinhIntroPath); return false; }

            dlgIntro.lines = new List<DialogueLine>
            {
                MakeLine("Linh", "linh", "Chào chị Wen! Em là Linh, người hay đi tìm thảo mộc quanh bờ sông. Sáng nay thấy cây cầu sửa xong, em mừng quá nên ghé sang làng ngay."),
                MakeLine("Wen", "wen", "Chào em, Linh. Mọi người đang muốn mở lại Chợ Đêm Bờ Sông sau nhiều năm, mà chị chưa từng chuẩn bị dịp này bao giờ."),
                MakeLine("Linh", "linh", "Bên bờ sông phía Đông đang nở rộ Cúc Bờ Sông, em hái sẵn một ít biếu chị nè. Hôm nào thiếu nguyên liệu chị cứ ra đó hái thêm."),
                MakeLine("Linh", "linh", "Trước khi bày biện, chị thử ghé qua lò bánh cũ của bà Hana xem sao, nghe dân làng bảo hơi ấm từ những mùa Chợ Đêm xưa vẫn còn vương ở đó."),
                MakeLine("Linh", "linh", "Còn mấy món quà mang ra chợ thì mình cứ gom nguyên liệu rồi làm dần tại bàn gỗ ở quảng trường trong ba ngày tới. Tới tối ngày thứ ba, khi mọi người dựng xong gian hàng ngoài cầu là Chợ Đêm sẽ lên đèn thôi!")
            };
            EditorUtility.SetDirty(dlgIntro);

            var dlgPrep = AssetDatabase.LoadAssetAtPath<DialogueData>(DlgLinhPrepPath);
            if (dlgPrep == null) { errors.Add("Missing " + DlgLinhPrepPath); return false; }

            dlgPrep.lines = new List<DialogueLine>
            {
                MakeLine("Linh", "linh", "Không khí trong làng mấy hôm nay rộn ràng hẳn lên chị Wen ha! Mấy món làm sẵn ở bàn gỗ trông hấp dẫn quá chừng."),
                MakeLine("Linh", "linh", "Mình có hẳn ba ngày để chuẩn bị nên chị đừng cố quá nhé, tối mệt cứ về nghỉ lấy sức. Chiều tối ngày thứ ba là ngoài cầu bờ sông sáng rực đèn lồng rồi!")
            };
            EditorUtility.SetDirty(dlgPrep);
            return true;
        }

        private static DialogueLine MakeLine(string speaker, string speakerId, string text)
        {
            return new DialogueLine
            {
                speakerNameKey = speaker,
                speakerId = speakerId,
                textKey = text
            };
        }

        private static void AssignArray<T>(SerializedProperty prop, T[] items) where T : Object
        {
            if (prop == null) return;
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
#endif
