using UnityEngine;
using MoonpetalValley.Combat;
using MoonpetalValley.Farming;
using MoonpetalValley.Chapter2;
using MoonpetalValley.Chapter3;
using MoonpetalValley.Chapter4;
using MoonpetalValley.Chapter5;

namespace MoonpetalValley.Core
{
    public static class StoryProgressionPresets
    {
        public static readonly string[] Chapter1PrologueFlags =
        {
            "flag_ch1_opening_monologue_done",
            "flag_intro_cutscene_done",
            "flag_intro_letter_read",
            "flag_greenhouse_cleared",
            "flag_lumi_awakened",
            "flag_solo_plant_failed",
            "flag_tutorial_done",
            "flag_guided_tutorial_finished"
        };

        public static readonly string[] Chapter1PreClimaxFlags =
        {
            "flag_met_bach_at_gate",
            "flag_garden_slimes_cleared",
            "flag_garden_bench_cleaned",
            "flag_hana_bread_done",
            "flag_toby_cat_slimes_cleared",
            "flag_miu_comforted",
            "flag_toby_cat_saved",
            "flag_otis_mailbox_fixed",
            "flag_bach_letters_read"
        };

        public static readonly string[] Chapter2ProgressionFlags =
        {
            "flag_ch2_entered_riverbank",
            Chapter2StateManager.FlagSoloBridgeFailed,
            Chapter2StateManager.FlagMetKael,
            Chapter2StateManager.FlagClue1Done,
            Chapter2StateManager.FlagMetMara,
            Chapter2StateManager.FlagClue2Done,
            Chapter2StateManager.FlagOtisMovedToCh2,
            Chapter2StateManager.FlagClue3Done,
            Chapter2StateManager.FlagKaelGaveLantern,
            "flag_ch2_choice_tell_truth",
            Chapter2StateManager.FlagSwampUnlocked,
            Chapter2StateManager.FlagSwampCleared,
            Chapter2StateManager.FlagEcho1Done,
            Chapter2StateManager.FlagEcho2Done,
            Chapter2StateManager.FlagRelayAgreed,
            Chapter2StateManager.FlagRelayDone,
            Chapter2StateManager.FlagCh2Completed
        };

        public static readonly string[] Chapter3ProgressionFlags =
        {
            Chapter3StateManager.FlagCh3Started,
            Chapter3StateManager.FlagCh3HanaEchoDone,
            Chapter3StateManager.FlagCh3WenExhaustedNight2,
            Chapter3StateManager.FlagCh3StallsBuiltDay3,
            Chapter3StateManager.FlagCh3MarketDone,
            Chapter3StateManager.FlagCh3WarmthBonus,
            Chapter3StateManager.FlagCh3ClimaxDone,
            Chapter3StateManager.FlagCh3Completed
        };

        public static readonly string[] AllChapter3KeepsakeIds =
        {
            "ks_mini_hoe",
            "ks_wooden_spoon",
            "ks_glow_paper_fish",
            "ks_post_stamp",
            "ks_wood_spyglass",
            "ks_carpenter_pencil",
            "ks_net_needle"
        };

        public static readonly string[] Chapter4ProgressionFlags =
        {
            Chapter4StateManager.FlagCh4Started,
            Chapter4StateManager.FlagCh4MetLinhForest,
            Chapter4StateManager.FlagCh4SilverSickleForged,
            Chapter4StateManager.FlagCh4Relief1Read,
            Chapter4StateManager.FlagCh4Relief2Read,
            Chapter4StateManager.FlagCh4Relief3Read,
            Chapter4StateManager.FlagCh4MirrorCorridorSolved,
            Chapter4StateManager.FlagCh4Relief4Read,
            Chapter4StateManager.FlagCh4FlashbackDone,
            Chapter4StateManager.FlagCh4LumiAwakened,
            Chapter4StateManager.FlagCh4Completed,
            "flag_ch4_thorn_nest_cleared",
            "flag_ch4_mist_root_center_cut",
            "flag_ch4_mist_roots_cleared",
            "flag_ch4_hollow_echo_tip_shown",
            "flag_ch4_shard_node_0",
            "flag_ch4_shard_node_1",
            "flag_ch4_shard_node_2",
            "flag_ch4_shard_node_3",
            "flag_ch4_shard_node_4",
            "flag_ch4_zone_1_cleared",
            "flag_ch4_zone_2_cleared",
            "flag_ch4_zone_3_cleared",
            "flag_ch4_zone_4_cleared"
        };

