using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ANIME POWERS for 1 V 1 and SKIRMISH.
/// Pick them on the ARMY SETUP screen (ANIME tab next to SPECIAL), or while you build your castle
/// (the RESOURCES panel has the same ANIME tab next to SPECIAL). Both show ALL the powers -
/// the Blue King's crew AND the Red King's crew. Pick up to 4 of them; in the battle each one can be used twice
/// (pick it on your turn, then fire as usual). In SKIRMISH the computer picks its own powers if you took any.
/// Your picks are remembered for next time.
/// </summary>
public static class AnimePowers
{
    /// <summary>The most of one power you can take (same as the pieces in ARMY SETUP).</summary>
    public const int MaxEach = 20;

    /// <summary>Every power, in the order of the ANIME tab (Blue King's crew first, then the Red King's crew).</summary>
    public static readonly StorySpecial.Kind[] All =
    {
        StorySpecial.Kind.Rasengan, StorySpecial.Kind.GiantFist, StorySpecial.Kind.SteelBall, StorySpecial.Kind.SoulPunisher,
        StorySpecial.Kind.GreenBomb, StorySpecial.Kind.CrescentSlash, StorySpecial.Kind.IronSword,
        StorySpecial.Kind.ControllerBomb, StorySpecial.Kind.Chidori, StorySpecial.Kind.Lava, StorySpecial.Kind.DirtyDeeds,
        StorySpecial.Kind.Supernova, StorySpecial.Kind.DeathDisc, StorySpecial.Kind.PurpleBlast, StorySpecial.Kind.FeatherSlash
    };

    static readonly string[] Owners =
    {
        "NARUTO", "LUFFY", "JOHNNY + GYRO", "GOGETA", "BROLY", "ICHIGO", "GUTS",
        "RED KING", "SASUKE", "AKAINU", "VALENTINE", "COOLER", "FRIEZA", "AIZEN", "GRIFFITH"
    };

    public static string Owner(StorySpecial.Kind k)
    {
        int i = System.Array.IndexOf(All, k);
        return i >= 0 ? Owners[i] : "";
    }

    public static bool IsRedCrew(StorySpecial.Kind k) => System.Array.IndexOf(All, k) >= 7;

    /// <summary>Only in 1 V 1 and SKIRMISH (never in LEVELS, the TUTORIAL or the story).</summary>
    public static bool AppliesTo() =>
        MatchSettings.HasChoice && !MatchSettings.Sandbox && (MatchSettings.Mode == MatchMode.OneVsOne || MatchSettings.Mode == MatchMode.Skirmish);

    // ---------------------------------------------------------------- how many of each power, per team (remembered)

    static readonly int[][] counts = { new int[15], new int[15] };

    public static int Count(int team, StorySpecial.Kind k)
    {
        int i = System.Array.IndexOf(All, k);
        return i >= 0 ? counts[Mathf.Clamp(team, 0, 1)][i] : 0;
    }

    public static void Change(int team, StorySpecial.Kind k, int d)
    {
        int i = System.Array.IndexOf(All, k);
        if (i < 0) return;
        var c = counts[Mathf.Clamp(team, 0, 1)];
        c[i] = Mathf.Clamp(c[i] + d, 0, MaxEach);
        Save(team);
    }

    public static void ClearAll(int team)
    {
        var c = counts[Mathf.Clamp(team, 0, 1)];
        for (int i = 0; i < c.Length; i++) c[i] = 0;
        Save(team);
    }

    public static int Total(int team) { int n = 0; foreach (var v in counts[Mathf.Clamp(team, 0, 1)]) n += v; return n; }

    /// <summary>The powers this team brings (count above 0).</summary>
    public static List<StorySpecial.Kind> Picks(int team)
    {
        var list = new List<StorySpecial.Kind>();
        for (int i = 0; i < All.Length; i++) if (counts[Mathf.Clamp(team, 0, 1)][i] > 0) list.Add(All[i]);
        return list;
    }

    public static void LoadPicks()
    {
        for (int t = 0; t < 2; t++)
        {
            var parts = PlayerPrefs.GetString("CB_AnimeCounts_" + t, "").Split(',');
            for (int i = 0; i < All.Length; i++)
            {
                int v = 0;
                if (i < parts.Length) int.TryParse(parts[i], out v);
                counts[t][i] = Mathf.Clamp(v, 0, MaxEach);
            }
        }
    }

    static void Save(int team)
    {
        var c = counts[Mathf.Clamp(team, 0, 1)];
        var parts = new string[c.Length];
        for (int i = 0; i < c.Length; i++) parts[i] = c[i].ToString();
        PlayerPrefs.SetString("CB_AnimeCounts_" + Mathf.Clamp(team, 0, 1), string.Join(",", parts));
        PlayerPrefs.Save();
    }

