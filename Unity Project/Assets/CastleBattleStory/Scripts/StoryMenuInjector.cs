using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Hooks Story mode into the game without changing any of the game's own files:
/// the main menu gets a STORY button, the Game scene gets the story director while a chapter is played.
/// </summary>
public static class StoryBoot
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // "Enter Play Mode Options" (no domain reload) keeps old values between plays: start clean every time
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        StoryMode.Active = false;
        StoryMode.OpenStoryPanelOnMenu = false;
        StoryMode.RestoreLevelMap();
        lastHandled = default(Scene);
    }

    // the first scene of a Play session doesn't always send sceneLoaded, so check it here too
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void FirstScene()
    {
        Hook();
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static Scene lastHandled;

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        if (lastHandled.IsValid() && scene == lastHandled) return;    // already set up this scene
        lastHandled = scene;
        var menu = FindCompat.First<MainMenuController>();
        if (menu != null)
        {
            new GameObject("StoryMenu").AddComponent<StoryMenuInjector>().Init(menu);
            return;
        }
        var gm = FindCompat.First<GameManager>();
        if (gm == null) return;
        if (StoryMode.Active) StoryGameDirector.Begin(gm);
        else
        {
            StoryMode.RestoreLevelMap();                        // normal LEVELS always get their own castles
            LevelKnights.Begin(gm);                             // ... and knights instead of Kings (not on boss levels)
            try { if (MatchSettings.HasChoice && MatchSettings.Sandbox) SandboxCastles.Begin(gm); }   // SANDBOX: MY CASTLES
            catch (System.Exception ex) { Debug.LogError("[Sandbox] Could not add MY CASTLES: " + ex); }
            try { if (AnimePowers.AppliesTo()) AnimeMatch.Begin(gm); }   // 1 V 1 / SKIRMISH: the ANIME tab while building
            catch (System.Exception ex) { Debug.LogError("[Anime] Could not start the anime powers: " + ex); }
        }
    }
}

/// <summary>The STORY button on the main menu, the chapter screen and the story trophies.</summary>
public class StoryMenuInjector : MonoBehaviour
{
    MainMenuController menu;
    Canvas canvas;
    RectTransform panel, chaptersView, trophiesView;
    Text progress, trophyButtonLabel;
    bool busy;

    static readonly Color Gold = new Color(1f, 0.84f, 0.35f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.87f);
    static readonly Color Navy = new Color(0.08f, 0.1f, 0.2f, 0.94f);

    public void Init(MainMenuController m)
    {
        menu = m;
        StoryMode.Active = false;
        StoryMode.RestoreLevelMap();
        StoryMusic.Stop(1f);
        Time.timeScale = 1f;
        try { AddStoryButton(); }
        catch (System.Exception ex) { Debug.LogError("[Story] Could not add the STORY button: " + ex); }
        canvas = StoryUI.MakeCanvas("StoryMenuCanvas", 200);
        BuildPanel();
        panel.gameObject.SetActive(false);
        MatchSettings.Sandbox = false;
        try { ShopPlus.Attach(menu); }
        catch (System.Exception ex) { Debug.LogError("[Shop] Could not build the new shop: " + ex); }
        try { AddSandboxCard(); }
        catch (System.Exception ex) { Debug.LogError("[Sandbox] Could not add the SANDBOX card: " + ex); }
        // the ANIME tab on ARMY SETUP (1 V 1 / SKIRMISH) - an error here must never break the story
        try { AnimeArmyTab.Attach(menu.armyPanel); }
        catch (System.Exception ex) { Debug.LogError("[Anime] Could not add the ANIME tab to ARMY SETUP: " + ex); }

        StoryFade.In(0.6f);
        if (StoryMode.OpenStoryPanelOnMenu)
        {
            StoryMode.OpenStoryPanelOnMenu = false;
            Open();
        }
    }

    // ---------------------------------------------------------------- the STORY button

