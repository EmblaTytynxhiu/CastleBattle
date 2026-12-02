using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runs a Story chapter inside the normal Game scene:
///   cutscene -> your normal build + battle (as the BLUE King, with special attacks) -> cutscene -> fight 2 or back to the menu.
/// Story fights never change your LEVELS progress, stars or gold.
/// </summary>
public class StoryGameDirector : MonoBehaviour
{
    GameManager gm;
    StoryStage stage;
    StorySpecialHud hud;
    int chapter, round, level;
    bool redWasFired, blueWasFired;
    int playerShots, enemyShots;
    bool gutsDone, cutsceneRunning, battleStarted;
    string lastBannerOut;

    // what the player had before this fight (put back afterwards)
    int savedUnlocked, savedStars, savedGold;

    /// <summary>Called when the Game scene has loaded (after Awake, before Start).</summary>
    public static void Begin(GameManager gm)
    {
        gm.enabled = false;                                  // the match waits until the opening cutscene is over
        try
        {
            var d = new GameObject("StoryDirector").AddComponent<StoryGameDirector>();
            d.Setup(gm);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[Story] Could not start the story here, playing a normal match instead: " + ex);
            Time.timeScale = 1f;
            gm.enabled = true;
        }
    }

    void Setup(GameManager g)
    {
        gm = g;
        chapter = StoryMode.Chapter;
        round = StoryMode.Round;
        level = StoryMode.Chapters[chapter].level;

        savedUnlocked = MatchSettings.UnlockedLevels;
        savedStars = MatchSettings.Stars(level);
        savedGold = Shop.Gold;

        // in Story mode YOU are the Blue King: swap the Kings (and the result screen pictures)
        if (gm.red != null && gm.blue != null)
        {
            var k = gm.red.kingPrefab; gm.red.kingPrefab = gm.blue.kingPrefab; gm.blue.kingPrefab = k;
            var c = gm.red.catalog; gm.red.catalog = gm.blue.catalog; gm.blue.catalog = c;
        }
        var rs = gm.resultScreen;
        if (rs != null)
        {
            var a = rs.ribbonRedWins; rs.ribbonRedWins = rs.ribbonBlueWins; rs.ribbonBlueWins = a;
            var b = rs.kingRed; rs.kingRed = rs.kingBlue; rs.kingBlue = b;
            var ch = rs.cheerRed; rs.cheerRed = rs.cheerBlue; rs.cheerBlue = ch;
        }

        GameManager.QuietWin = true;           // a won story fight goes straight on with the story (no level screen)
        stage = StoryStage.Create();
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        bool couldPause = gm.pauseMenu != null && gm.pauseMenu.canPause;
        if (gm.pauseMenu) gm.pauseMenu.canPause = false;

        // ---- the opening cutscene
        cutsceneRunning = true;
        Debug.Log("[Story] Chapter " + chapter + ", fight " + round + ": opening cutscene");
        StoryFade.In(0.6f);
        yield return StoryStage.Safe(StoryScripts.Intro(stage, chapter, round), "opening");
        yield return stage.Close();
        cutsceneRunning = false;
        if (gm.pauseMenu) gm.pauseMenu.canPause = couldPause;

        // ---- the game's own match starts (build your castle, then the battle)
        gm.enabled = true;
        Debug.Log("[Story] Match started");
        // every story fight has the special attacks - yours AND the Red King's crew's
        hud = StorySpecialHud.Create(this, StoryScripts.PlayerSpecials(chapter, false));
        enemyKinds = StoryScripts.EnemySpecials(chapter, round);
        if (gm.ai != null) gm.ai.SetStrength(1f);                          // the story's enemies always aim well

        // fight 2: your castle from fight 1 is rebuilt exactly as it was
        if (round == 2 && !string.IsNullOrEmpty(StoryMode.SavedCastle)) StartCoroutine(RebuildYourCastle());

        while (!Block.DamageEnabled && !gm.IsEnding) yield return null;
        if (!gm.IsEnding)
        {
            battleStarted = true;
            if (round == 1 && gm.red != null) StoryMode.SavedCastle = gm.red.ExportLayout();
            MakeEnemyTougher();
            StartCoroutine(stage.Banner(StoryScripts.FightBanner(chapter, round)));
            StartCoroutine(SpecialsUnlocked());
            if (chapter == 6 && round == 2) GriffithOverpowered(true);
        }

        // ---- wait until the match is over (a won fight skips the level screen)
        while (!gm.MatchOver) yield return null;
        RestoreProgress();
        hud.Hide();

        bool won = gm.blue != null && (gm.blue.King == null || gm.blue.King.IsDefeated) &&
                   gm.red != null && gm.red.King != null && !gm.red.King.IsDefeated;
        if (!won) yield break;              // lost: the normal result screen (PLAY AGAIN replays this fight)

        // ---- won: the cutscene after the fight
        yield return new WaitForSecondsRealtime(0.4f);
        var root = gm.resultScreen != null ? gm.resultScreen.screenRoot : null;
        if (root) root.SetActive(false);
        if (gm.bannerRoot) gm.bannerRoot.gameObject.SetActive(false);
        cutsceneRunning = true;
        yield return StoryStage.Safe(StoryScripts.Outro(stage, chapter, round), "ending");
        yield return StoryFade.Out(0.5f);
        stage.Hide();

        var def = StoryMode.Chapters[chapter];
        if (round == 1 && def.round2Map != null) StoryMode.StartRound2();
        else
        {
            StoryMode.Complete(chapter);
            StoryMode.ReturnToMenu();
        }
    }