    /// <summary>The computer's powers: a few random ones, about as many uses as the player brought.</summary>
    public static void RandomPicks(int team, int totalUses)
    {
        var c = counts[Mathf.Clamp(team, 0, 1)];
        for (int i = 0; i < c.Length; i++) c[i] = 0;
        int n = Mathf.Clamp(totalUses, 4, 40);
        for (int k = 0; k < n; k++) c[Random.Range(0, c.Length)]++;
        // not saved: the computer picks fresh every battle
    }
}

/// <summary>Runs ANIME POWERS in a 1 V 1 / SKIRMISH match: the ANIME tab while building, the power buttons in battle.</summary>
public class AnimeMatch : MonoBehaviour
{
    GameManager gm;
    readonly StorySpecialHud[] huds = new StorySpecialHud[2];
    readonly bool[] wasFired = new bool[2];
    bool started;
    int aiUses;

    // the ANIME tab
    ResourcePanel rp;
    Image animeTab;
    RectTransform picker;
    bool pickerOpen;
    BuildManager lastBuilder;

    public static void Begin(GameManager gm)
    {
        var m = new GameObject("AnimeMatch").AddComponent<AnimeMatch>();
        m.gm = gm;
        AnimePowers.LoadPicks();
    }

    void Update()
    {
        if (gm == null) return;
        try { Tick(); }
        catch (System.Exception ex) { Debug.LogError("[Anime] " + ex); enabled = false; }
    }

    void Tick()
    {
        // ---- building: the ANIME tab in the RESOURCES panel
        if (gm.IsBuilding)
        {
            if (rp == null && gm.resourcePanel != null) MakeTab(gm.resourcePanel);
            if (rp != null && rp.builder != lastBuilder) { lastBuilder = rp.builder; ClosePicker(); }   // the next player builds
            return;
        }
        if (pickerOpen) ClosePicker();

        // ---- the battle
        if (!started)
        {
            if (!Block.DamageEnabled || gm.IsEnding) return;
            started = true;
            ArmyAmmo.Apply(gm.redCannon);                                  // the special ammo from ARMY SETUP
            ArmyAmmo.Apply(gm.blueCannon);
            bool anyone = AnimePowers.Total(0) > 0 || AnimePowers.Total(1) > 0;
            if (!anyone) { enabled = false; return; }                      // nobody took a power: a normal battle
            for (int t = 0; t < 2; t++)
            {
                if (!gm.IsHumanTeam(t)) { AnimePowers.RandomPicks(t, AnimePowers.Total(1 - t)); aiUses = AnimePowers.Total(t); }   // the computer brings powers too
                if (!gm.IsHumanTeam(t) || AnimePowers.Total(t) == 0) continue;
                var kinds = AnimePowers.Picks(t);
                huds[t] = StorySpecialHud.Create(this, kinds.ToArray());
                foreach (var k in kinds) huds[t].SetUses(k, AnimePowers.Count(t, k));
                huds[t].SetHeader(t == 0 ? "RED KING · ANIME" : "BLUE KING · ANIME");
            }
            StorySpecial.ShowShout("ANIME POWERS!", new Color(0.8f, 0.55f, 1f));
        }

        for (int t = 0; t < 2; t++)
        {
            var cannon = t == 0 ? gm.redCannon : gm.blueCannon;
            if (cannon == null) continue;
            bool canAim = !gm.IsEnding && gm.CurrentTeam == t && cannon.IsHumanTurn && Time.timeScale > 0f;
            if (huds[t] != null) huds[t].SetVisible(canAim);
            bool fired = cannon.HasFired;
            if (fired && !wasFired[t]) StartCoroutine(OnFired(t));
            wasFired[t] = fired;
        }
        if (gm.IsEnding) foreach (var h in huds) if (h != null) h.Hide();
    }

    System.Collections.IEnumerator OnFired(int team)
    {
        StorySpecial.Kind? kind = null;
        if (huds[team] != null) kind = huds[team].TakeArmed();
        else if (!gm.IsHumanTeam(team) && aiUses > 0 && Random.value < 0.6f)
        {
            var list = AnimePowers.Picks(team);                              // the computer uses its powers
            if (list.Count > 0) { kind = list[Random.Range(0, list.Count)]; aiUses--; }
        }
        if (kind == null) yield break;
        RefundAmmo(team == 0 ? gm.redCannon : gm.blueCannon);
        for (int i = 0; i < 10; i++)
        {
            var shot = StorySpecial.NewestShot(team);
            if (shot != null) { StorySpecial.Attach(shot, kind.Value); yield break; }
            yield return null;
        }
    }

