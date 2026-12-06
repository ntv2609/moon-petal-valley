#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using MoonpetalValley.Data;

namespace MoonpetalValley.Editor
{
    /// <summary>
    /// Tu dong sua 2 loi du lieu tu Static Audit & E2E:
    /// 1. Don sach 4 asset DialogueData trung dialogueID (uu tien giu file dang duoc scene/prefab tham chieu).
    /// 2. Dong bo day du toan bo ItemData (bao gom item_petal_of_memory) vao ItemDatabaseSO.
    /// </summary>
    public static class AutoBuilder_FixE2EFindings
    {
        [MenuItem("Moonpetal Valley/Tests/Fix All E2E Data Findings (Duplicate Dialogues + ItemDatabase)")]
        public static void FixAllDataFindings()
        {
            int removedDupes = FixDuplicateDialogueAssets();
            int addedItems = SyncAllItemsToDatabases();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[FixE2E] Hoan tat don du lieu! Da xoa " + removedDupes + " DialogueData trung lap | Da bo sung " + addedItems + " ItemData vao ItemDatabaseSO.");
            MoonpetalFullAuditRunner.RunStaticAudit(false);
        }

        private static int FixDuplicateDialogueAssets()
        {
            string[] dlgGuids = AssetDatabase.FindAssets("t:DialogueData");
            Dictionary<string, List<string>> byId = new Dictionary<string, List<string>>();

            for (int i = 0; i < dlgGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(dlgGuids[i]);
                DialogueData dlg = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
                if (dlg == null || string.IsNullOrWhiteSpace(dlg.dialogueID)) continue;

                if (!byId.ContainsKey(dlg.dialogueID))
                    byId[dlg.dialogueID] = new List<string>();
                byId[dlg.dialogueID].Add(path);
            }

            // Quet cac dependency tu tat ca scene & prefab de biet file nao dang duoc dung that
            Dictionary<string, int> refCounts = new Dictionary<string, int>();
            string[] refSources = AssetDatabase.FindAssets("t:Scene t:Prefab");
            for (int i = 0; i < refSources.Length; i++)
            {
                string srcPath = AssetDatabase.GUIDToAssetPath(refSources[i]);
                if (!srcPath.StartsWith("Assets/")) continue;
                string[] deps = AssetDatabase.GetDependencies(srcPath, true);
                for (int d = 0; d < deps.Length; d++)
                {
                    if (!deps[d].EndsWith(".asset")) continue;
                    if (!refCounts.ContainsKey(deps[d])) refCounts[deps[d]] = 0;
                    refCounts[deps[d]]++;
                }
            }

            int removed = 0;
            foreach (KeyValuePair<string, List<string>> kv in byId)
            {
                if (kv.Value.Count <= 1) continue;

                // Sap xep: uu tien file co nhieu tham chieu hon; neu bang nhau thi loai file co ten "Dlg_dlg_"
                kv.Value.Sort((a, b) =>
                {
                    int ra = refCounts.ContainsKey(a) ? refCounts[a] : 0;
                    int rb = refCounts.ContainsKey(b) ? refCounts[b] : 0;
                    if (ra != rb) return rb.CompareTo(ra);

                    bool aBad = Path.GetFileName(a).StartsWith("Dlg_dlg_");
                    bool bBad = Path.GetFileName(b).StartsWith("Dlg_dlg_");
                    if (aBad != bBad) return aBad ? 1 : -1;

                    return string.CompareOrdinal(a, b);
                });

                string keeper = kv.Value[0];
                int keeperRefs = refCounts.ContainsKey(keeper) ? refCounts[keeper] : 0;
                Debug.Log("[FixE2E][Dialogue] Giu file chinh cho '" + kv.Key + "': " + keeper + " (refs=" + keeperRefs + ")");

                for (int i = 1; i < kv.Value.Count; i++)
                {
                    string dup = kv.Value[i];
                    int dupRefs = refCounts.ContainsKey(dup) ? refCounts[dup] : 0;
                    if (dupRefs == 0)
                    {
                        if (AssetDatabase.DeleteAsset(dup))
                        {
                            removed++;
                            Debug.Log("[FixE2E][Dialogue] Da xoa ban trung khong tham chieu: " + dup);
                        }
                    }
                    else
                    {
                        // Neu ca 2 deu dang duoc tham chieu thi doi ID de khong bao gio mat reference
                        DialogueData dupObj = AssetDatabase.LoadAssetAtPath<DialogueData>(dup);
                        if (dupObj != null)
                        {
                            dupObj.dialogueID = kv.Key + "_alt" + i;
                            EditorUtility.SetDirty(dupObj);
                            Debug.LogWarning("[FixE2E][Dialogue] Ban trung '" + dup + "' van co " + dupRefs + " tham chieu -> doi ID thanh " + dupObj.dialogueID);
                        }
                    }
                }
            }

            return removed;
        }

        private static int SyncAllItemsToDatabases()
        {
            string[] dbGuids = AssetDatabase.FindAssets("t:ItemDatabaseSO");
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemData");

            List<ItemData> allProjectItems = new List<ItemData>();
            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (item != null && !string.IsNullOrWhiteSpace(item.itemID))
                {
                    allProjectItems.Add(item);
                }
            }

            int totalAdded = 0;
            for (int d = 0; d < dbGuids.Length; d++)
            {
                string dbPath = AssetDatabase.GUIDToAssetPath(dbGuids[d]);
                ItemDatabaseSO db = AssetDatabase.LoadAssetAtPath<ItemDatabaseSO>(dbPath);
                if (db == null) continue;

                if (db.allItems == null) db.allItems = new List<ItemData>();
                HashSet<string> existingIds = new HashSet<string>();
                for (int i = db.allItems.Count - 1; i >= 0; i--)
                {
                    if (db.allItems[i] == null)
                    {
                        db.allItems.RemoveAt(i);
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(db.allItems[i].itemID))
                    {
                        existingIds.Add(db.allItems[i].itemID);
                    }
                }

                int addedToThisDb = 0;
                for (int i = 0; i < allProjectItems.Count; i++)
                {
                    ItemData item = allProjectItems[i];
                    if (existingIds.Add(item.itemID))
                    {
                        db.allItems.Add(item);
                        addedToThisDb++;
                        totalAdded++;
                        Debug.Log("[FixE2E][ItemDB] Da them '" + item.itemID + "' vao " + dbPath);
                    }
                }

                if (addedToThisDb > 0)
                {
                    EditorUtility.SetDirty(db);
                }
            }

            return totalAdded;
        }
    }
}
#endif
