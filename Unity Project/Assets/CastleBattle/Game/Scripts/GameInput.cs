using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Mouse/keyboard helper that works with the old Input Manager AND the new Input System.</summary>
public static class GameInput
{
    public static Vector2 MouseScreen
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) return m.position.ReadValue();
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mousePosition;
#else
            return Vector2.zero;
#endif
        }
    }

    public static bool LeftDown
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null && m.leftButton.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(0)) return true;
#endif
            return false;
        }
    }

    public static bool LeftUp
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null && m.leftButton.wasReleasedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonUp(0)) return true;
#endif
            return false;
        }
    }

    public static bool RightDown
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null && m.rightButton.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButtonDown(1)) return true;
#endif
            return false;
        }
    }

    /// <summary>Mouse wheel this frame (positive = up), with either input system.</summary>
    public static float Scroll
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) return m.scroll.ReadValue().y;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.mouseScrollDelta.y;
#else
            return 0f;
#endif
        }
    }

    /// <summary>+1 = turn the piece clockwise (R, E, wheel down, middle click), -1 = back (Q, wheel up), 0 = nothing.</summary>
    public static int RotateStep
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var m = UnityEngine.InputSystem.Mouse.current;
            var pad = Pad;
            if (pad != null && pad.buttonNorth.wasPressedThisFrame) return 1;     // TRIANGLE
            if (kb != null && (kb.rKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) return 1;
            if (kb != null && kb.qKey.wasPressedThisFrame) return -1;
            if (m != null)
            {
                if (m.middleButton.wasPressedThisFrame) return 1;
                float sy = m.scroll.ReadValue().y;
                if (sy < -0.01f) return 1;
                if (sy > 0.01f) return -1;
            }
            if (kb != null || m != null) return 0;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(2)) return 1;
            if (Input.GetKeyDown(KeyCode.Q)) return -1;
            if (Input.mouseScrollDelta.y < -0.01f) return 1;
            if (Input.mouseScrollDelta.y > 0.01f) return -1;
#endif
            return 0;
        }
    }

    // ------------------------------------------------------------ any key (keyboard controls)

#if ENABLE_INPUT_SYSTEM
    static UnityEngine.InputSystem.Controls.KeyControl KeyOf(KeyCode k)
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return null;
        switch (k)
        {
            case KeyCode.UpArrow: return kb.upArrowKey;
            case KeyCode.DownArrow: return kb.downArrowKey;
            case KeyCode.LeftArrow: return kb.leftArrowKey;
            case KeyCode.RightArrow: return kb.rightArrowKey;
            case KeyCode.Return: return kb.enterKey;
            case KeyCode.KeypadEnter: return kb.numpadEnterKey;
            case KeyCode.Space: return kb.spaceKey;
            case KeyCode.Tab: return kb.tabKey;
            case KeyCode.Backspace: return kb.backspaceKey;
            case KeyCode.Delete: return kb.deleteKey;
            case KeyCode.LeftShift: return kb.leftShiftKey;
            case KeyCode.A: return kb.aKey;
            case KeyCode.C: return kb.cKey;
            case KeyCode.D: return kb.dKey;
            case KeyCode.E: return kb.eKey;
            case KeyCode.F: return kb.fKey;
            case KeyCode.K: return kb.kKey;
            case KeyCode.Q: return kb.qKey;
            case KeyCode.R: return kb.rKey;
            case KeyCode.S: return kb.sKey;
            case KeyCode.W: return kb.wKey;
            case KeyCode.X: return kb.xKey;
            case KeyCode.Z: return kb.zKey;
        }
        return null;
    }
#endif

    /// <summary>A key went down this frame (works with both input systems).</summary>
    public static bool KeyDown(KeyCode k)
    {
        if (PadDown(k)) return true;
#if ENABLE_INPUT_SYSTEM
        var c = KeyOf(k);
        if (c != null) return c.wasPressedThisFrame;
        if (UnityEngine.InputSystem.Keyboard.current != null) return false;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(k);
#else
        return false;
#endif
    }

    /// <summary>A key is being held.</summary>
    public static bool KeyHeld(KeyCode k)
    {
        if (PadHeld(k)) return true;
#if ENABLE_INPUT_SYSTEM
        var c = KeyOf(k);
        if (c != null) return c.isPressed;
        if (UnityEngine.InputSystem.Keyboard.current != null) return false;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(k);
#else
        return false;
#endif
    }

    /// <summary>Number keys 1..9 on the top row.</summary>
    public static bool NumberDown(int n)
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            UnityEngine.InputSystem.Controls.KeyControl k = null;
            switch (n)
            {
                case 1: k = kb.digit1Key; break;
                case 2: k = kb.digit2Key; break;
                case 3: k = kb.digit3Key; break;
                case 4: k = kb.digit4Key; break;
                case 5: k = kb.digit5Key; break;
                case 6: k = kb.digit6Key; break;
                case 7: k = kb.digit7Key; break;
                case 8: k = kb.digit8Key; break;
                case 9: k = kb.digit9Key; break;
            }
            if (k != null && k.wasPressedThisFrame) return true;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (n >= 1 && n <= 9 && Input.GetKeyDown(KeyCode.Alpha0 + n)) return true;