    /// <summary>An anime power rode on this shot: the special ammo that was picked is not used up.</summary>
    public static void RefundAmmo(CannonController c)
    {
        if (c == null || c.ammo == null) return;
        int i = (int)c.LastShotAmmo;
        if (i > 0 && i < c.ammo.Length) c.ammo[i]++;
    }

    // ================================================================ the ANIME tab (RESOURCES panel)

    AnimePickerGrid grid;

    void MakeTab(ResourcePanel panel)
    {
        if (panel.tabs == null || panel.tabs.Length < 4 || panel.tabs[3] == null) return;
        rp = panel;
        lastBuilder = rp.builder;

        // a wider background so five tabs and the 15 powers fit nicely inside the frame
        var bg = rp.transform.Find("Panel") as RectTransform;
        if (bg != null) bg.sizeDelta = new Vector2(Mathf.Max(bg.sizeDelta.x, 920f), bg.sizeDelta.y);

        // five tabs in a row
        var t0 = panel.tabs[0].rectTransform;
        var t3 = panel.tabs[3].rectTransform;
        float centre = (t0.anchoredPosition.x + t3.anchoredPosition.x) * 0.5f;
        float y = t0.anchoredPosition.y;
        const float step = 150f, scale = 0.78f;
        for (int i = 0; i < 4; i++)
        {
            var r = panel.tabs[i].rectTransform;
            r.anchoredPosition = new Vector2(centre + (i - 2) * step, y);
            r.localScale = Vector3.one * scale;
            var b = panel.tabs[i].GetComponent<Button>();
            if (b != null) b.onClick.AddListener(ClosePicker);               // WOOD / STONE / METAL / SPECIAL close the ANIME page
        }

        var copy = Instantiate(panel.tabs[3].gameObject, panel.tabs[3].transform.parent, false);
        copy.name = "Tab_Anime";
        animeTab = copy.GetComponent<Image>();
        animeTab.sprite = AnimePickerGrid.TabSprite(false);
        var art = animeTab.rectTransform;
        art.anchoredPosition = new Vector2(centre + 2 * step, y);
        art.localScale = Vector3.one * scale;
        var ab = copy.GetComponent<Button>();
        if (ab == null) ab = copy.AddComponent<Button>();
        ab.onClick = new Button.ButtonClickedEvent();                       // drop the copied SPECIAL action
        ab.onClick.AddListener(OpenPicker);
        animeTab.raycastTarget = true;

        // the page sits where the 12 piece slots are
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var sl in rp.slots)
        {
            if (sl == null) continue;
            var pos = sl.rectTransform.anchoredPosition;
            min = Vector2.Min(min, pos); max = Vector2.Max(max, pos);
        }
        var a = rp.slots[0].rectTransform;
        var go = new GameObject("AnimePicker", typeof(RectTransform));
        picker = (RectTransform)go.transform;
        picker.SetParent(rp.slots[0].transform.parent, false);
        picker.anchorMin = a.anchorMin; picker.anchorMax = a.anchorMax; picker.pivot = new Vector2(0.5f, 0.5f);
        picker.anchoredPosition = (min + max) * 0.5f;
        float rowStep = Mathf.Max(140f, Mathf.Abs(max.y - min.y) / 2f);
        picker.sizeDelta = new Vector2(760f, rowStep * 2f + 200f);

        Font font = rp.infoTitle != null ? rp.infoTitle.font : StoryUI.Font;
        var spots = new Vector2[AnimePowers.All.Length];
        for (int i = 0; i < spots.Length; i++)
            spots[i] = new Vector2((i % 5 - 2) * 140f, rowStep - (i / 5) * rowStep - 10f);
        Sprite badge = rp.slotBadges != null && rp.slotBadges.Length > 0 && rp.slotBadges[0] != null ? rp.slotBadges[0].GetComponent<Image>().sprite : null;
        grid = AnimePickerGrid.Build(picker, spots, 112f, 140f, font, 17, rp.slotNormal, rp.slotLocked,
                                     new Vector2(0f, rowStep + 88f), 28, () => Team, OnPicked, null, null, null, badge, true);
        picker.gameObject.SetActive(false);
        Debug.Log("[Anime] ANIME tab added to the RESOURCES panel");
    }

    int Team => rp != null && rp.builder != null ? rp.builder.team : 0;

    void OnPicked()
    {
        if (rp == null) return;
        if (rp.infoTitle) rp.infoTitle.text = "ANIME POWERS";
        if (rp.infoText) rp.infoText.text = "Your powers for this battle  ·  change them in ARMY SETUP";
    }

    void OpenPicker()
    {
        if (rp == null) return;
        pickerOpen = true;
        for (int i = 0; i < rp.tabs.Length; i++)
            if (rp.tabs[i] && rp.tabInactive != null && i < rp.tabInactive.Length) rp.tabs[i].sprite = rp.tabInactive[i];
        animeTab.sprite = AnimePickerGrid.TabSprite(true);
        foreach (var sl in rp.slots) if (sl) sl.gameObject.SetActive(false);
        picker.gameObject.SetActive(true);
        picker.SetAsLastSibling();
        grid.Refresh();
        OnPicked();
    }

    void ClosePicker()
    {
        if (!pickerOpen || rp == null) return;
        pickerOpen = false;
        if (animeTab) animeTab.sprite = AnimePickerGrid.TabSprite(false);
        if (picker) picker.gameObject.SetActive(false);
        foreach (var sl in rp.slots) if (sl) sl.gameObject.SetActive(true);
        rp.SelectTab(rp.CurrentCategory);                                  // puts the tab pictures and slots back
    }

    void OnDestroy()
    {
        foreach (var h in huds) if (h != null) Destroy(h.gameObject);
    }
}

