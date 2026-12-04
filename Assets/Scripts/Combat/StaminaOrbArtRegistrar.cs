using UnityEngine;
using TMPro;

namespace MoonpetalValley.Combat
{
    public class StaminaOrbArtRegistrar : MonoBehaviour
    {
        [SerializeField] private Sprite staminaOrbSprite;
        [SerializeField] private Sprite staminaSurgeSprite;
        [SerializeField] private TMP_FontAsset popupFont;

        private void Awake()
        {
            InstantRecoveryOrb.SetCustomOrbSprites(staminaOrbSprite, staminaSurgeSprite);
            if (popupFont != null)
            {
                InstantRecoveryOrb.SetSharedAssets(null, popupFont);
            }
        }
    }
}
