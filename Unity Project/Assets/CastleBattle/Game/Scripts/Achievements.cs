using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ACHIEVEMENTS: 16 trophies, saved in PlayerPrefs. The game calls the On...() methods; when one unlocks,
/// a gold banner slides in at the top of the screen. The ACHIEVEMENTS screen in the main menu lists them all.
/// </summary>
public static class Achievements
{
    public struct Def { public string id, title, info; }

    public static readonly Def[] All =
    {
        new Def { id = "first_win",  title = "FIRST VICTORY",     info = "Win your first battle" },
        new Def { id = "flawless",   title = "FLAWLESS FORTRESS", info = "Win without losing a single block" },
        new Def { id = "one_shot",   title = "ONE SHOT, ONE KING", info = "Topple a King with your very first shot" },
        new Def { id = "sharp",      title = "SHARPSHOOTER",      info = "Win a battle in 3 shots or fewer" },
        new Def { id = "demolition", title = "DEMOLITION CREW",   info = "Destroy 15 enemy pieces in one battle" },
        new Def { id = "long_shot",  title = "LONG SHOT",         info = "Hit the enemy from 30 squares away" },
        new Def { id = "trick",      title = "TRICK SHOT",        info = "Hit a King with a Bouncy Ball after a bounce" },
        new Def { id = "lumberjack", title = "LUMBERJACK",        info = "Cut 3 beams with one Chain Shot" },
        new Def { id = "bubbles",    title = "BUBBLE POPPER",     info = "Pop 10 power-up bubbles" },
        new Def { id = "warlord",    title = "WARLORD SLAYER",    info = "Beat a boss level" },
        new Def { id = "stars",      title = "STAR COLLECTOR",    info = "Earn 30 stars in the levels" },
        new Def { id = "conqueror",  title = "CONQUEROR",         info = "Beat all 30 levels" },
        new Def { id = "iron_will",  title = "IRON WILL",         info = "Beat the computer on HARD" },
        new Def { id = "siege",      title = "SIEGE MASTER",      info = "Win with the cannon, catapult and trebuchet" },
        new Def { id = "student",    title = "EAGER STUDENT",     info = "Finish the tutorial" },
        new Def { id = "veteran",    title = "VETERAN",           info = "Fight 25 battles" },
    };

    /// <summary>Raised when a trophy unlocks (its definition).</summary>
    public static System.Action<Def> Unlocked;

    static string Key(string id) => "CB_Ach_" + id;
    public static bool Has(string id) => PlayerPrefs.GetInt(Key(id), 0) == 1;
    public static int Count { get { int n = 0; foreach (var d in All) if (Has(d.id)) n++; return n; } }

    public static void Unlock(string id)
    {
        if (Has(id)) return;
        PlayerPrefs.SetInt(Key(id), 1);
        PlayerPrefs.Save();
        foreach (var d in All)
            if (d.id == id)
            {
                AchievementToast.Show(d);
                Unlocked?.Invoke(d);
            }
    }

    public static void ResetAll()
    {
        foreach (var d in All) PlayerPrefs.DeleteKey(Key(d.id));
        PlayerPrefs.DeleteKey("CB_Ach_Bubbles");
        for (int i = 0; i < 3; i++) PlayerPrefs.DeleteKey("CB_SiegeWin_" + i);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ events from the game

    public static void OnLongHit(float distance) { if (distance >= 30f) Unlock("long_shot"); }
    public static void OnChainCuts(int cuts) { if (cuts >= 3) Unlock("lumberjack"); }
    public static void OnBouncyKingHit() { Unlock("trick"); }

    public static void OnBubblePopped()
    {
        int n = PlayerPrefs.GetInt("CB_Ach_Bubbles", 0) + 1;
        PlayerPrefs.SetInt("CB_Ach_Bubbles", n);
        if (n >= 10) Unlock("bubbles");
    }

    /// <summary>A human player won a battle.</summary>
    public static void OnHumanWin(int shots, int blocksLost, int enemyBlocksDestroyed, bool firstShotKnockout,
                                  bool hard, bool boss, bool tutorial, SiegeWeapon weapon)
    {
        Unlock("first_win");
        if (blocksLost == 0) Unlock("flawless");
        if (firstShotKnockout) Unlock("one_shot");
        if (shots <= 3) Unlock("sharp");
        if (enemyBlocksDestroyed >= 15) Unlock("demolition");
        if (hard) Unlock("iron_will");
        if (boss) Unlock("warlord");
        if (tutorial) Unlock("student");
        PlayerPrefs.SetInt("CB_SiegeWin_" + (int)weapon, 1);
        bool all = true;
        for (int i = 0; i < 3; i++) if (PlayerPrefs.GetInt("CB_SiegeWin_" + i, 0) == 0) all = false;
        if (all) Unlock("siege");
    }

    /// <summary>After every battle (and level progress).</summary>
    public static void OnBattleEnd()
    {
        if (Stats.Battles >= 25) Unlock("veteran");
        if (MatchSettings.TotalStars >= 30) Unlock("stars");
        if (MatchSettings.UnlockedLevels >= MatchSettings.LevelCount && MatchSettings.Stars(MatchSettings.LevelCount) > 0) Unlock("conqueror");
    }
}

/// <summary>The gold "ACHIEVEMENT UNLOCKED" banner. Lives across scenes; several queue up one after another.</summary>
public class AchievementToast : MonoBehaviour
{
    static AchievementToast inst;
    readonly Queue<Achievements.Def> queue = new Queue<Achievements.Def>();
    RectTransform box;
    Text title, info;
    Image icon;
    float t = -1f;
    const float Life = 3.6f;

