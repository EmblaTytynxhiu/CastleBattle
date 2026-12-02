using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A speech bubble that always fits its text: it grows (and the letters shrink only if a line is really long),
/// sits above the speaker's head with its tail pointing at him, shows the speaker's name, and is
/// blue for the Blue King's side, red for the Red King's side. Styles: Speech, Shout (big, shaking), Thought.
/// </summary>
public class StoryBubble : MonoBehaviour
{
    public enum Style { Speech, Shout, Thought }

    const float MaxWidth = 760f, MinWidth = 300f, MaxHeight = 380f, Pad = 34f, NameH = 50f;

    RectTransform rt, body, tail, nameTag;
    Image bodyOutline, bodyFill, tailOutline, tailFill, nameFill;
    Image[] dots;
    Text text, nameText;
    CanvasGroup group;
    Canvas canvas;
    Coroutine anim;

    // ------------------------------------------------------------------ shapes, made once

    static Sprite round, triangle, circle;

    static Sprite Round()
    {
        if (round != null) return round;
        const int S = 64, R = 26;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(R - d + 0.5f)));
            }
        tex.Apply();
        round = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
        return round;
    }

    static Sprite Triangle()
    {
        if (triangle != null) return triangle;
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                // point at the bottom middle, wide at the top
                float half = (y + 0.5f) / S * (S * 0.5f);
                float d = half - Mathf.Abs(x + 0.5f - S * 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(d + 0.5f)));
            }
        tex.Apply();
        triangle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0f), 100f);
        return triangle;
    }

    static Sprite Circle()
    {
        if (circle != null) return circle;
        const int S = 48;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S * 0.5f, S * 0.5f));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(S * 0.5f - d)));
            }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return circle;
    }

    static Image Part(string name, Transform parent, Sprite s, Color c, bool sliced)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = s;
        img.color = c;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    // ------------------------------------------------------------------ build

    public static StoryBubble Create(Transform layer, Canvas canvas)
    {
        var go = new GameObject("Bubble", typeof(RectTransform), typeof(CanvasGroup));
        go.transform.SetParent(layer, false);
        var b = go.AddComponent<StoryBubble>();
        b.canvas = canvas;
        b.rt = (RectTransform)go.transform;
        b.rt.anchorMin = b.rt.anchorMax = Vector2.zero;
        b.rt.pivot = new Vector2(0.5f, 0f);
        b.group = go.GetComponent<CanvasGroup>();
        b.group.blocksRaycasts = false;

        // tail first (behind the body)
        b.tailOutline = Part("TailOutline", go.transform, Triangle(), Color.white, false);
        b.tail = b.tailOutline.rectTransform;
        b.tail.pivot = new Vector2(0.5f, 0f);

        b.dots = new Image[3];
        for (int i = 0; i < 3; i++) b.dots[i] = Part("ThoughtDot" + i, go.transform, Circle(), Color.white, false);

        b.bodyOutline = Part("Body", go.transform, Round(), Color.white, true);
        b.body = b.bodyOutline.rectTransform;
        b.body.anchorMin = b.body.anchorMax = new Vector2(0.5f, 0f);
        b.body.pivot = new Vector2(0.5f, 0f);
        b.bodyFill = Part("Fill", b.body, Round(), Color.white, true);
        var bf = b.bodyFill.rectTransform;
        bf.anchorMin = Vector2.zero; bf.anchorMax = Vector2.one;
        bf.offsetMin = new Vector2(6f, 6f); bf.offsetMax = new Vector2(-6f, -6f);

        // the tail's inside is drawn over the bubble's edge, so tail and bubble look like one shape
        b.tailFill = Part("TailFill", go.transform, Triangle(), Color.white, false);
        b.tailFill.rectTransform.pivot = new Vector2(0.5f, 0f);
        b.tailFill.transform.SetSiblingIndex(b.body.GetSiblingIndex() + 1);

        b.text = StoryUI.Txt("Text", b.body, Vector2.zero, Vector2.one, "", 40, new Color(0.1f, 0.1f, 0.14f));
        b.text.resizeTextForBestFit = false;
        b.text.verticalOverflow = VerticalWrapMode.Overflow;
        b.text.lineSpacing = 1.05f;
        var trt = b.text.rectTransform;
        trt.offsetMin = new Vector2(Pad, Pad * 0.8f);
        trt.offsetMax = new Vector2(-Pad, -Pad * 0.8f);

        // the name tag sits on the top-left corner of the bubble
        b.nameFill = Part("NameTag", b.body, Round(), Color.white, true);
        b.nameTag = b.nameFill.rectTransform;
        b.nameTag.anchorMin = b.nameTag.anchorMax = new Vector2(0f, 1f);
        b.nameTag.pivot = new Vector2(0f, 0.5f);
        b.nameTag.anchoredPosition = new Vector2(22f, 4f);
        b.nameText = StoryUI.Txt("Name", b.nameTag, Vector2.zero, Vector2.one, "", 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
        b.nameText.resizeTextForBestFit = false;
        b.nameText.horizontalOverflow = HorizontalWrapMode.Overflow;

        go.SetActive(false);
        return b;
    }

    // ------------------------------------------------------------------ who's who

    static readonly HashSet<string> RedSide = new HashSet<string>
        { "red", "couchRed", "sasuke", "akainu", "valentine", "cooler", "frieza", "aizen", "griffith" };
    static readonly HashSet<string> BlueSide = new HashSet<string>
        { "blue", "couchBlue", "naruto", "luffy", "johnny", "gyro", "gogeta", "ichigo", "guts" };

    public static string DisplayName(string id)
    {
        switch (id)
        {
            case "blue": case "couchBlue": return "BLUE KING";
            case "red": case "couchRed": return "RED KING";
            default: return string.IsNullOrEmpty(id) ? "" : id.ToUpperInvariant();
        }
    }

    static readonly Color Blue = new Color(0.16f, 0.4f, 0.9f), Red = new Color(0.82f, 0.13f, 0.13f),
                          Gray = new Color(0.45f, 0.47f, 0.55f), Gold = new Color(1f, 0.78f, 0.2f);

    // ------------------------------------------------------------------ show

    /// <summary>Shows a line over a speaker. head = top of the speaker's head (screen point).</summary>
    public void Show(string id, string line, Style style, Vector2 head, bool onLeftHalf)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();

        bool red = RedSide.Contains(id) || (!BlueSide.Contains(id) && !onLeftHalf);
        Color side = red ? Red : Blue;
        bool shout = style == Style.Shout, thought = style == Style.Thought;

        Color outline = shout ? Red : thought ? Gray : side;
        Color fill = shout ? new Color(1f, 0.97f, 0.82f) : Color.white;
        bodyOutline.color = outline;
        bodyFill.color = fill;
        tailOutline.color = outline;
        tailFill.color = fill;
        bodyFill.rectTransform.offsetMin = new Vector2(shout ? 10f : 6f, shout ? 10f : 6f);
        bodyFill.rectTransform.offsetMax = new Vector2(shout ? -10f : -6f, shout ? -10f : -6f);
        text.color = shout ? new Color(0.72f, 0.05f, 0.05f) : new Color(0.1f, 0.1f, 0.14f);
        text.fontStyle = thought ? FontStyle.Italic : FontStyle.Bold;

        // the name tag
        string who = DisplayName(id);
        nameTag.gameObject.SetActive(!thought && who.Length > 0);
        nameFill.color = shout ? Red : side;
        nameText.text = who;
        nameTag.sizeDelta = new Vector2(nameText.preferredWidth + 36f, NameH);

        // size the bubble to the text: as wide as needed, then as tall as needed
        int size = shout ? 46 : thought ? 44 : 40;
        text.text = line;
        float w = 0f, h = 0f;
        for (; size >= 24; size -= 2)
        {
            text.fontSize = size;
            float single = text.cachedTextGeneratorForLayout.GetPreferredWidth(line, text.GetGenerationSettings(Vector2.zero)) / text.pixelsPerUnit;
            w = Mathf.Clamp(single + Pad * 2f + 8f, Mathf.Max(MinWidth, nameTag.sizeDelta.x + 60f), MaxWidth);
            var settings = text.GetGenerationSettings(new Vector2(w - Pad * 2f, 0f));
            h = text.cachedTextGeneratorForLayout.GetPreferredHeight(line, settings) / text.pixelsPerUnit + Pad * 1.6f;
            if (h <= MaxHeight) break;
        }
        h = Mathf.Max(h, 96f);
        body.sizeDelta = new Vector2(w, h);

        // tail / thought dots
        float tailH = thought ? 64f : 46f;
        tail.gameObject.SetActive(!thought);
        tailFill.gameObject.SetActive(!thought);
        foreach (var d in dots) d.gameObject.SetActive(thought);
        rt.sizeDelta = new Vector2(w, h + tailH);
        body.anchoredPosition = new Vector2(0f, tailH);

        Place(head, w, h + tailH, tailH, thought);

        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(Pop(shout));
    }

    void Place(Vector2 head, float w, float totalH, float tailH, bool thought)
    {
        float k = canvas.scaleFactor;
        // canvas units from here on
        Vector2 h = head / k;
        Vector2 screen = new Vector2(Screen.width, Screen.height) / k;
        float margin = 16f;
        float x = Mathf.Clamp(h.x, w * 0.5f + margin, screen.x - w * 0.5f - margin);
        float y = Mathf.Clamp(h.y + 8f, margin, screen.y - totalH - margin);
        rt.anchoredPosition = new Vector2(x, y);

        // the tail points at the speaker, wherever the bubble had to move
        float tailX = Mathf.Clamp(h.x - x, -w * 0.5f + 46f, w * 0.5f - 46f);
        if (!thought)
        {
            tail.anchorMin = tail.anchorMax = new Vector2(0.5f, 0f);
            tail.sizeDelta = new Vector2(52f, tailH + 10f);
            tail.anchoredPosition = new Vector2(tailX, 0f);
            var f = tailFill.rectTransform;
            f.anchorMin = f.anchorMax = new Vector2(0.5f, 0f);
            float edge = bodyFill.rectTransform.offsetMin.x;          // outline thickness
            f.sizeDelta = new Vector2(52f - edge * 3f, tailH + 10f - edge * 2.2f + edge);
            f.anchoredPosition = new Vector2(tailX, edge * 2.2f);
        }
        else
        {
            float[] s = { 30f, 20f, 12f };
            for (int i = 0; i < 3; i++)
            {
                var d = dots[i].rectTransform;
                d.anchorMin = d.anchorMax = new Vector2(0.5f, 0f);
                d.sizeDelta = Vector2.one * s[i];
                d.anchoredPosition = new Vector2(tailX * (0.6f + 0.2f * i), tailH - 14f - i * 20f);
                dots[i].color = bodyFill.color;
            }
        }
    }

    IEnumerator Pop(bool shout)
    {
        // a quick, soft pop: fade in and grow with a little overshoot
        for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.2f;
            float s = Mathf.LerpUnclamped(0.7f, 1f, EaseOutBack(k));
            rt.localScale = Vector3.one * s;
            group.alpha = Mathf.Clamp01(k * 1.6f);
            yield return null;
        }
        rt.localScale = Vector3.one;
        group.alpha = 1f;
        if (!shout) { anim = null; yield break; }
        // shouts keep shaking a little
        var basePos = rt.anchoredPosition;
        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            float amount = Mathf.Lerp(7f, 2f, Mathf.Clamp01(t / 0.8f));
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 47f), Mathf.Cos(t * 39f)) * amount;
            yield return null;
        }
    }

    public IEnumerator FadeOut()
    {
        if (!gameObject.activeSelf) yield break;
        if (anim != null) { StopCoroutine(anim); anim = null; }
        float a = group.alpha;
        for (float t = 0f; t < 0.12f; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(a, 0f, t / 0.12f);
            rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.92f, t / 0.12f);
            yield return null;
        }
        Hide();
    }

    public void Hide()
    {
        if (anim != null) { StopCoroutine(anim); anim = null; }
        group.alpha = 0f;
        gameObject.SetActive(false);
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}

