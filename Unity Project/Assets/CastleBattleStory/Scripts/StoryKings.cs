using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The game's own King models (the same frames the Kings use in battle), for the Story cutscenes.
/// Filled in automatically by Tools > Castle Battle > Story > Fix Story Assets (Resources/Story/StoryKings.asset).
/// </summary>
public class StoryKings : ScriptableObject
{
    public Sprite[] blueIdle, blueWalk, blueCheer, blueFall;
    public Sprite[] redIdle, redWalk, redCheer, redFall;

    static StoryKings inst;
    static bool looked;

    public static StoryKings Get()
    {
        if (inst == null && !looked) { looked = true; inst = Resources.Load<StoryKings>("Story/StoryKings"); }
        return inst;
    }

    static bool Ok(Sprite[] a) => a != null && a.Length > 0 && a[0] != null;

    /// <summary>
    /// The animation for a story pose name like "king_blue_scream" (false if it isn't a King pose or the frames are missing).
    ///   idle / point / phone / smug / controller -> Idle,  run -> Walk,  scream / laugh / happy -> Cheer,  dizzy / cry -> knocked down
    /// </summary>
    public static bool Frames(string art, out Sprite[] frames, out float fps)
    {
        frames = null;
        fps = 8f;
        var k = Get();
        if (k == null || string.IsNullOrEmpty(art) || !art.StartsWith("king_")) return false;
        bool blue = art.StartsWith("king_blue");
        string pose = art.Substring(art.LastIndexOf('_') + 1);
        Sprite[] idle = blue ? k.blueIdle : k.redIdle, walk = blue ? k.blueWalk : k.redWalk,
                 cheer = blue ? k.blueCheer : k.redCheer, fall = blue ? k.blueFall : k.redFall;
        switch (pose)
        {
            case "run": frames = walk; fps = 12f; break;
            case "scream": case "laugh": case "happy": frames = cheer; fps = 10f; break;
            case "dizzy": case "cry":
                if (Ok(fall)) frames = new[] { fall[fall.Length - 1] };
                break;
            default: frames = idle; fps = 8f; break;
        }
        if (!Ok(frames)) frames = idle;
        return Ok(frames);
    }
}

/// <summary>Flips through frames on a UI Image (keeps going while the game is paused).</summary>
public class StoryFrameAnim : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;
    Image img;
    float t;

    public void Set(Sprite[] f, float speed)
    {
        frames = f;
        fps = speed;
        t = 0f;
        if (img == null) img = GetComponent<Image>();
        if (img != null && f != null && f.Length > 0) img.sprite = f[0];
        enabled = f != null && f.Length > 1;
    }

    void Update()
    {
        if (img == null || frames == null || frames.Length < 2) return;
        t += Time.unscaledDeltaTime;
        img.sprite = frames[(int)(t * fps) % frames.Length];
    }
}
