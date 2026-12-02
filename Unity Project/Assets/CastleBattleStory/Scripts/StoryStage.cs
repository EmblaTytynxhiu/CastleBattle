using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The Story cutscene stage, built at runtime on its own canvas: characters, speech / shout / thought bubbles
/// (text always fits inside), smoke puffs, flashes, run-offs, "???", the letter, the phone, banners, titles and
/// the ">" button. Everything runs on unscaled time, so the game stays paused underneath.
/// Click / Space / Enter = next line.  Escape = skip the talking.
/// </summary>
public class StoryStage : MonoBehaviour
{
    Canvas canvas;
    RectTransform root, actorLayer, fxLayer, bubbleLayer;
    CanvasGroup group;
    Image dim, background, smoke, flash, letter, phone;
    Text letterText, title, subtitle;
    RectTransform bannerRT;
    Text bannerText;
    Button nextButton;
    bool nextPressed;
    StoryBubble bubble;
    Image fadeBlack;
    Coroutine stageFade;
    Text questionTemplate;
    AudioSource sfx;
    readonly Dictionary<string, Image> actors = new Dictionary<string, Image>();
    readonly Dictionary<string, float> actorHeights = new Dictionary<string, float>();
    float savedTimeScale = 1f;

    public bool Skipping { get; private set; }

    /// <summary>
    /// Runs a cutscene so that an error inside it can never freeze the game: the error goes to the Console
    /// (with "[Story]") and the cutscene just ends.
    /// </summary>
    public static IEnumerator Safe(IEnumerator routine, string what)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        while (stack.Count > 0)
        {
            var top = stack.Peek();
            bool moved;
            try { moved = top.MoveNext(); }
            catch (System.Exception ex)
            {
                Debug.LogError("[Story] The " + what + " cutscene hit an error and was skipped: " + ex);
                yield break;
            }
            if (!moved) { stack.Pop(); continue; }
            var current = top.Current;
            if (current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return current;
        }
    }

    // ================================================================ creation

    public static StoryStage Create(string name = "StoryStage", int order = 400)
    {
        var canvas = StoryUI.MakeCanvas(name, order);
        var st = canvas.gameObject.AddComponent<StoryStage>();
        st.canvas = canvas;
        st.Build();
        return st;
    }