/// <summary>
/// A black screen that fades in before a scene change and fades away in the next scene,
/// so going from cutscene to fight to menu is smooth instead of a hard cut.
/// </summary>
public class StoryFade : MonoBehaviour
{
    static StoryFade inst;
    Image black;

    static StoryFade Get()
    {
        if (inst != null) return inst;
        var c = StoryUI.MakeCanvas("StoryFade", 900);
        c.GetComponent<GraphicRaycaster>().enabled = false;
        DontDestroyOnLoad(c.gameObject);
        inst = c.gameObject.AddComponent<StoryFade>();
        inst.black = StoryUI.Img(StoryUI.Rect("Black", c.transform, Vector2.zero, Vector2.one), null, new Color(0, 0, 0, 0));
        return inst;
    }

    public static bool Covering => inst != null && inst.black.color.a > 0.01f;

    /// <summary>Fades the screen to black.</summary>
    public static IEnumerator Out(float seconds = 0.45f)
    {
        var f = Get();
        float a0 = f.black.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            f.black.color = new Color(0, 0, 0, Mathf.Lerp(a0, 1f, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        f.black.color = Color.black;
    }

    /// <summary>Fades the black away again (in the new scene).</summary>
    public static void In(float seconds = 0.6f)
    {
        if (!Covering) return;
        inst.StopAllCoroutines();
        inst.StartCoroutine(inst.FadeIn(seconds));
    }

    IEnumerator FadeIn(float seconds)
    {
        yield return null;                          // let the new scene draw once first
        float a0 = black.color.a;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            black.color = new Color(0, 0, 0, Mathf.Lerp(a0, 0f, Mathf.SmoothStep(0f, 1f, t / seconds)));
            yield return null;
        }
        black.color = new Color(0, 0, 0, 0);
    }
}
