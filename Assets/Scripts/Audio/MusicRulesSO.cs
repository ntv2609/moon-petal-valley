using System.Collections.Generic;
using UnityEngine;

namespace MoonpetalValley.Audio
{
    [CreateAssetMenu(fileName = "MusicRules", menuName = "Moonpetal/Audio/Music Rules")]
    public class MusicRulesSO : ScriptableObject
    {
        [Header("Polling & Detection")]
        [Min(0.25f)] public float pollIntervalSeconds = 0.25f;
        public LayerMask enemyLayerMask = 1 << 9;
        [Min(0.5f)] public float combatDetectRadius = 6.5f;
        [Min(0f)] public float combatHoldSeconds = 6.0f;
        [Min(0f)] public float mistDetectPadding = 0.5f;
        [Min(0.5f)] public float mistFallbackRadius = 4.5f;
        public bool useDuskAsNight = true;

        [Header("Crossfade & Ducking")]
        [Min(0.1f)] public float defaultCrossfadeSeconds = 1.6f;
        [Range(0f, 1f)] public float dialogueDuckFactor = 0.45f;
        [Range(0f, 1f)] public float stingerDuckFactor = 0.30f;
        [Range(0f, 1f)] public float bossStingerDuckFactor = 0.68f;
        [Min(0.05f)] public float duckTransitionSeconds = 0.35f;
        [Min(0f)] public float saveLoadSuppressSeconds = 2.5f;
        [Min(0f)] public float stingerCooldownSeconds = 1.5f;

        [Header("Scene Routing")]
        public List<string> titleSceneNames = new List<string> { "MainMenu", "Bootstrap" };
        public List<string> villageSceneNames = new List<string> { "MoonpetalValley_MVP" };
        public List<string> riverSceneNames = new List<string> { "Riverbank_Chapter2", "WestSwamp_Chapter2" };
        public List<string> northForestSceneNames = new List<string> { "NorthForest_Chapter4" };
        public List<string> flashbackSceneNames = new List<string> { "Flashback_TenNights" };
        public List<string> mistPeakSceneNames = new List<string> { "MistPeak_Chapter5" };

        [Header("Stinger Signal Rules")]
        public List<string> petalFlagIds = new List<string>
        {
            "flag_nv1_completed", "flag_ch2_completed", "flag_ch3_completed",
            "flag_ch4_flashback_done", "flag_ch4_completed",
            "flag_ch5_petal_shared", "flag_ch5_completed"
        };
        public List<string> petalItemKeywords = new List<string> { "petal" };
        public List<string> questCompleteFlagIds = new List<string>
        {
            "flag_greenhouse_cleared", "flag_tutorial_done", "flag_garden_slimes_cleared",
            "flag_hana_bread_done", "flag_toby_cat_saved", "flag_otis_mailbox_fixed",
            "flag_bach_letters_read", "flag_ch2_inv_night1_done", "flag_ch2_inv_night2_done",
            "flag_ch2_inv_night3_done", "flag_ch2_swamp_unlocked", "flag_ch2_swamp_cleared",
            "flag_ch2_echo1_lantern_done", "flag_ch2_echo2_pier_done",
            "flag_ch4_silver_sickle_forged", "flag_ch4_mirror_corridor_solved", "flag_ch4_lumi_awakened",
            "flag_ch5_chair_seated", "flag_ch5_ten_hands_planted"
        };
        public List<string> bossPhaseBreakFlagIds = new List<string>
        {
            "flag_ch5_boss_phase1_cleared"
        };
        public List<string> bossDefeatedFlagIds = new List<string>
        {
            "flag_ch4_boss_hollow_echo_defeated",
            "flag_ch4_mirror_fortress_cleared",
            "flag_ch5_boss_phase2_cleared"
        };
    }
}