    /// <summary>
    /// Special attacks only come with the BOSS fight: the second fight of a two-fight chapter,
    /// or the only fight of a one-fight chapter.
    /// </summary>
    bool bossFight => round == 2 || StoryMode.Chapters[chapter].round2Map == null;

    IEnumerator SpecialsUnlocked()
    {
        yield return new WaitForSecondsRealtime(1.6f);
        StorySpecial.ShowShout(bossFight ? "BOSS BATTLE!  SPECIAL ATTACKS READY!" : "SPECIAL ATTACKS READY!", new Color(1f, 0.84f, 0.35f));
    }

    StorySpecial.Kind[] enemyKinds = new StorySpecial.Kind[0];
    readonly List<StorySpecial.Kind> enemyBag = new List<StorySpecial.Kind>();

    /// <summary>The next power of the Red King's crew: every member gets a turn before anyone repeats.</summary>
    StorySpecial.Kind? NextEnemyKind()
    {
        if (enemyKinds.Length == 0) return null;
        if (enemyBag.Count == 0)
        {
            enemyBag.AddRange(enemyKinds);
            for (int i = enemyBag.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var t = enemyBag[i]; enemyBag[i] = enemyBag[j]; enemyBag[j] = t; }
        }
        var k = enemyBag[0];
        enemyBag.RemoveAt(0);
        return k;
    }

    /// <summary>Story enemies are tougher than the normal levels.</summary>
    void MakeEnemyTougher()
    {
        var king = gm.blue != null ? gm.blue.King : null;
        if (king != null && !king.IsWarlord) king.ScaleHealth(1.2f + chapter * 0.12f);
        if (gm.blueCannon != null) gm.blueCannon.shotDamage *= 1.1f + chapter * 0.04f;
    }

    /// <summary>Fight 2: puts your fight-1 castle back, then carries on to the battle.</summary>
    IEnumerator RebuildYourCastle()
    {
        while (gm.red == null || !gm.red.IsBuilding) { if (gm.IsEnding) yield break; yield return null; }
        yield return new WaitForSeconds(0.3f);
        int n = gm.red.ImportLayout(StoryMode.SavedCastle);
        Debug.Log("[Story] Rebuilt your castle from fight 1 (" + n + " pieces)");
        gm.Announce("YOUR CASTLE FROM THE LAST FIGHT!", 2f);
        yield return new WaitForSeconds(1.4f);
        if (gm.red.IsBuilding) gm.PlayerReady();
    }

