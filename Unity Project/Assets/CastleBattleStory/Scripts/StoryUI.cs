using UnityEngine;
using UnityEngine.UI;

/// <summary>Small helpers that build Story mode's UI at runtime with the game's own font.</summary>
public static class StoryUI
{
    static Font font;

    /// <summary>The game's font (taken from any Text in the scene), or Unity's built-in one.</summary>
    public static Font Font
    {
        get
        {
            if (font != null) return font;
            var t = FindCompat.First<Text>();
            if (t != null && t.font != null) font = t.font;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
        set { font = value; }
    }

    // ---------------------------------------------------------------- loading
    public static Sprite Art(string name) => Resources.Load<Sprite>("Story/Art/" + name);
    public static AudioClip Sfx(string name) => Resources.Load<AudioClip>("Story/Audio/" + name);
    public static AudioClip Song(string name) => Resources.Load<AudioClip>("Story/Music/" + name);
    public static Sprite Character(string name) => Resources.Load<Sprite>("Story/Characters/" + name);

    // ---------------------------------------------------------------- building
    public static Canvas MakeCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        return c;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>A rect of a fixed size, placed at an anchor point with a pivot.</summary>
    public static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 offset = default)
    {
        var rt = Rect(name, parent, anchor, anchor);
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite sprite, Color? color = null, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color ?? Color.white;
        img.raycastTarget = raycast;
        return img;
    }

    public static Text Txt(string name, Transform parent, Vector2 aMin, Vector2 aMax, string text, int size, Color color,
                           TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Bold, bool outline = false)
    {
        var rt = Rect(name, parent, aMin, aMax);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 10;
        t.resizeTextMaxSize = size;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.supportRichText = true;
        t.raycastTarget = false;
        if (outline)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.05f, 0.03f, 0.1f, 0.9f);
            o.effectDistance = new Vector2(3f, -3f);
        }
        return t;
    }

    /// <summary>A plain coloured button with a text label.</summary>
    public static Button TextButton(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 size, string label,
                                    Color bg, Color textColor, int textSize = 40)
    {
        var rt = Box(name, parent, anchor, pivot, size);
        var img = Img(rt, null, bg, true);
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(1f, 0.8f, 0.3f);
        o.effectDistance = new Vector2(4f, -4f);
        Txt("Label", rt, Vector2.zero, Vector2.one, label, textSize, textColor);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        return b;
    }

    /// <summary>A button made of a picture.</summary>
    public static Button PictureButton(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 size, Sprite sprite)
    {
        var rt = Box(name, parent, anchor, pivot, size);
        var img = Img(rt, sprite, Color.white, true);
        img.preserveAspect = true;
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var c = b.colors;
        c.highlightedColor = new Color(1f, 0.95f, 0.75f);
        c.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = c;
        return b;
    }

    /// <summary>Size (in canvas units) that keeps a sprite's shape at a given height.</summary>
    public static Vector2 FitHeight(Sprite s, float height)
    {
        if (s == null) return new Vector2(height * 0.5f, height);
        return new Vector2(height * s.rect.width / Mathf.Max(1f, s.rect.height), height);
    }
}

/// <summary>"Next" and "skip" for cutscenes - mouse, keyboard and controller, both input systems (via GameInput).</summary>
public static class StoryInput
{
    public static bool Next => GameInput.LeftDown || GameInput.KeyDown(KeyCode.Space) || GameInput.KeyDown(KeyCode.Return);
    public static bool Skip => GameInput.KeyDown(KeyCode.Escape) || GameInput.PadBackDown;
}

/// <summary>Story songs: start at a set time, keep playing across scenes, and quiet the game's own music meanwhile.</summary>
public class StoryMusic : MonoBehaviour
{
    static StoryMusic inst;
    AudioSource src;
    Coroutine fade;
    float target = 0.8f;

    static StoryMusic Get()
    {
        if (inst == null)
        {
            var go = new GameObject("StoryMusic");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<StoryMusic>();
            inst.src = go.AddComponent<AudioSource>();
            inst.src.loop = true;
            inst.src.playOnAwake = false;
            inst.src.spatialBlend = 0f;
        }
        return inst;
    }

    public static bool Playing => inst != null && inst.src != null && inst.src.isPlaying;

    /// <summary>The song playing right now ("" if none).</summary>
    public static string Current => Playing && inst.src.clip != null ? inst.src.clip.name : "";

    /// <summary>Plays the song unless it is already playing (so it carries on from one fight to the next).</summary>
    public static void Ensure(string songName, float startSeconds)
    {
        if (Current != songName) Play(songName, startSeconds);
    }

    /// <summary>Plays a song from Resources/Story/Music (e.g. "naruto_song") from a time in seconds.</summary>
    public static void Play(string songName, float startSeconds)
    {
        var clip = StoryUI.Song(songName);
        if (clip == null)
        {
            Debug.Log("[Story] No song '" + songName + "' in Assets/CastleBattleStory/Resources/Story/Music - skipping music.");
            return;
        }
        var m = Get();
        if (m.fade != null) m.StopCoroutine(m.fade);
        m.target = Volume;
        m.src.clip = clip;
        m.src.volume = 0f;
        m.src.Play();
        m.src.time = Mathf.Clamp(startSeconds, 0f, Mathf.Max(0f, clip.length - 0.5f));
        m.fade = m.StartCoroutine(m.FadeTo(m.target, 0.6f, false));
    }

    public static void Stop(float seconds)
    {
        if (inst == null || inst.src == null || !inst.src.isPlaying) return;
        if (inst.fade != null) inst.StopCoroutine(inst.fade);
        inst.fade = inst.StartCoroutine(inst.FadeTo(0f, seconds, true));
    }

    System.Collections.IEnumerator FadeTo(float to, float seconds, bool stopAfter)
    {
        float from = src.volume;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            src.volume = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        src.volume = to;
        if (stopAfter) { src.Stop(); AudioManager.DuckMusic(1f); }
        fade = null;
    }

    /// <summary>The MUSIC slider (Settings / pause Options) - story songs follow it straight away.</summary>
    static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat("CB_MusicVolume", 0.8f));

    void Update()
    {
        if (src == null || !src.isPlaying) return;
        // keep the game's own music quiet while a story song plays
        AudioManager.DuckMusic(0f);
        // follow the music slider while it is being moved (also in the pause menu)
        target = Volume;
        if (fade == null) src.volume = target;
    }
}
