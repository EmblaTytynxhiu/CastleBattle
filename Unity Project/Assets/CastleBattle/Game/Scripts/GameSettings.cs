using UnityEngine;

public enum ControlScheme { Mouse, Keyboard, Both, Gamepad }

/// <summary>
/// Player options from SETTINGS (main menu) and OPTIONS (pause menu). Saved in PlayerPrefs.
///   HitEffects        screen shake on explosions + slow motion on the knockout shot
///   DefensiveSpecials the catapult turret fires back, the repair banner heals blocks
///   Weather           random night / snow / rain battles
///   Controls          MOUSE (drag + panel), KEYBOARD (arrows / WASD, Enter, Space), BOTH at once,
///                     or GAMEPAD (a PlayStation / Xbox controller; the mouse and keys still work too)
/// </summary>
public static class GameSettings
{
    const string HitKey = "CB_HitEffects", DefKey = "CB_DefensiveSpecials", WeatherKey = "CB_Weather", CtrlKey = "CB_Controls";

    /// <summary>Raised whenever an option changes (the HUD hints listen to this).</summary>
    public static event System.Action Changed;

    public static bool HitEffects
    {
        get => PlayerPrefs.GetInt(HitKey, 1) == 1;
        set { PlayerPrefs.SetInt(HitKey, value ? 1 : 0); Changed?.Invoke(); }
    }

    public static bool DefensiveSpecials
    {
        get => PlayerPrefs.GetInt(DefKey, 1) == 1;
        set { PlayerPrefs.SetInt(DefKey, value ? 1 : 0); Changed?.Invoke(); }
    }

    public static bool Weather
    {
        get => PlayerPrefs.GetInt(WeatherKey, 1) == 1;
        set { PlayerPrefs.SetInt(WeatherKey, value ? 1 : 0); Changed?.Invoke(); }
    }

    public static ControlScheme Controls
    {
        get => (ControlScheme)Mathf.Clamp(PlayerPrefs.GetInt(CtrlKey, 0), 0, 3);
        set { PlayerPrefs.SetInt(CtrlKey, (int)value); Changed?.Invoke(); }
    }

    /// <summary>The keyboard controls are on (KEYBOARD or BOTH).</summary>
    public static bool Keyboard => Controls != ControlScheme.Mouse;
    /// <summary>The mouse controls are on (MOUSE or BOTH).</summary>
    public static bool Mouse => Controls != ControlScheme.Keyboard;
    public static bool Both => Controls == ControlScheme.Both;
    /// <summary>The controller is on (GAMEPAD, or BOTH).</summary>
    public static bool Gamepad => Controls == ControlScheme.Gamepad || Controls == ControlScheme.Both;
}