    void AddStoryButton()
    {
        Transform main = menu.mainPanel != null ? menu.mainPanel.transform : null;
        RectTransform tutorial = main != null ? FindDeep(main, "TutorialButton") as RectTransform : null;
        RectTransform model = main != null ? (FindDeep(main, "StatisticsButton") ?? FindDeep(main, "TutorialButton")) as RectTransform : null;
        Button b;
        if (tutorial != null && model != null)
        {
            // Match the side buttons and keep Story in the lower left.
            var copy = Instantiate(model.gameObject, tutorial.parent, false);
            copy.name = "StoryButton";
            var rt = (RectTransform)copy.transform;
            rt.anchorMin = tutorial.anchorMin;
            rt.anchorMax = tutorial.anchorMax;
            rt.pivot = tutorial.pivot;
            rt.anchoredPosition = new Vector2(tutorial.anchoredPosition.x, model.anchoredPosition.y + 80f);
            var label = copy.GetComponentInChildren<Text>(true);
            if (label != null) label.text = "STORY";
            b = copy.GetComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();          // drop the copied STATISTICS action
            var icon = StoryUI.Img(StoryUI.Box("StoryIcon", rt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(64f, 64f), new Vector2(-6f, 0f)),
                                   StoryUI.Art("ui_icon_story"));
            icon.preserveAspect = true;
        }
        else
        {
            // a menu without those buttons: our own STORY button at the bottom-left
            var c = StoryUI.MakeCanvas("StoryButtonCanvas", 150);
            b = StoryUI.TextButton("StoryButton", c.transform, new Vector2(0.06f, 0.08f), new Vector2(0f, 0f), new Vector2(240f, 84f),
                                   "STORY", new Color(0.15f, 0.3f, 0.75f), Cream, 40);
        }
        b.onClick.AddListener(Open);
    }

    // ---------------------------------------------------------------- the SANDBOX card (START screen)

    void AddSandboxCard()
    {
        if (menu.modePanel == null) return;
        Transform root = menu.modePanel.transform;
        if (FindDeep(root, "SandboxCard") != null) return;
        // the game's own three cards, found by what they do (not by name)
        Button one = null, levels = null, skirmish = null;
        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            string m = b.onClick.GetPersistentEventCount() > 0 ? b.onClick.GetPersistentMethodName(0) : "";
            if (m == "ChooseOneVsOne") one = b;
            else if (m == "ChooseLevels") levels = b;
            else if (m == "ChooseSkirmish") skirmish = b;
        }
        var model = levels ?? one ?? skirmish;
        if (model == null) { Debug.LogWarning("[Sandbox] No mode cards found on the START screen."); return; }
        var modelRt = (RectTransform)model.transform;

        // a brand-new card (nothing copied from LEVELS, so LEVELS stays exactly as it was)
        var go = new GameObject("SandboxCard", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)go.transform;
        rt.SetParent(modelRt.parent, false);
        rt.anchorMin = modelRt.anchorMin; rt.anchorMax = modelRt.anchorMax; rt.pivot = modelRt.pivot;
        rt.sizeDelta = new Vector2(380f, 460f);
        rt.anchoredPosition = modelRt.anchoredPosition;
        var img = go.GetComponent<Image>();
        img.sprite = StoryUI.Art("Mode_Sandbox");
        img.preserveAspect = true;
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = model.colors;
        btn.onClick.AddListener(menu.ChooseSandbox);
        var fxModel = model.GetComponent<MenuButtonFX>();
        var fx = go.AddComponent<MenuButtonFX>();
        if (fxModel != null) { fx.hoverSound = fxModel.hoverSound; fx.clickSound = fxModel.clickSound; }

        // four full-size cards in a row: 1 V 1, LEVELS, SKIRMISH, SANDBOX
        Button[] row = { one, levels, skirmish, btn };
        for (int i = 0; i < row.Length; i++)
        {
            if (row[i] == null) continue;
            var r = (RectTransform)row[i].transform;
            r.gameObject.SetActive(true);
            r.anchoredPosition = new Vector2(-630f + i * 420f, modelRt.anchoredPosition.y);
        }