/// <summary>
/// The 15 powers with how many of each you take (used by the RESOURCES panel and the ARMY SETUP screen).
///   ARMY SETUP:   [ - ] count [ + ] under each power, just like the pieces
///   RESOURCES:    click a power = one more, right-click = one less
/// </summary>
public interface ICountSource
{
    int Length { get; }
    string Name(int i);
    Sprite Icon(int i);
    Color NameColor(int i);
    int Get(int team, int i);
    void Change(int team, int i, int d);
    int Total(int team);
    string Sound(int i, int d);
    string Title(int team);
}

/// <summary>The 15 anime powers, counted per team.</summary>
public class AnimeSource : ICountSource
{
    public int Length => AnimePowers.All.Length;
    public string Name(int i) => AnimePowers.Owner(AnimePowers.All[i]);
    public Sprite Icon(int i) => StoryUI.Art(StorySpecial.Get(AnimePowers.All[i]).icon);
    public Color NameColor(int i) => AnimePowers.IsRedCrew(AnimePowers.All[i]) ? new Color32(170, 40, 40, 255) : new Color32(30, 60, 150, 255);
    public int Get(int team, int i) => AnimePowers.Count(team, AnimePowers.All[i]);
    public void Change(int team, int i, int d) => AnimePowers.Change(team, AnimePowers.All[i], d);
    public int Total(int team) => AnimePowers.Total(team);
    public string Sound(int i, int d) => d > 0 ? StorySpecial.Get(AnimePowers.All[i]).launch : "poof";
    public string Title(int team) => "ANIME POWERS  ·  " + Total(team) + " USES";
}

/// <summary>The special ammo (everything except the endless cannonball), the same for both players.</summary>
public class AmmoSource : ICountSource
{
    public int Length => ArmyAmmo.Kinds.Length;
    public string Name(int i) => Stats.AmmoName(ArmyAmmo.Kinds[i]);
    public Sprite Icon(int i) => Projectile.Icon(ArmyAmmo.Kinds[i]);
    public Color NameColor(int i) => new Color32(58, 36, 20, 255);
    public int Get(int team, int i) => ArmyAmmo.Get(ArmyAmmo.Kinds[i]);
    public void Change(int team, int i, int d) => ArmyAmmo.Change(ArmyAmmo.Kinds[i], d);
    public int Total(int team) => ArmyAmmo.Total;
    public string Sound(int i, int d) => d > 0 ? "steel_launch" : "poof";
    public string Title(int team) => "SPECIAL AMMO  ·  " + Total(team) + " SHOTS";
}

/// <summary>
/// SPECIAL AMMO for 1 V 1 and SKIRMISH: how many of each special ammo both cannons get (ARMY SETUP, AMMO tab).
/// Until you change it, the cannons keep their normal amounts.
/// </summary>
public static class ArmyAmmo
{
    public const int MaxEach = 20;
    const string Key = "CB_ArmyAmmo";

    public static readonly AmmoType[] Kinds =
    {
        AmmoType.StoneBall, AmmoType.Fire, AmmoType.Explosive, AmmoType.Chain, AmmoType.Split,
        AmmoType.Boulder, AmmoType.Bouncy, AmmoType.GrapeShot, AmmoType.Bolt, AmmoType.Anvil
    };
    static readonly int[] Defaults = { 3, 2, 2, 2, 2, 1, 2, 2, 2, 1 };
    static int[] counts;

