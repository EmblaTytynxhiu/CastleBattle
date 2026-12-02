using UnityEngine;

/// <summary>
/// THE ROYAL SHOP (LEVELS only). Win levels to earn gold, spend it on upgrades that make the
/// Red King's army stronger in every level. Saved in PlayerPrefs.
/// </summary>
public static class Shop
{
    public enum Upgrade { StoneWalls, RoyalArmour, AmmoStore, HeavyShot, BigPowder, ExtraPieces, GoldMine, RoyalMedic }

    public struct Def
    {
        public Upgrade id;
        public string title, info, per;
        public int[] cost;        // price of level 1, 2, 3
    }

    public static readonly Def[] All =
    {
        new Def { id = Upgrade.StoneWalls,  title = "STONE WALLS",   info = "Stone and metal pieces are tougher", per = "+15% health",  cost = new[] { 60, 120, 220 } },
        new Def { id = Upgrade.RoyalArmour, title = "ROYAL ARMOUR",  info = "Your King can take more hits",       per = "+25% King health", cost = new[] { 80, 150, 260 } },
        new Def { id = Upgrade.AmmoStore,   title = "AMMO STORE",    info = "More special ammo every battle",     per = "+1 of each",   cost = new[] { 70, 140, 240 } },
        new Def { id = Upgrade.HeavyShot,   title = "HEAVY SHOT",    info = "Every shot hits harder",             per = "+10% damage",  cost = new[] { 90, 170, 280 } },
        new Def { id = Upgrade.BigPowder,   title = "BIG POWDER",    info = "Your weapon throws further",         per = "+6% power",    cost = new[] { 60, 120, 200 } },
        new Def { id = Upgrade.ExtraPieces, title = "MASON'S GUILD", info = "Place more pieces in your square",   per = "+3 pieces",    cost = new[] { 50, 110, 190 } },
        new Def { id = Upgrade.GoldMine,    title = "GOLD MINE",     info = "More gold for every level you win",  per = "+20% gold",    cost = new[] { 80, 160, 300 } },
        new Def { id = Upgrade.RoyalMedic,  title = "ROYAL MEDIC",   info = "Your King heals a little every turn", per = "+4% health a turn", cost = new[] { 90, 180, 320 } },
    };

    public const int MaxLevel = 3;
    const string GoldKey = "CB_Gold";

