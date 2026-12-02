using UnityEngine;

public enum CastleTheme { Meadow, Desert, Snow, Dark }

/// <summary>
/// CASTLE THEMES: the battlefield picture, ground colour and battle music.
///   MEADOW       green hills (the original)
///   DESERT       dunes, pyramids and cacti
///   SNOW         snowy mountains and a frozen castle
///   DARK CASTLE  a red moon, dead trees and a haunted fortress
/// Levels 1-7 are Meadow, 8-15 Desert, 16-23 Snow Kingdom, 24-30 Dark Castle. 1 V 1 and Skirmish pick one at random.
/// </summary>
public static class Themes
{
    public static CastleTheme Current { get; private set; } = CastleTheme.Meadow;

    public static CastleTheme Pick(bool levelMode, int level, bool tutorial)
    {
        if (tutorial) return CastleTheme.Meadow;
        if (levelMode)
        {
            if (level <= 7) return CastleTheme.Meadow;
            if (level <= 15) return CastleTheme.Desert;
            if (level <= 23) return CastleTheme.Snow;
            return CastleTheme.Dark;
        }
        return (CastleTheme)Random.Range(0, 4);
    }

    public static string Name(CastleTheme t)
    {
        switch (t)
        {
            case CastleTheme.Desert: return "DESERT KINGDOM";
            case CastleTheme.Snow: return "SNOW KINGDOM";
            case CastleTheme.Dark: return "DARK CASTLE";
            default: return "GREEN MEADOW";
        }
    }

    static Color GroundColor(CastleTheme t)
    {
        switch (t)
        {
            case CastleTheme.Desert: return new Color32(140, 84, 48, 255);
            case CastleTheme.Snow: return new Color32(76, 82, 104, 255);
            case CastleTheme.Dark: return new Color32(44, 28, 34, 255);
            default: return new Color(0.27f, 0.17f, 0.11f);
        }
    }

    static Color SkyColor(CastleTheme t)
    {
        switch (t)
        {
            case CastleTheme.Desert: return new Color32(78, 150, 230, 255);
            case CastleTheme.Snow: return new Color32(92, 128, 196, 255);
            case CastleTheme.Dark: return new Color32(26, 18, 46, 255);
            default: return new Color(0.36f, 0.62f, 0.95f);
        }
    }

    /// <summary>Some weather makes no sense with a theme (no snow in the desert, no rain in the snow kingdom).</summary>
    public static WeatherKind FitWeather(CastleTheme t, WeatherKind w)
    {
        if (t == CastleTheme.Desert && w == WeatherKind.Snow) return WeatherKind.Clear;
        if (t == CastleTheme.Snow && w == WeatherKind.Rain) return WeatherKind.Snow;
        if (t == CastleTheme.Dark && w == WeatherKind.Night) return WeatherKind.Clear;   // it is always night there
        return w;
    }

    public static AudioClip Music(GameAssets ga, CastleTheme t)
    {
        if (ga == null) return null;
        int i = (int)t;
        if (ga.themeMusic != null && i < ga.themeMusic.Length && ga.themeMusic[i] != null) return ga.themeMusic[i];
        return ga.music;
    }

    /// <summary>Swaps the battlefield picture (keeping its size and grass line) and the ground / sky colours.</summary>
    public static void Apply(CastleTheme t, GameAssets ga)
    {
        Current = t;
        var bg = GameObject.Find("Background");
        Sprite pic = ga != null && ga.themeBackgrounds != null && (int)t < ga.themeBackgrounds.Length ? ga.themeBackgrounds[(int)t] : null;
        if (bg != null && pic != null)
        {
            var sr = bg.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != pic)
            {
                float oldH = sr.bounds.size.y;
                sr.sprite = pic;
                float newH = sr.bounds.size.y;
                if (newH > 0.001f) bg.transform.localScale *= oldH / newH;
            }
        }
        var fill = GameObject.Find("GroundFill");
        if (fill != null && fill.GetComponent<SpriteRenderer>() != null) fill.GetComponent<SpriteRenderer>().color = GroundColor(t);
        if (Camera.main != null) Camera.main.backgroundColor = SkyColor(t);
    }
}