    static void Load()
    {
        if (counts != null) return;
        counts = (int[])Defaults.Clone();
        var parts = PlayerPrefs.GetString(Key, "").Split(',');
        for (int i = 0; i < counts.Length && i < parts.Length; i++)
        {
            int v;
            if (int.TryParse(parts[i], out v)) counts[i] = Mathf.Clamp(v, 0, MaxEach);
        }
    }

    public static bool IsSet => PlayerPrefs.HasKey(Key);

    public static int Get(AmmoType t) { Load(); int i = System.Array.IndexOf(Kinds, t); return i >= 0 ? counts[i] : 0; }

    public static void Change(AmmoType t, int d)
    {
        Load();
        int i = System.Array.IndexOf(Kinds, t);
        if (i < 0) return;
        counts[i] = Mathf.Clamp(counts[i] + d, 0, MaxEach);
        Save();
    }

    public static void ClearAll() { Load(); for (int i = 0; i < counts.Length; i++) counts[i] = 0; Save(); }

    public static int Total { get { Load(); int n = 0; foreach (var v in counts) n += v; return n; } }

    static void Save()
    {
        var parts = new string[counts.Length];
        for (int i = 0; i < counts.Length; i++) parts[i] = counts[i].ToString();
        PlayerPrefs.SetString(Key, string.Join(",", parts));
        PlayerPrefs.Save();
    }

    /// <summary>Gives a cannon these amounts (only once you've changed them in ARMY SETUP).</summary>
    public static void Apply(CannonController c)
    {
        if (c == null || c.ammo == null || !IsSet) return;
        Load();
        for (int i = 0; i < Kinds.Length; i++)
        {
            int idx = (int)Kinds[i];
            if (idx < c.ammo.Length) c.ammo[idx] = counts[i];
        }
    }
}

public class AnimePickerGrid : MonoBehaviour
{
    readonly List<Image> frames = new List<Image>();
    readonly List<Text> countTexts = new List<Text>();
    readonly List<Image> icons = new List<Image>();
    Sprite normal, empty;
    Text title;
    System.Func<int> team;
    System.Action changed;
    ICountSource src;

    public static Sprite TabSprite(bool active) => StoryUI.Art(active ? "Tab_Anime_Active" : "Tab_Anime_Inactive");

