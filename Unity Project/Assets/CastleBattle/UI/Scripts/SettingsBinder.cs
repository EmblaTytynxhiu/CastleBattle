using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Connects the game options on a SETTINGS / OPTIONS panel to GameSettings:
///   HIT EFFECTS (shake + slow motion), DEFENSIVE SPECIALS, WEATHER, and CONTROLS (MOUSE / KEYBOARD).
/// The same component is used in the main menu and in the pause menu. The builder wires it up.
/// </summary>
public class SettingsBinder : MonoBehaviour
{
    public Toggle hitEffects, defensiveSpecials, weather;
    public Button mouseButton, keyboardButton, bothButton, gamepadButton;
    public Text controlsInfo;

    void Awake()
    {
        if (hitEffects) hitEffects.onValueChanged.AddListener(v => GameSettings.HitEffects = v);
        if (defensiveSpecials) defensiveSpecials.onValueChanged.AddListener(v => GameSettings.DefensiveSpecials = v);
        if (weather) weather.onValueChanged.AddListener(v => GameSettings.Weather = v);
        if (mouseButton) mouseButton.onClick.AddListener(() => SetControls(ControlScheme.Mouse));
        if (keyboardButton) keyboardButton.onClick.AddListener(() => SetControls(ControlScheme.Keyboard));
        if (bothButton) bothButton.onClick.AddListener(() => SetControls(ControlScheme.Both));
        if (gamepadButton) gamepadButton.onClick.AddListener(() => SetControls(ControlScheme.Gamepad));
    }

    void OnEnable() { Refresh(); }

    float recheck;
    void Update()
    {
        // the "controller found" line updates when one is plugged in
        recheck -= Time.unscaledDeltaTime;
        if (recheck <= 0f) { recheck = 1f; if (GameSettings.Controls == ControlScheme.Gamepad) Refresh(); }
    }

    void SetControls(ControlScheme c)
    {
        GameSettings.Controls = c;
        Refresh();
    }

    void Refresh()
    {
        if (hitEffects) hitEffects.SetIsOnWithoutNotify(GameSettings.HitEffects);
        if (defensiveSpecials) defensiveSpecials.SetIsOnWithoutNotify(GameSettings.DefensiveSpecials);
        if (weather) weather.SetIsOnWithoutNotify(GameSettings.Weather);
        var c = GameSettings.Controls;
        Mark(mouseButton, c == ControlScheme.Mouse);
        Mark(keyboardButton, c == ControlScheme.Keyboard);
        Mark(bothButton, c == ControlScheme.Both);
        Mark(gamepadButton, c == ControlScheme.Gamepad);
        if (controlsInfo)
            controlsInfo.text = c == ControlScheme.Keyboard ? "Arrows / WASD, Enter, Space and letter keys"
                              : c == ControlScheme.Both ? "Mouse, keyboard and controller together"
                              : c == ControlScheme.Gamepad ? (GameInput.PadConnected ? "Controller found: " + GameInput.PadName : "No controller found - plug one in (USB or Bluetooth)")
                              : "Click, drag and the mouse wheel";
    }

    /// <summary>The chosen button is bright and a little bigger, the other one is faded.</summary>
    static void Mark(Button b, bool on)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img) img.color = on ? Color.white : new Color(0.62f, 0.62f, 0.68f, 1f);
        var t = b.GetComponentInChildren<Text>();
        if (t) t.color = on ? new Color32(255, 246, 222, 255) : new Color32(200, 200, 210, 255);
        var fx = b.GetComponent<MenuButtonFX>();
        b.transform.localScale = Vector3.one * (on ? 1.06f : 0.94f);
        if (fx) fx.enabled = false;            // keep the chosen size (no hover zoom)
    }
}
