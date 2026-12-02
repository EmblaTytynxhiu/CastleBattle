using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// REPLAY OF THE WINNING SHOT + KILL CAM.
/// Every turn, from the moment the cannon fires until everything is calm again, this records what every
/// sprite in the battle looks like each frame (and which sounds play). When that turn knocks a King out,
/// GameManager plays the recording back: the shot flies again in slow motion with the camera riding along,
/// and just before the King goes down the camera swoops in on him (kill cam) with dramatic music.
/// While the replay runs the real game is frozen (time scale 0) and hidden; click / SPACE / ENTER skips it.
/// </summary>
public class ShotReplay : MonoBehaviour
{
    public static ShotReplay I;

    [Tooltip("Normal replay speed (1 = real time).")]
    public float replaySpeed = 0.7f;
    [Tooltip("Replay speed around the knockout.")]
    public float knockoutSpeed = 0.25f;
    [Tooltip("Pictures taken per second while recording (real time), and the most kept (60 x 40 = 40 s).")]
    public float sampleRate = 60f;
    public int maxFrames = 2400;

    struct Item
    {
        public int id;
        public Sprite sprite;
        public Vector3 pos, scale;
        public Quaternion rot;
        public Color color;
        public bool flipX, flipY;
        public int order;
    }

    struct Frame { public float t; public int start, count; }
    struct Sound { public float t; public AudioClip clip; public float vol; }

    readonly List<Item> items = new List<Item>(60000);
    readonly List<Frame> frames = new List<Frame>(1200);
    readonly List<Sound> sounds = new List<Sound>();
    readonly Dictionary<int, bool> isShot = new Dictionary<int, bool>();
    readonly Dictionary<SpriteRenderer, int> ids = new Dictionary<SpriteRenderer, int>();
    int nextId = 1;

    int IdOf(SpriteRenderer r)
    {
        if (!ids.TryGetValue(r, out int id)) { id = nextId++; ids[r] = id; }
        return id;
    }
    // A pooled renderer's next appearance represents a new effect in the recording.
    internal void ForgetRenderer(SpriteRenderer renderer) => ids.Remove(renderer);

    bool recording;
    float recT, koTime = -1f, lastSample;
    int koKingId;
    Transform weatherRoot;

    public bool IsPlaying { get; private set; }
    public bool HasKnockout => koTime >= 0f && frames.Count > 5;

    void Awake() { I = this; }
    void OnDestroy() { AudioManager.OnPlayed -= OnSound; if (I == this) I = null; }

    // ------------------------------------------------------------------ recording

    public void BeginRecording()
    {
        items.Clear(); frames.Clear(); sounds.Clear(); ids.Clear(); isShot.Clear(); nextId = 1;
        recT = 0f; koTime = -1f; koKingId = 0; lastSample = Time.unscaledTime;
        recording = true;
        var wm = FindCompat.First<WeatherManager>();
        weatherRoot = wm != null ? wm.transform : null;
        AudioManager.OnPlayed -= OnSound;
        AudioManager.OnPlayed += OnSound;
        Capture();
    }

    public void StopRecording()
    {
        recording = false;
        AudioManager.OnPlayed -= OnSound;
    }

    void OnSound(AudioClip c, float v)
    {
        if (recording && sounds.Count < 400) sounds.Add(new Sound { t = recT, clip = c, vol = v });
    }

    void LateUpdate()
    {
        if (!recording || IsPlaying || Time.timeScale == 0f) return;
        recT += Time.deltaTime;
        if (koTime < 0f && GameManager.I != null)
            foreach (var bm in new[] { GameManager.I.red, GameManager.I.blue })
            {
                var k = bm != null ? bm.King : null;
                if (k != null && k.IsDefeated)
                {
                    koTime = recT;
                    var sr = k.GetComponent<SpriteRenderer>();
                    koKingId = sr != null ? IdOf(sr) : 0;
                }
            }
        // a fixed number of pictures per second: a fast computer would otherwise fill the recording
        // in a couple of seconds and the replay would stop before the knockout
        if (frames.Count < maxFrames && Time.unscaledTime - lastSample >= 1f / sampleRate)
        {
            lastSample = Time.unscaledTime;
            Capture();
        }
    }

