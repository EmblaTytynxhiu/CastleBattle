#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One-click menu builder.
///   Tools > Castle Battle > 1. Set Up Sprite Import Settings
///   Tools > Castle Battle > 2. Build Main Menu In Open Scene
/// Keep the CastleBattleUI folder structure (Sprites/Buttons, Sprites/Panels, ...) anywhere under Assets.
/// </summary>
public static partial class CastleBattleMenuBuilder
{
    static readonly Vector2 KingPivot = new Vector2(0.475f, 0.057f);      // between his boots
    static readonly Vector2 KingFallPivot = new Vector2(0.70f, 0.057f);   // his feet in the (wider) fall frames

    static string spritesDir;
    static Font titleFont, bodyFont;

    // ------------------------------------------------------------------ import settings
    [MenuItem("Tools/Castle Battle/1. Set Up Sprite Import Settings")]
    public static void SetupImports()
    {
        if (!Locate()) return;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { spritesDir });
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool isKing = path.Replace('\\', '/').Contains("/King/");
                Vector2 kingPivot = Path.GetFileNameWithoutExtension(path).Contains("_Fall_") ? KingFallPivot : KingPivot;
                bool pivotOk = true;
                if (isKing)
                {
                    var cur = new TextureImporterSettings();
                    ti.ReadTextureSettings(cur);
                    pivotOk = cur.spriteAlignment == (int)SpriteAlignment.Custom && Vector2.Distance(cur.spritePivot, kingPivot) < 0.001f;
                }
                if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled && ti.isReadable && pivotOk &&
                    Mathf.Approximately(ti.spritePixelsPerUnit, isKing ? 320 : 100)) continue;   // already set up
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritePixelsPerUnit = 100;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.isReadable = true;                       // needed for precise (alpha) button hit areas
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                string n = Path.GetFileNameWithoutExtension(path);
                if (n == "Slider_Track" || n == "Slider_Fill") ti.spriteBorder = new Vector4(22, 0, 22, 0);
                if (n == "Panel_Wide" || n == "Panel_Main") ti.spriteBorder = new Vector4(70, 70, 70, 70);   // can stretch without bending the frame
                if (path.Replace('\\', '/').Contains("/King/"))
                {
                    ti.spritePixelsPerUnit = 320;                  // King is ~2 grid blocks tall
                    var set = new TextureImporterSettings();
                    ti.ReadTextureSettings(set);
                    set.spriteAlignment = (int)SpriteAlignment.Custom;
                    set.spritePivot = kingPivot;                       // his feet
                    ti.SetTextureSettings(set);
                }
                ti.SaveAndReimport();
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        AssetDatabase.Refresh();
        Debug.Log($"[Castle Battle] Import settings applied to {guids.Length} sprites.");
    }

    // ------------------------------------------------------------------ build
    [MenuItem("Tools/Castle Battle/2. Build Main Menu In Open Scene")]
    public static void Build()
    {
        if (!Locate()) return;
        SetupImports();
        titleFont = LoadFont("Cardo-Bold");
        bodyFont = LoadFont("CrimsonText-SemiBold");

        var canvasGO = new GameObject("CastleBattle_MainMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Build Castle Battle Menu");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        Transform root = canvasGO.transform;

        // ---------- background ----------
        var bgImg = Img("Background", root, "BG_MainMenu");
        Stretch(bgImg);
        var fitter = bgImg.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;   // always fills the screen, no stretching
        fitter.aspectRatio = 1920f / 1080f;

        var ctrl = canvasGO.AddComponent<MainMenuController>();

        // ---------- main panel (title + 4 buttons) ----------
        var main = Group("MainPanel", root);
        var title = Img("Title", main, "Title_CastleBattle");
        title.rectTransform.sizeDelta = new Vector2(620, 273);
        title.rectTransform.anchoredPosition = new Vector2(0, 380);
        Place(Img("Panel", main, "Panel_Main"), 0, -150);
        Place(Img("Ribbon", main, "Ribbon_MainMenu"), 0, 168);
        var bStart = MakeButton("StartButton", main, "Button_Start", 0, 35);
        var bHow = MakeButton("HowToPlayButton", main, "Button_HowToPlay", 0, -85);
        var bSet = MakeButton("SettingsButton", main, "Button_Settings", 0, -195);
        var bExit = MakeButton("ExitButton", main, "Button_Exit", 0, -305);
        Place(Img("Divider", main, "Divider"), 0, -405);
        UnityEventTools.AddPersistentListener(bStart.onClick, ctrl.StartGame);
        UnityEventTools.AddPersistentListener(bHow.onClick, ctrl.OpenHowToPlay);
        UnityEventTools.AddPersistentListener(bSet.onClick, ctrl.OpenSettings);
        UnityEventTools.AddPersistentListener(bExit.onClick, ctrl.ExitGame);

        var bTut = ChoiceButton(main, "TutorialButton", "TUTORIAL", "Button_Blank_Emerald", -440, -85);
        var bStats = ChoiceButton(main, "StatisticsButton", "STATISTICS", "Button_Blank_Blue", 440, -420);
        var bAch = ChoiceButton(main, "AchievementsButton", "ACHIEVEMENTS", "Button_Blank_Crimson", 440, -340);
        foreach (var b in new[] { bTut, bStats, bAch })
        {
            ((RectTransform)b.transform).sizeDelta = new Vector2(260, 68);
            b.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(230, 42);
        }
        UnityEventTools.AddPersistentListener(bTut.onClick, ctrl.StartTutorial);
        UnityEventTools.AddPersistentListener(bStats.onClick, ctrl.OpenStats);
        UnityEventTools.AddPersistentListener(bAch.onClick, ctrl.OpenAchievements);

        // ---------- how to play (a book you flip through) ----------
        var how = BuildHowToPlay(root, ctrl);

        // ---------- settings ----------
        var set = Group("SettingsPanel", root);
        Dim(set);
        Slider music, sfx; Toggle fs;
        SettingsContent(set, "Ribbon_Settings", out music, out sfx, out fs);
        var setBack = MakeButton("BackButton", set, "Button_Back", 0, -372);
        var setClose = MakeButton("CloseButton", set, "Button_Close", 600, 300);
        UnityEventTools.AddPersistentListener<float>(music.onValueChanged, ctrl.SetMusicVolume);
        UnityEventTools.AddPersistentListener<float>(sfx.onValueChanged, ctrl.SetSfxVolume);
        UnityEventTools.AddPersistentListener<bool>(fs.onValueChanged, ctrl.SetFullscreen);
        UnityEventTools.AddPersistentListener(setBack.onClick, ctrl.ShowMain);
        UnityEventTools.AddPersistentListener(setClose.onClick, ctrl.ShowMain);

        BuildModeScreens(root, ctrl);
        ctrl.statsPanel = BuildStatsPanel(root, ctrl);
        ctrl.achievementsPanel = BuildAchievementsPanel(root, ctrl);
        ctrl.shopPanel = BuildShopPanel(root, ctrl);
        ctrl.battlefieldPanel = BuildBattlefieldPanel(root, ctrl);
        ctrl.menuMusic = FindClip("music_battle_loop");

        ctrl.mainPanel = main.gameObject;
        ctrl.howToPlayPanel = how.gameObject;
        ctrl.settingsPanel = set.gameObject;
        ctrl.musicSlider = music;
        ctrl.sfxSlider = sfx;
        ctrl.fullscreenToggle = fs;
        how.gameObject.SetActive(false);
        set.gameObject.SetActive(false);

        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[Castle Battle] Main menu built. Press Play to try it. Set 'Game Scene Name' on MainMenuController to your game scene.");
    }

    // ------------------------------------------------------------------ START -> modes, grids, levels
    static void BuildModeScreens(Transform root, MainMenuController ctrl)
    {
        // ---------- 1. the three modes ----------
        var modes = Group("ModePanel", root);
        Dim(modes);
        BigPanel(modes);
        RibbonTitle(modes, "CHOOSE A MODE");
        var c1 = CardButton("OneVsOne", modes, "Mode_1v1", -440, -30);
        var c2 = CardButton("Levels", modes, "Mode_Levels", 0, -30);
        var c3 = CardButton("Skirmish", modes, "Mode_Skirmish", 440, -30);
        UnityEventTools.AddPersistentListener(c1.onClick, ctrl.ChooseOneVsOne);
        UnityEventTools.AddPersistentListener(c2.onClick, ctrl.ChooseLevels);
        UnityEventTools.AddPersistentListener(c3.onClick, ctrl.ChooseSkirmish);
        var mClose = MakeButton("CloseButton", modes, "Button_Close", 680, 320);
        UnityEventTools.AddPersistentListener(mClose.onClick, ctrl.ShowMain);

        // ---------- 2. grids (+ difficulty for skirmish) ----------
        var grids = Group("GridPanel", root);
        Dim(grids);
        BigPanel(grids);
        var title = RibbonTitle(grids, "CHOOSE A GRID");
        string[] gn = { "Grid_8x8", "Grid_12x10", "Grid_12x12", "Grid_16x16" };
        var cards = Group("Cards", grids);
        ctrl.gridCards = cards;
        for (int i = 0; i < 4; i++)
        {
            var gb = CardButton("Grid_" + i, cards, gn[i], -480 + i * 320, 40);
            UnityEventTools.AddIntPersistentListener(gb.onClick, ctrl.PickGrid, i);
        }
        var diffRow = Group("DifficultyRow", grids);
        Label("DifficultyLabel", diffRow, titleFont, 34, new Vector2(500, 50), new Vector2(0, -190), TextAnchor.MiddleCenter).text = "DIFFICULTY";
        var glow = Img("SelectedGlow", diffRow, "Select_Glow");
        glow.rectTransform.sizeDelta = new Vector2(380, 136);
        string[] dn = { "EASY", "NORMAL", "HARD" };
        string[] db = { "Button_Blank_Emerald", "Button_Blank_Blue", "Button_Blank_Crimson" };
        ctrl.difficultyButtons = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            var b = MakeButton("Difficulty_" + dn[i], diffRow, db[i], -380 + i * 380, -270);
            ((RectTransform)b.transform).sizeDelta = new Vector2(320, 94);
            var t = Label("Label", b.transform, titleFont, 36, new Vector2(300, 60), Vector2.zero, TextAnchor.MiddleCenter);
            t.text = dn[i]; t.color = new Color32(255, 246, 222, 255);
            t.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            UnityEventTools.AddIntPersistentListener(b.onClick, ctrl.SetDifficulty, i);
            ctrl.difficultyButtons[i] = (RectTransform)b.transform;
        }
        glow.rectTransform.anchoredPosition = ctrl.difficultyButtons[1].anchoredPosition;
        var gClose = MakeButton("CloseButton", grids, "Button_Close", 680, 320);
        UnityEventTools.AddPersistentListener(gClose.onClick, ctrl.ShowModes);

        // ---------- 3. levels 1-30 ----------
        var levels = Group("LevelPanel", root);
        Dim(levels);
        BigPanel(levels);
        RibbonTitle(levels, "LEVELS");
        int n = MatchSettings.LevelCount;
        ctrl.levelButtons = new Button[n];
        ctrl.levelImages = new Image[n];
        ctrl.levelNumbers = new Text[n];
        ctrl.levelGrids = new Text[n];
        ctrl.levelOpenSprite = S("Level_Button");
        ctrl.levelStars = new Image[n * 3];
        ctrl.starFull = S("Star_Full"); ctrl.starEmpty = S("Star_Empty");
        ctrl.levelLockedSprite = S("Level_Button_Locked");
        for (int i = 0; i < n; i++)
        {
            int col = i % 10, row = i / 10;
            var img = Img("Level_" + (i + 1), levels, "Level_Button");
            img.rectTransform.sizeDelta = new Vector2(112, 112);
            img.rectTransform.anchoredPosition = new Vector2(-585 + col * 130, 175 - row * 150);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors; colors.disabledColor = Color.white; colors.highlightedColor = new Color(1f, 1f, 0.85f); b.colors = colors;
            var fx = img.gameObject.AddComponent<MenuButtonFX>();
            fx.hoverSound = FindClip("ui_hover"); fx.clickSound = FindClip("ui_click");
            var num = Label("Number", img.transform, titleFont, 44, new Vector2(110, 60), new Vector2(0, 10), TextAnchor.MiddleCenter);
            num.text = (i + 1).ToString(); num.color = new Color32(255, 238, 190, 255);
            num.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            var gl = Label("Grid", img.transform, bodyFont, 18, new Vector2(110, 24), new Vector2(0, -30), TextAnchor.MiddleCenter);
            bool boss = MatchSettings.IsBossLevel(i + 1);
            gl.text = boss ? "BOSS" : MatchSettings.GridName(LevelDesigns.GridFor(i + 1));
            gl.color = boss ? new Color32(255, 120, 100, 255) : new Color32(210, 220, 240, 255);
            gl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            if (boss) img.color = new Color(1f, 0.82f, 0.8f);
            // three small stars under the button
            for (int k = 0; k < 3; k++)
            {
                var st = Img("Star_" + k, img.transform, "Star_Empty");
                st.rectTransform.sizeDelta = new Vector2(30, 30);
                st.rectTransform.anchoredPosition = new Vector2(-32 + k * 32, k == 1 ? -72 : -68);
                ctrl.levelStars[i * 3 + k] = st;
            }
            UnityEventTools.AddIntPersistentListener(b.onClick, ctrl.PlayLevel, i + 1);
            ctrl.levelButtons[i] = b; ctrl.levelImages[i] = img; ctrl.levelNumbers[i] = num; ctrl.levelGrids[i] = gl;
        }
        ctrl.levelProgress = Label("Progress", levels, titleFont, 30, new Vector2(1000, 50), new Vector2(-110, -262), TextAnchor.MiddleCenter);
        // THE ROYAL SHOP
        var shopBtn = ChoiceButton(levels, "ShopButton", "SHOP", "Button_Blank_Emerald", 560, -262);
        ((RectTransform)shopBtn.transform).sizeDelta = new Vector2(220, 68);
        shopBtn.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(190, 42);
        UnityEventTools.AddPersistentListener(shopBtn.onClick, ctrl.OpenShop);
        Label("Legend", levels, bodyFont, 26, new Vector2(1200, 44), new Vector2(0, -305), TextAnchor.MiddleCenter).text =
            "Win in few shots for 3 stars   ·   levels 10, 20 and 30 are BOSS fights against the Warlord King";
        var lClose = MakeButton("CloseButton", levels, "Button_Close", 680, 320);
        UnityEventTools.AddPersistentListener(lClose.onClick, ctrl.ShowModes);

        // ---------- 4. army setup (1 V 1 / skirmish, after the grid) ----------
        var army = BuildArmyScreen(root, ctrl);

        ctrl.armyPanel = army;
        ctrl.modePanel = modes.gameObject;
        ctrl.gridPanel = grids.gameObject;
        ctrl.levelPanel = levels.gameObject;
        ctrl.gridTitle = title;
        ctrl.difficultyRow = diffRow.gameObject;
        ctrl.difficultyGlow = glow.rectTransform;
        modes.gameObject.SetActive(false);
        grids.gameObject.SetActive(false);
        levels.gameObject.SetActive(false);
    }

    static ArmySetupPanel BuildArmyScreen(Transform root, MainMenuController ctrl)
    {
        var g = Group("ArmySetupPanel", root);
        Dim(g);
        BigPanel(g);
        var ap = g.gameObject.AddComponent<ArmySetupPanel>();
        ap.title = RibbonTitle(g, "ARMY SETUP");
        ap.title.fontSize = 32;
        ap.title.rectTransform.sizeDelta = new Vector2(700, 60);

        // pieces allowed in the square
        Label("MaxLabel", g, titleFont, 30, new Vector2(560, 50), new Vector2(-230, 232), TextAnchor.MiddleRight).text = "PIECES IN THE SQUARE";
        ap.maxMinus = StepButton("MaxMinus", g, false, 95, 232, 56);
        ap.maxValue = Label("MaxValue", g, titleFont, 44, new Vector2(120, 60), new Vector2(180, 232), TextAnchor.MiddleCenter);
        ap.maxPlus = StepButton("MaxPlus", g, true, 265, 232, 56);
        ap.maxHint = Label("MaxHint", g, bodyFont, 24, new Vector2(900, 34), new Vector2(0, 192), TextAnchor.MiddleCenter);
        ap.maxHint.color = new Color32(110, 80, 50, 255);

        // tabs
        string[] cats = { "Wood", "Stone", "Metal", "Special" };
        for (int c = 0; c < 4; c++)
        {
            ap.tabActive[c] = S("Tab_" + cats[c] + "_Active");
            ap.tabInactive[c] = S("Tab_" + cats[c] + "_Inactive");
            var tab = Place(Img("Tab_" + cats[c], g, "Tab_" + cats[c] + (c == 0 ? "_Active" : "_Inactive")), -277 + c * 185, 132);
            tab.rectTransform.sizeDelta = new Vector2(176, 102);
            tab.raycastTarget = true;
            var tb = tab.gameObject.AddComponent<Button>();
            tb.targetGraphic = tab;
            UnityEventTools.AddIntPersistentListener(tb.onClick, ap.SelectTab, c);
            ap.tabs[c] = tab;
        }
        var clear = MakeButton("ClearTabButton", g, "Button_Blank_Crimson", 500, 132);
        ((RectTransform)clear.transform).sizeDelta = new Vector2(190, 66);
        var clt = Label("Label", clear.transform, titleFont, 24, new Vector2(180, 40), Vector2.zero, TextAnchor.MiddleCenter);
        clt.text = "ALL 0"; clt.color = new Color32(255, 246, 222, 255);
        clt.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        UnityEventTools.AddPersistentListener(clear.onClick, ap.ClearTab);

        ap.woodIcons = IconFrames("Wood"); ap.stoneIcons = IconFrames("Stone");
        ap.metalIcons = IconFrames("Metal"); ap.specialIcons = IconFrames("Special");
        ap.slotNormal = S("Slot_Normal"); ap.slotEmpty = S("Slot_Locked");

        // 12 slots in two rows, each with - count +
        for (int i = 0; i < 12; i++)
        {
            float x = -510 + (i % 6) * 204, y = i < 6 ? 28 : -138;
            var sg = Group("SlotGroup_" + i, g);          // slot + its - count + (hidden when the tab has no piece here)
            ap.slotGroups[i] = sg.gameObject;
            var slot = Place(Img("Slot_" + i, sg, "Slot_Normal"), x, y);
            slot.rectTransform.sizeDelta = new Vector2(104, 104);
            var ic = Img("Icon", slot.transform, "Slot_Normal");
            ic.sprite = null; ic.preserveAspect = true;
            ic.rectTransform.sizeDelta = new Vector2(74, 74);
            ic.rectTransform.anchoredPosition = new Vector2(0, 2);
            var minus = StepButton("Minus_" + i, sg, false, x - 54, y - 76, 42);
            var count = Label("Count_" + i, sg, titleFont, 34, new Vector2(64, 44), new Vector2(x, y - 76), TextAnchor.MiddleCenter);
            var plus = StepButton("Plus_" + i, sg, true, x + 54, y - 76, 42);
            UnityEventTools.AddIntPersistentListener(minus.onClick, ap.Decrease, i);
            UnityEventTools.AddIntPersistentListener(plus.onClick, ap.Increase, i);
            ap.slots[i] = slot; ap.slotIcons[i] = ic; ap.slotCounts[i] = count;
        }

        // bottom row
        var reset = MakeButton("ResetButton", g, "Button_Blank_Blue", -400, -292);
        ((RectTransform)reset.transform).sizeDelta = new Vector2(270, 78);
        var rl = Label("Label", reset.transform, titleFont, 32, new Vector2(280, 56), Vector2.zero, TextAnchor.MiddleCenter);
        rl.text = "DEFAULTS"; rl.color = new Color32(255, 246, 222, 255);
        rl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        UnityEventTools.AddPersistentListener(reset.onClick, ap.ResetDefaults);
        ap.summary = Label("Summary", g, titleFont, 30, new Vector2(420, 50), new Vector2(0, -292), TextAnchor.MiddleCenter);
        var go = MakeButton("StartBattleButton", g, "Button_Blank_Emerald", 400, -292);
        ((RectTransform)go.transform).sizeDelta = new Vector2(320, 84);
        var gl = Label("Label", go.transform, titleFont, 32, new Vector2(320, 56), Vector2.zero, TextAnchor.MiddleCenter);
        gl.text = "NEXT"; gl.color = new Color32(255, 246, 222, 255);
        gl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        UnityEventTools.AddPersistentListener(go.onClick, ctrl.OpenBattlefield);

        var close = MakeButton("CloseButton", g, "Button_Close", 680, 320);
        UnityEventTools.AddPersistentListener(close.onClick, ctrl.BackToGrids);

        g.gameObject.SetActive(false);
        return ap;
    }

    /// <summary>A round - or + button (the aiming panel's pictures).</summary>
    static Button StepButton(string name, Transform parent, bool plus, float x, float y, float size)
    {
        string b = plus ? "Aim_Button_Plus" : "Aim_Button_Minus";
        var img = Place(Img(name, parent, b + "_Normal"), x, y);
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.preserveAspect = true;
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        var st = new SpriteState { pressedSprite = S(b + "_Pressed") };
        btn.spriteState = st;
        var fx = img.gameObject.AddComponent<MenuButtonFX>();
        fx.clickSound = FindClip("ui_click");
        fx.hoverScale = 1.08f;
        return btn;
    }

    /// <summary>
    /// The SETTINGS / OPTIONS content (main menu and pause menu share it):
    ///   left   MUSIC, SOUND EFFECTS, FULLSCREEN
    ///   right  SCREEN SHAKE & SLOW-MO, DEFENSIVE SPECIALS, WEATHER, CONTROLS (MOUSE / KEYBOARD)
    /// </summary>
    static SettingsBinder SettingsContent(Transform g, string ribbon, out Slider music, out Slider sfx, out Toggle fs)
    {
        var panel = Place(Img("Panel", g, "Panel_Wide"), 0, -40);
        panel.type = Image.Type.Sliced;
        panel.rectTransform.sizeDelta = new Vector2(1240, 780);
        Place(Img("Ribbon", g, ribbon), 0, 310);

        // ---- left column: sound and screen ----
        Label("SoundHeading", g, titleFont, 30, new Vector2(500, 44), new Vector2(-300, 222), TextAnchor.MiddleCenter).text = "<color=#962818>SOUND & SCREEN</color>";
        Label("MusicLabel", g, titleFont, 32, new Vector2(420, 46), new Vector2(-300, 160), TextAnchor.MiddleCenter).text = "MUSIC";
        music = MakeSlider("MusicSlider", g, new Vector2(-300, 110), 0.8f);
        Label("SfxLabel", g, titleFont, 32, new Vector2(420, 46), new Vector2(-300, 40), TextAnchor.MiddleCenter).text = "SOUND EFFECTS";
        sfx = MakeSlider("SfxSlider", g, new Vector2(-300, -10), 1f);
        Label("FullscreenLabel", g, titleFont, 32, new Vector2(300, 56), new Vector2(-350, -105), TextAnchor.MiddleRight).text = "FULLSCREEN";
        fs = MakeToggle("FullscreenToggle", g, new Vector2(-145, -105));

        // ---- right column: game options ----
        var binder = g.gameObject.AddComponent<SettingsBinder>();
        Label("GameHeading", g, titleFont, 30, new Vector2(500, 44), new Vector2(300, 222), TextAnchor.MiddleCenter).text = "<color=#962818>GAME</color>";
        binder.hitEffects = OptionToggle(g, 150, "SHAKE & SLOW-MO", "Big hits shake the screen, slow-mo knockouts");
        binder.defensiveSpecials = OptionToggle(g, 62, "DEFENSIVE SPECIALS", "Turret fires back, banner repairs");
        binder.weather = OptionToggle(g, -26, "WEATHER", "Night, snow and rain battles");

        Label("ControlsLabel", g, titleFont, 30, new Vector2(500, 44), new Vector2(280, -105), TextAnchor.MiddleCenter).text = "CONTROLS";
        binder.mouseButton = ChoiceButton(g, "MouseButton", "MOUSE", "Button_Blank_Blue", 74, -168);
        binder.keyboardButton = ChoiceButton(g, "KeyboardButton", "KEYBOARD", "Button_Blank_Emerald", 202, -168);
        binder.bothButton = ChoiceButton(g, "BothButton", "BOTH", "Button_Blank_Crimson", 330, -168);
        binder.gamepadButton = ChoiceButton(g, "GamepadButton", "GAMEPAD", "Button_Blank_Blue", 458, -168);
        foreach (var cb in new[] { binder.mouseButton, binder.keyboardButton, binder.bothButton, binder.gamepadButton })
        {
            ((RectTransform)cb.transform).sizeDelta = new Vector2(120, 58);
            cb.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(106, 34);
        }
        binder.controlsInfo = Label("ControlsInfo", g, bodyFont, 22, new Vector2(520, 32), new Vector2(280, -228), TextAnchor.MiddleCenter);
        binder.controlsInfo.color = new Color32(110, 80, 50, 255);

        // thin divider between the columns
        var div = new GameObject("Divider", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        div.transform.SetParent(g, false);
        div.color = new Color(0.45f, 0.32f, 0.2f, 0.35f);
        div.raycastTarget = false;
        div.rectTransform.sizeDelta = new Vector2(3, 470);
        div.rectTransform.anchoredPosition = new Vector2(0, 0);
        return binder;
    }

    static Toggle OptionToggle(Transform g, float y, string label, string sub)
    {
        var t = MakeToggle("Toggle_" + label, g, new Vector2(80, y));
        t.GetComponent<RectTransform>().sizeDelta = new Vector2(64, 64);
        var l = Label("Label_" + label, g, titleFont, 26, new Vector2(420, 34), new Vector2(340, y + 12), TextAnchor.MiddleLeft);
        l.text = label;
        var s2 = Label("Sub_" + label, g, bodyFont, 20, new Vector2(420, 28), new Vector2(340, y - 18), TextAnchor.MiddleLeft);
        s2.text = sub;
        s2.color = new Color32(110, 80, 50, 255);
        return t;
    }

    static Button ChoiceButton(Transform g, string name, string text, string baseName, float x, float y)
    {
        var b = MakeButton(name, g, baseName, x, y);
        ((RectTransform)b.transform).sizeDelta = new Vector2(160, 64);
        var t = Label("Label", b.transform, titleFont, 24, new Vector2(148, 40), new Vector2(0, 2), TextAnchor.MiddleCenter);
        t.text = text;
        t.color = new Color32(255, 246, 222, 255);
        t.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        return b;
    }

    // ------------------------------------------------------------------ HOW TO PLAY book

    class HowPic
    {
        public Sprite sprite; public string caption; public Sprite[] anim; public float fps = 8f, hold;
        public HowPic(Sprite s, string c) { sprite = s; caption = c; }
    }

    class HowPage
    {
        public string heading, body;            // right page
        public HowPic[] pics;                    // left page: pictures ...
        public string leftHeading, leftBody;     // ... or text
    }

    const string Gap = "\n<size=9> </size>\n";
    static string K(string s) { return "<color=#962818><b>" + s + "</b></color>"; }
    static string Bullets(params string[] lines) { return "• " + string.Join(Gap + "• ", lines); }
    static string Lines(params string[] lines) { return "• " + string.Join("\n• ", lines); }
    static Sprite Pick(Sprite[] a, int i) { return a != null && i >= 0 && i < a.Length ? a[i] : null; }
    static Sprite Last(Sprite[] a) { return a != null && a.Length > 0 ? a[a.Length - 1] : null; }

    static HowPic Anim(Sprite[] frames, string caption, float fps, float hold = 0f)
    {
        var p = new HowPic(Pick(frames, 0), caption) { anim = frames, fps = fps, hold = hold };
        return p;
    }

    static RectTransform BuildHowToPlay(Transform root, MainMenuController ctrl)
    {
        var how = Group("HowToPlayPanel", root);
        Dim(how);
        var howPanel = Place(Img("Panel", how, "Panel_Wide"), 0, -50);
        howPanel.type = Image.Type.Sliced;
        howPanel.rectTransform.sizeDelta = new Vector2(1240, 840);

        // ---- the pictures ----
        var wood = IconFrames("Wood"); var stone = IconFrames("Stone"); var metal = IconFrames("Metal"); var special = IconFrames("Special");
        var redIdle = Frames("Red", "Idle"); var blueIdle = Frames("Blue", "Idle");
        var redWalk = Frames("Red", "Walk"); var blueCheer = Frames("Blue", "Cheer");
        var redCheer = Frames("Red", "Cheer");
        Sprite A(string n) { return FindSpriteAnywhere(n); }

        var pages = new System.Collections.Generic.List<HowPage>
        {
            new HowPage {
                heading = "WELCOME, YOUR MAJESTY!",
                pics = new[] { Anim(redIdle, "RED KING", 8f), Anim(blueIdle, "BLUE KING", 8f) },
                body = "Two kingdoms, two castles and one cannon each." + Gap + Bullets(
                    "First you " + K("BUILD") + " a castle around your King.",
                    "Then you take turns to " + K("FIRE") + " your cannon at the enemy castle.",
                    "Knock the enemy King " + K("DOWN") + ", or empty his health bar, to win the battle!") +
                    Gap + "<i>Turn the pages with NEXT, the arrow keys, the mouse wheel, or by clicking a page.</i>" },

            new HowPage {
                heading = "GAME MODES",
                pics = new[] { new HowPic(S("Mode_1v1"), "1 V 1"), new HowPic(S("Mode_Skirmish"), "SKIRMISH"), new HowPic(S("Mode_Levels"), "LEVELS") },
                body = Bullets(
                    K("1 V 1") + " – two players on one screen take turns building and firing.",
                    K("SKIRMISH") + " – you against the computer. Choose " + K("EASY") + ", " + K("NORMAL") + " or " + K("HARD") + ".",
                    K("LEVELS") + " – 30 enemy castles in four lands: meadow, desert, snow and the dark castle.",
                    "New here? Press " + K("TUTORIAL") + " on the main menu for a guided first battle.",
                    "In 1 V 1 and Skirmish, " + K("ARMY SETUP") + " lets you choose how many of each piece you get, and the most pieces allowed in your square.",
                    "Then the " + K("BATTLEFIELD") + " screen lets you pick the land (meadow, desert, snow, dark) and the weather (clear, night, snow, rain).") },

            new HowPage {
                heading = "BUILDING YOUR CASTLE",
                pics = new[] { new HowPic(Pick(stone, 4), "STONE 2x2"), new HowPic(Pick(wood, 7), "WOOD ROOF"),
                                new HowPic(Pick(metal, 8), "METAL ARCH"), new HowPic(Pick(stone, 11), "BATTLEMENT") },
                body = Bullets(
                    "Pick a piece in " + K("RESOURCES") + " (WOOD, STONE, METAL and SPECIAL tabs), then click a square to place it.",
                    K("R") + " or the mouse wheel turns the piece, " + K("Q") + " turns it back.",
                    K("RIGHT-CLICK") + " a piece to take it back. " + K("UNDO") + ", " + K("CLEAR") + ", " + K("SAVE") + " and " + K("LOAD") + " sit under the pieces.",
                    "Press " + K("READY") + " when your castle is finished.") },

            new HowPage {
                heading = "BUILD IT STRONG",
                pics = new[] { new HowPic(Pick(stone, 4), "HEAVY BOTTOM"), new HowPic(Pick(metal, 8), "STRONG ARCHES"), new HowPic(Pick(wood, 7), "LIGHT ROOF") },
                body = Bullets(
                    "When the battle starts, " + K("GRAVITY") + " switches on. Every piece needs something under it.",
                    "Pieces that touch " + K("STICK TOGETHER") + ", so walls built side by side hold as one.",
                    "If your own King " + K("FALLS OFF") + " a wobbly castle before the fighting starts, " + K("YOU LOSE") + "!",
                    "If both Kings fall, both players build again.") },

            new HowPage {
                heading = "MATERIALS",
                pics = new[] { new HowPic(Pick(wood, 0), "WOOD"), new HowPic(Pick(stone, 0), "STONE"), new HowPic(Pick(metal, 0), "METAL"),
                                new HowPic(Pick(special, 0), "GLASS"), new HowPic(Pick(special, 2), "ICE") },
                body = Bullets(
                    K("WOOD") + " – light and handy, but it " + K("BURNS") + ".",
                    K("STONE") + " – heavy and tough. Perfect for the bottom of your castle.",
                    K("METAL") + " – the toughest of all. Great armour for your King.",
                    K("GLASS") + " – shatters at the smallest hit. Never hide behind it!",
                    K("ICE") + " – breaks quickly and turns " + K("SLIPPERY") + " in snow.") },

            new HowPage {
                heading = "SPECIAL PIECES",
                pics = new[] { new HowPic(Pick(special, 4), "DEFLECTOR"), new HowPic(Pick(special, 6), "SHIELD"), new HowPic(Pick(special, 7), "TURRET"),
                                new HowPic(Pick(special, 11), "BANNER"), new HowPic(Pick(special, 9), "WATER"), new HowPic(Pick(special, 8), "WHEEL"),
                                new HowPic(Pick(special, 10), "WEIGHT") },
                body = Bullets(
                    K("DEFLECTOR") + " and " + K("SHIELD") + " – metal armour that turns shots away.",
                    K("TURRET") + " – fires back once when an enemy shot hits it.",
                    K("REPAIR BANNER") + " – mends the pieces around it every turn.",
                    K("WATER BARREL") + " – bursts and puts out fires nearby.",
                    K("WHEEL") + " rolls, and the " + K("COUNTERWEIGHT") + " is very heavy.") +
                    Gap + "<i>Turret and banner work when DEFENSIVE SPECIALS is on in Settings.</i>" },

            new HowPage {
                heading = "YOUR KING",
                pics = new[] { Anim(redWalk, "ON THE MOVE", 10f), new HowPic(A("PowerUp_Shield"), "ROYAL SHIELD") },
                body = Bullets(
                    "While building, " + K("CLICK YOUR KING") + " (or press " + K("K") + ") to pick him up, then put him anywhere in your square.",
                    "Hide him behind stone and metal, and give him a " + K("ROOF") + ".",
                    "His " + K("HEALTH BAR") + " goes green, yellow, then red. Cannonballs and falling pieces hurt him.",
                    "A " + K("GOLD") + " bar means a Royal Shield is protecting him.") },

            new HowPage {
                heading = "AIM AND FIRE",
                pics = new[] { new HowPic(A("Cannon_Full_Red") ?? S("Aim_Fire_Red_Normal"), "YOUR CANNON"), new HowPic(S("Aim_Panel"), "AIM PANEL") },
                body = Bullets(
                    K("MOUSE") + " – grab your cannon, drag back like a slingshot and let go.",
                    "Or use the " + K("ANGLE") + " and " + K("POWER") + " - / + buttons under your castle, then press " + K("FIRE") + ".",
                    K("KEYBOARD") + " – " + K("W / S") + " change the angle, " + K("A / D") + " the power, " + K("SPACE") + " fires. Hold " + K("SHIFT") + " for slow, precise aiming.",
                    "The dotted line shows how your shot starts. Learn the curve and adjust after each shot!") },

            new HowPage {
                heading = "AMMO",
                pics = new[] { new HowPic(A("Cannonball"), "1 BALL"), new HowPic(A("StoneBall"), "2 STONE"), new HowPic(A("FireShot"), "3 FIRE"),
                                new HowPic(A("ExplosiveBarrel"), "4 BARREL"), new HowPic(A("ChainShot"), "5 CHAIN"), new HowPic(A("SplitShot"), "6 SPLIT"),
                                new HowPic(A("Boulder"), "7 BOULDER"), new HowPic(A("BouncyBall"), "8 BOUNCY") },
                body = "Press " + K("1 - 8") + " or click the ammo bar. Cannonballs never run out." + Gap + Lines(
                    K("STONE BALL") + " - heavy, smashes wood.",
                    K("FIRE") + " - sets wood burning.",
                    K("BARREL") + " - explodes when it hits.",
                    K("CHAIN") + " - cuts through wooden beams.",
                    K("SPLIT") + " - click / SPACE in the air: three balls.",
                    K("BOULDER") + " - slow, but smashes stone.",
                    K("BOUNCY") + " - ricochets off walls.") },

            new HowPage {
                heading = "POWER-UP BUBBLES",
                pics = new[] { new HowPic(A("PowerUp_Bubble"), "BUBBLE"), new HowPic(A("PowerUp_Mega"), "MEGA"), new HowPic(A("PowerUp_Triple"), "TRIPLE"),
                                new HowPic(A("PowerUp_Explosive"), "BOOM"), new HowPic(A("PowerUp_Shield"), "SHIELD"), new HowPic(A("PowerUp_Ammo"), "AMMO") },
                body = "Bubbles drift around the sky. Pop one with a shot to win its power-up for your next turn:" + Gap + Bullets(
                    K("MEGA BALL") + " – a giant ball that hits extra hard.",
                    K("TRIPLE SHOT") + " – three balls at once.",
                    K("EXPLOSIVE SHOT") + " – your shot blows up on impact.",
                    K("ROYAL SHIELD") + " – your King takes no damage until your next turn.",
                    K("EXTRA AMMO") + " – one more of every special ammo.") },

            new HowPage {
                heading = "WEATHER AND FIRE",
                pics = new[] { new HowPic(A("Fire_1"), "FIRE"), new HowPic(Pick(special, 9), "WATER"), new HowPic(Pick(special, 2), "ICE") },
                body = "With " + K("WEATHER") + " on in Settings, some battles change:" + Gap + Bullets(
                    K("NIGHT") + " – a dark sky lit by the stars.",
                    K("SNOW") + " – ice pieces become slippery.",
                    K("RAIN") + " – fire shots fizzle out.",
                    "Burning wood keeps losing health until the fire dies or a " + K("WATER BARREL") + " puts it out.",
                    "Big hits " + K("SHAKE") + " the screen and knockouts play in " + K("SLOW MOTION") + ".") },

            new HowPage {
                heading = "LEVELS, STARS AND BOSSES",
                pics = new[] { new HowPic(S("Star_Full"), "FEW SHOTS"), new HowPic(S("Star_Empty"), "MANY SHOTS"),
                                Anim(blueCheer.Length > 0 ? blueCheer : blueIdle, "THE WARLORD", 10f) },
                body = Bullets(
                    "Win a level in " + K("FEW SHOTS") + " to earn up to " + K("3 STARS") + ". Your best stars stay on the level map.",
                    "After a win, press " + K("NEXT LEVEL") + " to go on, or " + K("PLAY AGAIN") + " to chase more stars.",
                    "Levels " + K("10, 20 AND 30") + " are boss fights: the " + K("WARLORD") + " King has triple health, a glowing aura, and fires a MEGA BALL every second turn.") },

            new HowPage {
                leftHeading = "MOUSE",
                leftBody = K("BUILDING") + "\n" + Lines(
                    "Click – place a piece",
                    "Right-click – remove a piece",
                    "Wheel or R – turn the piece",
                    "Click the King – move him") + Gap + K("BATTLE") + "\n" + Lines(
                    "Drag back from your cannon",
                    "Click the ammo bar to switch",
                    "Click a SPLIT shot in the air",
                    "ESC – pause"),
                heading = "KEYBOARD",
                body = K("BUILDING") + "\n" + Lines(
                    "Arrows / WASD – move,  ENTER – place",
                    "DELETE – remove,  BACKSPACE – undo",
                    "Q / E – turn,  Z / X – piece,  TAB – type",
                    "K – King,  F – ready") + Gap + K("BATTLE") + "\n" + Lines(
                    "W / S – angle,  A / D – power  (SHIFT = fine aim)",
                    "1 – 8 – ammo,  SPACE – fire (and split)",
                    "ESC – pause") + Gap + "<i>Pick MOUSE, KEYBOARD or BOTH in Settings.</i>" },

            new HowPage {
                heading = "SIEGE WEAPONS",
                pics = new[] { new HowPic(A("Cannon_Full_Red"), "CANNON"), new HowPic(A("Catapult_Full_Red"), "CATAPULT"), new HowPic(A("Trebuchet_Full_Red"), "TREBUCHET") },
                body = "Before you build, pick your weapon (keys " + K("1 2 3") + "):" + Gap + Bullets(
                    K("CANNON") + " - flat and fast. Smash walls head-on.",
                    K("CATAPULT") + " - a floaty lob over low walls. The easiest to aim.",
                    K("TREBUCHET") + " - huge, high throws that crash down with " + K("+50%") + " damage.",
                    "The dotted line always shows how YOUR weapon throws.") },

            new HowPage {
                leftHeading = "CONTROLLER",
                leftBody = "Plug in a PlayStation (or Xbox) controller and press any button - it turns on by itself." + Gap + K("MENUS") + "\n" + Lines(
                    "D-pad / stick - move",
                    "CROSS - press,  CIRCLE - back") + Gap + K("BATTLE") + "\n" + Lines(
                    "Up / down - angle",
                    "Left / right - power",
                    "L1 / R1 - ammo,  hold L2 - fine aim",
                    "CROSS - fire (and split)",
                    "OPTIONS - pause"),
                heading = "BUILDING",
                body = Lines(
                    "D-pad / stick - move the cursor",
                    "CROSS - place a piece",
                    "CIRCLE - remove a piece",
                    "TRIANGLE - turn the piece",
                    "SQUARE - pick up the King",
                    "L1 / R1 - change piece",
                    "L2 / R2 - wood, stone, metal, special",
                    "CREATE / SHARE - undo",
                    "OPTIONS - ready") },

            new HowPage {
                heading = "THE ROYAL SHOP",
                pics = new[] { new HowPic(S("Coin"), "GOLD") },
                body = Bullets(
                    "Every level you win pays " + K("GOLD") + " - more for 3 stars, extra for a first win and for bosses.",
                    "Spend it in the " + K("SHOP") + " on the LEVELS screen: tougher walls, royal armour, more ammo, heavier shots, more power and more pieces.",
                    "Each upgrade has " + K("3 LEVELS") + " and works in every level you play.") },

            new HowPage {
                heading = "TROPHIES AND REPLAYS",
                pics = new[] { new HowPic(S("Trophy_Gold"), "16 TROPHIES"), new HowPic(S("Trophy_Locked"), "LOCKED") },
                body = Bullets(
                    "Earn " + K("16 TROPHIES") + " - like winning without losing a single block, or toppling a King with your first shot.",
                    "See them all under " + K("ACHIEVEMENTS") + " on the main menu, and your numbers under " + K("STATISTICS") + ".",
                    "When a King falls, the winning shot plays again in " + K("SLOW MOTION") + " - click or SPACE to skip.") },

            new HowPage {
                heading = "ROYAL TIPS",
                pics = new[] { new HowPic(Pick(stone, 2), "STONE BASE"), Anim(redCheer.Length > 0 ? redCheer : redIdle, "GOOD LUCK!", 10f) },
                body = Bullets(
                    "Put " + K("STONE") + " at the bottom and lighter pieces on top. Very tall towers topple easily.",
                    "A " + K("ROOF") + " stops shots dropping in from above.",
                    "Aim at the " + K("BASE") + " of enemy walls to bring the whole castle down.",
                    "Use " + K("FIRE") + " on wooden castles and the " + K("STONE BALL") + " against thick walls.",
                    K("SAVE") + " your favourite castle so you can " + K("LOAD") + " it next battle.") },
        };

        // ---- the book ----
        var bookRoot = Group("Book", how);
        var book = how.gameObject.AddComponent<HowToPlayBook>();
        book.menu = ctrl;
        book.flipSound = FindClip("ui_page_flip") ?? FindClip("ui_click");

        const float pageW = 548f, pageH = 520f, bookY = -32f;
        var cover = new GameObject("Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        cover.transform.SetParent(bookRoot, false);
        cover.color = new Color32(104, 48, 30, 255);
        cover.raycastTarget = false;
        cover.rectTransform.sizeDelta = new Vector2(pageW * 2 + 30, pageH + 26);
        cover.rectTransform.anchoredPosition = new Vector2(0, bookY);
        var coverEdge = cover.gameObject.AddComponent<Outline>();
        coverEdge.effectColor = new Color32(214, 170, 74, 255);
        coverEdge.effectDistance = new Vector2(3, -3);

        var pageHolder = Group("Pages", bookRoot);
        int n = pages.Count;
        book.pages = new GameObject[n];
        book.lefts = new RectTransform[n];
        book.rights = new RectTransform[n];
        for (int i = 0; i < n; i++)
        {
            var pg = pages[i];
            var spread = Group("Page_" + (i + 1), pageHolder);
            book.pages[i] = spread.gameObject;
            var left = PageHalf(spread, "Left", false, pageW, pageH, bookY, book);
            var right = PageHalf(spread, "Right", true, pageW, pageH, bookY, book);
            book.lefts[i] = left;
            book.rights[i] = right;

            if (pg.pics != null && pg.pics.Length > 0) PagePictures(left, pg.pics);
            else PageText(left, pg.leftHeading, pg.leftBody);
            PageText(right, pg.heading, pg.body);

            PageNumber(left, (i * 2 + 1).ToString());
            PageNumber(right, (i * 2 + 2).ToString());
            spread.gameObject.SetActive(i == 0);
        }

        // spine line drawn over every page
        var spine = new GameObject("Spine", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        spine.transform.SetParent(bookRoot, false);
        spine.color = new Color(0.3f, 0.17f, 0.08f, 0.55f);
        spine.raycastTarget = false;
        spine.rectTransform.sizeDelta = new Vector2(4, pageH);
        spine.rectTransform.anchoredPosition = new Vector2(0, bookY);

        Place(Img("Ribbon", how, "Ribbon_HowToPlay"), 0, 330);     // drawn over the top of the book

        // ---- page dots ----
        book.dots = new Image[n];
        float dotGap = 30f;
        for (int i = 0; i < n; i++)
        {
            var d = new GameObject("Dot_" + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            d.transform.SetParent(how, false);
            d.raycastTarget = false;
            d.rectTransform.sizeDelta = new Vector2(12, 12);
            d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            d.rectTransform.anchoredPosition = new Vector2((i - (n - 1) / 2f) * dotGap, -336);
            book.dots[i] = d;
        }

        // ---- buttons ----
        var prev = ChoiceButton(how, "PrevPageButton", "PREVIOUS", "Button_Blank_Blue", -440, -336);
        ((RectTransform)prev.transform).sizeDelta = new Vector2(210, 62);
        prev.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(184, 40);
        var next = ChoiceButton(how, "NextPageButton", "NEXT", "Button_Blank_Emerald", 440, -336);
        ((RectTransform)next.transform).sizeDelta = new Vector2(210, 62);
        next.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(184, 40);
        book.prevButton = prev;
        book.nextButton = next;
        book.nextLabel = next.transform.Find("Label").GetComponent<Text>();
        UnityEventTools.AddPersistentListener(prev.onClick, book.Prev);
        UnityEventTools.AddPersistentListener(next.onClick, book.Next);

        var howBack = MakeButton("BackButton", how, "Button_Back", 0, -405);
        var howClose = MakeButton("CloseButton", how, "Button_Close", 600, 330);
        UnityEventTools.AddPersistentListener(howBack.onClick, ctrl.ShowMain);
        UnityEventTools.AddPersistentListener(howClose.onClick, ctrl.ShowMain);
        return how;
    }

    /// <summary>One half of a spread: a paper sheet with its pivot on the spine so it can fold over.</summary>
    static RectTransform PageHalf(Transform spread, string name, bool right, float w, float h, float y, HowToPlayBook book)
    {
        var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(spread, false);
        img.color = HowToPlayBook.PaperColor;
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.sizeDelta = new Vector2(w, h);
        rt.pivot = new Vector2(right ? 0f : 1f, 0.5f);
        rt.anchoredPosition = new Vector2(0, y);
        var click = img.gameObject.AddComponent<HowToPlayPageClick>();
        click.book = book;
        click.rightHalf = right;

        // soft shadow next to the spine, and a darker outer edge
        AddStrip(rt, "SpineShade", right ? 0f : 1f, 34f, new Color(0.35f, 0.2f, 0.08f, 0.16f));
        AddStrip(rt, "SpineShade2", right ? 0f : 1f, 12f, new Color(0.35f, 0.2f, 0.08f, 0.14f));
        AddStrip(rt, "Edge", right ? 1f : 0f, 6f, new Color(0.5f, 0.35f, 0.18f, 0.35f));
        return rt;
    }

    static void AddStrip(RectTransform parent, string name, float anchorX, float width, Color c)
    {
        var s = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        s.transform.SetParent(parent, false);
        s.color = c;
        s.raycastTarget = false;
        var r = s.rectTransform;
        r.anchorMin = new Vector2(anchorX, 0f);
        r.anchorMax = new Vector2(anchorX, 1f);
        r.pivot = new Vector2(anchorX, 0.5f);
        r.sizeDelta = new Vector2(width, 0f);
        r.anchoredPosition = Vector2.zero;
    }

    static void PageText(RectTransform page, string heading, string body)
    {
        var h = Label("Heading", page, titleFont, 36, new Vector2(470, 54), new Vector2(0, 212), TextAnchor.MiddleCenter);
        h.text = heading;
        h.color = new Color32(150, 40, 24, 255);
        h.verticalOverflow = VerticalWrapMode.Truncate;

        var line = new GameObject("Underline", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        line.transform.SetParent(page, false);
        line.color = new Color(0.55f, 0.38f, 0.2f, 0.45f);
        line.raycastTarget = false;
        line.rectTransform.sizeDelta = new Vector2(360, 3);
        line.rectTransform.anchoredPosition = new Vector2(0, 180);

        var t = Label("Body", page, bodyFont, 25, new Vector2(470, 370), new Vector2(0, -16), TextAnchor.UpperLeft);
        t.text = body;
        t.lineSpacing = 1f;
        t.verticalOverflow = VerticalWrapMode.Truncate;     // so best fit shrinks long pages instead of spilling
        t.resizeTextMinSize = 15;
    }

    static void PagePictures(RectTransform page, HowPic[] pics)
    {
        int n = Mathf.Min(pics.Length, 8);
        int cols = n <= 3 ? n : n == 4 ? 2 : n <= 6 ? 3 : 4;
        int rows = n <= 3 ? 1 : 2;
        float size = n == 1 ? 260 : n == 2 ? 200 : n == 3 ? 150 : n == 4 ? 165 : n <= 6 ? 140 : 108;
        float gapX = size + (n >= 7 ? 16 : 30);
        float gapY = size + 66;
        for (int i = 0; i < n; i++)
        {
            int r = i / cols, c = i % cols;
            int inRow = r == rows - 1 ? n - r * cols : cols;            // the last row may be shorter: centre it
            float x = (c - (inRow - 1) / 2f) * gapX;
            float y = 14 + ((rows - 1) / 2f - r) * gapY;
            var p = pics[i];

            var frame = Place(Img("Frame_" + p.caption, page, "Slot_Normal"), x, y + 12);
            frame.rectTransform.sizeDelta = new Vector2(size, size);
            var ic = Img("Picture", frame.transform, "Slot_Normal");
            ic.sprite = p.sprite;
            ic.enabled = p.sprite != null;
            ic.preserveAspect = true;
            ic.rectTransform.sizeDelta = new Vector2(size * 0.8f, size * 0.8f);
            ic.rectTransform.anchoredPosition = Vector2.zero;
            if (p.anim != null && p.anim.Length > 1)
            {
                var a = ic.gameObject.AddComponent<UIFrameAnimation>();
                a.frames = p.anim;
                a.fps = p.fps;
                a.holdAtEnd = p.hold;
            }

            var cap = Label("Caption_" + p.caption, page, titleFont, n >= 7 ? 17 : 21, new Vector2(gapX - 4, 30), new Vector2(x, y + 12 - size / 2f - 22), TextAnchor.MiddleCenter);
            cap.text = p.caption;
            cap.color = new Color32(96, 58, 30, 255);
            cap.verticalOverflow = VerticalWrapMode.Truncate;
        }
    }

    static void PageNumber(RectTransform page, string number)
    {
        var t = Label("PageNumber", page, titleFont, 20, new Vector2(120, 28), new Vector2(0, -238), TextAnchor.MiddleCenter);
        t.text = "~ " + number + " ~";
        t.color = new Color32(130, 96, 60, 255);
    }

    /// <summary>Finds a sprite anywhere in the project (for pictures that live outside the UI folder).</summary>
    static Sprite FindSpriteAnywhere(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Sprite"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        return null;
    }

    static void BigPanel(Transform parent)
    {
        var p = Place(Img("Panel", parent, "Panel_Wide"), 0, -30);
        p.type = Image.Type.Sliced;
        p.rectTransform.sizeDelta = new Vector2(1460, 760);
    }

    /// <summary>THE ROYAL SHOP: six upgrades for the levels, bought with gold.</summary>
    /// <summary>BATTLEFIELD: pick the land and the weather for 1 V 1 / SKIRMISH.</summary>
    static GameObject BuildBattlefieldPanel(Transform root, MainMenuController ctrl)
    {
        var g = Group("BattlefieldPanel", root);
        Dim(g);
        BigPanel(g);
        var bp = g.gameObject.AddComponent<BattlefieldPanel>();
        bp.title = RibbonTitle(g, "BATTLEFIELD");
        bp.title.fontSize = 32;
        bp.title.rectTransform.sizeDelta = new Vector2(700, 60);

        // the preview: a dark frame, the land picture and a weather tint on top
        var frame = new GameObject("PreviewFrame", typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(g, false);
        var fr = frame.GetComponent<Image>(); fr.color = new Color32(58, 36, 24, 255);
        fr.rectTransform.sizeDelta = new Vector2(584, 274); fr.rectTransform.anchoredPosition = new Vector2(0, 150);
        bp.preview = Img("Preview", g, "BG_Battlefield");
        bp.preview.rectTransform.sizeDelta = new Vector2(570, 260);
        bp.preview.rectTransform.anchoredPosition = new Vector2(0, 150);
        bp.preview.raycastTarget = false;
        var tint = new GameObject("WeatherTint", typeof(RectTransform), typeof(Image));
        tint.transform.SetParent(g, false);
        bp.weatherTint = tint.GetComponent<Image>();
        bp.weatherTint.rectTransform.sizeDelta = new Vector2(570, 260);
        bp.weatherTint.rectTransform.anchoredPosition = new Vector2(0, 150);
        bp.weatherTint.raycastTarget = false;
        bp.weatherTint.color = new Color(0f, 0f, 0f, 0f);
        bp.landPictures = new[] { S("BG_Battlefield"), S("BG_Desert"), S("BG_Snow"), S("BG_Dark") };
        bp.randomPicture = bp.landPictures[0];
        bp.previewLabel = Label("PreviewLabel", g, titleFont, 30, new Vector2(900, 46), new Vector2(0, -8), TextAnchor.MiddleCenter);

        string[] lands = { "RANDOM", "MEADOW", "DESERT", "SNOW", "DARK" };
        string[] skies = { "RANDOM", "CLEAR", "NIGHT", "SNOW", "RAIN" };
        string[] landBase = { "Button_Blank_Blue", "Button_Blank_Emerald", "Button_Blank_Emerald", "Button_Blank_Emerald", "Button_Blank_Emerald" };
        string[] skyBase = { "Button_Blank_Blue", "Button_Blank_Crimson", "Button_Blank_Crimson", "Button_Blank_Crimson", "Button_Blank_Crimson" };
        Label("LandLabel", g, titleFont, 34, new Vector2(220, 50), new Vector2(-575, -75), TextAnchor.MiddleCenter).text = "LAND";
        Label("WeatherLabel", g, titleFont, 34, new Vector2(220, 50), new Vector2(-575, -165), TextAnchor.MiddleCenter).text = "WEATHER";
        var lg = Img("LandGlow", g, "Select_Glow"); lg.rectTransform.sizeDelta = new Vector2(250, 100); lg.raycastTarget = false;
        var wg = Img("WeatherGlow", g, "Select_Glow"); wg.rectTransform.sizeDelta = new Vector2(250, 100); wg.raycastTarget = false;
        bp.landGlow = lg.rectTransform; bp.weatherGlow = wg.rectTransform;
        for (int i = 0; i < 5; i++)
        {
            float x = -350 + i * 222;
            var lb = ChoiceButton(g, "Land_" + lands[i], lands[i], landBase[i], x, -75);
            ((RectTransform)lb.transform).sizeDelta = new Vector2(200, 66);
            lb.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(184, 42);
            UnityEventTools.AddIntPersistentListener(lb.onClick, bp.PickLand, i);
            bp.landButtons[i] = (RectTransform)lb.transform;
            var wb = ChoiceButton(g, "Weather_" + skies[i], skies[i], skyBase[i], x, -165);
            ((RectTransform)wb.transform).sizeDelta = new Vector2(200, 66);
            wb.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(184, 42);
            UnityEventTools.AddIntPersistentListener(wb.onClick, bp.PickWeather, i);
            bp.weatherButtons[i] = (RectTransform)wb.transform;
        }
        bp.info = Label("Info", g, bodyFont, 26, new Vector2(1000, 40), new Vector2(0, -228), TextAnchor.MiddleCenter);
        bp.info.color = new Color32(110, 80, 50, 255);

        var back = MakeButton("BackButton", g, "Button_Blank_Blue", -400, -292);
        ((RectTransform)back.transform).sizeDelta = new Vector2(270, 78);
        var bl = Label("Label", back.transform, titleFont, 32, new Vector2(260, 56), Vector2.zero, TextAnchor.MiddleCenter);
        bl.text = "BACK"; bl.color = new Color32(255, 246, 222, 255);
        bl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.BackToArmy);
        var go = MakeButton("StartBattleButton", g, "Button_Blank_Emerald", 400, -292);
        ((RectTransform)go.transform).sizeDelta = new Vector2(320, 84);
        var gl = Label("Label", go.transform, titleFont, 32, new Vector2(320, 56), Vector2.zero, TextAnchor.MiddleCenter);
        gl.text = "START BATTLE"; gl.color = new Color32(255, 246, 222, 255);
        gl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
        UnityEventTools.AddPersistentListener(go.onClick, ctrl.StartCustomMatch);
        var close = MakeButton("CloseButton", g, "Button_Close", 680, 320);
        UnityEventTools.AddPersistentListener(close.onClick, ctrl.BackToArmy);

        g.gameObject.SetActive(false);
        return g.gameObject;
    }

    static GameObject BuildShopPanel(Transform root, MainMenuController ctrl)
    {
        var g = Group("ShopPanel", root);
        Dim(g);
        BigPanel(g);
        RibbonTitle(g, "ROYAL SHOP");
        var sp = g.gameObject.AddComponent<ShopPanel>();
        sp.pipOn = S("Star_Full"); sp.pipOff = S("Star_Empty");
        sp.buySound = FindClip("sfx_powerup"); sp.failSound = FindClip("sfx_hit_metal");

        var coin = new GameObject("Coin", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        coin.transform.SetParent(g, false);
        coin.sprite = S("Coin");
        coin.preserveAspect = true;
        coin.raycastTarget = false;
        coin.rectTransform.sizeDelta = new Vector2(54, 54);
        coin.rectTransform.anchoredPosition = new Vector2(-120, 262);
        sp.goldText = Label("Gold", g, titleFont, 38, new Vector2(320, 54), new Vector2(50, 262), TextAnchor.MiddleLeft);
        sp.goldText.color = new Color32(150, 100, 20, 255);

        Sprite[] icons =
        {
            Pick(IconFrames("Stone"), 4), Pick(Frames("Red", "Idle"), 0), FindSpriteAnywhere("PowerUp_Ammo"),
            FindSpriteAnywhere("PowerUp_Mega"), FindSpriteAnywhere("Cannon_Full_Red"), Pick(IconFrames("Wood"), 4)
        };
        int n = Shop.All.Length;
        sp.buyButtons = new Button[n]; sp.buyLabels = new Text[n]; sp.pips = new Image[n * Shop.MaxLevel];
        for (int i = 0; i < n; i++)
        {
            var d = Shop.All[i];
            var pos = new Vector2(-462 + (i % 3) * 462, 105 - (i / 3) * 262);
            var card = new GameObject("Upgrade_" + d.id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            card.transform.SetParent(g, false);
            card.color = new Color(1f, 0.95f, 0.82f, 1f);
            card.raycastTarget = false;
            card.rectTransform.sizeDelta = new Vector2(440, 246);
            card.rectTransform.anchoredPosition = pos;
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.45f, 0.32f, 0.2f, 0.7f);
            ol.effectDistance = new Vector2(3, -3);

            var ic = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ic.transform.SetParent(card.transform, false);
            ic.sprite = icons[i];
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            ic.rectTransform.sizeDelta = new Vector2(120, 120);
            ic.rectTransform.anchoredPosition = new Vector2(-145, 34);

            var t = Label("Title", card.transform, titleFont, 30, new Vector2(270, 40), new Vector2(68, 80), TextAnchor.MiddleLeft);
            t.text = d.title; t.color = new Color32(150, 40, 24, 255);
            var info = Label("Info", card.transform, bodyFont, 22, new Vector2(270, 54), new Vector2(68, 34), TextAnchor.UpperLeft);
            info.text = d.info;
            var per = Label("Per", card.transform, bodyFont, 22, new Vector2(270, 30), new Vector2(68, -12), TextAnchor.MiddleLeft);
            per.text = "Each level: " + d.per; per.color = new Color32(40, 110, 60, 255);
            for (int k = 0; k < Shop.MaxLevel; k++)
            {
                var pip = new GameObject("Pip" + k, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                pip.transform.SetParent(card.transform, false);
                pip.raycastTarget = false;
                pip.rectTransform.sizeDelta = new Vector2(38, 38);
                pip.rectTransform.anchoredPosition = new Vector2(-185 + k * 42, -74);
                sp.pips[i * Shop.MaxLevel + k] = pip;
            }
            var b = ChoiceButton(card.transform, "BuyButton", "BUY", "Button_Blank_Emerald", 95, -76);
            ((RectTransform)b.transform).sizeDelta = new Vector2(210, 62);
            b.transform.Find("Label").GetComponent<RectTransform>().sizeDelta = new Vector2(186, 38);
            UnityEventTools.AddIntPersistentListener(b.onClick, sp.Buy, i);
            sp.buyButtons[i] = b;
            sp.buyLabels[i] = b.transform.Find("Label").GetComponent<Text>();
        }
        sp.message = Label("Message", g, titleFont, 28, new Vector2(1100, 40), new Vector2(0, -322), TextAnchor.MiddleCenter);
        sp.message.color = new Color32(150, 40, 24, 255);
        var back = MakeButton("BackButton", g, "Button_Back", 0, -405);
        var close = MakeButton("CloseButton", g, "Button_Close", 690, 300);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.ChooseLevels);
        UnityEventTools.AddPersistentListener(close.onClick, ctrl.ChooseLevels);
        g.gameObject.SetActive(false);
        return g.gameObject;
    }

    /// <summary>ACHIEVEMENTS: 16 trophy cards (filled in by AchievementsPanel when it opens).</summary>
    static GameObject BuildAchievementsPanel(Transform root, MainMenuController ctrl)
    {
        var g = Group("AchievementsPanel", root);
        Dim(g);
        BigPanel(g);
        RibbonTitle(g, "ACHIEVEMENTS");
        var ap = g.gameObject.AddComponent<AchievementsPanel>();
        ap.trophyGold = S("Trophy_Gold");
        ap.trophyLocked = S("Trophy_Locked");
        int n = Achievements.All.Length;
        ap.cards = new Image[n]; ap.icons = new Image[n]; ap.titles = new Text[n]; ap.infos = new Text[n];
        for (int i = 0; i < n; i++)
        {
            int col = i % 4, row = i / 4;
            var pos = new Vector2(-510 + col * 340, 215 - row * 138);
            var card = new GameObject("Trophy_" + Achievements.All[i].id, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            card.transform.SetParent(g, false);
            card.raycastTarget = false;
            card.rectTransform.sizeDelta = new Vector2(325, 124);
            card.rectTransform.anchoredPosition = pos;
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectColor = new Color(0.45f, 0.32f, 0.2f, 0.7f);
            ol.effectDistance = new Vector2(3, -3);
            ap.cards[i] = card;
            var ic = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ic.transform.SetParent(card.transform, false);
            ic.preserveAspect = true;
            ic.raycastTarget = false;
            ic.rectTransform.sizeDelta = new Vector2(86, 86);
            ic.rectTransform.anchoredPosition = new Vector2(-108, 0);
            ap.icons[i] = ic;
            var t = Label("Title", card.transform, titleFont, 23, new Vector2(212, 34), new Vector2(46, 26), TextAnchor.MiddleLeft);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            ap.titles[i] = t;
            var d = Label("Info", card.transform, bodyFont, 19, new Vector2(212, 62), new Vector2(46, -20), TextAnchor.UpperLeft);
            d.verticalOverflow = VerticalWrapMode.Truncate;
            ap.infos[i] = d;
        }
        ap.progress = Label("Progress", g, titleFont, 26, new Vector2(520, 40), new Vector2(0, 276), TextAnchor.MiddleCenter);
        ap.progress.color = new Color32(255, 238, 214, 255);
        ap.progress.GetComponent<Shadow>().effectColor = new Color(0.1f, 0.06f, 0.2f, 0.8f);
        ap.progress.rectTransform.anchoredPosition = new Vector2(0, -330);
        ap.progress.color = new Color32(150, 40, 24, 255);
        ap.progress.GetComponent<Shadow>().effectColor = new Color(1f, 0.96f, 0.85f, 0.6f);
        var back = MakeButton("BackButton", g, "Button_Back", 0, -405);
        var close = MakeButton("CloseButton", g, "Button_Close", 690, 300);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.ShowMain);
        UnityEventTools.AddPersistentListener(close.onClick, ctrl.ShowMain);
        g.gameObject.SetActive(false);
        return g.gameObject;
    }

    /// <summary>STATISTICS: lifetime numbers (filled in by StatsPanel when it opens).</summary>
    static GameObject BuildStatsPanel(Transform root, MainMenuController ctrl)
    {
        var g = Group("StatsPanel", root);
        Dim(g);
        var panel = Place(Img("Panel", g, "Panel_Wide"), 0, -30);
        panel.type = Image.Type.Sliced;
        panel.rectTransform.sizeDelta = new Vector2(1180, 760);
        RibbonTitle(g, "STATISTICS");
        var sp = g.gameObject.AddComponent<StatsPanel>();
        string[] names = { "SHOTS FIRED", "ACCURACY", "KINGS TOPPLED", "BATTLES", "PIECES DESTROYED", "FAVOURITE AMMO", "LONGEST SHOT", "LEVELS" };
        var values = new Text[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            float y = 225 - i * 62;
            if (i % 2 == 0)
            {
                var stripe = new GameObject("Stripe", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                stripe.transform.SetParent(g, false);
                stripe.color = new Color(0.55f, 0.38f, 0.2f, 0.12f);
                stripe.raycastTarget = false;
                stripe.rectTransform.sizeDelta = new Vector2(1000, 56);
                stripe.rectTransform.anchoredPosition = new Vector2(0, y);
            }
            var l = Label("Name_" + names[i], g, titleFont, 28, new Vector2(440, 44), new Vector2(-250, y), TextAnchor.MiddleRight);
            l.text = names[i];
            l.color = new Color32(150, 40, 24, 255);
            var v = Label("Value_" + names[i], g, bodyFont, 30, new Vector2(520, 44), new Vector2(290, y), TextAnchor.MiddleLeft);
            v.text = "-";
            values[i] = v;
        }
        sp.shots = values[0]; sp.accuracy = values[1]; sp.kings = values[2]; sp.battles = values[3];
        sp.blocks = values[4]; sp.favourite = values[5]; sp.longest = values[6]; sp.levels = values[7];
        // a little picture of the favourite ammo
        var fav = new GameObject("FavouriteIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fav.transform.SetParent(g, false);
        fav.preserveAspect = true;
        fav.raycastTarget = false;
        fav.rectTransform.sizeDelta = new Vector2(48, 48);
        fav.rectTransform.anchoredPosition = new Vector2(2, 225 - 5 * 62);
        sp.favouriteIcon = fav;
        string[] ammo = { "Cannonball", "StoneBall", "FireShot", "ExplosiveBarrel", "ChainShot", "SplitShot", "Boulder", "BouncyBall" };
        sp.ammoIcons = new Sprite[ammo.Length];
        for (int i = 0; i < ammo.Length; i++) sp.ammoIcons[i] = FindSpriteAnywhere(ammo[i]);
        values[5].rectTransform.anchoredPosition += new Vector2(40, 0);

        var reset = ChoiceButton(g, "ResetStatsButton", "RESET", "Button_Blank_Crimson", 430, -300);
        sp.resetLabel = reset.transform.Find("Label").GetComponent<Text>();
        UnityEventTools.AddPersistentListener(reset.onClick, sp.ResetPressed);
        var back = MakeButton("BackButton", g, "Button_Back", 0, -372);
        var close = MakeButton("CloseButton", g, "Button_Close", 560, 300);
        UnityEventTools.AddPersistentListener(back.onClick, ctrl.ShowMain);
        UnityEventTools.AddPersistentListener(close.onClick, ctrl.ShowMain);
        g.gameObject.SetActive(false);
        return g.gameObject;
    }

    static Text RibbonTitle(Transform parent, string text)
    {
        var r = Place(Img("Ribbon", parent, "Ribbon_Blank"), 0, 340);
        r.rectTransform.sizeDelta = new Vector2(760, 150);
        var t = Label("Title", r.transform, titleFont, 40, new Vector2(640, 60), new Vector2(0, 8), TextAnchor.MiddleCenter);
        t.text = text;
        t.color = new Color32(255, 238, 214, 255);
        t.GetComponent<Shadow>().effectColor = new Color(0.1f, 0.06f, 0.2f, 0.8f);
        return t;
    }

    static Button CardButton(string name, Transform parent, string sprite, float x, float y)
    {
        var img = Place(Img(name, parent, sprite), x, y);
        img.raycastTarget = true;
        img.alphaHitTestMinimumThreshold = 0.3f;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors; colors.highlightedColor = new Color(1f, 1f, 0.82f); colors.pressedColor = new Color(0.85f, 0.85f, 0.85f); b.colors = colors;
        var fx = img.gameObject.AddComponent<MenuButtonFX>();
        fx.hoverSound = FindClip("ui_hover");
        fx.clickSound = FindClip("ui_click");
        return b;
    }

    // ------------------------------------------------------------------ result screen
    [MenuItem("Tools/Castle Battle/3. Build Result Screen (Victory - Defeat) In Open Scene")]
    public static void BuildResults() { CreateResults(); }

    static ResultScreen CreateResults()
    {
        if (!Locate()) return null;
        SetupImports();

        var canvasGO = new GameObject("CastleBattle_ResultScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Build Castle Battle Result Screen");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;                       // draws above the game UI
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();

        var rs = canvasGO.AddComponent<ResultScreen>();
        var screen = Group("Screen", canvasGO.transform);

        var bg = Img("Background", screen, "BG_Battlefield");
        Stretch(bg);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;

        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        dim.transform.SetParent(screen, false);
        Stretch(dim);
        dim.raycastTarget = true;                        // blocks clicks to the game underneath

        var rays = Place(Img("Rays", screen, "Rays_Victory"), 0, 20);
        var pedestal = Place(Img("Pedestal", screen, "Pedestal"), 0, -250);
        var king = Img("WinnerKing", screen, "King_Red_Winner");
        king.rectTransform.sizeDelta = new Vector2(380, 500);
        king.rectTransform.anchoredPosition = new Vector2(0, 10);
        king.preserveAspect = true;

        var confetti = Group("Confetti", screen);
        var c1 = Img("ConfettiA", confetti, "Confetti_Overlay"); c1.rectTransform.anchoredPosition = Vector2.zero;
        var c2 = Img("ConfettiB", confetti, "Confetti_Overlay"); c2.rectTransform.anchoredPosition = new Vector2(0, 1080);

        var title = Place(Img("Title", screen, "Title_Victory"), 0, 390);
        title.rectTransform.localScale = Vector3.one * 0.73f;
        var ribbon = Place(Img("WinnerRibbon", screen, "Ribbon_Winner_Red"), 0, 235);

        var buttonPanel = Place(Img("ButtonPanel", screen, "Panel_Buttons"), 0, -425);
        var bPlay = MakeButton("PlayAgainButton", screen, "Button_PlayAgain", -470, -425);
        var bMenu = MakeButton("MainMenuButton", screen, "Button_MainMenu", 0, -425);
        var bExit = MakeButton("ExitGameButton", screen, "Button_ExitGame", 470, -425);
        var nav = bPlay.navigation; nav.mode = Navigation.Mode.Horizontal;
        bPlay.navigation = nav; bMenu.navigation = nav; bExit.navigation = nav;
        UnityEventTools.AddPersistentListener(bPlay.onClick, rs.PlayAgain);
        UnityEventTools.AddPersistentListener(bMenu.onClick, rs.MainMenu);
        UnityEventTools.AddPersistentListener(bExit.onClick, rs.ExitGame);

        // NEXT LEVEL (only shown after winning a level)
        var bNext = MakeButton("NextLevelButton", screen, "Button_Blank_Blue", -565, -425);
        ((RectTransform)bNext.transform).sizeDelta = new Vector2(380, 110);
        var nl = Label("Label", bNext.transform, titleFont, 36, new Vector2(360, 60), new Vector2(0, 4), TextAnchor.MiddleCenter);
        nl.text = "NEXT LEVEL \u00BB"; nl.color = new Color32(255, 246, 222, 255);
        var nls = nl.GetComponent<Shadow>(); nls.effectColor = new Color(0.05f, 0.08f, 0.25f, 1f); nls.effectDistance = new Vector2(2, -3);
        nl.gameObject.AddComponent<Outline>().effectColor = new Color(0.05f, 0.08f, 0.25f, 0.9f);
        UnityEventTools.AddPersistentListener(bNext.onClick, rs.NextLevel);
        // stars card (right of the King, only after winning a level)
        var card = Group("StarsCard", screen);
        var cardPanel = Place(Img("Panel", card, "Panel_Wide"), 600, 30);
        cardPanel.type = Image.Type.Sliced;
        cardPanel.rectTransform.sizeDelta = new Vector2(400, 330);
        rs.starsTitle = Label("Level", card, titleFont, 38, new Vector2(360, 50), new Vector2(600, 130), TextAnchor.MiddleCenter);
        rs.starsTitle.color = new Color32(150, 40, 28, 255);
        rs.starImages = new Image[3];
        for (int k = 0; k < 3; k++)
        {
            var st = Img("Star_" + k, card, "Star_Empty");
            st.rectTransform.sizeDelta = new Vector2(96, 96);
            st.rectTransform.anchoredPosition = new Vector2(600 + (k - 1) * 104, k == 1 ? 48 : 36);
            rs.starImages[k] = st;
        }
        rs.starsInfo = Label("Shots", card, titleFont, 30, new Vector2(360, 110), new Vector2(600, -75), TextAnchor.MiddleCenter);
        rs.starFull = S("Star_Full"); rs.starEmpty = S("Star_Empty");
        rs.starsCard = card.gameObject;

        rs.nextLevelButton = (RectTransform)bNext.transform;
        rs.playAgainButton = (RectTransform)bPlay.transform;
        rs.mainMenuButton = (RectTransform)bMenu.transform;
        rs.exitButton = (RectTransform)bExit.transform;
        rs.buttonPanel = buttonPanel.rectTransform;

        rs.screenRoot = screen.gameObject;
        rs.dim = dim; rs.rays = rays; rs.title = title; rs.winnerRibbon = ribbon; rs.winnerKing = king;
        rs.confetti = confetti.gameObject;
        rs.victoryTitle = S("Title_Victory"); rs.defeatTitle = S("Title_Defeat");
        rs.raysVictory = S("Rays_Victory"); rs.raysDefeat = S("Rays_Defeat");
        rs.ribbonRedWins = S("Ribbon_Winner_Red"); rs.ribbonBlueWins = S("Ribbon_Winner_Blue");
        rs.kingRed = S("King_Red_Winner"); rs.kingBlue = S("King_Blue_Winner");
        rs.cheerRed = Frames("Red", "Cheer"); rs.cheerBlue = Frames("Blue", "Cheer");
        dim.color = rs.victoryDim;

        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[Castle Battle] Result screen built. It hides itself on Play; call ShowVictory/ShowDefeat from your game, " +
                  "or right-click the ResultScreen component in Play Mode and pick a Test option.");
        return rs;
    }

    // ------------------------------------------------------------------ animated kings
    [MenuItem("Tools/Castle Battle/4. Add Animated Kings To Scene")]
    public static void AddKings()
    {
        if (!Locate()) return;
        SetupImports();
        var red = MakeKing("Red", new Vector3(-6f, 0f, 0f), false);
        var blue = MakeKing("Blue", new Vector3(6f, 0f, 0f), true);
        Selection.objects = new Object[] { red, blue };
        EditorSceneManager.MarkSceneDirty(red.scene);
        Debug.Log("[Castle Battle] Added King_Red and King_Blue. Their feet are at the object's position. " +
                  "Call GetComponent<KingAnimator>().Play(...) to switch animations.");
    }

    static GameObject MakeKing(string team, Vector3 pos, bool faceLeft)
    {
        var go = new GameObject("King_" + team, typeof(SpriteRenderer), typeof(KingAnimator));
        Undo.RegisterCreatedObjectUndo(go, "Add King");
        go.transform.position = pos;
        var k = go.GetComponent<KingAnimator>();
        k.idle = Frames(team, "Idle"); k.walk = Frames(team, "Walk");
        k.cheer = Frames(team, "Cheer"); k.fall = Frames(team, "Fall");
        k.faceLeft = faceLeft;
        var sr = go.GetComponent<SpriteRenderer>();
        if (k.idle.Length > 0) sr.sprite = k.idle[0];
        sr.flipX = faceLeft;
        sr.sortingOrder = 10;
        return go;
    }

    static Sprite[] Frames(string team, string anim)
    {
        string dir = spritesDir + "/King/" + team + "/" + anim;
        if (!AssetDatabase.IsValidFolder(dir)) { Debug.LogWarning("[Castle Battle] Missing folder " + dir); return new Sprite[0]; }
        var list = new System.Collections.Generic.List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { dir })) list.Add(AssetDatabase.GUIDToAssetPath(g));
        list.Sort(System.StringComparer.Ordinal);
        var res = new Sprite[list.Count];
        for (int i = 0; i < list.Count; i++) res[i] = AssetDatabase.LoadAssetAtPath<Sprite>(list[i]);
        return res;
    }

    // ------------------------------------------------------------------ castle building screen
    [MenuItem("Tools/Castle Battle/5. Build Castle Building Screen/8 x 8")]   static void Build8x8()   { BuildBuildScreen("8x8", 8, 8, 88); }
    [MenuItem("Tools/Castle Battle/5. Build Castle Building Screen/12 x 12")] static void Build12x12() { BuildBuildScreen("12x12", 12, 12, 58); }
    [MenuItem("Tools/Castle Battle/5. Build Castle Building Screen/12 x 10")] static void Build12x10() { BuildBuildScreen("12x10", 12, 10, 58); }
    [MenuItem("Tools/Castle Battle/5. Build Castle Building Screen/16 x 16")] static void Build16x16() { BuildBuildScreen("16x16", 16, 16, 44); }

    static Vector2 Scr(float x, float y) { return new Vector2(x - 960f, 540f - y); }   // screen px (y down) -> canvas

    static void BuildBuildScreen(string grid, int cols, int rows, int cell)
    {
        if (!Locate()) return;
        SetupImports();
        titleFont = LoadFont("Cardo-Bold");
        bodyFont = LoadFont("CrimsonText-SemiBold");

        var canvasGO = new GameObject("CastleBattle_BuildScreen_" + grid, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Build Castle Building Screen");
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        Transform root = canvasGO.transform;

        var bg = Img("Background", root, "BG_Build");
        Stretch(bg);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;

        // ----- left: build area -----
        int gw = cols * cell, gh = rows * cell;
        var gridImg = Img("BuildGrid", root, "BuildGrid_" + grid);
        gridImg.rectTransform.sizeDelta = new Vector2(gw, gh);
        gridImg.rectTransform.anchoredPosition = Scr(450, 590);
        gridImg.raycastTarget = true;                                   // receives clicks / drops for building
        Img("GridFrame", root, "Frame_Grid_" + grid).rectTransform.anchoredPosition = Scr(450, 590);
        Img("GridRibbon", root, "Ribbon_BuildArea_" + grid).rectTransform.anchoredPosition = Scr(450, 590 - (gh + 48) / 2f - 2);

        BuildResourcesPanel(root);

        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[Castle Battle] Building screen (" + grid + ") built. Hook ResourcePanel.onPieceSelected / onReady to your building code.");
    }

    static Sprite[] IconFrames(string cat)
    {
        string dir = spritesDir + "/Build/Icons/" + cat;
        if (!AssetDatabase.IsValidFolder(dir)) return new Sprite[0];
        var list = new System.Collections.Generic.List<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p).Contains("Archer")) continue;     // archers were removed from the game
            list.Add(p);
        }
        list.Sort(System.StringComparer.Ordinal);
        var res = new Sprite[list.Count];
        for (int i = 0; i < list.Count; i++) res[i] = AssetDatabase.LoadAssetAtPath<Sprite>(list[i]);
        return res;
    }

    static string PrettyName(string file)
    {
        // "02_Wood_Block_3x1" -> "WOOD BLOCK 3 x 1"
        int us = file.IndexOf('_');
        string s = us >= 0 ? file.Substring(us + 1) : file;
        s = s.Replace('_', ' ');
        var m = System.Text.RegularExpressions.Regex.Match(s, @"(\d+)x(\d+)");
        if (m.Success) s = s.Replace(m.Value, m.Groups[1].Value + " x " + m.Groups[2].Value);
        return s.ToUpper();
    }

    // ------------------------------------------------------------------ pause menu
    [MenuItem("Tools/Castle Battle/6. Add Pause Menu To Scene")]
    public static void BuildPause() { CreatePause(); }

    static PauseMenu CreatePause()
    {
        if (!Locate()) return null;
        SetupImports();
        titleFont = LoadFont("Cardo-Bold");
        bodyFont = LoadFont("CrimsonText-SemiBold");

        var canvasGO = new GameObject("CastleBattle_PauseMenu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Add Pause Menu");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;                         // above the game, below the result screen (100)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        var pm = canvasGO.AddComponent<PauseMenu>();

        // small pause button in the top-right corner (visible while playing)
        var pb = MakeButton("PauseButton", canvasGO.transform, "Button_PauseIcon", 0, 0);
        var pbr = pb.GetComponent<RectTransform>();
        pbr.anchorMin = pbr.anchorMax = new Vector2(1, 1);
        pbr.anchoredPosition = new Vector2(-80, -80);
        UnityEventTools.AddPersistentListener(pb.onClick, pm.Pause);

        var root = Group("PauseScreen", canvasGO.transform);
        var bg = Img("Background", root, "BG_Build");
        Stretch(bg);
        var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 1920f / 1080f;
        bg.raycastTarget = true;
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        dim.transform.SetParent(root, false);
        Stretch(dim);
        dim.color = new Color(0.02f, 0.04f, 0.11f, 0.58f);
        dim.raycastTarget = true;
        // Tip: to show the frozen game instead of the picture, delete "Background" and raise Dim's alpha.

        var main = Group("PausePanel", root);
        var title = Img("Title", main, "Title_Paused");
        title.rectTransform.sizeDelta = new Vector2(980, 280);
        title.rectTransform.anchoredPosition = Scr(960, 135);
        Img("Panel", main, "Panel_Pause").rectTransform.anchoredPosition = Scr(960, 645);
        string[] names = { "Resume", "Restart", "Options", "MainMenu", "ExitGame" };
        float[] ys = { 365, 480, 595, 710, 825 };
        var buttons = new Button[5];
        for (int i = 0; i < 5; i++)
        {
            buttons[i] = MakeButton(names[i] + "Button", main, "Button_Pause_" + names[i], 0, 0);
            buttons[i].GetComponent<RectTransform>().anchoredPosition = Scr(960, ys[i]);
        }
        UnityEventTools.AddPersistentListener(buttons[0].onClick, pm.Resume);
        UnityEventTools.AddPersistentListener(buttons[1].onClick, pm.Restart);
        UnityEventTools.AddPersistentListener(buttons[2].onClick, pm.OpenOptions);
        UnityEventTools.AddPersistentListener(buttons[3].onClick, pm.MainMenu);
        UnityEventTools.AddPersistentListener(buttons[4].onClick, pm.ExitGame);
        Img("EscHint", main, "Hint_EscToResume").rectTransform.anchoredPosition = Scr(960, 935);

        var opt = Group("OptionsPanel", root);
        Slider music, sfx; Toggle fs;
        SettingsContent(opt, "Ribbon_Options", out music, out sfx, out fs);
        var back = MakeButton("BackButton", opt, "Button_Back", 0, -372);
        UnityEventTools.AddPersistentListener<float>(music.onValueChanged, pm.SetMusicVolume);
        UnityEventTools.AddPersistentListener<float>(sfx.onValueChanged, pm.SetSfxVolume);
        UnityEventTools.AddPersistentListener<bool>(fs.onValueChanged, pm.SetFullscreen);
        UnityEventTools.AddPersistentListener(back.onClick, pm.CloseOptions);

        pm.pauseRoot = root.gameObject; pm.pausePanel = main.gameObject; pm.optionsPanel = opt.gameObject;
        pm.pauseButton = pb.gameObject;
        pm.musicSlider = music; pm.sfxSlider = sfx; pm.fullscreenToggle = fs;
        opt.gameObject.SetActive(false);
        root.gameObject.SetActive(false);

        Selection.activeGameObject = canvasGO;
        EditorSceneManager.MarkSceneDirty(canvasGO.scene);
        Debug.Log("[Castle Battle] Pause menu added. Press Esc (or the round pause button) in Play Mode.");
        return pm;
    }

    static ResourcePanel BuildResourcesPanel(Transform root)
    {
        // ----- right: resources -----
        var panelRoot = Group("ResourcesPanel", root);
        var rp = panelRoot.gameObject.AddComponent<ResourcePanel>();
        Img("Panel", panelRoot, "Panel_Resources").rectTransform.anchoredPosition = Scr(1440, 548);
        Img("Ribbon", panelRoot, "Ribbon_Resources").rectTransform.anchoredPosition = Scr(1440, 100);
        // the "pieces left" badge sits on the LEFT end of the ribbon (the pause button is in the top-right corner)
        Img("CounterBadge", panelRoot, "Badge_Counter").rectTransform.anchoredPosition = Scr(1098, 112);
        var counter = Label("CounterText", panelRoot, titleFont, 46, new Vector2(110, 70), Scr(1096, 108), TextAnchor.MiddleCenter);
        counter.color = new Color32(255, 246, 222, 255);
        counter.GetComponent<Shadow>().effectColor = new Color(0.05f, 0.1f, 0.3f, 1f);

        string[] cats = { "Wood", "Stone", "Metal", "Special" };
        string[] desc = { "Light and cheap · burns easily", "Heavy and strong · fireproof", "The toughest · bounces shots away", "Glass, ice, defenses and helpers" };
        float[] tabX = { -247, -82, 82, 247 };
        rp.tabs = new Image[4]; rp.tabActive = new Sprite[4]; rp.tabInactive = new Sprite[4];
        rp.categories = new ResourcePanel.Category[4];
        int[] defaultCounts = { 6, 4, 3, 4, 2, 4, 2, 2, 2, 3, 4, 2 };
        for (int c = 0; c < 4; c++)
        {
            rp.tabActive[c] = S("Tab_" + cats[c] + "_Active");
            rp.tabInactive[c] = S("Tab_" + cats[c] + "_Inactive");
            var tab = Img("Tab_" + cats[c], panelRoot, "Tab_" + cats[c] + (c == 0 ? "_Active" : "_Inactive"));
            tab.rectTransform.anchoredPosition = Scr(1440 + tabX[c], 215);
            tab.raycastTarget = true;
            var tb = tab.gameObject.AddComponent<Button>();
            tb.targetGraphic = tab;
            UnityEventTools.AddIntPersistentListener(tb.onClick, rp.SelectTab, c);
            rp.tabs[c] = tab;

            var icons = IconFrames(cats[c]);
            var names = new string[icons.Length];
            var counts = new int[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                names[i] = PrettyName(icons[i] ? icons[i].name : "");
                counts[i] = defaultCounts[i % defaultCounts.Length];
            }
            rp.categories[c] = new ResourcePanel.Category { name = cats[c], description = desc[c], icons = icons, pieceNames = names, counts = counts };
        }

        float[] slotX = { -232, -77, 77, 232 };
        float[] slotY = { 345, 505, 665 };
        rp.slots = new Image[12]; rp.slotIcons = new Image[12]; rp.slotBadges = new GameObject[12]; rp.slotCounts = new Text[12];
        rp.slotNormal = S("Slot_Normal"); rp.slotSelected = S("Slot_Selected"); rp.slotLocked = S("Slot_Locked");
        for (int i = 0; i < 12; i++)
        {
            var slot = Img("Slot_" + i, panelRoot, "Slot_Normal");
            slot.rectTransform.anchoredPosition = Scr(1440 + slotX[i % 4], slotY[i / 4]);
            slot.raycastTarget = true;
            var b = slot.gameObject.AddComponent<Button>();
            b.targetGraphic = slot;
            var cb = b.colors; cb.highlightedColor = new Color(1f, 0.95f, 0.75f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); b.colors = cb;
            slot.gameObject.AddComponent<MenuButtonFX>().hoverScale = 1.06f;
            UnityEventTools.AddIntPersistentListener(b.onClick, rp.SelectSlot, i);
            var ic = Img("Icon", slot.transform, "Slot_Normal");
            ic.sprite = null; ic.preserveAspect = true;
            ic.rectTransform.anchoredPosition = new Vector2(0, 4);
            var badge = Img("CountBadge", slot.transform, "Badge_Count");
            badge.rectTransform.anchoredPosition = new Vector2(50, 50);
            var ct = Label("Count", badge.transform, titleFont, 22, new Vector2(52, 40), new Vector2(0, 1), TextAnchor.MiddleCenter);
            ct.color = new Color32(255, 246, 222, 255);
            ct.GetComponent<Shadow>().effectColor = new Color(0.2f, 0.03f, 0.03f, 1f);
            rp.slots[i] = slot; rp.slotIcons[i] = ic; rp.slotBadges[i] = badge.gameObject; rp.slotCounts[i] = ct;
        }

        rp.infoTitle = Label("InfoTitle", panelRoot, titleFont, 34, new Vector2(640, 46), Scr(1440, 758), TextAnchor.MiddleCenter);
        rp.infoText = Label("InfoText", panelRoot, bodyFont, 24, new Vector2(640, 34), Scr(1440, 796), TextAnchor.MiddleCenter);
        rp.infoText.color = new Color32(110, 80, 50, 255);
        rp.counterText = counter;

        // tool row:  ROTATE · UNDO · CLEAR · SAVE · LOAD
        string[] tools = { "ROTATE", "UNDO", "CLEAR", "SAVE", "LOAD" };
        string[] toolArt = { "Button_Blank_Blue", "Button_Blank_Blue", "Button_Blank_Crimson", "Button_Blank_Emerald", "Button_Blank_Emerald" };
        UnityEngine.Events.UnityAction[] toolCalls = { rp.Rotate, rp.Undo, rp.ClearCastle, rp.SaveCastle, rp.LoadCastle };
        for (int i = 0; i < tools.Length; i++)
        {
            var tb = MakeButton(tools[i] + "Button", panelRoot, toolArt[i], 0, 0);
            var trt = tb.GetComponent<RectTransform>();
            trt.anchoredPosition = Scr(1440 + (i - 2) * 128, 858);
            trt.sizeDelta = new Vector2(122, 60);
            var tl = Label("Label", tb.transform, titleFont, 21, new Vector2(118, 36), new Vector2(0, 2), TextAnchor.MiddleCenter);
            tl.text = tools[i]; tl.color = new Color32(255, 246, 222, 255);
            tl.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.55f);
            UnityEventTools.AddPersistentListener(tb.onClick, toolCalls[i]);
        }

        var ready = MakeButton("ReadyButton", panelRoot, "Button_Ready", 0, 0);
        var rrt = ready.GetComponent<RectTransform>();
        rrt.anchoredPosition = Scr(1440, 946);
        rrt.sizeDelta = new Vector2(372, 122);
        UnityEventTools.AddPersistentListener(ready.onClick, rp.Ready);

        return rp;
    }

    // ------------------------------------------------------------------ helpers
    static bool Locate()
    {
        var g = AssetDatabase.FindAssets("Button_Start_Normal t:Texture2D");
        if (g.Length == 0)
        {
            EditorUtility.DisplayDialog("Castle Battle", "Could not find the CastleBattleUI sprites. Copy the whole CastleBattleUI folder into your Assets folder first.", "OK");
            return false;
        }
        string buttons = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(g[0])).Replace('\\', '/');
        spritesDir = Path.GetDirectoryName(buttons).Replace('\\', '/');
        return true;
    }

    static Sprite S(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Sprite", new[] { spritesDir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Sprite>(p);
        }
        Debug.LogWarning("[Castle Battle] Sprite not found: " + name);
        return null;
    }

    static AudioClip FindClip(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:AudioClip"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<AudioClip>(p);
        }
        return null;
    }

    static Font LoadFont(string name)
    {
        foreach (var g in AssetDatabase.FindAssets(name + " t:Font"))
            return AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(g));
        return null;
    }

    static RectTransform Group(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Img(string name, Transform parent, string sprite)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = S(sprite);
        img.raycastTarget = false;
        if (img.sprite) img.SetNativeSize();
        return img;
    }

    static void Stretch(Image img)
    {
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static Image Place(Image img, float x, float y)
    {
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        return img;
    }

    static void Dim(Transform parent)
    {
        var go = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = new Color(0.03f, 0.05f, 0.12f, 0.55f);
        img.raycastTarget = true;   // blocks clicks to the menu behind
        Stretch(img);
    }

    static Button MakeButton(string name, Transform parent, string baseName, float x, float y)
    {
        var img = Place(Img(name, parent, baseName + "_Normal"), x, y);
        img.raycastTarget = true;
        img.alphaHitTestMinimumThreshold = 0.3f;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        var st = new SpriteState
        {
            highlightedSprite = S(baseName + "_Highlighted"),
            pressedSprite = S(baseName + "_Pressed"),
            selectedSprite = S(baseName + "_Normal"),
            disabledSprite = S(baseName + "_Disabled")
        };
        b.spriteState = st;
        var nav = b.navigation; nav.mode = Navigation.Mode.Vertical; b.navigation = nav;
        var fx = img.gameObject.AddComponent<MenuButtonFX>();
        fx.hoverSound = FindClip("ui_hover");
        fx.clickSound = FindClip("ui_click");
        return b;
    }

    static Text Label(string name, Transform parent, Font font, int size, Vector2 rectSize, Vector2 pos, TextAnchor align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        if (font) t.font = font;
        t.fontSize = size;
        t.color = new Color32(58, 36, 20, 255);
        t.alignment = align;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        // text that is too long for its box shrinks to fit instead of spilling out
        t.resizeTextForBestFit = true;
        t.resizeTextMaxSize = size;
        t.resizeTextMinSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.55f));
        t.raycastTarget = false;
        var sh = go.GetComponent<Shadow>();
        sh.effectColor = new Color(1f, 0.96f, 0.85f, 0.6f);
        sh.effectDistance = new Vector2(0, -2);
        t.rectTransform.sizeDelta = rectSize;
        t.rectTransform.anchoredPosition = pos;
        return t;
    }

    static Slider MakeSlider(string name, Transform parent, Vector2 pos, float value)
    {
        var track = Img(name, parent, "Slider_Track");
        track.type = Image.Type.Sliced;
        track.raycastTarget = true;
        track.rectTransform.sizeDelta = new Vector2(420, 40);
        track.rectTransform.anchoredPosition = pos;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        var fa = (RectTransform)fillArea.transform;
        fa.SetParent(track.transform, false);
        fa.anchorMin = Vector2.zero; fa.anchorMax = Vector2.one;
        fa.offsetMin = new Vector2(2, 0); fa.offsetMax = new Vector2(-2, 0);
        var fill = Img("Fill", fa, "Slider_Fill");
        fill.type = Image.Type.Sliced;
        fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        var ha = (RectTransform)handleArea.transform;
        ha.SetParent(track.transform, false);
        ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one;
        ha.offsetMin = new Vector2(18, 0); ha.offsetMax = new Vector2(-18, 0);
        var handle = Img("Handle", ha, "Slider_Handle");
        handle.raycastTarget = true;
        handle.rectTransform.sizeDelta = new Vector2(64, 30);   // height = track height + 30

        var s = track.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0; s.maxValue = 1;
        s.value = value;
        return s;
    }

    static Toggle MakeToggle(string name, Transform parent, Vector2 pos)
    {
        var box = Img(name, parent, "Toggle_Box");
        box.raycastTarget = true;
        box.rectTransform.anchoredPosition = pos;
        var check = Img("Checkmark", box.transform, "Toggle_Check");
        var t = box.gameObject.AddComponent<Toggle>();
        t.targetGraphic = box;
        t.graphic = check;
        t.isOn = true;
        return t;
    }

    static void EnsureEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
#else
        if (Object.FindObjectOfType<EventSystem>() != null) return;
#endif
        var es = new GameObject("EventSystem", typeof(EventSystem));
        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var t = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (t != null) es.AddComponent(t);
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }
}
#endif