    void Build()
    {
        Transform c = canvas.transform;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.spatialBlend = 0f;

        root = StoryUI.Rect("Stage", c, Vector2.zero, Vector2.one);
        group = root.gameObject.AddComponent<CanvasGroup>();
        background = StoryUI.Img(StoryUI.Rect("Background", root, Vector2.zero, Vector2.one), null, Color.white, true);
        background.enabled = false;
        dim = StoryUI.Img(StoryUI.Rect("Dim", root, Vector2.zero, Vector2.one), null, new Color(0f, 0f, 0.05f, 0.55f), true);
        actorLayer = StoryUI.Rect("Actors", root, Vector2.zero, Vector2.one);
        fxLayer = StoryUI.Rect("Effects", root, Vector2.zero, Vector2.one);

        smoke = StoryUI.Img(StoryUI.Box("Smoke", fxLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(520, 520)), StoryUI.Art("fx_smoke_puff"));
        smoke.gameObject.SetActive(false);

        phone = StoryUI.Img(StoryUI.Box("Phone", fxLayer, new Vector2(0.8f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(393, 720)), StoryUI.Art("ui_phone_notification"));
        phone.gameObject.SetActive(false);

        letter = StoryUI.Img(StoryUI.Box("Letter", fxLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(769, 1000)), StoryUI.Art("ui_letter_blank"));
        letterText = StoryUI.Txt("Text", letter.rectTransform, new Vector2(0.11f, 0.29f), new Vector2(0.89f, 0.9f), "", 56,
                                 new Color(0.29f, 0.16f, 0.06f), TextAnchor.MiddleCenter, FontStyle.BoldAndItalic);
        letter.gameObject.SetActive(false);

        questionTemplate = StoryUI.Txt("Question", fxLayer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), "???", 90,
                                       new Color(1f, 0.9f, 0.3f), TextAnchor.LowerCenter, FontStyle.Bold, true);
        questionTemplate.rectTransform.sizeDelta = new Vector2(260, 120);
        questionTemplate.rectTransform.pivot = new Vector2(0.5f, 0f);
        questionTemplate.gameObject.SetActive(false);

        bubbleLayer = StoryUI.Rect("Bubbles", root, Vector2.zero, Vector2.one);
        bubble = StoryBubble.Create(bubbleLayer, canvas);

        title = StoryUI.Txt("Title", root, new Vector2(0.1f, 0.07f), new Vector2(0.9f, 0.25f), "", 130, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
        subtitle = StoryUI.Txt("Subtitle", root, new Vector2(0.1f, 0.01f), new Vector2(0.9f, 0.08f), "", 42, new Color(1f, 0.9f, 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold, true);
        title.gameObject.SetActive(false);
        subtitle.gameObject.SetActive(false);

        nextButton = StoryUI.PictureButton("Next", root, new Vector2(0.97f, 0.05f), new Vector2(1f, 0f), new Vector2(280, 100), StoryUI.Art("ui_button_next"));
        nextButton.onClick.AddListener(() => nextPressed = true);
        nextButton.gameObject.SetActive(false);

        // the banner lives on the canvas itself, so it can show while the stage is hidden
        bannerRT = StoryUI.Box("Banner", c, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(900, 198));
        StoryUI.Img(bannerRT, StoryUI.Art("ui_banner"));
        bannerText = StoryUI.Txt("Text", bannerRT, new Vector2(0.1f, 0.18f), new Vector2(0.9f, 0.82f), "FIGHT!", 90, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
        bannerRT.gameObject.SetActive(false);

        flash = StoryUI.Img(StoryUI.Rect("Flash", c, Vector2.zero, Vector2.one), null, Color.white);
        flash.gameObject.SetActive(false);

        // for soft cuts between places (throne room -> stairs -> treasury)
        fadeBlack = StoryUI.Img(StoryUI.Rect("CutBlack", root, Vector2.zero, Vector2.one), null, new Color(0, 0, 0, 0));

        Hide();
    }

    // ================================================================ open / close

    /// <summary>Shows the stage and pauses the game underneath.</summary>
    public void Open(bool dimmed = true)
    {
        bool wasOpen = root.gameObject.activeSelf;
        if (!wasOpen) savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        root.gameObject.SetActive(true);
        group.blocksRaycasts = true;
        dim.enabled = dimmed;
        if (dimmed) dim.color = new Color(0f, 0f, 0.05f, 0.5f);
        fadeBlack.color = new Color(0, 0, 0, 0);
        Time.timeScale = 0f;
        Skipping = false;
        // fade the whole stage in softly
        if (!wasOpen)
        {
            if (stageFade != null) StopCoroutine(stageFade);
            stageFade = StartCoroutine(FadeGroup(0f, 1f, 0.35f));
        }
    }

    /// <summary>Fades the stage away, then lets the game run again.</summary>
    public IEnumerator Close(float seconds = 0.35f)
    {
        if (root == null || !root.gameObject.activeSelf) yield break;
        HideBubbles();
        if (stageFade != null) StopCoroutine(stageFade);
        stageFade = null;
        yield return FadeGroup(group.alpha, 0f, seconds);
        Hide();
    }

    IEnumerator FadeGroup(float from, float to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        group.alpha = to;
    }

    /// <summary>Hides the stage at once and lets the game run again.</summary>
    public void Hide()
    {
        if (root == null || !root.gameObject.activeSelf) return;
        if (stageFade != null) { StopCoroutine(stageFade); stageFade = null; }
        root.gameObject.SetActive(false);
        HideBubbles();
        Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
    }

    /// <summary>A soft cut: the screen goes dark, 'change' happens, and it fades back.</summary>
    public IEnumerator Cut(System.Action change, float seconds = 0.3f)
    {
        HideBubbles();
        fadeBlack.transform.SetAsLastSibling();
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { fadeBlack.color = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
        fadeBlack.color = Color.black;
        change?.Invoke();
        fadeBlack.transform.SetAsLastSibling();
        yield return null;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) { fadeBlack.color = new Color(0, 0, 0, 1f - Mathf.SmoothStep(0f, 1f, t / seconds)); yield return null; }
        fadeBlack.color = new Color(0, 0, 0, 0);
    }

    public void SetBackground(string art)
    {
        var s = string.IsNullOrEmpty(art) ? null : StoryUI.Art(art);
        background.sprite = s;
        background.enabled = s != null;
    }

    public void SetDim(float alpha) { dim.enabled = alpha > 0f; dim.color = new Color(0f, 0f, 0.05f, alpha); }

    // ================================================================ characters

    /// <summary>
    /// Adds (or moves) a character standing at the bottom of the screen. x = 0..1 across.
    /// art = a picture in Story/Art; if empty, the character image from Story/Characters (your own png).
    /// </summary>
    public Image Actor(string id, string art, float x, float height, float raise = 0f, bool visible = true)
    {
        Image img;
        if (!actors.TryGetValue(id, out img))
        {
            var rt = StoryUI.Box(id, actorLayer, new Vector2(x, 0.03f), new Vector2(0.5f, 0f), new Vector2(200, height));
            img = StoryUI.Img(rt, null);
            img.preserveAspect = true;
            actors[id] = img;
        }
        var r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(x, 0.03f);
        r.anchoredPosition = new Vector2(0f, raise);
        r.localScale = Vector3.one;
        if (string.IsNullOrEmpty(art)) height *= CharacterHeightScale(id);
        actorHeights[id] = height;
        SetSprite(img, Resolve(img, art, id), id, height);
        // Character PNGs face right in the source art. Mirror the right side toward the center.
        if (string.IsNullOrEmpty(art) && img.sprite != null && x > 0.5f)
            r.localScale = new Vector3(-1f, 1f, 1f);
        bool wasVisible = img.gameObject.activeSelf;
        img.gameObject.SetActive(visible);
        if (visible && !wasVisible) FadeIn(img);
        return img;
    }

    // Scale the full-body art relative to Naruto while keeping each scene's framing.
    static float CharacterHeightScale(string id) => id switch
    {
        "luffy" => 0.85f,
        "frieza" => 0.90f,
        "sasuke" => 1.02f,
        "ichigo" or "aizen" or "valentine" => 1.04f,
        "gogeta" or "griffith" => 1.06f,
        "akainu" or "cooler" or "guts" => 1.10f,
        "broly" => 1.14f,
        _ => 1f
    };

    void SetSprite(Image img, Sprite s, string id, float height)
    {
        var label = img.transform.Find("Name");
        if (s != null)
        {
            img.sprite = s;
            img.color = Color.white;
            if (label) label.gameObject.SetActive(false);
        }
        else
        {
            // no picture yet: a grey stand-in with the name (add the png to Story/Characters)
            img.sprite = null;
            img.color = new Color(0.55f, 0.56f, 0.62f, 0.9f);
            if (label == null)
            {
                var t = StoryUI.Txt("Name", img.rectTransform, Vector2.zero, Vector2.one, id.ToUpper(), 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
                label = t.transform;
            }
            label.gameObject.SetActive(true);
        }
        img.rectTransform.sizeDelta = StoryUI.FitHeight(s, height);
    }

    public bool Has(string id) => actors.ContainsKey(id) && actors[id] != null;
    public Image Get(string id) => Has(id) ? actors[id] : null;
    public void Show(string id, bool on)
    {
        if (!Has(id)) return;
        var img = actors[id];
        bool was = img.gameObject.activeSelf;
        img.gameObject.SetActive(on);
        if (on && !was) FadeIn(img);
    }

    /// <summary>Characters fade in (and rise a little) instead of popping up.</summary>
    void FadeIn(Image img)
    {
        if (img == null || !isActiveAndEnabled) return;
        var cg = img.GetComponent<CanvasGroup>();
        if (cg == null) cg = img.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        StartCoroutine(FadeInActor(img.rectTransform, cg));
    }

    IEnumerator FadeInActor(RectTransform r, CanvasGroup cg)
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            if (r == null) yield break;
            float k = Mathf.SmoothStep(0f, 1f, t / 0.25f);
            cg.alpha = k;
            yield return null;
        }
        if (cg != null) cg.alpha = 1f;
    }
    public void HideAllActors() { foreach (var a in actors.Values) if (a) a.gameObject.SetActive(false); }

    public void Pose(string id, string art)
    {
        if (!Has(id)) return;
        var s = Resolve(actors[id], art, id);
        if (s != null) SetSprite(actors[id], s, id, actorHeights[id]);
    }

    /// <summary>
    /// The picture for a character: the game's own animated King models for "king_..." poses,
    /// otherwise the story art, or your character png (Story/Characters/&lt;id&gt;.png).
    /// </summary>
    Sprite Resolve(Image img, string art, string id)
    {
        var anim = img.GetComponent<StoryFrameAnim>();
        if (StoryKings.Frames(art, out var frames, out var fps))
        {
            if (anim == null) anim = img.gameObject.AddComponent<StoryFrameAnim>();
            anim.Set(frames, fps);
            return frames[0];
        }
        if (anim != null) anim.Set(null, 0f);
        return !string.IsNullOrEmpty(art) ? StoryUI.Art(art) : StoryUI.Character(id);
    }

    // ================================================================ talking

    public IEnumerator Say(string id, string line, bool flip = false) => Speak(StoryBubble.Style.Speech, id, line, true);
    public IEnumerator Shout(string id, string line, bool flip = false, bool close = true) => Speak(StoryBubble.Style.Shout, id, line, close);
    public IEnumerator Think(string id, string line) => Speak(StoryBubble.Style.Thought, id, line, true);

    /// <summary>
    /// Shows the whole line at once in a bubble that fits it, over the speaker's head.
    /// One click (or Space / Enter) goes to the next line.
    /// </summary>
    IEnumerator Speak(StoryBubble.Style style, string id, string line, bool close)
    {
        if (Skipping) yield break;
        Vector2 head;
        bool left;
        Head(id, out head, out left);
        bubble.Show(id, line, style, head, left);
        // ignore the click that closed the previous line
        for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime) { if (CheckSkip()) { bubble.Hide(); yield break; } yield return null; }
        if (!close) yield break;
        yield return WaitClick();
        yield return bubble.FadeOut();
    }

    /// <summary>The top of a character's head in screen pixels (for the bubble's tail).</summary>
    void Head(string id, out Vector2 head, out bool leftHalf)
    {
        if (Has(id) && actors[id].gameObject.activeInHierarchy)
        {
            var c = new Vector3[4];
            actors[id].rectTransform.GetWorldCorners(c);
            var top = (c[1] + c[2]) * 0.5f;
            // the King pictures have some empty space above the crown
            float empty = actors[id].GetComponent<StoryFrameAnim>() != null ? (c[1].y - c[0].y) * 0.09f : 0f;
            head = new Vector2(top.x, top.y - empty);
        }
        else head = new Vector2(Screen.width * 0.5f, Screen.height * 0.55f);
        leftHalf = head.x < Screen.width * 0.5f;
    }

    public void HideBubbles()
    {
        if (bubble != null) bubble.Hide();
    }

    // ================================================================ waiting

    bool CheckSkip()
    {
        if (StoryInput.Skip) Skipping = true;
        return Skipping;
    }

    public IEnumerator WaitClick()
    {
        yield return null;
        while (!StoryInput.Next && !CheckSkip()) yield return null;
    }

    public IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds && !Skipping; t += Time.unscaledDeltaTime) { CheckSkip(); yield return null; }
    }

    /// <summary>The pulsing ">" button (or Enter) - always waits, even when skipping.</summary>
    public IEnumerator WaitForNextButton()
    {
        // the last line (e.g. the scream) stays up next to the ">" button
        nextPressed = false;
        nextButton.gameObject.SetActive(true);
        nextButton.transform.SetAsLastSibling();
        var t0 = nextButton.transform.localScale;
        float t = 0f;
        yield return null;
        while (!nextPressed && !GameInput.KeyDown(KeyCode.Return))
        {
            t += Time.unscaledDeltaTime;
            nextButton.transform.localScale = t0 * (1f + Mathf.Sin(t * 5f) * 0.06f);
            yield return null;
        }
        nextButton.transform.localScale = t0;
        nextButton.gameObject.SetActive(false);
        Skipping = false;
    }

    // ================================================================ effects

    public void Sfx(string name, float volume = 1f)
    {
        var clip = StoryUI.Sfx(name);
        if (clip != null) sfx.PlayOneShot(clip, volume * MainMenuController.SfxVolume);
    }

    public IEnumerator Poof(string id)
    {
        if (!Has(id)) yield break;
        Sfx("poof");
        var a = actors[id].rectTransform;
        var p = smoke.rectTransform;
        p.position = a.TransformPoint(a.rect.center);
        smoke.gameObject.SetActive(true);
        smoke.transform.SetAsLastSibling();
        for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            p.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.2f, t / 0.3f);
            smoke.color = new Color(1, 1, 1, t / 0.3f);
            yield return null;
        }
        actors[id].gameObject.SetActive(true);
        for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
        {
            p.localScale = Vector3.one * Mathf.Lerp(1.2f, 1.5f, t / 0.45f);
            smoke.color = new Color(1, 1, 1, 1f - t / 0.45f);
            yield return null;
        }
        smoke.gameObject.SetActive(false);
    }

    public IEnumerator DropIn(string id)
    {
        if (!Has(id)) yield break;
        var r = actors[id].rectTransform;
        Vector2 land = r.anchoredPosition;
        actors[id].gameObject.SetActive(true);
        for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.5f;
            r.anchoredPosition = new Vector2(land.x, Mathf.Lerp(land.y + 1200f, land.y, k * k));
            yield return null;
        }
        Sfx("poof");
        StartCoroutine(Shake(0.3f, 10f));
        for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            r.anchoredPosition = land + Vector2.up * Mathf.Sin(t / 0.3f * Mathf.PI) * 40f;
            yield return null;
        }
        r.anchoredPosition = land;
    }

    public IEnumerator WalkIn(string id, bool fromLeft, float seconds)
    {
        if (!Has(id)) yield break;
        var r = actors[id].rectTransform;
        Vector2 end = r.anchoredPosition, start = end + new Vector2(fromLeft ? -1400f : 1400f, 0f);
        actors[id].gameObject.SetActive(true);
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            r.anchoredPosition = Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, t / seconds)) + Vector2.up * Mathf.Abs(Mathf.Sin(t * 9f)) * 12f;
            yield return null;
        }
        r.anchoredPosition = end;
    }

    /// <summary>Moves a character across the screen to x (0..1), bobbing like he's running.</summary>
    public IEnumerator RunTo(string id, float x, float seconds)
    {
        if (!Has(id)) yield break;
        var r = actors[id].rectTransform;
        float fromX = r.anchorMin.x, baseY = r.anchoredPosition.y;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            float ax = Mathf.Lerp(fromX, x, t / seconds);
            r.anchorMin = r.anchorMax = new Vector2(ax, r.anchorMin.y);
            r.anchoredPosition = new Vector2(0f, baseY + Mathf.Abs(Mathf.Sin(t * 16f)) * 18f);
            yield return null;
        }
        r.anchorMin = r.anchorMax = new Vector2(x, r.anchorMin.y);
        r.anchoredPosition = new Vector2(0f, baseY);
    }

    /// <summary>Jumps in an arc to x (0..1 across), landing "raise" units above the ground (e.g. on someone's shoulders).</summary>
    public IEnumerator JumpTo(string id, float x, float raise, float seconds)
    {
        if (!Has(id)) yield break;
        var r = actors[id].rectTransform;
        actors[id].gameObject.SetActive(true);
        r.SetAsLastSibling();                         // lands in front of the one he stands on
        float fromX = r.anchorMin.x, fromY = r.anchoredPosition.y;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = t / seconds;
            r.anchorMin = r.anchorMax = new Vector2(Mathf.Lerp(fromX, x, k), r.anchorMin.y);
            r.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, raise, k) + Mathf.Sin(k * Mathf.PI) * 220f);
            yield return null;
        }
        r.anchorMin = r.anchorMax = new Vector2(x, r.anchorMin.y);
        r.anchoredPosition = new Vector2(0f, raise);
        Sfx("poof", 0.5f);
    }

    /// <summary>Draws this character in front of the others (front row).</summary>
    public void Front(string id)
    {
        if (Has(id)) actors[id].transform.SetAsLastSibling();
    }

    /// <summary>Waits even when the talking is being skipped (for timed moments like an entrance).</summary>
    public IEnumerator WaitAlways(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }

    /// <summary>Runs along a path of points (x = 0..1 across, y = height above the ground in canvas units).</summary>
    public IEnumerator RunPath(string id, Vector2[] points, float speed)
    {
        if (!Has(id) || points.Length < 2) yield break;
        var r = actors[id].rectTransform;
        actors[id].gameObject.SetActive(true);
        float t = 0f;
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 a = points[i - 1], b = points[i];
            float dist = Mathf.Abs(b.x - a.x) * 1920f + Mathf.Abs(b.y - a.y);
            float dur = Mathf.Max(0.05f, dist / speed);
            for (float e = 0f; e < dur; e += Time.unscaledDeltaTime)
            {
                t += Time.unscaledDeltaTime;
                Vector2 p = Vector2.Lerp(a, b, e / dur);
                r.anchorMin = r.anchorMax = new Vector2(p.x, r.anchorMin.y);
                r.anchoredPosition = new Vector2(0f, p.y + Mathf.Abs(Mathf.Sin(t * 16f)) * 14f);
                yield return null;
            }
        }
        var last = points[points.Length - 1];
        r.anchorMin = r.anchorMax = new Vector2(last.x, r.anchorMin.y);
        r.anchoredPosition = new Vector2(0f, last.y);
    }

    /// <summary>An invisible spot a speech bubble can point at (x, y = 0..1 of the screen).</summary>
    public void Point(string id, float x, float y)
    {
        if (actors.TryGetValue(id, out var old) && old != null) Destroy(old.gameObject);
        var rt = StoryUI.Box(id, actorLayer, new Vector2(x, y), new Vector2(0.5f, 1f), new Vector2(10f, 10f));
        actors[id] = StoryUI.Img(rt, null, new Color(0, 0, 0, 0));
        actorHeights[id] = 10f;
    }

    /// <summary>Everyone listed runs off to the right at once.</summary>
    public IEnumerator RunOff(params string[] ids)
    {
        var list = new List<RectTransform>();
        foreach (var id in ids) if (Has(id) && actors[id].gameObject.activeSelf) list.Add(actors[id].rectTransform);
        var start = new Dictionary<RectTransform, Vector2>();
        var facing = new Dictionary<RectTransform, Vector3>();
        foreach (var r in list)
        {
            start[r] = r.anchoredPosition;
            facing[r] = r.localScale;
            var scale = r.localScale;
            r.localScale = new Vector3(Mathf.Abs(scale.x), scale.y, scale.z);
        }
        for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
        {
            foreach (var r in list)
                r.anchoredPosition = new Vector2(start[r].x + t * 1800f, start[r].y + Mathf.Abs(Mathf.Sin(t * 18f)) * 18f);
            yield return null;
        }
        foreach (var r in list)
        {
            r.gameObject.SetActive(false);
            r.anchoredPosition = start[r];
            r.localScale = facing[r];
        }
    }

    public IEnumerator Flash(System.Action atPeak = null)
    {
        Sfx("cut_flash", 0.8f);
        flash.gameObject.SetActive(true);
        flash.transform.SetAsLastSibling();
        for (float t = 0; t < 0.14f; t += Time.unscaledDeltaTime) { flash.color = new Color(1, 1, 1, 0.9f * Mathf.SmoothStep(0f, 1f, t / 0.14f)); yield return null; }
        flash.color = new Color(1, 1, 1, 0.9f);
        atPeak?.Invoke();
        yield return null;
        for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { flash.color = new Color(1, 1, 1, 0.9f * (1f - Mathf.SmoothStep(0f, 1f, t / 0.5f))); yield return null; }
        flash.gameObject.SetActive(false);
    }

    public IEnumerator Teleport(string[] appear, string[] vanish)
    {
        Sfx("teleport");
        yield return Flash(() =>
        {
            if (appear != null) foreach (var a in appear) Show(a, true);
            if (vanish != null) foreach (var v in vanish) Show(v, false);
        });
    }

    /// <summary>"???" (or "?") over several heads at once, until you click.</summary>
    public IEnumerator Questions(string text, params string[] ids)
    {
        Sfx("question");
        var made = new List<Text>();
        foreach (var id in ids)
        {
            if (!Has(id) || !actors[id].gameObject.activeInHierarchy) continue;
            var q = Instantiate(questionTemplate, fxLayer);
            q.text = text;
            q.gameObject.SetActive(true);
            var c = new Vector3[4];
            actors[id].rectTransform.GetWorldCorners(c);
            q.rectTransform.position = (c[1] + c[2]) * 0.5f + Vector3.up * 30f * canvas.scaleFactor;
            made.Add(q);
        }
        for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            float s = Mathf.Lerp(0.2f, 1f, t / 0.25f);
            foreach (var q in made) q.rectTransform.localScale = Vector3.one * s;
            yield return null;
        }
        foreach (var q in made) q.rectTransform.localScale = Vector3.one;
        yield return WaitClick();
        foreach (var q in made) Destroy(q.gameObject);
    }

    public IEnumerator Banner(string text)
    {
        bannerText.text = text;
        bannerRT.gameObject.SetActive(true);
        bannerRT.SetAsLastSibling();
        var cg = bannerRT.GetComponent<CanvasGroup>();
        if (cg == null) cg = bannerRT.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        // swoops in big and settles, waits, then fades up and away
        for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
            bannerRT.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, k);
            cg.alpha = k;
            yield return null;
        }
        bannerRT.localScale = Vector3.one;
        cg.alpha = 1f;
        for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime) yield return null;
        var p0 = bannerRT.anchoredPosition;
        for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.4f);
            cg.alpha = 1f - k;
            bannerRT.anchoredPosition = p0 + Vector2.up * 40f * k;
            yield return null;
        }
        bannerRT.anchoredPosition = p0;
        bannerRT.gameObject.SetActive(false);
    }

    public IEnumerator Letter(string text)
    {
        Sfx("poof", 0.4f);
        letterText.text = text;
        letter.gameObject.SetActive(true);
        letter.transform.SetAsLastSibling();
        var cg = letter.GetComponent<CanvasGroup>();
        if (cg == null) cg = letter.gameObject.AddComponent<CanvasGroup>();
        var r = letter.rectTransform;
        // the letter unfolds into view
        for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
            cg.alpha = k;
            r.localScale = new Vector3(1f, Mathf.Lerp(0.6f, 1f, k), 1f);
            yield return null;
        }
        cg.alpha = 1f;
        r.localScale = Vector3.one;
        yield return WaitClick();
        for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { cg.alpha = 1f - t / 0.25f; yield return null; }
        letter.gameObject.SetActive(false);
    }

    public void Phone(string art)
    {
        if (string.IsNullOrEmpty(art)) { phone.gameObject.SetActive(false); return; }
        phone.sprite = StoryUI.Art(art);
        phone.gameObject.SetActive(true);
    }

    public IEnumerator Buzz(float seconds)
    {
        var t0 = phone.transform.localRotation;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            phone.transform.localRotation = t0 * Quaternion.Euler(0, 0, Mathf.Sin(t * 60f) * 4f);
            yield return null;
        }
        phone.transform.localRotation = t0;
    }

    public IEnumerator Shake(float seconds, float strength)
    {
        Vector3 basePos = root.localPosition;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            root.localPosition = basePos + (Vector3)(Random.insideUnitCircle * strength * (1f - t / seconds));
            yield return null;
        }
        root.localPosition = basePos;
    }

    public IEnumerator Title(string big, string small)
    {
        title.text = big;
        subtitle.text = small;
        title.gameObject.SetActive(true);
        subtitle.gameObject.SetActive(!string.IsNullOrEmpty(small));
        title.transform.SetAsLastSibling();
        subtitle.transform.SetAsLastSibling();
        for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.8f;
            title.color = new Color(1, 1, 1, k);
            subtitle.color = new Color(1f, 0.9f, 0.5f, k);
            title.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, k);
            yield return null;
        }
        title.color = Color.white;
        subtitle.color = new Color(1f, 0.9f, 0.5f, 1f);
        title.transform.localScale = Vector3.one;
    }

    public void HideTitle() { title.gameObject.SetActive(false); subtitle.gameObject.SetActive(false); }

    /// <summary>A big extra image (e.g. the tower, the hill, the red button), standing on the ground.</summary>
    public Image Prop(string id, string art, Vector2 anchor, Vector2 pivot, float height, Vector2 offset = default)
    {
        if (actors.TryGetValue(id, out var old) && old != null) Destroy(old.gameObject);
        var s = StoryUI.Art(art);
        var rt = StoryUI.Box(id, actorLayer, anchor, pivot, StoryUI.FitHeight(s, height), offset);
        var img = StoryUI.Img(rt, s);
        rt.SetAsFirstSibling();                 // behind the characters
        actors[id] = img;
        actorHeights[id] = height;
        return img;
    }
}