    bool Wanted(SpriteRenderer r)
    {
        if (r == null || !r.enabled || r.sprite == null || !r.gameObject.activeInHierarchy) return false;
        if (r.sortingOrder <= -50) return false;                       // background, ground, stars
        if (weatherRoot != null && r.transform.parent == weatherRoot) return false;   // rain / snow
        if (r.name.StartsWith("AimDot") || r.name.StartsWith("ReplayGhost")) return false;
        return true;
    }

    void Capture()
    {
        int start = items.Count;
        foreach (var r in FindCompat.All<SpriteRenderer>())
        {
            if (!Wanted(r)) continue;
            int id = IdOf(r);
            if (!isShot.ContainsKey(id)) isShot[id] = r.GetComponent<Projectile>() != null;
            var t = r.transform;
            items.Add(new Item
            {
                id = id, sprite = r.sprite, pos = t.position, rot = t.rotation, scale = t.lossyScale,
                color = r.color, flipX = r.flipX, flipY = r.flipY, order = r.sortingOrder
            });
        }
        frames.Add(new Frame { t = recT, start = start, count = items.Count - start });
    }

    // ------------------------------------------------------------------ playback

    /// <summary>Plays the recorded knockout turn. Calls back when done (or skipped).</summary>
    public IEnumerator Play(Font font)
    {
        if (!HasKnockout) yield break;
        IsPlaying = true;
        float oldScale = Time.timeScale;
        Time.timeScale = 0f;

        // hide the real battle
        var hidden = new List<Renderer>();
        foreach (var r in FindCompat.All<SpriteRenderer>())
            if (Wanted(r)) { r.enabled = false; hidden.Add(r); }
        foreach (var tm in FindCompat.All<MeshRenderer>())
            if (tm.enabled && tm.GetComponent<TextMesh>() != null) { tm.enabled = false; hidden.Add(tm); }

        var root = new GameObject("ReplayGhosts").transform;
        var ghosts = new Dictionary<int, SpriteRenderer>();
        var overlay = MakeOverlay(font);
        var cam = CameraController.I;
        if (cam) cam.speedBoost = 2.2f;
        AudioManager.DuckMusic(0.35f);

        float end = Mathf.Min(frames[frames.Count - 1].t, koTime + 3.6f);
        float rt = 0f;
        int fi = 0, si = 0;
        bool stung = false;
        float skipLock = 0.4f;
        while (rt < end)
        {
            skipLock -= Time.unscaledDeltaTime;
            if (skipLock <= 0f && (GameInput.LeftDown || GameInput.FireDown || GameInput.KeyDown(KeyCode.Return))) break;

            bool nearKo = rt > koTime - 0.5f && rt < koTime + 3.6f;
            float speed = nearKo ? knockoutSpeed : replaySpeed;
            rt += Time.unscaledDeltaTime * speed;
            while (fi < frames.Count - 1 && frames[fi + 1].t <= rt) fi++;

            // show this frame
            var f = frames[fi];
            foreach (var g in ghosts.Values) g.enabled = false;
            Transform shot = null;
            for (int i = f.start; i < f.start + f.count; i++)
            {
                var it = items[i];
                if (!ghosts.TryGetValue(it.id, out var g) || g == null)
                {
                    var go = new GameObject("ReplayGhost");
                    go.transform.SetParent(root, false);
                    g = go.AddComponent<SpriteRenderer>();
                    ghosts[it.id] = g;
                }
                g.enabled = true;
                g.sprite = it.sprite; g.color = it.color; g.flipX = it.flipX; g.flipY = it.flipY; g.sortingOrder = it.order;
                g.transform.SetPositionAndRotation(it.pos, it.rot);
                g.transform.localScale = it.scale;
                if (shot == null && isShot.TryGetValue(it.id, out bool s) && s) shot = g.transform;
            }

            // sounds, deeper in slow motion
            while (si < sounds.Count && sounds[si].t <= rt)
            {
                AudioManager.PlayPitched(sounds[si].clip, sounds[si].vol, Mathf.Lerp(0.55f, 1f, speed));
                si++;
            }

            // camera: ride with the shot, then the kill cam on the King
            if (cam)
            {
                if (rt >= koTime - 0.35f && ghosts.TryGetValue(koKingId, out var kg) && kg != null)
                {
                    cam.Track(kg.transform, 4.2f, new Vector2(0f, 1.1f));
                    if (!stung)
                    {
                        stung = true;
                        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.killCam, 0.9f, 0f);
                        if (overlay.label) overlay.label.text = "KNOCKOUT!";
                    }
                }
                else if (shot != null) cam.Track(shot, 7.5f);
            }
            if (overlay.label && !stung)
            {
                float blink = Mathf.Repeat(Time.unscaledTime, 1f);
                overlay.dot.enabled = blink < 0.6f;
            }
            yield return null;
        }