    public static void Show(Achievements.Def d)
    {
        if (inst == null) Create();
        inst.queue.Enqueue(d);
    }

    static void Create()
    {
        var go = new GameObject("AchievementToast", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(go);
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 500;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        inst = go.AddComponent<AchievementToast>();
        inst.Build();
    }

    void Build()
    {
        var bgo = new GameObject("Box", typeof(RectTransform), typeof(Image), typeof(Outline));
        bgo.transform.SetParent(transform, false);
        box = (RectTransform)bgo.transform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
        box.pivot = new Vector2(0.5f, 1f);
        box.sizeDelta = new Vector2(620f, 112f);
        var img = bgo.GetComponent<Image>();
        img.color = new Color(0.24f, 0.15f, 0.08f, 0.96f);
        img.raycastTarget = false;
        var ol = bgo.GetComponent<Outline>();
        ol.effectColor = new Color(1f, 0.78f, 0.25f);
        ol.effectDistance = new Vector2(4f, -4f);

        var igo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        igo.transform.SetParent(box, false);
        icon = igo.GetComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        var irt = (RectTransform)igo.transform;
        irt.sizeDelta = new Vector2(88f, 88f);
        irt.anchoredPosition = new Vector2(-250f, 0f);
        icon.sprite = Resources.Load<Sprite>("Trophy_Gold");

        Font font = null;
        var any = FindCompat.First<Text>();
        if (any != null) font = any.font;
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        MakeText("Header", font, 22, new Color(1f, 0.8f, 0.35f), new Vector2(50f, 28f), "ACHIEVEMENT UNLOCKED!");
        title = MakeText("Title", font, 34, new Color(1f, 0.97f, 0.88f), new Vector2(50f, -4f), "");
        info = MakeText("Info", font, 20, new Color(0.92f, 0.85f, 0.72f), new Vector2(50f, -36f), "");
        box.gameObject.SetActive(false);
    }

    Text MakeText(string name, Font f, int size, Color c, Vector2 pos, string s)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(box, false);
        var t = go.GetComponent<Text>();
        t.font = f; t.fontSize = size; t.color = c; t.text = s;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = 12;
        t.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(470f, size + 10f);
        rt.anchoredPosition = pos;
        return t;
    }

    void Update()
    {
        if (t < 0f)
        {
            if (queue.Count == 0) return;
            var d = queue.Dequeue();
            title.text = d.title;
            info.text = d.info;
            if (icon.sprite == null) icon.sprite = Resources.Load<Sprite>("Trophy_Gold");
            box.gameObject.SetActive(true);
            t = 0f;
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.powerUpSfx, 0.8f, 0f);
        }
        t += Time.unscaledDeltaTime;
        float inK = Mathf.Clamp01(t / 0.35f), outK = Mathf.Clamp01((t - (Life - 0.35f)) / 0.35f);
        float y = Mathf.Lerp(130f, -24f, 1f - (1f - inK) * (1f - inK)) + outK * 154f;
        box.anchoredPosition = new Vector2(0f, y);
        if (t >= Life) { t = -1f; box.gameObject.SetActive(false); }
    }
}
