using UnityEngine;

public enum MatchMode { OneVsOne, Level, Skirmish, Tutorial }
public enum Difficulty { Easy, Normal, Hard }

/// <summary>
/// What the player picked in the main menu (1V1 / LEVELS / SKIRMISH, grid, difficulty, level).
/// It survives the scene change into the Game scene. If you press Play straight in the Game scene,
/// nothing was picked and the GameManager's own Inspector settings are used.
/// </summary>
public static class MatchSettings
{
    public static bool HasChoice;

    /// <summary>SANDBOX: build castles just for fun (no enemy, no limits), save them and use them in battles.</summary>
    public static bool Sandbox;

    public static void SetSandbox(GridSize grid)
    {
        HasChoice = true; Sandbox = false;
        Mode = MatchMode.OneVsOne; Grid = grid; CustomArmy = false;
        Sandbox = true;
    }
    public static MatchMode Mode = MatchMode.Skirmish;
    public static GridSize Grid = GridSize.Grid12x10;
    public static Difficulty Difficulty = Difficulty.Normal;
    public static int Level = 1;

    public const int LevelCount = 30;

    // ---------------- battlefield (1 V 1 and SKIRMISH) ----------------
    /// <summary>-1 = random, else a CastleTheme (0 Meadow, 1 Desert, 2 Snow Kingdom, 3 Dark Castle).</summary>
    public static int LandChoice
    {
        get => PlayerPrefs.GetInt("CB_LandChoice", -1);
        set => PlayerPrefs.SetInt("CB_LandChoice", Mathf.Clamp(value, -1, 3));
    }
    /// <summary>-1 = random, else a WeatherKind (0 Clear, 1 Night, 2 Snow, 3 Rain).</summary>
    public static int WeatherChoice
    {
        get => PlayerPrefs.GetInt("CB_WeatherChoice", -1);
        set => PlayerPrefs.SetInt("CB_WeatherChoice", Mathf.Clamp(value, -1, 3));
    }

    // ---------------- custom army (1 V 1 and SKIRMISH) ----------------
    /// <summary>True when the player set up the pieces themselves (1 V 1 / SKIRMISH). Levels never use it.</summary>
    public static bool CustomArmy;
    /// <summary>How many pieces each player may place inside the build square.</summary>
    public static int MaxPieces = 30;
    /// <summary>How many of each piece a player has: [tab 0-3: Wood, Stone, Metal, Special][slot 0-11].</summary>
    public static int[][] Counts;
    /// <summary>The normal amount of each piece (same for every tab).</summary>
    public static readonly int[] DefaultCounts = { 6, 4, 3, 4, 2, 4, 2, 2, 2, 3, 4, 2 };
    public const int MaxPerPiece = 20;
    const string ArmyKey = "CB_ArmyCounts";

    public static int DefaultMaxPieces(GridSize g) => GameManager.PiecesAllowed(g);
    public static int MaxPiecesCap(GridSize g) { var d = GameManager.Dimensions(g); return d.x * d.y; }

    public static int[][] DefaultArmy()
    {
        var a = new int[4][];
        for (int c = 0; c < 4; c++) a[c] = (int[])DefaultCounts.Clone();
        return a;
    }

    /// <summary>Loads the last custom army (or the defaults) for a grid.</summary>
    public static void LoadArmy(GridSize g)
    {
        MaxPieces = Mathf.Clamp(PlayerPrefs.GetInt("CB_MaxPieces_" + (int)g, DefaultMaxPieces(g)), 1, MaxPiecesCap(g));
        Counts = DefaultArmy();
        string saved = PlayerPrefs.GetString(ArmyKey, "");
        var parts = saved.Split(',');
        if (parts.Length == 48)
            for (int i = 0; i < 48; i++)
                if (int.TryParse(parts[i], out int v)) Counts[i / 12][i % 12] = Mathf.Clamp(v, 0, MaxPerPiece);
    }

