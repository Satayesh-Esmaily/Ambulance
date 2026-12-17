using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif


public static class GameInput
{
#if ENABLE_INPUT_SYSTEM
    static Keyboard K { get { return Keyboard.current; } }
    static float B(bool v) { return v ? 1f : 0f; }
    public static float Gas { get { return K == null ? 0 : B(K.wKey.isPressed || K.upArrowKey.isPressed) - B(K.sKey.isPressed || K.downArrowKey.isPressed); } }
    public static float Steer { get { return K == null ? 0 : B(K.dKey.isPressed || K.rightArrowKey.isPressed) - B(K.aKey.isPressed || K.leftArrowKey.isPressed); } }
    public static bool Siren { get { return K != null && K.spaceKey.isPressed; } }
    public static bool Confirm { get { return K != null && K.enterKey.wasPressedThisFrame; } }
    public static bool Pause { get { return K != null && K.escapeKey.wasPressedThisFrame; } }
    public static bool Restart { get { return K != null && K.rKey.wasPressedThisFrame; } }
#else
    public static float Gas { get { return Input.GetAxisRaw("Vertical"); } }
    public static float Steer { get { return Input.GetAxisRaw("Horizontal"); } }
    public static bool Siren { get { return Input.GetKey(KeyCode.Space); } }
    public static bool Confirm { get { return Input.GetKeyDown(KeyCode.Return); } }
    public static bool Pause { get { return Input.GetKeyDown(KeyCode.Escape); } }
    public static bool Restart { get { return Input.GetKeyDown(KeyCode.R); } }
#endif
}