    /// <param name="stepButtons">a - and + button to copy (ARMY SETUP); null = click / right-click on the power instead</param>
    public static AnimePickerGrid Build(RectTransform parent, Vector2[] spots, float cell, float nameWidth, Font font, int nameSize,
                                        Sprite normal, Sprite empty, Vector2 titlePos, int titleSize,
                                        System.Func<int> team, System.Action changed,
                                        GameObject minusModel = null, GameObject plusModel = null, Text countModel = null, Sprite badge = null,
                                        bool readOnly = false, ICountSource source = null)
    {
        var g = parent.gameObject.AddComponent<AnimePickerGrid>();
        g.normal = normal; g.empty = empty; g.team = team; g.changed = changed;
        g.src = source ?? new AnimeSource();
        var src = g.src;
        if (titleSize > 0)
            g.title = MakeText("Title", parent, titlePos, new Vector2(900f, 36f), font, titleSize, new Color32(110, 80, 50, 255));
        bool steppers = minusModel != null && plusModel != null;
        for (int i = 0; i < src.Length && i < spots.Length; i++)
        {
            int kind = i;
            string label = src.Name(i);
            var c = new GameObject("Entry_" + label, typeof(RectTransform), typeof(Image));
            var crt = (RectTransform)c.transform;
            crt.SetParent(parent, false);
            crt.sizeDelta = new Vector2(cell, cell);
            crt.anchoredPosition = spots[i];
            var frame = c.GetComponent<Image>();
            frame.sprite = normal;
            frame.raycastTarget = true;
            if (!steppers && !readOnly)
            {
                var click = c.AddComponent<AnimeCellClick>();
                click.onLeft = () => g.Change(kind, +1);
                click.onRight = () => g.Change(kind, -1);
            }

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(crt, false);
            icon.sprite = src.Icon(i);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(cell * 0.72f, cell * 0.72f);
            icon.rectTransform.anchoredPosition = new Vector2(0f, cell * 0.04f);

            // the name: above the power when there are - / + buttons under it, otherwise under it
            float ny = steppers ? cell * 0.5f + 12f : -cell * 0.5f - 12f;
            var name = MakeText("Name", parent, spots[i] + new Vector2(0f, ny), new Vector2(nameWidth, 22f), font, nameSize, src.NameColor(i));
            name.text = label;
            var o = name.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.97f, 0.88f, 0.9f);
            o.effectDistance = new Vector2(1f, -1f);

            Text count;
            if (steppers)
            {
                float by = spots[i].y - cell * 0.5f - 22f;
                var minus = Instantiate(minusModel, parent, false);
                minus.name = "Minus_" + label;
                ((RectTransform)minus.transform).anchoredPosition = new Vector2(spots[i].x - cell * 0.5f + 2f, by);
                var mb = minus.GetComponent<Button>();
                mb.onClick = new Button.ButtonClickedEvent();
                mb.onClick.AddListener(() => g.Change(kind, -1));
                var plus = Instantiate(plusModel, parent, false);
                plus.name = "Plus_" + label;
                ((RectTransform)plus.transform).anchoredPosition = new Vector2(spots[i].x + cell * 0.5f - 2f, by);
                var pb = plus.GetComponent<Button>();
                pb.onClick = new Button.ButtonClickedEvent();
                pb.onClick.AddListener(() => g.Change(kind, +1));
                if (countModel != null)
                {
                    count = Instantiate(countModel, parent, false);
                    count.name = "Count_" + label;
                    count.rectTransform.anchoredPosition = new Vector2(spots[i].x, by);
                }
                else count = MakeText("Count", parent, new Vector2(spots[i].x, by), new Vector2(60f, 40f), font, 30, new Color32(58, 36, 20, 255));
            }
            else
            {
                // a count badge in the corner, like the piece slots
                var bgo = new GameObject("CountBadge", typeof(RectTransform), typeof(Image));
                var brt = (RectTransform)bgo.transform;
                brt.SetParent(crt, false);
                brt.sizeDelta = new Vector2(44f, 44f);
                brt.anchoredPosition = new Vector2(cell * 0.38f, cell * 0.38f);
                var bimg = bgo.GetComponent<Image>();
                bimg.sprite = badge;
                bimg.raycastTarget = false;
                if (badge == null) bimg.color = new Color(0.7f, 0.15f, 0.12f);
                count = MakeText("Count", brt, new Vector2(0f, 1f), new Vector2(44f, 36f), font, 22, new Color32(255, 246, 222, 255));
            }
            g.frames.Add(frame);
            g.icons.Add(icon);
            g.countTexts.Add(count);
        }
        return g;
    }

    public static Text MakeText(string n, Transform parent, Vector2 pos, Vector2 size, Font font, int fontSize, Color color)
    {
        var t = new GameObject(n, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        t.transform.SetParent(parent, false);
        t.rectTransform.sizeDelta = size;
        t.rectTransform.anchoredPosition = pos;
        t.font = font;
        t.fontSize = fontSize;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    void Change(int i, int d)
    {
        int t = team != null ? team() : 0;
        int before = src.Get(t, i);
        src.Change(t, i, d);
        if (src.Get(t, i) != before) StorySpecial.PlaySound(src.Sound(i, d), 0.35f);
        Refresh();
    }

    public void Refresh()
    {
        int t = team != null ? team() : 0;
        for (int i = 0; i < frames.Count; i++)
        {
            int n = src.Get(t, i);
            frames[i].sprite = n > 0 || empty == null ? normal : empty;
            icons[i].color = n > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            if (countTexts[i]) countTexts[i].text = n.ToString();
        }
        if (title) title.text = src.Title(t);
        if (changed != null) changed();
    }
}

/// <summary>Left click / right click on a power (RESOURCES panel).</summary>
public class AnimeCellClick : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
{
    public System.Action onLeft, onRight;

    public void OnPointerClick(UnityEngine.EventSystems.PointerEventData e)
    {
        if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) { if (onRight != null) onRight(); }
        else if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left) { if (onLeft != null) onLeft(); }
    }
}

/// <summary>
/// Two extra tabs on the ARMY SETUP screen (1 V 1 and SKIRMISH), after SPECIAL:
///   ANIME - how many of each anime power (1 V 1: for the Red King or the Blue King)
///   AMMO  - how many of each special ammo both cannons get
/// Both work like the piece tabs: [ - ] count [ + ] under each one, and ALL 0.
/// </summary>
public class AnimeArmyTab : MonoBehaviour
{
    class Page
    {
        public string name;
        public Image tab;
        public RectTransform root;
        public AnimePickerGrid grid;
        public ICountSource src;
        public bool perTeam;
        public System.Action clearAll;
    }

    ArmySetupPanel ap;
    readonly List<Page> pages = new List<Page>();
    Page open;
    Button forButton, clearButton, extraClear;
    Text forLabel;
    int team;
    int lastPieceTab;

