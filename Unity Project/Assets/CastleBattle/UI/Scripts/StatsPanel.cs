using UnityEngine;
using UnityEngine.UI;

/// <summary>STATISTICS screen: fills in its numbers every time it opens. RESET clears them (asks twice).</summary>
public class StatsPanel : MonoBehaviour
{
    public Text shots, accuracy, kings, battles, blocks, favourite, longest, levels;
    public Image favouriteIcon;
    public Sprite[] ammoIcons;
    public Text resetLabel;
    bool armed;

    void OnEnable() { armed = false; if (resetLabel) resetLabel.text = "RESET"; Refresh(); }

    public void Refresh()
    {
        Set(shots, Stats.Shots.ToString());
        Set(accuracy, Stats.Shots > 0 ? Stats.AccuracyPercent + "%  (" + Stats.Hits + " hits)" : "-");
        Set(kings, Stats.KingsToppled.ToString());
        Set(battles, Stats.Battles + "  (" + Stats.Wins + " won, " + Stats.Losses + " lost)");
        Set(blocks, Stats.BlocksDestroyed.ToString());
        var fav = Stats.FavouriteAmmo;
        Set(favourite, Stats.Shots > 0 ? Stats.AmmoName(fav) + "  (" + Stats.AmmoUsed(fav) + "x)" : "-");
        if (favouriteIcon)
        {
            Sprite s = ammoIcons != null && (int)fav < ammoIcons.Length ? ammoIcons[(int)fav] : null;
            favouriteIcon.sprite = s;
            favouriteIcon.enabled = s != null && Stats.Shots > 0;
        }
        Set(longest, Stats.LongestShot > 0f ? Stats.LongestShot.ToString("0.0") + " squares" : "-");
        Set(levels, MatchSettings.TotalStars + " / " + MatchSettings.LevelCount * 3 + " stars  ·  " + (MatchSettings.UnlockedLevels - 1) + " levels beaten");
    }

    static void Set(Text t, string s) { if (t) t.text = s; }

    /// <summary>RESET: the first press asks "SURE?", the second clears everything.</summary>
    public void ResetPressed()
    {
        if (!armed) { armed = true; if (resetLabel) resetLabel.text = "SURE?"; return; }
        Stats.ResetAll();
        armed = false;
        if (resetLabel) resetLabel.text = "RESET";
        Refresh();
    }
}
