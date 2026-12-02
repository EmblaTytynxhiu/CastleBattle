using UnityEngine;

/// <summary>
/// LEVELS: on normal levels both Kings are played by KNIGHTS. The Kings only appear on boss levels
/// (every 5th level: 5, 10, 15, 20, 25, 30) and in Story mode. Only the look changes - the knight
/// still has the King's health and falls over the same way.
/// </summary>
public class LevelKnights : MonoBehaviour
{
    public static bool IsBossLevel(int level) => level % 5 == 0;

    GameManager gm;
    bool redDone, blueDone;
    float giveUp = 20f;

    public static void Begin(GameManager gm)
    {
        if (MatchSettings.Mode != MatchMode.Level || IsBossLevel(MatchSettings.Level)) return;
        var k = new GameObject("LevelKnights").AddComponent<LevelKnights>();
        k.gm = gm;
    }

    void LateUpdate()
    {
        // the Kings are placed when the match starts: swap them as soon as they exist
        if (gm == null || (giveUp -= Time.unscaledDeltaTime) < 0f) { Destroy(gameObject); return; }
        if (!redDone && gm.red != null && gm.red.King != null) redDone = Swap(gm.red.King, "red");
        if (!blueDone && gm.blue != null && gm.blue.King != null) blueDone = Swap(gm.blue.King, "blue");
        if (redDone && blueDone) Destroy(gameObject);
    }

    // sizes chosen so a knight stands as tall as the King and on the same spot
    const float PixelsPerUnit = 425f;

    static Sprite Make(string art, Vector2 pivot)
    {
        var s = StoryUI.Art(art);
        if (s == null) return null;
        var tex = s.texture;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, PixelsPerUnit);
    }

    static bool Swap(KingUnit king, string color)
    {
        var anim = king.GetComponent<KingAnimator>();
        if (anim == null) return true;
        var idle = Make("knight_" + color + "_idle", new Vector2(0.54f, 0.059f));
        var hurt = Make("knight_" + color + "_hurt", new Vector2(0.54f, 0.059f));
        var down = Make("knight_" + color + "_fallen", new Vector2(0.508f, 0.123f));
        if (idle == null) return true;                     // no knight pictures: keep the King
        anim.idle = new[] { idle };
        anim.walk = new[] { idle };
        anim.cheer = new[] { idle };
        anim.fall = down != null ? new[] { hurt ?? idle, hurt ?? idle, down, down } : new[] { hurt ?? idle };
        anim.Play(anim.Current);
        return true;
    }
}