#endif
        return false;
    }

    /// <summary>+1 while W / Up arrow is held, -1 while S / Down arrow is held (cannon angle).</summary>
    public static float AngleAxis
    {
        get
        {
            float v = PadAxis(true);
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
                return Mathf.Clamp(v, -1f, 1f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v -= 1f;
#endif
            return v;
        }
    }

    /// <summary>+1 while D / Right arrow is held, -1 while A / Left arrow is held (cannon power).</summary>
    public static float PowerAxis
    {
        get
        {
            float v = PadAxis(false);
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v -= 1f;
                return Mathf.Clamp(v, -1f, 1f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v -= 1f;
#endif
            return v;
        }
    }

    /// <summary>Space bar pressed this frame (fire).</summary>
    public static bool FireDown
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.spaceKey.wasPressedThisFrame) return true;
            var gp = Pad;
            if (gp != null && gp.buttonSouth.wasPressedThisFrame) return true;     // CROSS
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Space)) return true;
#endif
            return false;
        }
    }

    // ------------------------------------------------------------ GAMEPAD (PlayStation / Xbox controller)
    //   building: D-pad / left stick = move, CROSS = place, CIRCLE = remove, TRIANGLE = turn,
    //             SQUARE = pick up the King, L1 / R1 = piece, L2 / R2 = piece type (wood, stone, metal, special),
    //             CREATE / SHARE = undo, OPTIONS = ready
    //   battle:   up / down = angle, left / right = power, CROSS = fire (and split), L1 / R1 = ammo, OPTIONS = pause
    //   menus:    D-pad / stick = move, CROSS = press, CIRCLE = back (see GamepadUI)

#if ENABLE_INPUT_SYSTEM
    static UnityEngine.InputSystem.Gamepad Pad => GameSettings.Gamepad ? UnityEngine.InputSystem.Gamepad.current : null;
    static int stickFrame = -1;
    static Vector2 stickNow, stickPrev;

    static void UpdateStick()
    {
        if (Time.frameCount == stickFrame) return;
        stickFrame = Time.frameCount;
        stickPrev = stickNow;
        var p = Pad;
        stickNow = p != null ? p.leftStick.ReadValue() : Vector2.zero;
    }
#endif

    /// <summary>Any button / D-pad / stick push on a plugged-in controller this frame (even if GAMEPAD is not chosen yet).</summary>
    public static bool AnyPadPressRaw
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Gamepad.current;
            if (p == null) return false;
            return p.buttonSouth.wasPressedThisFrame || p.buttonEast.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame ||
                   p.buttonWest.wasPressedThisFrame || p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame ||
                   p.dpad.up.wasPressedThisFrame || p.dpad.down.wasPressedThisFrame || p.dpad.left.wasPressedThisFrame ||
                   p.dpad.right.wasPressedThisFrame || p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame ||
                   p.leftStick.ReadValue().magnitude > 0.7f;
#else
            return false;
#endif
        }
    }

    /// <summary>A controller is plugged in.</summary>
    public static bool PadConnected
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            return UnityEngine.InputSystem.Gamepad.current != null;
#else
            return false;
#endif
        }
    }

    public static string PadName
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var p = UnityEngine.InputSystem.Gamepad.current;
            if (p == null) return "";
            string n = p.displayName ?? p.name;
            if (p.GetType().Name.Contains("DualSense")) return "PlayStation 5 controller";
            if (p.GetType().Name.Contains("DualShock")) return "PlayStation 4 controller";
            return n;
#else
            return "";
#endif
        }
    }

    /// <summary>Only the controller (not the keyboard): the key this button stands for went down.</summary>
    public static bool PadDown(KeyCode k)
    {
#if ENABLE_INPUT_SYSTEM
        var p = Pad;
        if (p == null) return false;
        UpdateStick();
        switch (k)
        {
            // the stick only counts in its main direction (a slightly diagonal stick moved two ways at once)
            case KeyCode.UpArrow: return p.dpad.up.wasPressedThisFrame || (StickDir(stickNow) == 1 && StickDir(stickPrev) != 1);
            case KeyCode.DownArrow: return p.dpad.down.wasPressedThisFrame || (StickDir(stickNow) == 2 && StickDir(stickPrev) != 2);
            case KeyCode.LeftArrow: return p.dpad.left.wasPressedThisFrame || (StickDir(stickNow) == 3 && StickDir(stickPrev) != 3);
            case KeyCode.RightArrow: return p.dpad.right.wasPressedThisFrame || (StickDir(stickNow) == 4 && StickDir(stickPrev) != 4);
            case KeyCode.Return: return p.buttonSouth.wasPressedThisFrame;       // CROSS
            case KeyCode.Delete: return p.buttonEast.wasPressedThisFrame;        // CIRCLE
            case KeyCode.K: return p.buttonWest.wasPressedThisFrame;             // SQUARE
            case KeyCode.Backspace: return p.selectButton.wasPressedThisFrame;   // CREATE / SHARE
            case KeyCode.F: return p.startButton.wasPressedThisFrame;            // OPTIONS
            case KeyCode.X: return p.rightShoulder.wasPressedThisFrame;          // R1
            case KeyCode.Z: return p.leftShoulder.wasPressedThisFrame;           // L1
        }
#endif
        return false;
    }

    /// <summary>Only the controller: the key this button stands for is held.</summary>
    public static bool PadHeld(KeyCode k)
    {
#if ENABLE_INPUT_SYSTEM
        var p = Pad;
        if (p == null) return false;
        UpdateStick();
        switch (k)
        {
            case KeyCode.UpArrow: return p.dpad.up.isPressed || StickDir(stickNow) == 1;
            case KeyCode.DownArrow: return p.dpad.down.isPressed || StickDir(stickNow) == 2;
            case KeyCode.LeftArrow: return p.dpad.left.isPressed || StickDir(stickNow) == 3;
            case KeyCode.RightArrow: return p.dpad.right.isPressed || StickDir(stickNow) == 4;
            case KeyCode.Return: return p.buttonSouth.isPressed;
        }
#endif
        return false;
    }

