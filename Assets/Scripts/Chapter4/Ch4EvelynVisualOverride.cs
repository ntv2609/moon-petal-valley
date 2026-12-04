using UnityEngine;
using MoonpetalValley.Core;
using MoonpetalValley.Player;

namespace MoonpetalValley.Chapter4
{
    /// <summary>
    /// Chay trong Flashback_TenNights: tat chien dau, an Lumi (chua ra doi 50 nam truoc)
    /// va ap dung bo skin/animation Evelyn tre (11 hanh dong tuong thich 100% WenSpriteAnimator).
    /// Tu dong fallback sang 4 huong + idle/action cua echo_grandma_young neu chua nap du PixelLab.
    /// </summary>
    public class Ch4EvelynVisualOverride : MonoBehaviour
    {
        [Header("Full 11-Action Evelyn Skin (Optional - Auto-bound by Step 60)")]
        [SerializeField] private PlayableCharacterSkinSO evelynSkin;

        [Header("4-Direction + Idle/Action Fallback (echo_grandma_young)")]
        [SerializeField] private Sprite southSprite;
        [SerializeField] private Sprite northSprite;
        [SerializeField] private Sprite eastSprite;
        [SerializeField] private Sprite westSprite;
        [SerializeField] private Sprite[] idleFallbackFrames;
        [SerializeField] private Sprite[] actionFallbackFrames;

        private PlayerController2D _player;
        private WenSpriteAnimator _wenAnim;
        private PlayableCharacterSkinSO _runtimeFallbackSkin;
        private bool _applied;
        private bool _inventoryStashed;

        private void Start()
        {
            ApplyEvelynVisuals();
        }

        private void OnDisable()
        {
            RestoreWenVisuals();
        }

        private void OnDestroy()
        {
            RestoreWenVisuals();
            if (_runtimeFallbackSkin != null)
            {
                Destroy(_runtimeFallbackSkin);
                _runtimeFallbackSkin = null;
            }
        }

        public void ApplyEvelynVisuals()
        {
            _player = GetComponent<PlayerController2D>();
            if (_player == null) _player = UnityEngine.Object.FindAnyObjectByType<PlayerController2D>();

            if (_player != null)
            {
                PlayerCombatController combat = _player.GetComponent<PlayerCombatController>();
                if (combat != null) combat.enabled = false;

                _wenAnim = _player.GetComponentInChildren<WenSpriteAnimator>(true);
                PlayableCharacterSkinSO activeSkin = ResolveSkin();
                if (_wenAnim != null && activeSkin != null && activeSkin.HasValidSprites)
                {
                    _wenAnim.enabled = true;
                    _wenAnim.ApplySkinOverride(activeSkin);
                    _applied = true;
                }
            }

            if (!_inventoryStashed && GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
            {
                GameRoot.Instance.Inventory.StashForFlashback();
                _inventoryStashed = true;
            }

            LumiCompanionController lumi = UnityEngine.Object.FindAnyObjectByType<LumiCompanionController>();
            if (lumi != null) lumi.gameObject.SetActive(false);
        }

        private PlayableCharacterSkinSO ResolveSkin()
        {
            if (evelynSkin != null && evelynSkin.HasValidSprites) return evelynSkin;

            if (_runtimeFallbackSkin == null)
            {
                _runtimeFallbackSkin = ScriptableObject.CreateInstance<PlayableCharacterSkinSO>();
                Sprite[] sIdle = (idleFallbackFrames != null && idleFallbackFrames.Length > 0 && idleFallbackFrames[0] != null)
                    ? idleFallbackFrames
                    : (southSprite != null ? new Sprite[] { southSprite } : null);
                Sprite[] nIdle = northSprite != null ? new Sprite[] { northSprite } : sIdle;
                Sprite[] eIdle = eastSprite != null ? new Sprite[] { eastSprite } : sIdle;
                Sprite[] wIdle = westSprite != null ? new Sprite[] { westSprite } : sIdle;
                Sprite[] act = (actionFallbackFrames != null && actionFallbackFrames.Length > 0 && actionFallbackFrames[0] != null)
                    ? actionFallbackFrames
                    : sIdle;

                _runtimeFallbackSkin.idleSouth = sIdle;
                _runtimeFallbackSkin.idleNorth = nIdle;
                _runtimeFallbackSkin.idleEast = eIdle;
                _runtimeFallbackSkin.idleWest = wIdle;

                _runtimeFallbackSkin.walkSouth = sIdle;
                _runtimeFallbackSkin.walkNorth = nIdle;
                _runtimeFallbackSkin.walkEast = eIdle;
                _runtimeFallbackSkin.walkWest = wIdle;

                _runtimeFallbackSkin.toolSouth = act;
                _runtimeFallbackSkin.toolNorth = nIdle;
                _runtimeFallbackSkin.toolEast = eIdle;
                _runtimeFallbackSkin.toolWest = wIdle;
            }
            return _runtimeFallbackSkin;
        }

        private void RestoreWenVisuals()
        {
            if (_inventoryStashed)
            {
                _inventoryStashed = false;
                if (GameRoot.Instance != null && GameRoot.Instance.Inventory != null)
                {
                    GameRoot.Instance.Inventory.RestoreFromFlashback();
                }
            }

            if (!_applied) return;
            _applied = false;
            if (_wenAnim != null)
            {
                _wenAnim.ClearSkinOverride();
            }
            if (_player != null)
            {
                PlayerCombatController combat = _player.GetComponent<PlayerCombatController>();
                if (combat != null) combat.enabled = true;
            }
        }
    }
}