    // ---- FINAL CHAPTER, fight 2: Griffith is far too strong ... until Guts arrives
    float savedEnemyDamage = 1f;
    bool overpowered;

    void GriffithOverpowered(bool on)
    {
        var ai = gm.ai;
        var you = gm.red != null ? gm.red.King : null;
        if (on)
        {
            overpowered = true;
            if (ai != null) { ai.SetStrength(1f); ai.startError = 0.002f; ai.minError = 0.002f; }
            if (gm.blueCannon != null) { savedEnemyDamage = gm.blueCannon.shotDamage; gm.blueCannon.shotDamage *= 1.8f; }
            if (you != null) { you.minHealth = you.maxHealth * 0.12f; you.cannotFall = true; }   // he can't finish you before Guts comes
        }
        else
        {
            overpowered = false;
            if (ai != null) ai.SetStrength(0.8f);
            if (gm.blueCannon != null) gm.blueCannon.shotDamage = savedEnemyDamage;
            if (you != null)
            {
                you.StandUp();
                you.Heal(you.maxHealth * 0.45f);                      // Guts gives you a second wind
                you.minHealth = 0f;
                you.cannotFall = false;
            }
        }
    }

    void RestoreProgress()
    {
        MatchSettings.UnlockedLevels = savedUnlocked;
        PlayerPrefs.SetInt("CB_Stars_" + level, savedStars);
        int extra = Shop.Gold - savedGold;
        if (extra != 0) Shop.AddGold(-extra);
        PlayerPrefs.Save();
    }

    // ---------------------------------------------------------------- during the battle

    void Update()
    {
        if (gm != null && !gm.enabled && !cutsceneRunning)
        {
            Time.timeScale = 1f;                               // safety: the match must always get going
            gm.enabled = true;
        }
        if (gm == null || !gm.enabled || cutsceneRunning) return;

        bool rf = gm.redCannon != null && gm.redCannon.HasFired;
        if (rf && !redWasFired) OnPlayerFired();
        redWasFired = rf;

        bool bf = gm.blueCannon != null && gm.blueCannon.HasFired;
        if (bf && !blueWasFired) OnEnemyFired();
        blueWasFired = bf;

        if (hud != null) hud.SetVisible(PlayerCanAim());

        // FINAL CHAPTER, fight 2: Griffith overpowers you, then Guts crashes in
        // (when your King is badly hurt, or after Griffith's side has fired 3 times)
        var you = gm.red != null ? gm.red.King : null;
        bool beatenUp = you != null && (you.Health <= you.maxHealth * 0.45f || you.IsKnockedOver);
        if (chapter == 6 && round == 2 && !gutsDone && battleStarted && !gm.IsEnding && (beatenUp || enemyShots >= 3) &&
            Projectile.Active.Count == 0 && gm.CurrentTeam == 0 && gm.redCannon != null && gm.redCannon.IsHumanTurn)
        {
            gutsDone = true;
            StartCoroutine(Guts());
        }
    }

    bool PlayerCanAim() =>
        battleStarted && Block.DamageEnabled && !gm.IsEnding && gm.CurrentTeam == 0 &&
        gm.redCannon != null && gm.redCannon.IsHumanTurn && Time.timeScale > 0f;

    void OnPlayerFired()
    {
        playerShots++;
        var kind = hud != null ? hud.TakeArmed() : null;
        if (kind == null) return;
        AnimeMatch.RefundAmmo(gm.redCannon);                 // the power doesn't use up the special ammo
        var shot = StorySpecial.NewestShot(0);
        if (shot == null) return;
        StorySpecial.Attach(shot, kind.Value);
        StoryMode.OnPlayerSpecial(kind.Value);
    }

    void OnEnemyFired()
    {
        enemyShots++;
        // the Red King's crew use their powers on almost every turn (always while Griffith is overpowered)
        if (!overpowered && Random.value > 0.8f) return;
        StartCoroutine(AttachEnemySpecial());
    }

