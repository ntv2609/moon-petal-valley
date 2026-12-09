#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MoonpetalValley.Core;

namespace MoonpetalValley.EditorTools
{
    [InitializeOnLoad]
    public static class NightMarketNpcVisualsSync
    {
        private const string AssetFolderResources = "Assets/Resources";
        private const string AssetFolderMoonpetal = "Assets/Resources/Moonpetal";
        private const string AssetPath = "Assets/Resources/Moonpetal/NightMarketNpcVisuals.asset";

        static NightMarketNpcVisualsSync()
        {
            EditorApplication.delayCall += EnsureAssetSyncedSilent;
        }

        [MenuItem("Moonpetal Valley/Đồng bộ Sprite Chủ Quầy Chợ Đêm (Ch3)")]
        public static void SyncFromMenu()
        {
            bool changed = SyncAsset(true);
            Debug.Log(changed
                ? "[NightMarketNpcVisualsSync] Đã tạo/cập nhật NightMarketNpcVisuals.asset thành công."
                : "[NightMarketNpcVisualsSync] NightMarketNpcVisuals.asset đã đầy đủ sprite, không cần thay đổi.");
        }

        private static void EnsureAssetSyncedSilent()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SyncAsset(false);
        }

        private static bool SyncAsset(bool forceLog)
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder(AssetFolderResources, "Moonpetal");

            NightMarketNpcVisualsSO asset = AssetDatabase.LoadAssetAtPath<NightMarketNpcVisualsSO>(AssetPath);
            bool created = false;
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<NightMarketNpcVisualsSO>();
                AssetDatabase.CreateAsset(asset, AssetPath);
                created = true;
            }

            NightMarketNpcVisualsSO.Entry[] desired = new NightMarketNpcVisualsSO.Entry[]
            {
                BuildEntry(VillagerId.Bach, "Ông Bach", 2.4f,
                    new[]
                    {
                        "Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_00.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_01.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_02.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_bach/idle_03.png"
                    },
                    "Assets/Art/Sprites/Characters/spr_npc_bach.png"),

                BuildEntry(VillagerId.Hana, "Bà Hana", 2.4f,
                    new[]
                    {
                        "Assets/Art/Sprites/Animations/NPCs/npc_hana/idle_00.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_hana/idle_01.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_hana/idle_02.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_hana/idle_03.png"
                    },
                    "Assets/Art/Sprites/Characters/spr_npc_hana.png"),

                BuildEntry(VillagerId.Toby, "Toby", 2.8f,
                    new[]
                    {
                        "Assets/Art/Sprites/Animations/NPCs/npc_toby/idle_00.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_toby/idle_01.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_toby/idle_02.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_toby/idle_03.png"
                    },
                    "Assets/Art/Sprites/Characters/spr_npc_toby.png"),

                BuildEntry(VillagerId.Otis, "Bác Otis", 2.4f,
                    new[]
                    {
                        "Assets/Art/Sprites/Animations/NPCs/npc_otis/idle_00.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_otis/idle_01.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_otis/idle_02.png",
                        "Assets/Art/Sprites/Animations/NPCs/npc_otis/idle_03.png"
                    },
                    "Assets/Art/Sprites/Characters/spr_npc_otis.png"),

                BuildEntry(VillagerId.Linh, "Linh", 2.6f,
                    new[]
                    {
                        "Assets/Art/Sprites/Animations/NPCs/Linh/idle_00.png",
                        "Assets/Art/Sprites/Animations/NPCs/Linh/idle_01.png",
                        "Assets/Art/Sprites/Animations/NPCs/Linh/idle_02.png",
                        "Assets/Art/Sprites/Animations/NPCs/Linh/idle_03.png"
                    },
                    "Assets/Art/Sprites/Animations/NPCs/Linh/south.png"),

                BuildEntry(VillagerId.Kael, "Ông Kael", 2.4f,
                    new[]
                    {
                        "Assets/Art/Characters/npc_kael/npc_kael_idle_00.png",
                        "Assets/Art/Characters/npc_kael/npc_kael_idle_01.png",
                        "Assets/Art/Characters/npc_kael/npc_kael_idle_02.png",
                        "Assets/Art/Characters/npc_kael/npc_kael_idle_03.png"
                    },
                    null),

                BuildEntry(VillagerId.Mara, "Bà Mara", 2.4f,
                    new[]
                    {
                        "Assets/Art/Characters/npc_mara/npc_mara_idle_00.png",
                        "Assets/Art/Characters/npc_mara/npc_mara_idle_01.png",
                        "Assets/Art/Characters/npc_mara/npc_mara_idle_02.png",
                        "Assets/Art/Characters/npc_mara/npc_mara_idle_03.png"
                    },
                    null)
            };

            if (!created && AreEntriesEqual(asset.Entries, desired))
            {
                return false;
            }

            asset.Entries = desired;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            if (forceLog)
                AssetDatabase.Refresh();

            return true;
        }

        private static NightMarketNpcVisualsSO.Entry BuildEntry(
            VillagerId id, string nameLabel, float fps, string[] framePaths, string fallbackPath)
        {
            List<Sprite> sprites = new List<Sprite>();
            if (framePaths != null)
            {
                for (int i = 0; i < framePaths.Length; i++)
                {
                    Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(framePaths[i]);
                    if (sp != null) sprites.Add(sp);
                }
            }
            if (sprites.Count == 0 && !string.IsNullOrEmpty(fallbackPath))
            {
                Sprite fb = AssetDatabase.LoadAssetAtPath<Sprite>(fallbackPath);
                if (fb != null) sprites.Add(fb);
            }

            return new NightMarketNpcVisualsSO.Entry
            {
                villagerId = id,
                displayName = nameLabel,
                idleFrames = sprites.ToArray(),
                idleFps = fps
            };
        }

        private static bool AreEntriesEqual(NightMarketNpcVisualsSO.Entry[] a, NightMarketNpcVisualsSO.Entry[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] == null || b[i] == null) return false;
                if (a[i].villagerId != b[i].villagerId) return false;
                if (a[i].displayName != b[i].displayName) return false;
                Sprite[] fa = a[i].idleFrames;
                Sprite[] fb = b[i].idleFrames;
                if (fa == null || fb == null || fa.Length != fb.Length) return false;
                for (int j = 0; j < fa.Length; j++)
                {
                    if (fa[j] != fb[j]) return false;
                }
            }
            return true;
        }

        private static void EnsureFolder(string parent, string childName)
        {
            string full = parent + "/" + childName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, childName);
            }
        }
    }
}
#endif
