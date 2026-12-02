using UnityEngine;

/// <summary>
/// Lifetime statistics for the STATISTICS screen (saved in PlayerPrefs, like the stars).
/// Only the human players' shots count; in 1 V 1 both players count.
/// </summary>
public static class Stats
{
    const string P = "CB_Stat_";
    public const int AmmoKinds = 11;

    static int Get(string k) => PlayerPrefs.GetInt(P + k, 0);
    static void Add(string k, int n = 1) { PlayerPrefs.SetInt(P + k, Get(k) + n); }

    public static int Shots => Get("Shots");
    public static int Hits => Get("Hits");
    public static int KingsToppled => Get("Kings");
    public static int Battles => Get("Battles");
    public static int Wins => Get("Wins");
    public static int Losses => Get("Losses");
    public static int BlocksDestroyed => Get("Blocks");
    public static int AmmoUsed(AmmoType t) => Get("Ammo" + (int)t);
    public static float LongestShot => PlayerPrefs.GetFloat(P + "Longest", 0f);

    /// <summary>Hits per shot, 0..100 %.</summary>
    public static int AccuracyPercent => Shots > 0 ? Mathf.RoundToInt(100f * Hits / Shots) : 0;

    public static AmmoType FavouriteAmmo
    {
        get
        {
            int best = -1; AmmoType fav = AmmoType.Cannonball;
            for (int i = 0; i < AmmoKinds; i++)
            {
                int n = AmmoUsed((AmmoType)i);
                if (n > best) { best = n; fav = (AmmoType)i; }
            }
            return fav;
        }
    }

    public static void RecordShot(AmmoType t) { Add("Shots"); Add("Ammo" + (int)t); }

    /// <summary>A shot hit the enemy castle or King. distance = how far it flew (world units = grid squares).</summary>
    public static void RecordHit(float distance)
    {
        Add("Hits");
        Achievements.OnLongHit(distance);
        if (distance > LongestShot) PlayerPrefs.SetFloat(P + "Longest", distance);
    }

    public static void RecordBlockDestroyed() { Add("Blocks"); }

    /// <summary>End of a battle. humanWon = the (first) human player won; toppled = an enemy King went down.</summary>
    public static void RecordBattle(bool humanWon, bool toppledEnemy)
    {
        Add("Battles");
        Add(humanWon ? "Wins" : "Losses");
        if (toppledEnemy) Add("Kings");
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        foreach (var k in new[] { "Shots", "Hits", "Kings", "Battles", "Wins", "Losses", "Blocks" }) PlayerPrefs.DeleteKey(P + k);
        for (int i = 0; i < AmmoKinds; i++) PlayerPrefs.DeleteKey(P + "Ammo" + i);
        PlayerPrefs.DeleteKey(P + "Longest");
        PlayerPrefs.Save();
    }

    public static string AmmoName(AmmoType t)
    {
        switch (t)
        {
            case AmmoType.StoneBall: return "STONE BALL";
            case AmmoType.Fire: return "FIRE SHOT";
            case AmmoType.Explosive: return "BARREL";
            case AmmoType.Chain: return "CHAIN SHOT";
            case AmmoType.Split: return "SPLIT SHOT";
            case AmmoType.Boulder: return "BOULDER";
            case AmmoType.Bouncy: return "BOUNCY BALL";
            case AmmoType.GrapeShot: return "GRAPE SHOT";
            case AmmoType.Bolt: return "BALLISTA BOLT";
            case AmmoType.Anvil: return "ANVIL";
            default: return "CANNONBALL";
        }
    }
}