    public static int Gold
    {
        get => PlayerPrefs.GetInt(GoldKey, 0);
        private set { PlayerPrefs.SetInt(GoldKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static void AddGold(int amount) { Gold = Gold + amount; }

    public static int LevelOf(Upgrade u) => Mathf.Clamp(PlayerPrefs.GetInt("CB_Shop_" + u, 0), 0, MaxLevel);

    public static int NextCost(Upgrade u)
    {
        int lvl = LevelOf(u);
        if (lvl >= MaxLevel) return -1;
        foreach (var d in All) if (d.id == u) return d.cost[lvl];
        return -1;
    }

    /// <summary>Buys the next level of an upgrade. False if it is maxed or there is not enough gold.</summary>
    public static bool Buy(Upgrade u)
    {
        int cost = NextCost(u);
        if (cost < 0 || Gold < cost) return false;
        Gold -= cost;
        PlayerPrefs.SetInt("CB_Shop_" + u, LevelOf(u) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetAll()
    {
        foreach (var d in All) PlayerPrefs.DeleteKey("CB_Shop_" + d.id);
        PlayerPrefs.DeleteKey(GoldKey);
        PlayerPrefs.Save();
    }

    /// <summary>Gold for winning a level: more for more stars, extra for a first win and for bosses.</summary>
    public static int Reward(int level, int stars, bool firstWin)
    {
        int g = 15 + stars * 10;
        if (firstWin) g += 25;
        if (MatchSettings.IsBossLevel(level)) g += 50;
        return g;
    }

    // ------------------------------------------------------------------ the effects

    public static float BlockHealthMul => 1f + 0.15f * LevelOf(Upgrade.StoneWalls);
    public static float KingHealthMul => 1f + 0.25f * LevelOf(Upgrade.RoyalArmour);
    public static int ExtraAmmo => LevelOf(Upgrade.AmmoStore);
    public static float DamageMul => 1f + 0.10f * LevelOf(Upgrade.HeavyShot);
    public static float PowerMul => 1f + 0.06f * LevelOf(Upgrade.BigPowder);
    public static int ExtraPieces => 3 * LevelOf(Upgrade.ExtraPieces);
    public static float GoldMul => 1f + 0.2f * LevelOf(Upgrade.GoldMine);
    public static float MedicPerTurn => 0.04f * LevelOf(Upgrade.RoyalMedic);

    // ================================================================== SUPPLIES (bought, used up in the next level)

    public enum Supply { ExtraLife, KingPotion, AmmoCrate, MasonPack, GoldScroll, WoodBundle, StoneBundle, MetalBundle, SpecialBundle }

    public struct SupplyDef
    {
        public Supply id;
        public string title, info;
        public int cost;
        public bool material;      // shown on the MATERIALS page
    }

    public static readonly SupplyDef[] Supplies =
    {
        new SupplyDef { id = Supply.ExtraLife,     title = "EXTRA LIFE",     info = "Your King gets back up once when he is beaten", cost = 120 },
        new SupplyDef { id = Supply.KingPotion,    title = "KING'S POTION",  info = "+50% King health for one level",               cost = 50 },
        new SupplyDef { id = Supply.AmmoCrate,     title = "AMMO CRATE",     info = "+2 of every special ammo for one level",       cost = 60 },
        new SupplyDef { id = Supply.GoldScroll,    title = "GOLD SCROLL",    info = "Double gold from your next win",               cost = 45 },
        new SupplyDef { id = Supply.MasonPack,     title = "MASON'S PACK",   info = "+5 pieces in your square for one level",       cost = 40, material = true },
        new SupplyDef { id = Supply.WoodBundle,    title = "WOOD BUNDLE",    info = "+2 of every wood piece (+3 pieces) for one level",   cost = 25, material = true },
        new SupplyDef { id = Supply.StoneBundle,   title = "STONE BUNDLE",   info = "+2 of every stone piece (+3 pieces) for one level",  cost = 40, material = true },
        new SupplyDef { id = Supply.MetalBundle,   title = "METAL BUNDLE",   info = "+2 of every metal piece (+3 pieces) for one level",  cost = 60, material = true },
        new SupplyDef { id = Supply.SpecialBundle, title = "SPECIAL CHEST",  info = "+1 of every special piece (+3 pieces) for one level", cost = 80, material = true },
    };

    public const int MaxStock = 9;

    /// <summary>Supplies are for LEVELS only (not the story chapters).</summary>
    public static bool SuppliesActive => MatchSettings.Mode == MatchMode.Level && !StoryMode.Active;

    public static int Owned(Supply s) => Mathf.Clamp(PlayerPrefs.GetInt("CB_Supply_" + s, 0), 0, MaxStock);
    static void SetOwned(Supply s, int n) { PlayerPrefs.SetInt("CB_Supply_" + s, Mathf.Clamp(n, 0, MaxStock)); PlayerPrefs.Save(); }

    public static int CostOf(Supply s) { foreach (var d in Supplies) if (d.id == s) return d.cost; return 0; }

    /// <summary>Buys one. False if there is not enough gold or the stock is full.</summary>
    public static bool BuySupply(Supply s)
    {
        int cost = CostOf(s);
        if (Owned(s) >= MaxStock || Gold < cost) return false;
        Gold -= cost;
        SetOwned(s, Owned(s) + 1);
        return true;
    }

    /// <summary>Uses one up (true if you had one).</summary>
    public static bool UseSupply(Supply s)
    {
        if (!SuppliesActive || Owned(s) <= 0) return false;
        SetOwned(s, Owned(s) - 1);
        return true;
    }

    /// <summary>Start of building in a level: MASON'S PACK and the material bundles. Returns what was used (or "").</summary>
    public static string ApplyBuildSupplies(ResourcePanel panel)
    {
        if (panel == null || !SuppliesActive) return "";
        var used = new System.Collections.Generic.List<string>();
        if (UseSupply(Supply.MasonPack)) { panel.piecesLeft += 5; used.Add("MASON'S PACK"); }
        Supply[] bundles = { Supply.WoodBundle, Supply.StoneBundle, Supply.MetalBundle, Supply.SpecialBundle };
        string[] names = { "WOOD", "STONE", "METAL", "SPECIAL" };
        for (int c = 0; c < bundles.Length; c++)
        {
            if (panel.categories == null || c >= panel.categories.Length || !UseSupply(bundles[c])) continue;
            panel.AddToCategory(c, c == 3 ? 1 : 2);
            panel.piecesLeft += 3;
            used.Add(names[c]);
        }
        panel.RefreshAll();
        return used.Count == 0 ? "" : "SUPPLIES: " + string.Join(" + ", used.ToArray());
    }

    /// <summary>Gold for a win with the GOLD MINE and a GOLD SCROLL (used up) added.</summary>
    public static int FinalReward(int level, int stars, bool firstWin, out bool scroll)
    {
        int g = Mathf.RoundToInt(Reward(level, stars, firstWin) * GoldMul);
        scroll = UseSupply(Supply.GoldScroll);
        if (scroll) g *= 2;
        return g;
    }
}
