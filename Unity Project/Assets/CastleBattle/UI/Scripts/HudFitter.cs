using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu screens with a wooden border (ACHIEVEMENTS, STATISTICS, SHOP, SETTINGS, LEVELS ...):
/// if anything sticks out of the border, the BORDER grows so everything fits inside it.
/// Nothing on the screen is moved or squeezed (the ribbon, X and BACK buttons just stay on the frame's edge).
/// Only if the bigger panel no longer fits in the window does the whole screen scale down evenly.
/// The main menu and the in-game HUD are left alone. Nothing to set up: it hooks into every scene.
/// </summary>
public class HudFitter : MonoBehaviour
{
    const float Padding = 80f;        // space between the content and the outside of the frame (frame is ~70 px thick)
    const float ScreenMargin = 20f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        Hook(SceneManager.GetActiveScene());
    }

    static void OnLoaded(Scene s, LoadSceneMode m) { Hook(s); }

    static void Hook(Scene scene)
    {
        if (!scene.IsValid()) return;
        foreach (var rootGo in scene.GetRootGameObjects())
            foreach (var img in rootGo.GetComponentsInChildren<Image>(true))
            {
                if (img.name != "Panel" || img.sprite == null || img.sprite.name != "Panel_Wide") continue;
                var group = img.transform.parent as RectTransform;
                if (group == null || !FullScreen(group) || group.GetComponent<HudFitter>() != null) continue;
                if (group.GetComponent<AchievementsPanel>() != null) continue;   // lays itself out
                var f = group.gameObject.AddComponent<HudFitter>();
                f.panel = img.rectTransform;
                if (group.gameObject.activeInHierarchy) f.Fit();
            }
    }

    // a screen group fills the whole canvas; anything else (main menu, HUD boxes) is skipped
    static bool FullScreen(RectTransform r) => r.anchorMin == Vector2.zero && r.anchorMax == Vector2.one;

    static bool Centered(RectTransform r) =>
        r.anchorMin == r.anchorMax && Mathf.Approximately(r.anchorMin.x, 0.5f) && Mathf.Approximately(r.anchorMin.y, 0.5f);

    RectTransform panel;
    readonly List<RectTransform> items = new List<RectTransform>();
    readonly List<Vector2> homePos = new List<Vector2>();
    readonly List<Vector3> homeScale = new List<Vector3>();
    Vector2 panelHomePos, panelHomeSize;
    bool captured;

    void OnEnable() { Fit(); }
    void OnRectTransformDimensionsChange() { if (isActiveAndEnabled && captured) Fit(); }

    void Capture()
    {
        captured = true;
        panelHomePos = panel.anchoredPosition;
        panelHomeSize = panel.sizeDelta;
        foreach (Transform c in transform)
        {
            var r = c as RectTransform;
            if (r == null || !Centered(r)) continue;    // the Dim etc. stay as they are
            items.Add(r);
            homePos.Add(r.anchoredPosition);
            homeScale.Add(r.localScale);
        }
        // text inside these screens shrinks to fit its own box instead of spilling out
        foreach (var t in GetComponentsInChildren<Text>(true))
        {
            if (t.horizontalOverflow != HorizontalWrapMode.Wrap || t.GetComponent<ContentSizeFitter>()) continue;
            t.resizeTextForBestFit = true;
            if (t.resizeTextMaxSize < t.fontSize) t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Min(t.resizeTextMinSize, 10);
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }

    static bool OnFrame(string n) => n == "Ribbon" || n == "CloseButton" || n == "BackButton";

    public void Fit()
    {
        if (panel == null) return;
        if (!captured) Capture();
        for (int i = 0; i < items.Count; i++)
            if (items[i]) { items[i].anchoredPosition = homePos[i]; items[i].localScale = homeScale[i]; }
        panel.anchoredPosition = panelHomePos;
        panel.sizeDelta = panelHomeSize;

        // ---- 1) grow the border around the content ----
        Vector2 oMin = panelHomePos - panelHomeSize * 0.5f, oMax = panelHomePos + panelHomeSize * 0.5f;
        Vector2 nMin = oMin, nMax = oMax;
        for (int i = 0; i < items.Count; i++)
        {
            var r = items[i];
            if (!r || r == panel || OnFrame(r.name) || !r.gameObject.activeSelf) continue;
            Vector2 size = Vector2.Scale(r.rect.size, (Vector2)homeScale[i]);
            Vector2 lo = homePos[i] - Vector2.Scale(size, r.pivot);
            Vector2 hi = lo + size;
            nMin = Vector2.Min(nMin, lo - Vector2.one * Padding);
            nMax = Vector2.Max(nMax, hi + Vector2.one * Padding);
        }
        // keep it centred left/right so the screen stays balanced
        float halfW = Mathf.Max(Mathf.Abs(nMin.x - panelHomePos.x), Mathf.Abs(nMax.x - panelHomePos.x));
        nMin.x = panelHomePos.x - halfW; nMax.x = panelHomePos.x + halfW;

        if (nMin != oMin || nMax != oMax)
        {
            panel.anchoredPosition = (nMin + nMax) * 0.5f;
            panel.sizeDelta = nMax - nMin;
            // the ribbon, X and BACK keep the same spot on the frame
            for (int i = 0; i < items.Count; i++)
            {
                var r = items[i];
                if (!r || !OnFrame(r.name)) continue;
                Vector2 p = homePos[i];
                if (r.name == "BackButton") p.y = nMin.y + (p.y - oMin.y);
                else p.y = nMax.y - (oMax.y - p.y);
                if (r.name == "CloseButton") p.x = nMax.x - (oMax.x - p.x);
                r.anchoredPosition = p;
            }
        }

        // ---- 2) if the panel is now bigger than the window, scale the whole screen evenly ----
        var area = ((RectTransform)transform).rect.size;
        if (area.x <= 1f || area.y <= 1f) return;
        float top = nMax.y + 90f;                     // the ribbon pokes out above the frame
        float bottom = nMin.y - 40f;                  // the BACK button sits on the bottom edge
        float s = Mathf.Min(1f,
                            (area.x * 0.5f - ScreenMargin) / Mathf.Max(Mathf.Abs(nMin.x), Mathf.Abs(nMax.x)),
                            (area.y * 0.5f - ScreenMargin) / Mathf.Max(Mathf.Abs(top), Mathf.Abs(bottom)));
        if (s < 0.999f)
            foreach (var r in items)
                if (r) { r.anchoredPosition *= s; r.localScale *= s; }
    }
}
