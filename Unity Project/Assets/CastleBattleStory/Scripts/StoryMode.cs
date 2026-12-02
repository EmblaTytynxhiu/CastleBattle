using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// STORY MODE - its own mode, separate from LEVELS. Remembers which chapter is being played,
/// saves story progress and the story trophies (own PlayerPrefs keys, never the level ones).
/// </summary>
public static class StoryMode
{
    public static string GameScene = "Game";
    public static string MenuScene = "MainMenu";

    public static bool Active;            // a story chapter is being played right now
    public static int Chapter;
    public static int Round = 1;
    public static bool OpenStoryPanelOnMenu;
    /// <summary>The castle you built in fight 1 (rebuilt exactly for fight 2).</summary>
    public static string SavedCastle;

    public class ChapterDef
    {
        public string title, subtitle, thumb;
        public int level;                  // which level's grid size fight 1 uses (0 = no fight)
        public string[] round1Map;         // the enemy castle for fight 1 (bigger than the normal level's)
        public string[] round2Map;         // a brand-new story castle for fight 2 (null = one fight)
    }

    public static readonly ChapterDef[] Chapters =
    {
        new ChapterDef { title = "PROLOGUE",      subtitle = "The Stolen PS5",      thumb = "bg_treasury",          level = 0 },
        new ChapterDef { title = "CHAPTER 1",     subtitle = "The Ninja Way",       thumb = "ammo_rasengan",        level = 5,  round1Map = StoryCastles.Ch1Fort,          round2Map = StoryCastles.SasukeFort },
        new ChapterDef { title = "CHAPTER 2",     subtitle = "Light Speed My Ass",  thumb = "ammo_giant_fist",      level = 10, round1Map = StoryCastles.AkainuFort },
        new ChapterDef { title = "CHAPTER 3",     subtitle = "Better Wheels",       thumb = "ammo_steel_ball",      level = 15, round1Map = StoryCastles.ValentineCitadel },
        new ChapterDef { title = "CHAPTER 4",     subtitle = "Legendary Status",    thumb = "ammo_green_bomb",      level = 20, round1Map = StoryCastles.BrolyArena },
        new ChapterDef { title = "CHAPTER 5",     subtitle = "One Step Ahead",      thumb = "ammo_crescent_slash",  level = 25, round1Map = StoryCastles.FriezaFortress,   round2Map = StoryCastles.RedKingNewCastle },
        new ChapterDef { title = "FINAL CHAPTER", subtitle = "The PS5 Tower",       thumb = "ui_tower",             level = 30, round1Map = StoryCastles.PS5Tower,         round2Map = StoryCastles.GriffithKeep },
    };

    public static int Count => Chapters.Length;

    // ---------------------------------------------------------------- progress (own keys)
    static string DoneKey(int i) => "CBS_Done_" + i;
    public static bool IsDone(int i) => PlayerPrefs.GetInt(DoneKey(i), 0) == 1;
    public static bool IsUnlocked(int i) => i == 0 || IsDone(i - 1);
    public static int DoneCount { get { int n = 0; for (int i = 0; i < Count; i++) if (IsDone(i)) n++; return n; } }

    public static void Complete(int i)
    {
        PlayerPrefs.SetInt(DoneKey(i), 1);
        PlayerPrefs.Save();
        string[] ids = { "s_prologue", "s_ch1", "s_ch2", "s_ch3", "s_ch4", "s_ch5", "s_ch6" };
        if (i >= 0 && i < ids.Length) Unlock(ids[i]);
        if (i > 0 && specialsThisChapter == 0) Unlock("s_oldschool");
    }

    public static void ResetStory()
    {
        for (int i = 0; i < Count; i++) PlayerPrefs.DeleteKey(DoneKey(i));
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- starting chapters

    /// <summary>Chapters 1-6 run in the Game scene (fight 1 uses that level's castle).</summary>
    public static void PlayChapter(int i)
    {
        RestoreLevelMap();
        Active = true;
        Chapter = i;
        Round = 1;
        specialsThisChapter = 0;
        SavedCastle = null;
        MatchSettings.SetLevel(Chapters[i].level);
        SwapLevelMap(Chapters[i].level, Chapters[i].round1Map);
        LoadGame();
    }

    /// <summary>Fight 2: same grid, but the enemy castle is a new story castle.</summary>
    public static void StartRound2()
    {
        var c = Chapters[Chapter];
        Round = 2;
        MatchSettings.SetLevel(c.level);
        SwapLevelMap(c.level, c.round2Map);
        LoadGame();
    }

    public static void ReturnToMenu()
    {
        Active = false;
        OpenStoryPanelOnMenu = true;
        RestoreLevelMap();
        StoryMusic.Stop(0.6f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(MenuScene);
    }

    static void LoadGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameScene);
    }