    public static void Attach(ArmySetupPanel panel)
    {
        if (panel == null || panel.GetComponent<AnimeArmyTab>() != null) return;
        if (panel.tabs == null || panel.tabs.Length < 4 || panel.tabs[3] == null) return;
        AnimePowers.LoadPicks();
        var t = panel.gameObject.AddComponent<AnimeArmyTab>();
        t.ap = panel;
        t.Build();
        Debug.Log("[Anime] ANIME and AMMO tabs added to ARMY SETUP");
    }

    bool OneVsOne => ap.title != null && ap.title.text != null && ap.title.text.Contains("1 V 1");
    int CurrentTeam => open != null && open.perTeam && OneVsOne ? team : 0;

    void Build()
    {
        // six tabs in a row: a little narrower so they fit (the ALL 0 button moves right)
        float y = ap.tabs[0].rectTransform.anchoredPosition.y;
        const float step = 160f, first = -440f;
        var tabSize = new Vector2(152f, 88f);
        for (int i = 0; i < 4; i++)
        {
            var r = ap.tabs[i].rectTransform;
            r.anchoredPosition = new Vector2(first + i * step, y);
            r.sizeDelta = tabSize;
            var b = ap.tabs[i].GetComponent<Button>();
            int idx = i;
            if (b != null) b.onClick.AddListener(() => { lastPieceTab = idx; Close(); });
        }
        var clear = ap.transform.Find("ClearTabButton") as RectTransform;
        if (clear != null)
        {
            clear.anchoredPosition = new Vector2(575f, clear.anchoredPosition.y);
            clearButton = clear.GetComponent<Button>();
        }

        // the pieces' own - / + buttons and count text, so the new pages look the same
        var sg0 = ap.slotGroups != null && ap.slotGroups.Length > 0 ? ap.slotGroups[0] : null;
        GameObject minusModel = sg0 != null ? FindChild(sg0.transform, "Minus_0") : null;
        GameObject plusModel = sg0 != null ? FindChild(sg0.transform, "Plus_0") : null;
        var countGo = sg0 != null ? FindChild(sg0.transform, "Count_0") : null;
        Text countModel = countGo != null ? countGo.GetComponent<Text>() : null;
        Font font = ap.title != null ? ap.title.font : StoryUI.Font;

        // ANIME: 8 + 7 powers
        var animeSpots = new Vector2[AnimePowers.All.Length];
        for (int i = 0; i < animeSpots.Length; i++)
        {
            int row = i / 8, col = i % 8;
            float rowCount = row == 0 ? 8 : 7;
            animeSpots[i] = new Vector2((col - (rowCount - 1) * 0.5f) * 160f, row == 0 ? 0f : -160f);
        }
        AddPage("ANIME", "Tab_Anime", first + 4 * step, y, tabSize, new AnimeSource(), true, animeSpots,
                () => AnimePowers.ClearAll(CurrentTeam), font, minusModel, plusModel, countModel);

        // AMMO: 5 + 5 special ammo
        var ammoSpots = new Vector2[ArmyAmmo.Kinds.Length];
        for (int i = 0; i < ammoSpots.Length; i++)
            ammoSpots[i] = new Vector2((i % 5 - 2) * 210f, i < 5 ? 0f : -160f);
        AddPage("AMMO", "Tab_Ammo", first + 5 * step, y, tabSize, new AmmoSource(), false, ammoSpots,
                ArmyAmmo.ClearAll, font, minusModel, plusModel, countModel);

        if (clearButton != null)
        {
            // ALL 0 for the open page (the pieces' ALL 0 is hidden meanwhile)
            var z = Instantiate(clearButton.gameObject, clearButton.transform.parent, false);
            z.name = "ExtraAllZero";
            extraClear = z.GetComponent<Button>();
            extraClear.onClick = new Button.ButtonClickedEvent();
            extraClear.onClick.AddListener(() => { if (open != null) { open.clearAll(); open.grid.Refresh(); } });
            z.SetActive(false);

            // 1 V 1 anime powers: for the Red King or the Blue King (in SKIRMISH the computer brings its own)
            var fb = Instantiate(clearButton.gameObject, clearButton.transform.parent, false);
            fb.name = "AnimeForButton";
            forButton = fb.GetComponent<Button>();
            forButton.onClick = new Button.ButtonClickedEvent();
            forButton.onClick.AddListener(() => { team = 1 - team; RefreshFor(); });
            var frt = (RectTransform)fb.transform;
            frt.sizeDelta = new Vector2(300f, 70f);
            frt.anchoredPosition = new Vector2(0f, -292f);                 // where the army total is
            forLabel = fb.GetComponentInChildren<Text>(true);
            if (forLabel != null) forLabel.rectTransform.sizeDelta = new Vector2(290f, 44f);
            fb.SetActive(false);
        }
    }