#if ENABLE_INPUT_SYSTEM
    /// <summary>0 = centre, 1 up, 2 down, 3 left, 4 right (only the stronger direction counts).</summary>
    static int StickDir(Vector2 v)
    {
        const float T = 0.65f;
        if (v.magnitude < T) return 0;
        if (Mathf.Abs(v.y) >= Mathf.Abs(v.x)) return v.y > 0f ? 1 : 2;
        return v.x < 0f ? 3 : 4;
    }
#endif

    /// <summary>Piece type (WOOD / STONE / METAL / SPECIAL): +1 = TAB or R2, -1 = L2.</summary>
    public static int TabStep
    {
        get
        {
            if (KeyDown(KeyCode.Tab)) return 1;
#if ENABLE_INPUT_SYSTEM
            var p = Pad;
            if (p != null && p.rightTrigger.wasPressedThisFrame) return 1;
            if (p != null && p.leftTrigger.wasPressedThisFrame) return -1;
#endif
            return 0;
        }
    }

    /// <summary>Angle (vertical) or power (horizontal) from the D-pad / left stick.</summary>
    static float PadAxis(bool vertical)
    {
#if ENABLE_INPUT_SYSTEM
        var p = Pad;
        if (p == null) return 0f;
        float d = vertical ? p.dpad.ReadValue().y : p.dpad.ReadValue().x;
        float st = vertical ? p.leftStick.ReadValue().y : p.leftStick.ReadValue().x;
        if (Mathf.Abs(st) < 0.2f) st = 0f;
        return Mathf.Clamp(d + st, -1f, 1f);
#else
        return 0f;
#endif
    }

    /// <summary>Fine aiming: hold SHIFT (keyboard) or L2 (controller) to move the aim slowly and precisely.</summary>
    public static bool FineAim
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)) return true;
            var p = Pad;
            if (p != null && p.leftTrigger.ReadValue() > 0.4f) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER && !ENABLE_INPUT_SYSTEM
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return true;
#endif
            return false;
        }
    }

    /// <summary>L1 = -1 (previous ammo), R1 = +1 (next ammo).</summary>
    public static int AmmoCycle
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var p = Pad;
            if (p == null) return 0;
            if (p.rightShoulder.wasPressedThisFrame) return 1;
            if (p.leftShoulder.wasPressedThisFrame) return -1;
#endif
            return 0;
        }
    }

    /// <summary>OPTIONS on the controller (pause in battle, READY while building).</summary>
    public static bool PadStartDown
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var p = Pad;
            return p != null && p.startButton.wasPressedThisFrame;
#else
            return false;
#endif
        }
    }

    /// <summary>CIRCLE on the controller (back in menus).</summary>
    public static bool PadBackDown
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            var p = Pad;
            return p != null && p.buttonEast.wasPressedThisFrame;
#else
            return false;
#endif
        }
    }

    public static bool OverUI => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

    public static Vector2 MouseWorld(Camera cam)
    {
        if (cam == null) return Vector2.zero;
        Vector3 p = MouseScreen;
        p.z = -cam.transform.position.z;
        return cam.ScreenToWorldPoint(p);
    }
}

/// <summary>Rigidbody2D velocity that compiles on Unity 2021-2022 (velocity) and Unity 6 (linearVelocity).</summary>
public static class Rb2DCompat
{
    public static Vector2 Vel(this Rigidbody2D rb)
    {
#if UNITY_6000_0_OR_NEWER
        return rb.linearVelocity;
#else
        return rb.velocity;
#endif
    }

    public static void SetVel(this Rigidbody2D rb, Vector2 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}

public static class FindCompat
{
    public static T[] All<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindObjectsByType<T>(FindObjectsSortMode.None);
#else
        return Object.FindObjectsOfType<T>();
#endif
    }

    public static T First<T>() where T : Object
    {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<T>();
#else
        return Object.FindObjectOfType<T>();
#endif
    }
}
