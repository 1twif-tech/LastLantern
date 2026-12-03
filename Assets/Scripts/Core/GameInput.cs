using UnityEngine;
using UnityEngine.InputSystem;

namespace LastLantern
{
    public static class GameInput
    {
        public static Vector2 Move
        {
            get
            {
                Vector2 v = Vector2.zero;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
                }
                var g = Gamepad.current;
                if (g != null) v += g.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 AimStick => Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;

        public static Vector2 PointerScreen =>
            Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        public static bool FireHeld =>
            (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
            (Gamepad.current != null && Gamepad.current.rightTrigger.isPressed);

        public static bool DashPressed =>
            Pressed(Key.Space) || Pressed(Key.LeftShift) ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool FlarePressed =>
            Pressed(Key.Q) || Pressed(Key.E) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        public static bool AutoFireToggle => Pressed(Key.F);

        public static bool PausePressed =>
            Pressed(Key.Escape) || Pressed(Key.P) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool RestartPressed => Pressed(Key.R);

        public static bool EscPressed => Pressed(Key.Escape);

        public static bool QuitPressed =>
            Pressed(Key.Q) ||
            (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame);

        public static bool ConfirmPressed =>
            Pressed(Key.Space) || Pressed(Key.Enter) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static int ChoicePressed
        {
            get
            {
                if (Pressed(Key.Digit1) || Pressed(Key.Numpad1)) return 0;
                if (Pressed(Key.Digit2) || Pressed(Key.Numpad2)) return 1;
                if (Pressed(Key.Digit3) || Pressed(Key.Numpad3)) return 2;
                return -1;
            }
        }

        static bool Pressed(Key key)
        {
            var k = Keyboard.current;
            return k != null && k[key].wasPressedThisFrame;
        }
    }
}