    public static void SaveArmy(GridSize g)
    {
        if (Counts == null) return;
        PlayerPrefs.SetInt("CB_MaxPieces_" + (int)g, MaxPieces);
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < 48; i++) { if (i > 0) sb.Append(','); sb.Append(Counts[i / 12][i % 12]); }
        PlayerPrefs.SetString(ArmyKey, sb.ToString());
        PlayerPrefs.Save();
    }

    public static void ResetArmy(GridSize g)
    {
        MaxPieces = DefaultMaxPieces(g);
        Counts = DefaultArmy();
    }

    /// <summary>A copy of the counts that the game can use up.</summary>
    public static int[][] CopyCounts()
    {
        if (Counts == null) return null;
        var a = new int[Counts.Length][];
        for (int c = 0; c < Counts.Length; c++) a[c] = (int[])Counts[c].Clone();
        return a;
    }
    const string UnlockKey = "CB_LevelsUnlocked";

    public static void SetOneVsOne(GridSize grid)
    {
        HasChoice = true; Sandbox = false; Mode = MatchMode.OneVsOne; Grid = grid;
    }

    public static void SetSkirmish(GridSize grid, Difficulty d)
    {
        HasChoice = true; Sandbox = false; Mode = MatchMode.Skirmish; Grid = grid; Difficulty = d;
    }

    /// <summary>The TUTORIAL: an 8 x 8 match against a little wooden hut, with step-by-step help.</summary>
    public static void SetTutorial()
    {
        HasChoice = true; Sandbox = false; Mode = MatchMode.Tutorial; CustomArmy = false; Grid = GridSize.Grid8x8; Difficulty = Difficulty.Easy;
    }

    public static bool TutorialDone
    {
        get => PlayerPrefs.GetInt("CB_TutorialDone", 0) == 1;
        set { PlayerPrefs.SetInt("CB_TutorialDone", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static void SetLevel(int level)
    {
        HasChoice = true; Sandbox = false; Mode = MatchMode.Level; CustomArmy = false;
        Level = Mathf.Clamp(level, 1, LevelCount);
        Grid = LevelDesigns.GridFor(Level);
    }

    /// <summary>Highest level the player may start (1 = only the first level).</summary>
    public static int UnlockedLevels
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(UnlockKey, 1), 1, LevelCount);
        set { PlayerPrefs.SetInt(UnlockKey, Mathf.Clamp(value, 1, LevelCount)); PlayerPrefs.Save(); }
    }

    public static bool IsUnlocked(int level) => level <= UnlockedLevels;

    // ---------------- stars ----------------
    /// <summary>Levels 10, 20 and 30 are BOSS levels with the Warlord King.</summary>
    public static bool IsBossLevel(int level) => level % 10 == 0;

    /// <summary>Most shots that still earn 3 stars (2 stars: two more shots).</summary>
    public static int ThreeStarShots(int level) => 2 + (Mathf.Clamp(level, 1, LevelCount) - 1) / 8 + (IsBossLevel(level) ? 2 : 0);

    /// <summary>1 to 3 stars for winning a level with this many shots.</summary>
    public static int StarsFor(int level, int shots)
    {
        int three = ThreeStarShots(level);
        return shots <= three ? 3 : shots <= three + 2 ? 2 : 1;
    }

    /// <summary>Best stars ever earned on a level (0 = not beaten yet).</summary>
    public static int Stars(int level) => Mathf.Clamp(PlayerPrefs.GetInt("CB_Stars_" + level, 0), 0, 3);

    /// <summary>Saves the stars if they beat the best so far. Returns true for a new best.</summary>
    public static bool SaveStars(int level, int stars)
    {
        if (stars <= Stars(level)) return false;
        PlayerPrefs.SetInt("CB_Stars_" + level, stars);
        PlayerPrefs.Save();
        return true;
    }

    public static int TotalStars
    {
        get { int t = 0; for (int i = 1; i <= LevelCount; i++) t += Stars(i); return t; }
    }

    /// <summary>Called when a level is won: opens the next one.</summary>
    public static void CompleteLevel(int level)
    {
        if (level + 1 > UnlockedLevels) UnlockedLevels = level + 1;
    }

    public static string GridName(GridSize g)
    {
        switch (g)
        {
            case GridSize.Grid8x8: return "8 x 8";
            case GridSize.Grid12x12: return "12 x 12";
            case GridSize.Grid16x16: return "16 x 16";
            default: return "12 x 10";
        }
    }
}
