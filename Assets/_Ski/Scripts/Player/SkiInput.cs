using UnityEngine;
using UnityEngine.InputSystem;

namespace AlpineSki
{
    /// <summary>Klavye ve gamepad girişi (yeni Input System, asset gerektirmez).</summary>
    public static class SkiInput
    {
        static Keyboard K => Keyboard.current;
        static Gamepad G => Gamepad.current;

        public static float Steer
        {
            get
            {
                float v = 0f;
                if (K != null)
                {
                    if (K.aKey.isPressed || K.leftArrowKey.isPressed) v -= 1f;
                    if (K.dKey.isPressed || K.rightArrowKey.isPressed) v += 1f;
                }
                if (G != null) v += G.leftStick.x.ReadValue();
                return Mathf.Clamp(v + MobileControls.Steer, -1f, 1f);
            }
        }

        public static bool Tuck => MobileControls.Tuck || (K != null && (K.wKey.isPressed || K.upArrowKey.isPressed)) || (G != null && G.rightTrigger.isPressed);
        public static bool Brake => MobileControls.Brake || (K != null && (K.sKey.isPressed || K.downArrowKey.isPressed)) || (G != null && G.leftTrigger.isPressed);
        public static bool JumpHeld => MobileControls.Jump || (K != null && K.spaceKey.isPressed) || (G != null && G.buttonSouth.isPressed);
        public static bool Confirm => (K != null && K.enterKey.wasPressedThisFrame) || (G != null && G.buttonSouth.wasPressedThisFrame);
        public static bool Restart => (K != null && K.rKey.wasPressedThisFrame) || (G != null && G.selectButton.wasPressedThisFrame);
        public static bool Pause => (K != null && K.escapeKey.wasPressedThisFrame) || (G != null && G.startButton.wasPressedThisFrame);
        public static bool ToggleCamera => (K != null && (K.cKey.wasPressedThisFrame || K.vKey.wasPressedThisFrame)) || (G != null && G.buttonNorth.wasPressedThisFrame);
    }
}
