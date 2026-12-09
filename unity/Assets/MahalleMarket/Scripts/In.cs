using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MahalleMarket
{
    /// <summary>Eski Input Manager ve yeni Input System için ortak giriş katmanı.</summary>
    public static class In
    {
#if ENABLE_INPUT_SYSTEM
        static readonly Key[] Digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool LeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool LeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool LeftUp => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
        public static bool SpaceDown => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        public static bool DigitDown(int d) => Keyboard.current != null && d >= 1 && d <= 9 && Keyboard.current[Digits[d - 1]].wasPressedThisFrame;
#else
        public static Vector2 MousePos => Input.mousePosition;
        public static bool LeftDown => Input.GetMouseButtonDown(0);
        public static bool LeftHeld => Input.GetMouseButton(0);
        public static bool LeftUp => Input.GetMouseButtonUp(0);
        public static float Scroll => Input.mouseScrollDelta.y;
        public static bool SpaceDown => Input.GetKeyDown(KeyCode.Space);
        public static bool DigitDown(int d) => d >= 1 && d <= 9 && Input.GetKeyDown(KeyCode.Alpha1 + (d - 1));
#endif
    }
}
