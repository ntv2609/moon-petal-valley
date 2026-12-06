using UnityEngine;

namespace MoonpetalValley.Player
{
    public class GameInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public bool DashPressed { get; private set; }
        public bool ActionPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool LumiSkillPressed { get; private set; }
        public bool DiaryPressed { get; private set; }
        public bool InventoryPressed { get; private set; }
        public bool PausePressed { get; private set; }
        public int HotbarSlotPressed { get; private set; } = -1;
        private static float _suppressMouseActionUntil;
        private static Vector2 _aiMoveOverride;
        private static float _aiMoveOverrideUntil;

        public static void SuppressMouseAction(float durationSeconds = 0.22f)
        {
            float target = Time.unscaledTime + Mathf.Max(0.05f, durationSeconds);
            if (target > _suppressMouseActionUntil) _suppressMouseActionUntil = target;
        }

        public static void SetAiMoveOverride(Vector2 move, float durationSeconds = 0.25f)
        {
            _aiMoveOverride = move.sqrMagnitude > 1f ? move.normalized : move;
            _aiMoveOverrideUntil = Time.unscaledTime + Mathf.Max(0.05f, durationSeconds);
        }

        public static void ClearAiMoveOverride()
        {
            _aiMoveOverride = Vector2.zero;
            _aiMoveOverrideUntil = 0f;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) SuppressMouseAction(0.24f);
        }

        private void Update()
        {
            Vector2 move = Vector2.zero;
            bool dash = false;
            bool action = false;
            bool interact = false;
            bool lumi = false;
            bool diary = false;
            bool inv = false;
            bool pause = false;
            int hotbar = -1;

#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;

                if (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) dash = true;
                if (kb.jKey.wasPressedThisFrame) action = true;
                if (kb.eKey.wasPressedThisFrame) interact = true;
                if (kb.qKey.wasPressedThisFrame) lumi = true;
                if (kb.bKey.wasPressedThisFrame) diary = true;
                if (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame) inv = true;
                if (kb.escapeKey.wasPressedThisFrame) pause = true;

                if (kb.digit1Key.wasPressedThisFrame) hotbar = 0;
                else if (kb.digit2Key.wasPressedThisFrame) hotbar = 1;
                else if (kb.digit3Key.wasPressedThisFrame) hotbar = 2;
                else if (kb.digit4Key.wasPressedThisFrame) hotbar = 3;
                else if (kb.digit5Key.wasPressedThisFrame) hotbar = 4;
                else if (kb.digit6Key.wasPressedThisFrame) hotbar = 5;
                else if (kb.digit7Key.wasPressedThisFrame) hotbar = 6;
                else if (kb.digit8Key.wasPressedThisFrame) hotbar = 7;
            }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Time.unscaledTime >= _suppressMouseActionUntil)
            {
                action = true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
            dash = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
            action = Input.GetKeyDown(KeyCode.J) || (Input.GetMouseButtonDown(0) && Time.unscaledTime >= _suppressMouseActionUntil);
            interact = Input.GetKeyDown(KeyCode.E);
            lumi = Input.GetKeyDown(KeyCode.Q);
            diary = Input.GetKeyDown(KeyCode.B);
            inv = Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I);
            pause = Input.GetKeyDown(KeyCode.Escape);

            for (int i = 0; i < 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    hotbar = i;
                    break;
                }
            }
#endif

            if (move.sqrMagnitude > 0.01f)
            {
                // Nguoi choi nhan phim WASD that -> uu tien nguoi choi va huy AI override
                _aiMoveOverride = Vector2.zero;
                _aiMoveOverrideUntil = 0f;
            }
            else if (Time.unscaledTime < _aiMoveOverrideUntil && _aiMoveOverride.sqrMagnitude > 0.001f)
            {
                move = _aiMoveOverride;
            }

            MoveInput = move.sqrMagnitude > 1f ? move.normalized : move;
            DashPressed = dash;
            ActionPressed = action;
            InteractPressed = interact;
            LumiSkillPressed = lumi;
            DiaryPressed = diary;
            InventoryPressed = inv;
            PausePressed = pause;
            HotbarSlotPressed = hotbar;
        }
    }
}