    // The level's map is swapped only while a story round 2 is played, then put back.
    static string[] savedMap;
    static int savedIndex = -1;

    static void SwapLevelMap(int level, string[] map)
    {
        RestoreLevelMap();
        if (map == null) return;
        savedIndex = Mathf.Clamp(level, 1, LevelDesigns.Maps.Length) - 1;
        savedMap = LevelDesigns.Maps[savedIndex];
        LevelDesigns.Maps[savedIndex] = map;
    }

    public static void RestoreLevelMap()
    {
        if (savedIndex < 0) return;
        LevelDesigns.Maps[savedIndex] = savedMap;
        savedIndex = -1;
        savedMap = null;
    }

    // ---------------------------------------------------------------- story trophies

    public static readonly Achievements.Def[] Trophies =
    {
        new Achievements.Def { id = "s_prologue",  title = "WHERE'S MY PS5?!",          info = "Finish the Prologue" },
        new Achievements.Def { id = "s_ch1",       title = "DATTEBAYO!",                info = "Beat Chapter 1" },
        new Achievements.Def { id = "s_ch2",       title = "LIGHT SPEED MY ASS",        info = "Beat Chapter 2" },
        new Achievements.Def { id = "s_ch3",       title = "BETTER WHEELS",             info = "Beat Chapter 3" },
        new Achievements.Def { id = "s_ch4",       title = "LEGENDARY STATUS",          info = "Beat Chapter 4" },
        new Achievements.Def { id = "s_ch5",       title = "ONE STEP AHEAD",            info = "Beat Chapter 5" },
        new Achievements.Def { id = "s_ch6",       title = "YOU COULD'VE JUST ASKED",   info = "Finish the story" },
        new Achievements.Def { id = "s_first",     title = "SPECIAL DELIVERY",          info = "Fire your first special attack" },
        new Achievements.Def { id = "s_rasengan",  title = "SPIRAL POWER",              info = "Fire a Rasengan" },
        new Achievements.Def { id = "s_fist",      title = "GOMU GOMU NO...",           info = "Fire the Giant Fist" },
        new Achievements.Def { id = "s_soul",      title = "FUSION POWER",              info = "Fire the Soul Punisher" },
        new Achievements.Def { id = "s_guts",      title = "THE BLACK SWORDSMAN",       info = "Throw Guts's iron sword" },
        new Achievements.Def { id = "s_arsenal",   title = "FULL ARSENAL",              info = "Use all 7 special attacks" },
        new Achievements.Def { id = "s_oldschool", title = "OLD SCHOOL",                info = "Beat a story chapter without special attacks" },
        new Achievements.Def { id = "s_button",    title = "DO NOT PRESS",              info = "Watch the Red King press the big red button" },
        new Achievements.Def { id = "s_crybaby",   title = "WHO GETS THE CONTROLLER?",  info = "See the after-credits scene" },
    };

    static string TrophyKey(string id) => "CBS_Ach_" + id;
    public static bool HasTrophy(string id) => PlayerPrefs.GetInt(TrophyKey(id), 0) == 1;
    public static int TrophyCount { get { int n = 0; foreach (var t in Trophies) if (HasTrophy(t.id)) n++; return n; } }

    /// <summary>Unlocks a story trophy and shows the game's own gold banner.</summary>
    public static void Unlock(string id)
    {
        if (HasTrophy(id)) return;
        PlayerPrefs.SetInt(TrophyKey(id), 1);
        PlayerPrefs.Save();
        foreach (var t in Trophies) if (t.id == id) AchievementToast.Show(t);
    }

    static int specialsThisChapter;

    public static void OnPlayerSpecial(StorySpecial.Kind kind)
    {
        specialsThisChapter++;
        Unlock("s_first");
        if (kind == StorySpecial.Kind.Rasengan) Unlock("s_rasengan");
        if (kind == StorySpecial.Kind.GiantFist) Unlock("s_fist");
        if (kind == StorySpecial.Kind.SoulPunisher) Unlock("s_soul");
        if (kind == StorySpecial.Kind.IronSword) Unlock("s_guts");
        PlayerPrefs.SetInt("CBS_Fired_" + kind, 1);
        bool all = true;
        foreach (var k in StorySpecial.PlayerKinds) if (PlayerPrefs.GetInt("CBS_Fired_" + k, 0) == 0) all = false;
        if (all) Unlock("s_arsenal");
    }
}

