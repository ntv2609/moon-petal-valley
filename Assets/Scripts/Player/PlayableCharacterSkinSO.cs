using UnityEngine;

namespace MoonpetalValley.Player
{
    /// <summary>
    /// Bo khung hinh 11 hanh dong x 4 huong tuong thich 100% voi WenSpriteAnimator.
    /// Dung cho Evelyn tre (Hoi tuong Chuong 4) hoac bat ky nhan vat dieu khien nao khac.
    /// </summary>
    [CreateAssetMenu(fileName = "Skin_Character", menuName = "Moonpetal Valley/Playable Character Skin")]
    public class PlayableCharacterSkinSO : ScriptableObject
    {
        [Header("Idle (4 huong)")]
        public Sprite[] idleSouth;
        public Sprite[] idleNorth;
        public Sprite[] idleEast;
        public Sprite[] idleWest;

        [Header("Walk (4 huong)")]
        public Sprite[] walkSouth;
        public Sprite[] walkNorth;
        public Sprite[] walkEast;
        public Sprite[] walkWest;

        [Header("Dash (4 huong)")]
        public Sprite[] dashSouth;
        public Sprite[] dashNorth;
        public Sprite[] dashEast;
        public Sprite[] dashWest;

        [Header("Tool Use (4 huong)")]
        public Sprite[] toolSouth;
        public Sprite[] toolNorth;
        public Sprite[] toolEast;
        public Sprite[] toolWest;

        [Header("Hoe (4 huong)")]
        public Sprite[] hoeSouth;
        public Sprite[] hoeNorth;
        public Sprite[] hoeEast;
        public Sprite[] hoeWest;

        [Header("Watering Can (4 huong)")]
        public Sprite[] waterSouth;
        public Sprite[] waterNorth;
        public Sprite[] waterEast;
        public Sprite[] waterWest;

        [Header("Hatchet (4 huong)")]
        public Sprite[] hatchetSouth;
        public Sprite[] hatchetNorth;
        public Sprite[] hatchetEast;
        public Sprite[] hatchetWest;

        [Header("Moon Sickle Slash - Combo 1 (4 huong)")]
        public Sprite[] slashSouth;
        public Sprite[] slashNorth;
        public Sprite[] slashEast;
        public Sprite[] slashWest;

        [Header("Combo 2 - Nguyet Nguoc (4 huong)")]
        public Sprite[] combo2South;
        public Sprite[] combo2North;
        public Sprite[] combo2East;
        public Sprite[] combo2West;

        [Header("Combo 3 - Hoa Trang Xoay 360 (4 huong)")]
        public Sprite[] combo3South;
        public Sprite[] combo3North;
        public Sprite[] combo3East;
        public Sprite[] combo3West;

        [Header("Dash-Strike (4 huong)")]
        public Sprite[] dashStrikeSouth;
        public Sprite[] dashStrikeNorth;
        public Sprite[] dashStrikeEast;
        public Sprite[] dashStrikeWest;

        public bool HasValidSprites =>
            (idleSouth != null && idleSouth.Length > 0 && idleSouth[0] != null) ||
            (idleNorth != null && idleNorth.Length > 0 && idleNorth[0] != null) ||
            (idleEast != null && idleEast.Length > 0 && idleEast[0] != null) ||
            (idleWest != null && idleWest.Length > 0 && idleWest[0] != null);

        private static bool Valid(Sprite[] arr) => arr != null && arr.Length > 0 && arr[0] != null;

        private Sprite[] PickDir(int dirIdx, Sprite[] s, Sprite[] n, Sprite[] e, Sprite[] w, bool fallbackToSlash = false, bool fallbackToTool = false)
        {
            Sprite[] chosen = dirIdx switch { 1 => n, 2 => e, 3 => w, _ => s };
            if (Valid(chosen)) return chosen;

            if (fallbackToSlash)
            {
                Sprite[] sl = dirIdx switch { 1 => slashNorth, 2 => slashEast, 3 => slashWest, _ => slashSouth };
                if (Valid(sl)) return sl;
            }
            if (fallbackToTool)
            {
                Sprite[] tl = dirIdx switch { 1 => toolNorth, 2 => toolEast, 3 => toolWest, _ => toolSouth };
                if (Valid(tl)) return tl;
            }

            Sprite[] idl = dirIdx switch { 1 => idleNorth, 2 => idleEast, 3 => idleWest, _ => idleSouth };
            if (Valid(idl)) return idl;
            if (Valid(idleSouth)) return idleSouth;
            if (Valid(idleEast)) return idleEast;
            if (Valid(idleWest)) return idleWest;
            return idleNorth;
        }

        public Sprite[] GetFrames(int actionIdx, int dirIdx)
        {
            return actionIdx switch
            {
                1 => PickDir(dirIdx, walkSouth, walkNorth, walkEast, walkWest),
                2 => PickDir(dirIdx, dashSouth, dashNorth, dashEast, dashWest),
                3 => PickDir(dirIdx, toolSouth, toolNorth, toolEast, toolWest),
                4 => PickDir(dirIdx, hoeSouth, hoeNorth, hoeEast, hoeWest, false, true),
                5 => PickDir(dirIdx, waterSouth, waterNorth, waterEast, waterWest, false, true),
                6 => PickDir(dirIdx, hatchetSouth, hatchetNorth, hatchetEast, hatchetWest, false, true),
                7 => PickDir(dirIdx, slashSouth, slashNorth, slashEast, slashWest, false, true),
                8 => PickDir(dirIdx, combo2South, combo2North, combo2East, combo2West, true, true),
                9 => PickDir(dirIdx, combo3South, combo3North, combo3East, combo3West, true, true),
                10 => PickDir(dirIdx, dashStrikeSouth, dashStrikeNorth, dashStrikeEast, dashStrikeWest, true, true),
                _ => PickDir(dirIdx, idleSouth, idleNorth, idleEast, idleWest)
            };
        }
    }
}