        public static readonly string[] Chapter5ProgressionFlags =
        {
            Chapter5StateManager.FlagCh5Started,
            Chapter5StateManager.FlagCh5SoloIntroDone,
            Chapter5StateManager.FlagCh5AlliesArrived,
            Chapter5StateManager.FlagCh5BossPhase1Cleared,
            Chapter5StateManager.FlagCh5BossPhase2Cleared,
            Chapter5StateManager.FlagCh5ChairSeated,
            Chapter5StateManager.FlagCh5TenHandsPlanted,
            Chapter5StateManager.FlagCh5PetalShared,
            Chapter5StateManager.FlagCh5Completed
        };

        public static void ApplyChapter1PrologueOnly()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter1PrologueFlags.Length; i++)
                f.SetFlag(Chapter1PrologueFlags[i], true);
            for (int i = 0; i < Chapter1PreClimaxFlags.Length; i++)
                f.SetFlag(Chapter1PreClimaxFlags[i], false);
            f.SetFlag("flag_nv1_completed", false);
            ClearAllChapter2State();
            ClearAllChapter3State();
            ClearAllChapter4State();
            ClearAllChapter5State();
        }

        public static void ApplyChapter1PreClimax()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter1PrologueFlags.Length; i++)
                f.SetFlag(Chapter1PrologueFlags[i], true);
            for (int i = 0; i < Chapter1PreClimaxFlags.Length; i++)
                f.SetFlag(Chapter1PreClimaxFlags[i], true);
            f.SetFlag("flag_nv1_completed", false);
            ClearAllChapter2State();
            ClearAllChapter3State();
        }

        public static void ApplyChapter1Complete()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter1PrologueFlags.Length; i++)
                f.SetFlag(Chapter1PrologueFlags[i], true);
            for (int i = 0; i < Chapter1PreClimaxFlags.Length; i++)
                f.SetFlag(Chapter1PreClimaxFlags[i], true);
            f.SetFlag("flag_nv1_completed", true);

            var inv = GameRoot.Instance.Inventory;
            if (inv != null)
            {
                if (!inv.HasItem("item_moon_sickle", 1)
                    && !inv.HasItem("item_moon_sickle_lv2", 1)
                    && !inv.HasItem("item_silver_moon_sickle", 1))
                {
                    inv.AddItemById("item_moon_sickle", 1, false);
                }
                if (!inv.HasItem("item_moonpetal_seed_core", 1))
                    inv.AddItemById("item_moonpetal_seed_core", 1, false);
            }
        }

        public static void ClearAllChapter2State()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter2ProgressionFlags.Length; i++)
                f.SetFlag(Chapter2ProgressionFlags[i], false);
            f.SetFlag("flag_ch2_choice_keep_secret", false);

            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.SetRelayEventActive(false);
                Chapter2StateManager.Instance.SetInvestigationStage(0);
                Chapter2StateManager.Instance.SetBridgeState(RiverBridgeState.Broken);
            }
        }

        public static void ApplyChapter2Complete()
        {
            ApplyChapter1Complete();
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter2ProgressionFlags.Length; i++)
                f.SetFlag(Chapter2ProgressionFlags[i], true);
            f.SetFlag("flag_ch2_choice_keep_secret", false);

            var inv = GameRoot.Instance.Inventory;
            if (inv != null)
            {
                if (!inv.HasItem("item_storm_lantern_east", 1))
                    inv.AddItemById("item_storm_lantern_east", 1, false);
                if (!inv.HasItem("item_storm_lantern_west", 1))
                    inv.AddItemById("item_storm_lantern_west", 1, false);
            }

            if (Chapter2StateManager.Instance != null)
            {
                Chapter2StateManager.Instance.SetRelayEventActive(false);
                Chapter2StateManager.Instance.SetInvestigationStage(3);
                Chapter2StateManager.Instance.SetBridgeState(RiverBridgeState.Repaired);
            }
        }

        public static void ClearAllChapter3State(int prepStartDay = -1, int craftedCount = 0)
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter3ProgressionFlags.Length; i++)
                f.SetFlag(Chapter3ProgressionFlags[i], false);

            if (Chapter3StateManager.Instance != null)
            {
                Chapter3StateManager.Instance.DebugResetRuntimeState(prepStartDay, craftedCount, 0f, true);
                Chapter3StateManager.Instance.SyncFromFlagsAndDay();
            }
        }

        public static void ApplyChapter3Complete()
        {
            ApplyChapter2Complete();
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter3ProgressionFlags.Length; i++)
                f.SetFlag(Chapter3ProgressionFlags[i], true);

            if (Chapter3StateManager.Instance != null)
            {
                for (int i = 0; i < AllChapter3KeepsakeIds.Length; i++)
                    Chapter3StateManager.Instance.CollectKeepsake(AllChapter3KeepsakeIds[i], false);
                Chapter3StateManager.Instance.SyncFromFlagsAndDay();
            }

            var inv = GameRoot.Instance.Inventory;
            if (inv != null)
            {
                if (!inv.HasItem("item_petal_of_bond", 1))
                    inv.AddItemById("item_petal_of_bond", 1, false);
            }
        }

        public static void ClearAllChapter4State()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter4ProgressionFlags.Length; i++)
                f.SetFlag(Chapter4ProgressionFlags[i], false);

            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.ResetForNewGame();
                Chapter4StateManager.Instance.SyncFromFlags();
            }
        }

        public static void ApplyChapter4Complete()
        {
            ApplyChapter3Complete();
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter4ProgressionFlags.Length; i++)
                f.SetFlag(Chapter4ProgressionFlags[i], true);

            var inv = GameRoot.Instance.Inventory;
            if (inv != null)
            {
                if (!inv.HasItem("item_silver_moon_sickle", 1))
                {
                    if (inv.HasItem("item_moon_sickle_lv2", 1))
                        inv.ReplaceItemInPlace("item_moon_sickle_lv2", "item_silver_moon_sickle");
                    else if (inv.HasItem("item_moon_sickle", 1))
                        inv.ReplaceItemInPlace("item_moon_sickle", "item_silver_moon_sickle");
                    else
                        inv.AddItemById("item_silver_moon_sickle", 1, false);
                }
                if (!inv.HasItem("item_petal_of_memory", 1))
                    inv.AddItemById("item_petal_of_memory", 1, false);
            }

            if (Chapter4StateManager.Instance != null)
            {
                Chapter4StateManager.Instance.SetFlashbackRunning(false);
                Chapter4StateManager.Instance.SyncFromFlags();
            }
        }

        public static void ClearAllChapter5State()
        {
            if (GameRoot.Instance == null || GameRoot.Instance.Flags == null) return;
            StoryFlagManager f = GameRoot.Instance.Flags;
            for (int i = 0; i < Chapter5ProgressionFlags.Length; i++)
                f.SetFlag(Chapter5ProgressionFlags[i], false);

            if (Chapter5StateManager.Instance != null)
            {
                Chapter5StateManager.Instance.ResetForNewGame();
                Chapter5StateManager.Instance.SyncFromFlags();
            }
        }

        public static void RefreshActiveSceneWorldObjects()
        {
            var zones = UnityEngine.Object.FindObjectsByType<BlightEncounterZone>(FindObjectsInactive.Include);
            for (int i = 0; i < zones.Length; i++) zones[i].SyncWithStoryFlags();

            var nodes = UnityEngine.Object.FindObjectsByType<ResourceNodeController>(FindObjectsInactive.Include);
            for (int i = 0; i < nodes.Length; i++) nodes[i].SyncWithStoryFlags();

            var visList = UnityEngine.Object.FindObjectsByType<Ch3ConditionalVisibility>(FindObjectsInactive.Include);
            for (int i = 0; i < visList.Length; i++) visList[i].RefreshVisibility();

            var benches = UnityEngine.Object.FindObjectsByType<Ch3PrepWorkbenchInteractable>(FindObjectsInactive.Include);
            for (int i = 0; i < benches.Length; i++) benches[i].SyncVisibility();

            var daisies = UnityEngine.Object.FindObjectsByType<RiverDaisyForageNode>(FindObjectsInactive.Include);
            for (int i = 0; i < daisies.Length; i++) daisies[i].SyncVisuals();

            var schedules = UnityEngine.Object.FindObjectsByType<Chapter2NPCSchedule>(FindObjectsInactive.Include);
            for (int i = 0; i < schedules.Length; i++) schedules[i].ForceRefreshSchedule();

            var barriers = UnityEngine.Object.FindObjectsByType<SwampMistBarrierController>(FindObjectsInactive.Include);
            for (int i = 0; i < barriers.Length; i++) barriers[i].RefreshBarrierState();

            var waveArena = UnityEngine.Object.FindAnyObjectByType<SwampWaveCombatController>();
            if (waveArena != null) waveArena.SyncFromFlags();

            var overlay = UnityEngine.Object.FindAnyObjectByType<NightMarketOverlayController>();
            if (overlay != null) overlay.RefreshVisibility();

            if (Chapter4StateManager.Instance != null)
                Chapter4StateManager.Instance.SyncFromFlags();

            if (Chapter5StateManager.Instance != null)
                Chapter5StateManager.Instance.SyncFromFlags();

            WorldNPCPresenceDirector.RefreshActiveScene();

            if (GameRoot.Instance != null && GameRoot.Instance.Quests != null)
            {
                GameRoot.Instance.Quests.RecomputeObjective();
            }
        }
    }
}