/// <summary>
/// The story's enemy castles (same letters as LevelDesigns). Bigger and tougher than the normal levels:
/// every fight has its own castle.
/// </summary>
public static class StoryCastles
{
    // Chapter 1, fight 1: the Red King's stone hideout (8 x 8)
    public static readonly string[] Ch1Fort =
    {
        "..b..b..",
        "..SSSS..",
        "..P..P..",
        "..P..P..",
        ".LLLLLL.",
        ".s....s.",
        "dsPK.Psd",
        "dsPK.Psd",
    };

    // Chapter 1, fight 2: Sasuke's iron-topped fort (8 x 8)
    public static readonly string[] SasukeFort =
    {
        "..b..b..",
        "..MMMM..",
        "..I..I..",
        "..I..I..",
        ".NNNNNN.",
        ".gm..mg.",
        "dmIK.Imd",
        "dmIK.Imd",
    };

    // Chapter 2: Akainu's magma fort (12 x 10)
    public static readonly string[] AkainuFort =
    {
        "....b..b....",
        "....SSSS....",
        "....P..P....",
        "....P..P....",
        "..LLLLLLLLL.",
        "..s..P..s.s.",
        "..s..P..s.s.",
        "..SSSSSSSSSS",
        "d.P.mK.mP.sx",
        "d.P.mK.mP.sx",
    };

    // Chapter 3: Valentine's citadel (12 x 10)
    public static readonly string[] ValentineCitadel =
    {
        "..b..bb..b..",
        "..s.MMMM.s..",
        "..s.m..m.s..",
        "..s.m..m.s..",
        "..LLLLLLSS..",
        "..P..P...P..",
        "..P..P.g.P..",
        "..SSSSSSSS..",
        "DDP.mK.mP.x.",
        "DDP.mK.mP.x.",
    };

    // Chapter 4: Broly's arena (12 x 12)
    public static readonly string[] BrolyArena =
    {
        "...b.bb.b...",
        "...SSSSSS...",
        "...P.P..P...",
        "...P.P..P...",
        "..NNNNNNNNN.",
        "..m..g...m..",
        "..m..g...m..",
        "..LLLLLLLLL.",
        "..P..P.s.P..",
        "..P..P.s.P..",
        "EESSsK.sSSSS",
        "EEs.sK.s.s.x",
    };

    // Chapter 5, fight 1: Frieza and Cooler's fortress (16 x 16)
    public static readonly string[] FriezaFortress =
    {
        "..b..........b..",
        "..s...bbbb...s..",
        "..s...MMMM...s..",
        "..s...m..m...s..",
        "..s...m..m...s..",
        "..SS.NNNNNN.SS..",
        "..P..P....P..P..",
        "..P..P....P..P..",
        "..LLLLLLLLLLLL..",
        "..s..m.gg.m..s..",
        "..s..m.gg.m..s..",
        "..SSSSSSSSSSSS..",
        "DD.P.P.K.sP.P.x.",
        "DD.P.P.K.sP.P.x.",
    };

    // Chapter 5, fight 2: the Red King's new castle (16 x 16)
    public static readonly string[] RedKingNewCastle =
    {
        ".....b....b.....",
        ".....MMMMMM.....",
        ".....I.I..I.....",
        ".....I.I..I.....",
        "...b.NNNNNN.b...",
        "...s.m.gg.m.s...",
        "...s.m.gg.m.s...",
        "...SSSSSSSSSS...",
        "...P..dK..d.P...",
        "...P..sK..s.P...",
        "..SSSSSSSSSSSS..",
    };

    // Final chapter, fight 1: the PS5 tower (16 x 16)
    public static readonly string[] PS5Tower =
    {
        ".......bb.......",
        ".......MM.......",
        ".......mm.......",
        ".......mm.......",
        "......SSSS......",
        "......I..I......",
        "......I..I......",
        ".....NNNNNN.....",
        ".....m.gg.m.....",
        ".....m.gg.m.....",
        "...b.SSSSSS.b...",
        "...s.P.s..P.s...",
        "...s.P.s..P.s...",
        "..LLLLLLLLLLLL..",
        "DD.P..sK.s..P.x.",
        "DD.P..sK.s..P.x.",
    };

    // Final chapter, fight 2: Griffith's keep (16 x 16)
    public static readonly string[] GriffithKeep =
    {
        "......b..b......",
        "......MMMM......",
        "......I..I......",
        "......I..I......",
        "....EENNNEE.....",
        "....EE.g.EE.....",
        "....SS.SS.SS....",
        "....P..PP..P....",
        "....P..PP..P....",
        "...LLLLLLLLL....",
        "..b.s...s..s.b..",
        "..s.P...K..P.s..",
        "..s.P...K..P.s..",
        "DDNNNNNNNNNNNN..",
        "DDm.m.m.m.m.mm..",
    };
}