    void AddPage(string name, string art, float x, float y, Vector2 tabSize, ICountSource src, bool perTeam, Vector2[] spots,
                 System.Action clearAll, Font font, GameObject minusModel, GameObject plusModel, Text countModel)
    {
        var pg = new Page { name = name, src = src, perTeam = perTeam, clearAll = clearAll };
        var copy = Instantiate(ap.tabs[3].gameObject, ap.tabs[3].transform.parent, false);
        copy.name = "Tab_" + name;
        pg.tab = copy.GetComponent<Image>();
        pg.tab.sprite = StoryUI.Art(art + "_Inactive");
        pg.tab.rectTransform.anchoredPosition = new Vector2(x, y);
        pg.tab.rectTransform.sizeDelta = tabSize;
        var ab = copy.GetComponent<Button>();
        if (ab == null) ab = copy.AddComponent<Button>();
        ab.onClick = new Button.ButtonClickedEvent();
        ab.onClick.AddListener(() => Open(pg));

        var go = new GameObject(name + "Page", typeof(RectTransform));
        pg.root = (RectTransform)go.transform;
        pg.root.SetParent(ap.transform, false);
        pg.root.sizeDelta = new Vector2(1300f, 420f);
        pg.root.anchoredPosition = Vector2.zero;
        pg.grid = AnimePickerGrid.Build(pg.root, spots, 90f, 190f, font, 16, ap.slotNormal, ap.slotEmpty,
                                        Vector2.zero, 0, () => CurrentTeam, UpdateTotal, minusModel, plusModel, countModel,
                                        null, false, src);
        pg.root.gameObject.SetActive(false);
        pages.Add(pg);
    }

    static GameObject FindChild(Transform t, string name)
    {
        for (int i = 0; i < t.childCount; i++)
        {
            var c = t.GetChild(i);
            if (c.name == name) return c.gameObject;
            var deeper = FindChild(c, name);
            if (deeper != null) return deeper;
        }
        return null;
    }

    /// <summary>While a new page is open the bottom line shows its total (1 V 1 anime: the FOR button sits there instead).</summary>
    void UpdateTotal()
    {
        if (open == null || ap.summary == null) return;
        bool forShown = open.perTeam && OneVsOne;
        ap.summary.text = open.perTeam ? "Anime: " + open.src.Total(CurrentTeam) + " uses" : "Ammo: " + open.src.Total(0) + " shots";
        ap.summary.gameObject.SetActive(!forShown);
    }

    void OnEnable() { lastPieceTab = 0; if (pages.Count > 0) Close(); }    // the screen opens on WOOD

    void Open(Page pg)
    {
        if (open != null && open != pg) HidePage(open);
        open = pg;
        for (int i = 0; i < ap.tabs.Length; i++)
            if (ap.tabs[i] && ap.tabInactive != null && i < ap.tabInactive.Length) ap.tabs[i].sprite = ap.tabInactive[i];
        foreach (var other in pages) other.tab.sprite = StoryUI.Art((other.name == "ANIME" ? "Tab_Anime" : "Tab_Ammo") + (other == pg ? "_Active" : "_Inactive"));
        foreach (var sg in ap.slotGroups) if (sg) sg.SetActive(false);
        if (clearButton) clearButton.gameObject.SetActive(false);
        if (extraClear) extraClear.gameObject.SetActive(true);
        pg.root.gameObject.SetActive(true);
        pg.root.SetAsLastSibling();
        if (!OneVsOne) team = 0;
        RefreshFor();
    }

    void HidePage(Page pg)
    {
        pg.root.gameObject.SetActive(false);
        pg.tab.sprite = StoryUI.Art((pg.name == "ANIME" ? "Tab_Anime" : "Tab_Ammo") + "_Inactive");
    }

    void Close()
    {
        if (open == null) return;
        HidePage(open);
        open = null;
        if (clearButton) clearButton.gameObject.SetActive(true);
        if (extraClear) extraClear.gameObject.SetActive(false);
        if (forButton) forButton.gameObject.SetActive(false);
        if (ap.summary) ap.summary.gameObject.SetActive(true);
        ap.SelectTab(lastPieceTab);                                         // the army total comes back
    }

    void RefreshFor()
    {
        if (open == null) return;
        if (forButton)
        {
            forButton.gameObject.SetActive(open.perTeam && OneVsOne);
            if (forLabel) forLabel.text = team == 0 ? "FOR: RED KING" : "FOR: BLUE KING";
            var img = forButton.targetGraphic as Image;
            if (img) img.color = team == 0 ? Color.white : new Color(0.6f, 0.75f, 1f);
        }
        open.grid.Refresh();
    }
}
