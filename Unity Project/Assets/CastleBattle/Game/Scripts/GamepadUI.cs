using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Controller support for every menu (main menu, settings, levels, pause, victory screen):
///   D-pad / left stick  move between buttons (left / right on a slider changes it)
///   CROSS               press the highlighted button (or tick a box)
///   CIRCLE              back (handled by the menus themselves)
/// It starts by itself when the game starts. The first controller button you press switches CONTROLS
/// to GAMEPAD by itself. During the battle itself it stays out of the way (the game reads the pad directly).
/// </summary>
public class GamepadUI : MonoBehaviour
{
    static GamepadUI inst;
    GameObject highlightFor;
    Outline highlight;
    Vector2 heldDir;
    float repeatAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        var go = new GameObject("GamepadUI");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<GamepadUI>();
    }

    /// <summary>Menus are on screen (not the building / aiming itself).</summary>
    static bool MenusActive()
    {
        if (ShotReplay.I != null && ShotReplay.I.IsPlaying) return false;
        if (GameManager.I == null) return true;                  // the main menu scene
        if (Time.timeScale == 0f) return true;                   // paused
        return GameManager.I.IsEnding;                           // the victory / defeat screen
    }

    void Update()
    {
        // the controller turns itself on: the first button press switches CONTROLS to GAMEPAD
        // (mouse and keyboard keep working), so you never need the mouse to pick it in Settings
        if (!GameSettings.Gamepad && GameInput.AnyPadPressRaw)
        {
            GameSettings.Controls = ControlScheme.Gamepad;
            if (GameManager.I != null) GameManager.I.Announce("CONTROLLER ON: " + GameInput.PadName, 2.5f);
            foreach (var b in FindCompat.All<SettingsBinder>()) if (b.isActiveAndEnabled) b.SendMessage("Refresh", SendMessageOptions.DontRequireReceiver);
            return;
        }
        var es = EventSystem.current;
        bool padOn = GameSettings.Gamepad && GameInput.PadConnected;
        // Unity's own UI module also reads the controller (through the old input axes) and moved the
        // highlight a second time: that is what made the D-pad skip buttons. This script does it alone.
        if (es != null) es.sendNavigationEvents = !padOn;
        if (!padOn) { ClearHighlight(); return; }
        if (es == null || !MenusActive()) { ClearHighlight(); return; }

        var sel = es.currentSelectedGameObject;
        bool valid = sel != null && sel.activeInHierarchy && sel.GetComponent<Selectable>() != null && sel.GetComponent<Selectable>().IsInteractable();

        Vector2 dir = Vector2.zero;
        if (GameInput.PadDown(KeyCode.UpArrow)) dir = Vector2.up;
        else if (GameInput.PadDown(KeyCode.DownArrow)) dir = Vector2.down;
        else if (GameInput.PadDown(KeyCode.LeftArrow)) dir = Vector2.left;
        else if (GameInput.PadDown(KeyCode.RightArrow)) dir = Vector2.right;
        bool press = GameInput.PadDown(KeyCode.Return);
        // holding a direction repeats slowly (to walk along the level buttons)
        Vector2 held = GameInput.PadHeld(KeyCode.UpArrow) ? Vector2.up : GameInput.PadHeld(KeyCode.DownArrow) ? Vector2.down
                     : GameInput.PadHeld(KeyCode.LeftArrow) ? Vector2.left : GameInput.PadHeld(KeyCode.RightArrow) ? Vector2.right : Vector2.zero;
        if (dir != Vector2.zero) { heldDir = dir; repeatAt = Time.unscaledTime + 0.45f; }
        else if (held != Vector2.zero && held == heldDir && Time.unscaledTime >= repeatAt) { dir = held; repeatAt = Time.unscaledTime + 0.18f; }
        else if (held == Vector2.zero) heldDir = Vector2.zero;

        if (!valid)
        {
            if (dir != Vector2.zero || press)
            {
                var first = FirstSelectable();
                if (first != null) es.SetSelectedGameObject(first.gameObject);
            }
            UpdateHighlight(es.currentSelectedGameObject);
            return;
        }

        var cur = sel.GetComponent<Selectable>();
        if (dir != Vector2.zero)
        {
            var slider = cur as Slider;
            if (slider != null && dir.y == 0f)
                slider.value += (dir.x > 0f ? 1f : -1f) * (slider.maxValue - slider.minValue) * 0.1f;
            else
            {
                var next = cur.FindSelectable(dir);
                if (next != null && next.IsInteractable()) es.SetSelectedGameObject(next.gameObject);
            }
        }
        else if (press)
        {
            ExecuteEvents.Execute(sel, new PointerEventData(es) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
        }
        UpdateHighlight(es.currentSelectedGameObject);
    }

    /// <summary>The top-left button of whatever menu is showing.</summary>
    static Selectable FirstSelectable()
    {
        Selectable best = null;
        float bestScore = float.MaxValue;
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.IsInteractable() || !s.gameObject.activeInHierarchy) continue;
            var rt = s.transform as RectTransform;
            if (rt == null) continue;
            Vector3 p = rt.position;
            float score = -p.y * 4f + p.x;        // higher first, then left
            if (score < bestScore) { bestScore = score; best = s; }
        }
        return best;
    }

    /// <summary>A gold outline around the highlighted button (sprite-swap buttons don't show "selected" clearly).</summary>
    void UpdateHighlight(GameObject go)
    {
        if (go == highlightFor) return;
        ClearHighlight();
        if (go == null) return;
        var g = go.GetComponent<Selectable>() != null ? go.GetComponent<Selectable>().targetGraphic : null;
        if (g == null) return;
        highlight = g.gameObject.AddComponent<Outline>();
        highlight.effectColor = new Color(1f, 0.85f, 0.25f, 1f);
        highlight.effectDistance = new Vector2(5f, -5f);
        highlightFor = go;
    }

    void ClearHighlight()
    {
        if (highlight != null) Destroy(highlight);
        highlight = null;
        highlightFor = null;
    }
}