    IEnumerator AttachEnemySpecial()
    {
        // the shot can appear a frame after the cannon fires (catapult / trebuchet arms)
        for (int i = 0; i < 10; i++)
        {
            var shot = StorySpecial.NewestShot(1);
            if (shot != null)
            {
                var k = NextEnemyKind();
                if (k != null) StorySpecial.Attach(shot, k.Value);
                yield break;
            }
            yield return null;
        }
    }

    IEnumerator Guts()
    {
        yield return new WaitForSeconds(0.4f);
        if (gm.IsEnding) yield break;
        bool couldPause = gm.pauseMenu != null && gm.pauseMenu.canPause;
        if (gm.pauseMenu) gm.pauseMenu.canPause = false;
        cutsceneRunning = true;
        if (hud != null) hud.SetVisible(false);
        yield return StoryStage.Safe(StoryScripts.GutsArrives(stage), "Guts");
        yield return stage.Close();
        cutsceneRunning = false;
        if (gm.pauseMenu) gm.pauseMenu.canPause = couldPause;
        GriffithOverpowered(false);
        if (hud != null) hud.Add(StorySpecial.Kind.IronSword);
    }

    // ---------------------------------------------------------------- the banner says the story's names

    void LateUpdate()
    {
        var t = gm != null ? gm.bannerText : null;
        if (t == null || t.text == lastBannerOut) return;
        t.text = lastBannerOut = StoryText(t.text);
    }

    string StoryText(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        // you are the Blue King now
        s = s.Replace("RED KING", "\u0001").Replace("BLUE KING", "RED KING").Replace("\u0001", "BLUE KING");
        s = s.Replace("THE WARLORD KING", "THE RED KING").Replace("WARLORD KING", "RED KING");
        s = s.Replace("ALL 30 LEVELS CONQUERED!", "VICTORY!");
        s = Regex.Replace(s, @"(BOSS )?LEVEL \d+", StoryMode.Chapters[chapter].title + (round == 2 ? " · ROUND 2" : ""));
        return s;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}

/// <summary>Your special attacks: a column of buttons on your turn. Pick one, then fire as usual.</summary>
public class StorySpecialHud : MonoBehaviour
{
    class Slot
    {
        public StorySpecial.Kind kind;
        public int uses;
        public Button button;
        public Image frame;
        public Text count;
    }

    const int UsesPerFight = 2;
    readonly List<Slot> slots = new List<Slot>();
    RectTransform column;
    Text hint, header;
    StorySpecial.Kind? armed;
    bool visible = true;