        // back to the real battle
        Destroy(root.gameObject);
        Destroy(overlay.canvas);
        foreach (var r in hidden) if (r != null) r.enabled = true;
        AudioManager.DuckMusic(1f);
        if (cam) cam.speedBoost = 1f;
        Time.timeScale = oldScale <= 0f ? 1f : oldScale;
        Time.fixedDeltaTime = 0.02f;
        IsPlaying = false;
    }

    struct Overlay { public GameObject canvas; public Text label; public Image dot; }

    /// <summary>Black cinema bars and a blinking "REPLAY" sign.</summary>
    static Overlay MakeOverlay(Font font)
    {
        var o = new Overlay();
        var go = new GameObject("ReplayOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 400;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        o.canvas = go;
        Bar(go.transform, true); Bar(go.transform, false);

        var lgo = new GameObject("Label", typeof(RectTransform), typeof(Text));
        lgo.transform.SetParent(go.transform, false);
        var rt = (RectTransform)lgo.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(90f, -55f);
        rt.sizeDelta = new Vector2(600f, 60f);
        o.label = lgo.GetComponent<Text>();
        o.label.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        o.label.fontSize = 40;
        o.label.color = new Color(1f, 0.95f, 0.85f);
        o.label.alignment = TextAnchor.MiddleLeft;
        o.label.text = "REPLAY";

        var dgo = new GameObject("RecDot", typeof(RectTransform), typeof(Image));
        dgo.transform.SetParent(go.transform, false);
        var drt = (RectTransform)dgo.transform;
        drt.anchorMin = drt.anchorMax = new Vector2(0f, 1f);
        drt.anchoredPosition = new Vector2(60f, -55f);
        drt.sizeDelta = new Vector2(22f, 22f);
        drt.localRotation = Quaternion.Euler(0, 0, 45);
        o.dot = dgo.GetComponent<Image>();
        o.dot.color = new Color(0.9f, 0.12f, 0.1f);

        var hgo = new GameObject("Skip", typeof(RectTransform), typeof(Text));
        hgo.transform.SetParent(go.transform, false);
        var hrt = (RectTransform)hgo.transform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(1f, 0f);
        hrt.pivot = new Vector2(1f, 0.5f);
        hrt.anchoredPosition = new Vector2(-60f, 50f);
        hrt.sizeDelta = new Vector2(600f, 40f);
        var ht = hgo.GetComponent<Text>();
        ht.font = o.label.font;
        ht.fontSize = 24;
        ht.color = new Color(1f, 1f, 1f, 0.7f);
        ht.alignment = TextAnchor.MiddleRight;
        ht.text = "CLICK or SPACE to skip";
        return o;
    }

    static void Bar(Transform parent, bool top)
    {
        var go = new GameObject(top ? "BarTop" : "BarBottom", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, 110f);
        go.GetComponent<Image>().color = Color.black;
        go.GetComponent<Image>().raycastTarget = true;     // nothing behind can be clicked
    }
}