        // a wider background so all four fit, and the X moved to its new corner
        var bg = FindDeep(root, "Panel") as RectTransform;
        if (bg != null) bg.sizeDelta = new Vector2(Mathf.Max(bg.sizeDelta.x, 1800f), bg.sizeDelta.y);
        var close = FindDeep(root, "CloseButton") as RectTransform;
        if (close != null && bg != null) close.anchoredPosition = new Vector2(bg.sizeDelta.x * 0.5f - 50f, close.anchoredPosition.y);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var f = FindDeep(t.GetChild(i), name);
            if (f != null) return f;
        }
        return null;
    }

    // ---------------------------------------------------------------- the chapter screen

    void BuildPanel()
    {
        panel = StoryUI.Rect("StoryPanel", canvas.transform, Vector2.zero, Vector2.one);
        StoryUI.Img(panel, null, new Color(0f, 0f, 0.04f, 0.75f), true);

        var box = StoryUI.Box("Box", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1840f, 860f));
        StoryUI.Img(box, null, Navy, true);
        var o = box.gameObject.AddComponent<Outline>();
        o.effectColor = Gold;
        o.effectDistance = new Vector2(5f, -5f);

        var icon = StoryUI.Img(StoryUI.Box("Icon", box, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(110f, 110f), new Vector2(-290f, -70f)), StoryUI.Art("ui_icon_story"));
        icon.preserveAspect = true;
        StoryUI.Txt("Title", box, new Vector2(0.3f, 0.86f), new Vector2(0.7f, 0.99f), "STORY MODE", 76, Gold, TextAnchor.MiddleCenter, FontStyle.Bold, true);
        progress = StoryUI.Txt("Progress", box, new Vector2(0.3f, 0.8f), new Vector2(0.7f, 0.87f), "", 32, Cream);

        chaptersView = StoryUI.Rect("Chapters", box, new Vector2(0f, 0.14f), new Vector2(1f, 0.8f));
        trophiesView = StoryUI.Rect("Trophies", box, new Vector2(0f, 0.14f), new Vector2(1f, 0.8f));

        var tb = StoryUI.TextButton("TrophiesButton", box, new Vector2(0.3f, 0.07f), new Vector2(0.5f, 0.5f), new Vector2(420f, 84f),
                                    "TROPHIES", new Color(0.55f, 0.35f, 0.05f), Cream, 36);
        trophyButtonLabel = tb.GetComponentInChildren<Text>();
        tb.onClick.AddListener(ToggleTrophies);
        var close = StoryUI.TextButton("CloseButton", box, new Vector2(0.7f, 0.07f), new Vector2(0.5f, 0.5f), new Vector2(420f, 84f),
                                       "BACK", new Color(0.55f, 0.1f, 0.1f), Cream, 36);
        close.onClick.AddListener(Close);
    }

    void Refresh()
    {
        foreach (Transform c in chaptersView) Destroy(c.gameObject);
        foreach (Transform c in trophiesView) Destroy(c.gameObject);
        progress.text = StoryMode.DoneCount + " / " + StoryMode.Count + " chapters   ·   " + StoryMode.TrophyCount + " / " + StoryMode.Trophies.Length + " trophies";
        trophyButtonLabel.text = trophiesView.gameObject.activeSelf ? "CHAPTERS" : "TROPHIES";

        // chapter cards
        int n = StoryMode.Count;
        for (int i = 0; i < n; i++)
        {
            var def = StoryMode.Chapters[i];
            bool open = StoryMode.IsUnlocked(i), done = StoryMode.IsDone(i);
            float x = (i + 0.5f) / n;
            var card = StoryUI.Box("Chapter" + i, chaptersView, new Vector2(x, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(238f, 420f));
            var bg = StoryUI.Img(card, StoryUI.Art("ui_story_card"), open ? Color.white : new Color(0.45f, 0.45f, 0.5f), true);
            if (bg.sprite == null) bg.color = open ? new Color(0.2f, 0.28f, 0.55f) : new Color(0.2f, 0.2f, 0.25f);
            var thumb = StoryUI.Img(StoryUI.Box("Picture", card, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(170f, 170f)),
                                    StoryUI.Art(def.thumb), open ? Color.white : new Color(0.3f, 0.3f, 0.3f));
            thumb.preserveAspect = true;
            StoryUI.Txt("Title", card, new Vector2(0.06f, 0.83f), new Vector2(0.94f, 0.96f), def.title, 30, Gold, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            StoryUI.Txt("Subtitle", card, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.38f), def.subtitle, 28, Cream, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            string status = done ? "<color=#7CFF7C>DONE  ·  PLAY AGAIN</color>" : open ? "<color=#FFD75A>PLAY</color>" : "<color=#9A9AA8>LOCKED</color>";
            StoryUI.Txt("Status", card, new Vector2(0.05f, 0.04f), new Vector2(0.95f, 0.17f), status, 26, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            if (!open)
            {
                var lk = StoryUI.Img(StoryUI.Box("Lock", card, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(110f, 110f)), StoryUI.Art("ui_lock"));
                lk.preserveAspect = true;
            }
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.interactable = open;
            int idx = i;
            btn.onClick.AddListener(() => Play(idx));
        }

        // trophies: 4 x 4
        var all = StoryMode.Trophies;
        for (int i = 0; i < all.Length; i++)
        {
            int col = i % 4, row = i / 4;
            bool got = StoryMode.HasTrophy(all[i].id);
            var cell = StoryUI.Box("Trophy" + i, trophiesView, new Vector2((col + 0.5f) / 4f, 1f - (row + 0.5f) / 4f), new Vector2(0.5f, 0.5f), new Vector2(420f, 120f));
            StoryUI.Img(cell, null, got ? new Color(0.35f, 0.25f, 0.05f, 0.95f) : new Color(0.15f, 0.15f, 0.2f, 0.95f));
            var ic = StoryUI.Img(StoryUI.Box("Icon", cell, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 96f), new Vector2(10f, 0f)),
                                 StoryUI.Art(got ? "ui_trophy" : "ui_trophy_locked"));
            ic.preserveAspect = true;
            StoryUI.Txt("Name", cell, new Vector2(0.27f, 0.5f), new Vector2(0.98f, 0.95f), all[i].title, 28, got ? Gold : new Color(0.7f, 0.7f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
            StoryUI.Txt("Info", cell, new Vector2(0.27f, 0.06f), new Vector2(0.98f, 0.5f), all[i].info, 22, got ? Cream : new Color(0.6f, 0.6f, 0.65f), TextAnchor.MiddleLeft, FontStyle.Normal);
        }
    }

    public void Open()
    {
        if (busy) return;
        panel.gameObject.SetActive(true);
        chaptersView.gameObject.SetActive(true);
        trophiesView.gameObject.SetActive(false);
        Refresh();
    }

    void Close() { panel.gameObject.SetActive(false); }

    void ToggleTrophies()
    {
        bool show = !trophiesView.gameObject.activeSelf;
        trophiesView.gameObject.SetActive(show);
        chaptersView.gameObject.SetActive(!show);
        Refresh();
    }

    void Update()
    {
        if (!busy && panel != null && panel.gameObject.activeSelf && (GameInput.KeyDown(KeyCode.Escape) || GameInput.PadBackDown)) Close();
    }

    void Play(int i)
    {
        if (busy || !StoryMode.IsUnlocked(i)) return;
        if (i == 0) StartCoroutine(PlayPrologue());
        else StartCoroutine(FadeThenPlay(i));
    }

    IEnumerator FadeThenPlay(int i)
    {
        busy = true;
        yield return StoryFade.Out(0.45f);
        StoryMode.PlayChapter(i);
    }

    IEnumerator PlayPrologue()
    {
        busy = true;
        Close();
        yield return StoryFade.Out(0.35f);
        var stage = StoryStage.Create("PrologueStage", 450);
        StoryFade.In(0.5f);
        AudioManager.DuckMusic(0f);
        busy = true;
        yield return StoryStage.Safe(StoryScripts.Prologue(stage), "prologue");
        yield return StoryFade.Out(0.5f);
        stage.Hide();
        StoryMode.Complete(0);
        StoryMode.PlayChapter(1);              // the song keeps playing into Chapter 1
    }
}
