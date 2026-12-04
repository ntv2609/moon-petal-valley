using UnityEngine;

namespace MoonpetalValley.Data
{
    public enum ItemCategory
    {
        Tool,
        Seed,
        Crop,
        Material,
        Consumable,
        SeedBag,
        MoonpetalShard,
        KeyItem
    }

    [CreateAssetMenu(fileName = "Item_New", menuName = "Moonpetal/Data/ItemData")]
    public class ItemData : ScriptableObject
    {
        [Header("Định danh & Hiển thị")]
        public string itemID;
        public string displayNameKey;
        public string descriptionKey;
        public Sprite icon;
        public ItemCategory category;
        public int maxStack = 99;

        [Header("Hồi phục (Thực phẩm)")]
        public int staminaRestore;
        public int lightHPRestore;
        public bool clearsExhaustionPenalty;

        [Header("Canh tác (Hạt giống)")]
        public int growDays;
        public CropData linkedCropData;

        [Header("Bảo vệ nhiệm vụ")]
        public bool isQuestProtected;

        [Header("Hiệu ứng Icon động (Tùy chọn)")]
        public Sprite[] animatedIconFrames;
        public float animatedIconFps = 8f;

        public bool HasAnimatedIcon => animatedIconFrames != null && animatedIconFrames.Length > 1;

        public Sprite GetDisplayIcon(float unscaledTime)
        {
            if (HasAnimatedIcon)
            {
                float fps = animatedIconFps > 0.1f ? animatedIconFps : 8f;
                int idx = Mathf.FloorToInt(unscaledTime * fps) % animatedIconFrames.Length;
                if (idx < 0) idx += animatedIconFrames.Length;
                if (animatedIconFrames[idx] != null) return animatedIconFrames[idx];
            }
            return icon;
        }
    }
}