    public static StorySpecialHud Create(MonoBehaviour owner, StorySpecial.Kind[] kinds)
    {
        var canvas = StoryUI.MakeCanvas("StorySpecials", 300);
        var h = canvas.gameObject.AddComponent<StorySpecialHud>();
        h.column = StoryUI.Box("Specials", canvas.transform, new Vector2(0f, 0.86f), new Vector2(0f, 1f), new Vector2(300f, 700f), new Vector2(16f, 0f));
        h.header = StoryUI.Txt("Header", h.column, new Vector2(0f, 0.93f), new Vector2(1f, 1f), "SPECIAL ATTACKS", 30, new Color(1f, 0.84f, 0.35f), TextAnchor.MiddleLeft, FontStyle.Bold, true);
        h.hint = StoryUI.Txt("Hint", canvas.transform, new Vector2(0.3f, 0.78f), new Vector2(0.7f, 0.84f), "", 34, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
        foreach (var k in kinds) h.Add(k);
        h.SetVisible(false);
        return h;
    }

    public void Add(StorySpecial.Kind k)
    {
        foreach (var s in slots) if (s.kind == k) return;
        var d = StorySpecial.Get(k);
        int i = slots.Count;
        // up to 8 in a column, then a second column next to it
        var rt = StoryUI.Box(d.name, column, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, 78f), new Vector2((i / 8) * 300f, -56f - (i % 8) * 86f));
        var frame = StoryUI.Img(rt, StoryUI.Art("ui_ammo_slot"), Color.white, true);
        if (frame.sprite == null) frame.color = new Color(0.1f, 0.12f, 0.22f, 0.9f);
        frame.type = Image.Type.Simple;
        var ic = StoryUI.Img(StoryUI.Box("Icon", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(66f, 66f), new Vector2(6f, 0f)), StoryUI.Art(d.icon));
        ic.preserveAspect = true;
        StoryUI.Txt("Name", rt, new Vector2(0.27f, 0.1f), new Vector2(0.8f, 0.9f), d.name, 26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        var count = StoryUI.Txt("Count", rt, new Vector2(0.8f, 0.1f), new Vector2(0.97f, 0.9f), "", 28, new Color(1f, 0.84f, 0.35f), TextAnchor.MiddleRight, FontStyle.Bold, true);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = frame;
        var slot = new Slot { kind = k, uses = k == StorySpecial.Kind.IronSword ? 1 : UsesPerFight, button = b, frame = frame, count = count };
        b.onClick.AddListener(() => Toggle(slot));
        slots.Add(slot);
        if (k == StorySpecial.Kind.IronSword) StorySpecial.ShowShout("NEW: IRON SWORD!", d.color);
        Refresh();
    }

    void Toggle(Slot s)
    {
        if (s.uses <= 0) return;
        armed = armed == s.kind ? (StorySpecial.Kind?)null : s.kind;
        StorySpecial.PlaySound(armed != null ? StorySpecial.Get(s.kind).launch : "poof", 0.35f);
        Refresh();
    }

    /// <summary>The special picked for this shot (and uses it up).</summary>
    public StorySpecial.Kind? TakeArmed()
    {
        if (armed == null) return null;
        var k = armed;
        foreach (var s in slots) if (s.kind == k.Value) s.uses--;
        armed = null;
        RemoveEmpty();
        Refresh();
        return k;
    }

    /// <summary>Powers with no uses left are taken off the list; the others close the gap.</summary>
    void RemoveEmpty()
    {
        for (int i = slots.Count - 1; i >= 0; i--)
            if (slots[i].uses <= 0)
            {
                if (slots[i].button != null) Destroy(slots[i].button.gameObject);
                slots.RemoveAt(i);
            }
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].button != null)
                ((RectTransform)slots[i].button.transform).anchoredPosition = new Vector2((i / 8) * 300f, -56f - (i % 8) * 86f);
        if (slots.Count == 0 && column != null) column.gameObject.SetActive(false);
    }

    void Refresh()
    {
        foreach (var s in slots)
        {
            bool on = armed == s.kind;
            s.count.text = "x" + s.uses;
            s.button.interactable = s.uses > 0;
            s.frame.color = s.uses <= 0 ? new Color(0.45f, 0.45f, 0.5f, 0.7f)
                          : on ? new Color(1f, 0.85f, 0.35f) : (s.frame.sprite != null ? Color.white : new Color(0.1f, 0.12f, 0.22f, 0.9f));
            s.frame.rectTransform.localScale = on ? Vector3.one * 1.08f : Vector3.one;
        }
        if (hint != null)
            hint.text = armed != null ? StorySpecial.Get(armed.Value).name + " READY  ·  FIRE AWAY!" : "";
    }

    public void SetVisible(bool on)
    {
        if (on == visible) return;
        visible = on;
        column.gameObject.SetActive(on && slots.Count > 0);
        hint.gameObject.SetActive(on);
    }

    public void Hide() { armed = null; SetVisible(false); }

    public void SetHeader(string text) { if (header != null) header.text = text; }

    /// <summary>How many times this power can be used in this battle.</summary>
    public void SetUses(StorySpecial.Kind k, int n)
    {
        foreach (var s in slots) if (s.kind == k) s.uses = Mathf.Max(0, n);
        RemoveEmpty();
        Refresh();
    }
}
