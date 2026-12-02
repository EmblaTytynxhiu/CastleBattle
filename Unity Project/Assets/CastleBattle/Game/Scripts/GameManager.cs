using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public enum GameMode { VsComputer, TwoPlayers }
public enum GridSize { Grid8x8, Grid12x12, Grid12x10, Grid16x16 }

/// <summary>
/// Runs a whole match:
///   1. BUILD  – Red builds (then Blue, or the computer builds Blue instantly). READY ends a build.
///   2. BATTLE – physics turns on, the castles settle, then the players take turns firing.
///   3. END    – when a King is knocked over or loses his health, he plays his fall animation,
///               the winner cheers, and the Victory / Defeat screen appears.
/// "Tools > Castle Battle > 8. Build Game Scene" creates and wires all of this.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    [Header("Match")]
    public GameMode mode = GameMode.VsComputer;
    public GridSize gridSize = GridSize.Grid12x10;
    [Tooltip("Gap between the two castles, in grid squares.")]
    public float castleGap = 26f;
    [Tooltip("How far in front of its castle each cannon stands, in grid squares.")]
    public float cannonDistance = 1.6f;

    [Header("References (filled in by the builder)")]
    public GameAssets assets;
    public BuildManager red, blue;
    public CannonController redCannon, blueCannon;
    public AIPlayer ai;
    public CameraController cam;
    public ResourcePanel resourcePanel;
    public GameObject buildUI, battleUI;
    public Text bannerText;
    public RectTransform bannerRoot;
    public AmmoBar ammoBar;
    [Tooltip("Angle / Power / FIRE panel under the castle. Created automatically if empty.")]
    public AimPanel aimPanel;
    public ResultScreen resultScreen;
    public PauseMenu pauseMenu;
    [Tooltip("Small box at the bottom-left that lists the controls (mouse or keyboard).")]
    public GameObject controlsHelp;
    public Text controlsHelpText;

    public int CurrentTeam { get; private set; }

    /// <summary>Story mode: after a WON fight, skip the level result screen (stars / next level) - the story carries on.</summary>
    public static bool QuietWin;
    /// <summary>True once the match has completely finished (result screen shown, or skipped after a quiet win).</summary>
    public bool MatchOver { get; private set; }
    public PowerUpManager powerUps;
    bool readyPressed;
    bool levelMode;
    bool customArmy;
    int level;
    float announceUntil;
    int shotsFired;                 // the player's shots in a level (for the stars)
    bool bossLevel;
    bool building;
    WeatherKind weather;
    bool tutorial;
    CastleTheme theme;
    ShotReplay replay;
    TutorialGuide guide;

    readonly SiegeWeapon[] weapons = { SiegeWeapon.Cannon, SiegeWeapon.Cannon };
    SiegeChooser chooser;
    readonly int[] shotsByTeam = new int[2];
    readonly int[] blocksLost = new int[2];
    bool ending;

    /// <summary>True if this team is played by a person.</summary>
    public bool IsHumanTeam(int team) => mode == GameMode.TwoPlayers || team == 0;
    public bool IsBuilding => building;
    /// <summary>The match is over (replay, kill cam, result screen).</summary>
    public bool IsEnding => ending;

    /// <summary>A castle piece broke (achievements: flawless, demolition).</summary>
    public void OnBlockBroken(int team) { if (team == 0 || team == 1) blocksLost[team]++; }

    /// <summary>True if a human player is the one attacking this team's castle (statistics).</summary>
    public bool HumanAttacks(int team) => mode == GameMode.TwoPlayers || team == 1;

    public static Vector2Int Dimensions(GridSize g)
    {
        switch (g)
        {
            case GridSize.Grid8x8: return new Vector2Int(8, 8);
            case GridSize.Grid12x12: return new Vector2Int(12, 12);
            case GridSize.Grid16x16: return new Vector2Int(16, 16);
            default: return new Vector2Int(12, 10);
        }
    }

    public static int PiecesAllowed(GridSize g)
    {
        switch (g)
        {
            case GridSize.Grid8x8: return 18;
            case GridSize.Grid12x12: return 34;
            case GridSize.Grid16x16: return 56;
            default: return 30;
        }
    }

    /// <summary>Pieces each player may place in the square (custom from ARMY SETUP, or the grid's normal amount).</summary>
    int MaxPieces() => customArmy ? Mathf.Max(1, MatchSettings.MaxPieces) : PiecesAllowed(gridSize) + (levelMode ? Shop.ExtraPieces : 0);

    void Awake()
    {
        I = this;
        QuietWin = false;
        if (assets != null) GameAssets.I = assets;
        // what the player picked in the main menu (1V1 / LEVELS / SKIRMISH)
        if (MatchSettings.HasChoice)
        {
            gridSize = MatchSettings.Grid;
            mode = MatchSettings.Mode == MatchMode.OneVsOne ? GameMode.TwoPlayers : GameMode.VsComputer;
            levelMode = MatchSettings.Mode == MatchMode.Level;
            tutorial = MatchSettings.Mode == MatchMode.Tutorial;
            level = MatchSettings.Level;
            customArmy = !levelMode && !tutorial && MatchSettings.CustomArmy && MatchSettings.Counts != null;
            if (tutorial) gridSize = GridSize.Grid8x8;
            if (ai != null)
            {
                if (levelMode) ai.SetStrength(Mathf.Lerp(0.1f, 1f, LevelDesigns.Strength(level)));
                else if (tutorial) { ai.SetStrength(1f); ai.gentle = true; }   // accurate, but always lands short
                else ai.SetStrength(MatchSettings.Difficulty == Difficulty.Easy ? 0f : MatchSettings.Difficulty == Difficulty.Normal ? 0.5f : 1f);
            }
        }
        Block.DamageEnabled = false;
        MainMenuController.SfxVolume = PlayerPrefs.GetFloat("CB_SfxVolume", 1f);
    }

    void Start()
    {
        var d = Dimensions(gridSize);
        int gi = (int)gridSize;
        Sprite grid = assets != null && assets.grids != null && gi < assets.grids.Length ? assets.grids[gi] : null;
        red.transform.position = new Vector3(-castleGap * 0.5f - d.x, 0f, 0f);
        blue.transform.position = new Vector3(castleGap * 0.5f, 0f, 0f);
        red.faceLeft = false;                // left castle (RED) - always set here so saved castles know their side
        blue.faceLeft = true;                // right castle (BLUE)
        red.Init(d.x, d.y, grid);
        blue.Init(d.x, d.y, grid);
        // cannons stand ON THE GROUND just in front of their castles
        redCannon.PlaceOnGround(-castleGap * 0.5f + cannonDistance);
        blueCannon.PlaceOnGround(castleGap * 0.5f - cannonDistance);
        SetUpAimPanel();
        AddFlipButton();
        if (!IsSandbox) AddStabilityButton();
        if (bannerText)
        {
            bannerText.fontSize = 36;
            bannerText.resizeTextForBestFit = true;
            bannerText.resizeTextMinSize = 24;
            bannerText.resizeTextMaxSize = 36;
        }
        if (controlsHelpText)
        {
            controlsHelpText.fontSize = 19;
            controlsHelpText.color = new Color32(223, 210, 188, 255);
        }
        if (bannerRoot && bannerRoot.GetComponentInParent<CanvasScaler>() is CanvasScaler scaler)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        if (powerUps == null) powerUps = gameObject.AddComponent<PowerUpManager>();
        MakeGroundFill();
        // castle theme (Meadow / Desert / Snow Kingdom / Dark Castle) and weather (WEATHER in Settings)
        theme = Themes.Pick(levelMode, level, tutorial);
        bool picked = !levelMode && !tutorial;                       // 1 V 1 / SKIRMISH: the BATTLEFIELD screen choice
        if (picked && MatchSettings.LandChoice >= 0) theme = (CastleTheme)MatchSettings.LandChoice;
        Themes.Apply(theme, assets);
        var life = new GameObject("BackgroundLife").AddComponent<BackgroundLife>();
        life.Begin(theme, assets != null ? assets.silhouettes : null);
        if (picked && MatchSettings.WeatherChoice >= 0)
        {
            weather = (WeatherKind)MatchSettings.WeatherChoice;      // the player chose it: keep it (even snow in the desert)
            if (theme == CastleTheme.Dark && weather == WeatherKind.Night) weather = WeatherKind.Clear;   // always night there
        }
        else weather = Themes.FitWeather(theme, WeatherManager.Pick());
        if (tutorial) weather = WeatherKind.Clear;
        gameObject.AddComponent<WeatherManager>().Apply(weather);
        replay = gameObject.AddComponent<ShotReplay>();
        GameSettings.Changed += RefreshControlsHelp;
        // building has its own calm music; the battle music comes with the theme
        if (assets != null) AudioManager.PlayMusic(assets.buildMusic != null ? assets.buildMusic : assets.music, 0.8f);
        if (bannerText != null)
        {
            var hudCanvas = bannerText.canvas != null ? bannerText.canvas.rootCanvas.transform : null;
            Sprite boxSprite = controlsHelp != null && controlsHelp.GetComponent<Image>() != null ? controlsHelp.GetComponent<Image>().sprite : null;
            if (hudCanvas != null && tutorial) guide = TutorialGuide.Create(this, hudCanvas, bannerText.font, boxSprite);
            Font body = controlsHelpText != null ? controlsHelpText.font : bannerText.font;
            if (hudCanvas != null && !tutorial) chooser = SiegeChooser.Create(hudCanvas, bannerText.font, body, boxSprite,
                                                                              assets != null ? assets.weaponPictures : null);
        }
        if (battleUI) battleUI.SetActive(false);
        StartCoroutine(Match());
    }

    void SetUpAimPanel()
    {
        if (aimPanel == null) aimPanel = FindCompat.First<AimPanel>();
        if (aimPanel == null)
        {
            // put it inside the battle HUD so it hides together with the ammo bar
            Transform parent = battleUI != null ? battleUI.transform : null;
            if (parent == null)
            {
                var canvas = FindCompat.First<Canvas>();
                if (canvas != null) parent = canvas.transform;
            }
            if (parent == null) return;
            aimPanel = parent.gameObject.AddComponent<AimPanel>();
        }
        if (aimPanel.titleFont == null && bannerText != null) aimPanel.titleFont = bannerText.font;
    }

    void OnDestroy() { GameSettings.Changed -= RefreshControlsHelp; }

    /// <summary>
    /// Dark earth under the background picture, so a wide battlefield never shows empty sky at the very bottom.
    /// </summary>
    void MakeGroundFill()
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        tex.Apply();
        var go = new GameObject("GroundFill");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 1f), 2f);
        sr.color = new Color(0.27f, 0.17f, 0.11f);
        sr.sortingOrder = -101;                          // behind the background picture
        go.transform.position = new Vector3(0f, -5.5f, 6f);
        go.transform.localScale = new Vector3(300f, 40f, 1f);
    }

    void Update()
    {
        // KEYBOARD controls: the arrow keys / Enter must not also move between and press the on-screen
        // buttons, so nothing stays "selected" while playing (menus keep their normal behaviour)
        if (GameSettings.Keyboard && !ending && Time.timeScale > 0f && UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }

    /// <summary>Fills the controls box at the bottom-left for the current phase and control scheme.</summary>
    void RefreshControlsHelp()
    {
        if (controlsHelpText == null) return;
        bool kb = GameSettings.Keyboard;
        if (GameSettings.Controls == ControlScheme.Gamepad)
            controlsHelpText.text = building
                ? "<b>D-PAD</b> move   <b>CROSS</b> place   <b>CIRCLE</b> remove   <b>TRIANGLE</b> turn   <b>SQUARE</b> King\n<b>L1 / R1</b> piece   <b>L2 / R2</b> wood · stone · metal · special   <b>OPTIONS</b> ready"
                : "<b>UP / DOWN</b> angle   <b>LEFT / RIGHT</b> power   <b>L1 / R1</b> ammo   <b>CROSS</b> fire   <b>OPTIONS</b> pause";
        else if (GameSettings.Both)
            controlsHelpText.text = building
                ? "<b>CLICK</b> or <b>ENTER</b> place   <b>RIGHT CLICK</b> or <b>DELETE</b> remove   <b>WHEEL / R</b> turn\n<b>ARROWS</b> move   <b>Z / X</b> piece   <b>TAB</b> type   <b>K</b> King   <b>F</b> ready"
                : "<b>DRAG</b> from your cannon or <b>W/S A/D</b>   <b>1-8</b> ammo   <b>SPACE</b> fire";
        else if (building)
            controlsHelpText.text = kb
                ? "<b>ARROWS / WASD</b> move   <b>ENTER</b> place   <b>Z / X</b> piece   <b>TAB</b> type\n<b>Q / E</b> turn   <b>K</b> King   <b>DELETE</b> remove   <b>BACKSPACE</b> undo   <b>F</b> ready"
                : "<b>CLICK</b> place   <b>RIGHT CLICK</b> remove   <b>WHEEL / R</b> turn\n<b>CLICK THE KING</b> to move him";
        else
            controlsHelpText.text = kb
                ? "<b>W / S</b> angle   <b>A / D</b> power   <b>1-8</b> ammo   <b>SPACE</b> fire"
                : "<b>DRAG BACK</b> from your cannon, or use the panel   <b>1-8</b> ammo";
        controlsHelpText.text = controlsHelpText.text.Replace("1-8", "1–9");
        if (controlsHelp)
        {
            controlsHelp.SetActive(true);
            var rt = controlsHelp.transform as RectTransform;
            // building: under the build grid (left);  battle: above the ammo bar (centre)
            if (rt) rt.anchoredPosition = building ? new Vector2(-490f, 48f) : new Vector2(0f, 172f);
        }
    }

    /// <summary>Hooked to the READY! button of the RESOURCES panel.</summary>
    public void PlayerReady()
    {
        if (guide != null && !guide.BuildDone) { guide.NotYet(); return; }
        readyPressed = true;
    }

    void AddStabilityButton()
    {
        if (!resourcePanel || !(FindDeep(resourcePanel.transform, "ReadyButton") is RectTransform ready)) return;
        var test = new GameObject("Test Stability", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)test.transform;
        rect.SetParent(ready.parent, false);
        rect.anchorMin = ready.anchorMin;
        rect.anchorMax = ready.anchorMax;
        ready.anchoredPosition += new Vector2(114f, 0f);
        rect.anchoredPosition = ready.anchoredPosition + new Vector2(-ready.rect.width * 0.5f - 126f, 0f);
        rect.sizeDelta = new Vector2(228f, 60f);
        var image = test.GetComponent<Image>();
        var style = FindDeep(resourcePanel.transform, "LOADButton");
        if (style && style.GetComponent<Image>() is Image sample) image.sprite = sample.sprite;
        else image.color = new Color32(79, 54, 33, 255);
        var button = test.GetComponent<Button>();
        button.targetGraphic = image;
        var label = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.font = controlsHelpText ? controlsHelpText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.text = "TEST STABILITY";
        label.fontSize = 24;
        label.color = new Color32(255, 220, 152, 255);
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        button.onClick.AddListener(() =>
        {
            if (!building || !resourcePanel.builder || Time.timeScale <= 0f) return;
            string result = resourcePanel.builder.TestStability(GameObject.Find("Ground"), weather == WeatherKind.Snow);
            if (stabilityMessage != null) StopCoroutine(stabilityMessage);
            stabilityMessage = StartCoroutine(ShowStabilityResult(result));
        });
    }

    Coroutine stabilityMessage;

    IEnumerator ShowStabilityResult(string result)
    {
        if (controlsHelpText) controlsHelpText.text = result;
        yield return new WaitForSeconds(3f);
        if (building && controlsHelpText && controlsHelpText.text == result) RefreshControlsHelp();
        stabilityMessage = null;
    }

    void Banner(string text)
    {
        if (Time.time < announceUntil) return;      // a power-up message is showing
        if (bannerText) bannerText.text = text;
    }

    /// <summary>Shows a message on the banner for a couple of seconds (power-ups, level results).</summary>
    public void Announce(string text, float seconds = 2.5f)
    {
        if (bannerText) bannerText.text = text;
        announceUntil = Time.time + seconds;
    }

    // ================================================================ SANDBOX
    bool IsSandbox => MatchSettings.HasChoice && MatchSettings.Sandbox;

    /// <summary>
    /// SANDBOX: just a castle builder - no enemy, no fight, no READY. Build anything with as many pieces as you
    /// like; SAVE / LOAD keep your castles (they can be loaded in 1 V 1 and SKIRMISH too).
    /// </summary>
    IEnumerator SandboxLoop()
    {
        building = true;
        RefreshControlsHelp();
        if (buildUI) buildUI.SetActive(true);
        if (battleUI) battleUI.SetActive(false);
        if (ammoBar) ammoBar.gameObject.SetActive(false);
        if (aimPanel) aimPanel.Hide();
        if (bannerRoot) bannerRoot.anchoredPosition = new Vector2(-470f, -70f);
        HideReadyButton();
        var counts = new int[resourcePanel.categories.Length][];
        for (int c = 0; c < counts.Length; c++)
        {
            int n = resourcePanel.categories[c].icons != null ? resourcePanel.categories[c].icons.Length : 0;
            counts[c] = new int[n];
            for (int i = 0; i < n; i++) counts[c][i] = 99;
        }
        resourcePanel.ResetAll(999, counts);
        red.BeginBuild(resourcePanel);
        cam.ShowBuild(red);
        Banner("SANDBOX  ·  BUILD ANYTHING  ·  SAVE TO KEEP IT");
        while (true)
        {
            HideReadyButton();                       // keep READY away even if something turns it back on
            yield return null;
        }
    }

    /// <summary>Sandbox has no battle, so the READY button goes.</summary>
    void HideReadyButton()
    {
        if (resourcePanel == null) return;
        foreach (var b in resourcePanel.GetComponentsInChildren<Button>(true))
        {
            string m = b.onClick.GetPersistentEventCount() > 0 ? b.onClick.GetPersistentMethodName(0) : "";
            if (m == "Ready" || m == "PlayerReady" || b.name.ToUpperInvariant().Contains("READY"))
                if (b.gameObject.activeSelf) b.gameObject.SetActive(false);
        }
    }

    /// <summary>A FLIP button next to LOAD in the RESOURCES panel's tool row.</summary>
    void AddFlipButton()
    {
        if (resourcePanel == null) return;
        var load = FindDeep(resourcePanel.transform, "LOADButton") as RectTransform;
        var clear = FindDeep(resourcePanel.transform, "CLEARButton") as RectTransform;
        if (load == null || clear == null || FindDeep(resourcePanel.transform, "FLIPButton") != null) return;
        var copy = Instantiate(load.gameObject, load.parent, false);
        copy.name = "FLIPButton";
        var b = copy.GetComponent<Button>();
        if (b != null) { b.onClick = new Button.ButtonClickedEvent(); b.onClick.AddListener(resourcePanel.FlipCastle); }
        var label = copy.GetComponentInChildren<Text>(true);
        if (label != null) label.text = "FLIP";
        // six tool buttons in the row now
        string[] order = { "ROTATEButton", "UNDOButton", "CLEARButton", "SAVEButton", "LOADButton", "FLIPButton" };
        float cx = clear.anchoredPosition.x, y = clear.anchoredPosition.y;
        for (int i = 0; i < order.Length; i++)
        {
            var rt = FindDeep(resourcePanel.transform, order[i]) as RectTransform;
            if (rt == null) continue;
            rt.anchoredPosition = new Vector2(cx + (i - 2.5f) * 112f, y);
            rt.sizeDelta = new Vector2(106f, rt.sizeDelta.y);
            var t = rt.GetComponentInChildren<Text>(true);
            if (t != null) t.rectTransform.sizeDelta = new Vector2(102f, t.rectTransform.sizeDelta.y);
        }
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

    IEnumerator Match()
    {
        if (IsSandbox) { yield return SandboxLoop(); yield break; }

        // ---------------- build phase ----------------
        if (levelMode) LevelDesigns.Build(level, blue);     // the level's enemy castle is waiting for you
        if (tutorial) LevelDesigns.BuildMap(LevelDesigns.TutorialMap, blue);
        bossLevel = levelMode && MatchSettings.IsBossLevel(level);
        if (bossLevel && blue.King != null)
        {
            blue.King.MakeWarlord();                          // 3x health, red aura
            if (ai != null) ai.SetStrength(1f);
        }
        string title = bossLevel ? "BOSS LEVEL " + level + "  ·  THE WARLORD KING"
                     : tutorial ? "TUTORIAL  ·  BUILD YOUR CASTLE"
                     : levelMode ? "LEVEL " + level + "  ·  BUILD YOUR CASTLE" : "RED KING  ·  BUILD YOUR CASTLE";
        if (guide != null) StartCoroutine(guide.BuildSteps(red));
        yield return Build(red, title);
        if (guide != null) guide.Hide();
        if (mode == GameMode.TwoPlayers)
            yield return Build(blue, "BLUE KING  ·  BUILD YOUR CASTLE");
        else if (!levelMode && !tutorial)
            ai.BuildCastle(blue, MaxPieces(), customArmy ? MatchSettings.CopyCounts() : null);

        // ---------------- siege weapons ----------------
        if (mode != GameMode.TwoPlayers && ai != null && !tutorial)
            weapons[1] = bossLevel ? SiegeWeapon.Trebuchet : ai.ChooseWeapon();
        ApplyWeapon(redCannon, 0, -castleGap * 0.5f + cannonDistance);
        ApplyWeapon(blueCannon, 1, castleGap * 0.5f - cannonDistance);
        if (bossLevel) blueCannon.maxPower *= 1.12f;          // the Warlord's weapon is stronger

        // ---------------- battle ----------------
        if (buildUI) buildUI.SetActive(false);
        if (battleUI) battleUI.SetActive(true);
        if (bannerRoot) bannerRoot.anchoredPosition = new Vector2(0f, -70f);      // centred for the battle
        building = false;
        RefreshControlsHelp();
        cam.ShowBattle(red, blue);
        WeatherManager.ApplyPhysics();                      // SNOW: ice gets slippery
        float redKingY = red.King != null ? red.King.transform.position.y : 0f;
        float blueKingY = blue.King != null ? blue.King.transform.position.y : 0f;
        red.ActivatePhysics();
        blue.ActivatePhysics();
        AudioManager.PlayMusic(Themes.Music(assets, theme), 1.5f);
        Banner(weather != WeatherKind.Clear ? "TO BATTLE!  ·  " + WeatherManager.Describe(weather) : "TO BATTLE!  ·  " + Themes.Name(theme));
        // let the castles settle before anything can break (at least 2 s, until calm, at most 5 s)
        float settle = 0f, calmFor = 0f;
        while (settle < 5f)
        {
            settle += Time.deltaTime;
            calmFor = red.IsCalm() && blue.IsCalm() ? calmFor + Time.deltaTime : 0f;
            if (settle >= 2f && calmFor > 0.5f) break;
            yield return null;
        }

        // a badly built castle: if a King fell off or tipped over on his own, he loses right away
        bool redFell = KingFell(red.King, redKingY);
        bool blueFell = KingFell(blue.King, blueKingY);
        if (redFell && blueFell)
        {
            Announce("BOTH KINGS FELL OFF THEIR CASTLES!  BUILD AGAIN!", 3f);
            yield return new WaitForSeconds(3f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield break;
        }
        if (redFell || blueFell)
        {
            var fallen = redFell ? red.King : blue.King;
            fallen.ForceDefeat();
            string who = redFell ? "RED" : "BLUE";
            Announce("THE " + who + " KING FELL OFF HIS OWN CASTLE!", 2.5f);
            yield return new WaitForSeconds(2.5f);
            yield return EndGame(redFell ? 1 : 0, true);
            yield break;
        }
        Block.DamageEnabled = true;
        red.ArmGlue();
        blue.ArmGlue();
        if (red.King) red.King.ShowHealthBar();
        if (blue.King) blue.King.ShowHealthBar();
        if (levelMode) ApplyShopUpgrades();

        // power-up bubbles float in the open space between the cannons
        var dims = Dimensions(gridSize);
        float half = castleGap * 0.5f - cannonDistance - 2.2f;
        powerUps.Setup(-half, half, 3f, Mathf.Max(6f, dims.y * 0.75f));

        CurrentTeam = 0;
        while (true)
        {
            var cannon = CurrentTeam == 0 ? redCannon : blueCannon;
            var enemy = CurrentTeam == 0 ? blue : red;
            bool human = mode == GameMode.TwoPlayers || CurrentTeam == 0;
            string who = CurrentTeam == 0 ? "RED KING" : "BLUE KING";
            if (ammoBar) ammoBar.Bind(cannon);
            cannon.BeginTurn(human);
            var king = CurrentTeam == 0 ? red.King : blue.King;
            var pu = powerUps.BeginTurn(CurrentTeam, cannon, king);
            // the Warlord King fires a MEGA BALL every second turn
            if (bossLevel && CurrentTeam == 1 && pu == PowerUpType.None && cannon.ShotPowerUp == PowerUpType.None && (turnNumber / 2) % 2 == 1)
                cannon.SetShotPowerUp(PowerUpType.MegaBall);
            int mended = RepairBanner.TickAll(CurrentTeam);
            if (pu != PowerUpType.None)
                Announce(who + "  ·  POWER-UP: " + PowerUpManager.Name(pu) + "!", 2.2f);
            else if (mended > 0)
                Announce(who + "'S BANNER MENDED " + mended + (mended == 1 ? " PIECE" : " PIECES"), 2f);
            string whoName = bossLevel && CurrentTeam == 1 ? "THE WARLORD KING" : who;
            Banner(human ? who + "  ·  TAKE AIM!" : whoName + " IS AIMING...");
            if (aimPanel) aimPanel.Bind(cannon, human);
            if (!human) StartCoroutine(ai.TakeTurn(cannon, enemy.KingTarget));
            if (guide != null && human && turnNumber == 0) StartCoroutine(guide.BattleSteps(cannon, enemy.TutorialSupport()));
            if (guide != null && turnNumber == 2) StartCoroutine(guide.FinalTip());
            // a drumroll when this shot could finish the enemy King
            var enemyKing = enemy.King;
            bool finalShot = enemyKing != null && !enemyKing.IsDefeated && enemyKing.Health <= enemyKing.maxHealth * 0.35f;
            if (finalShot && assets != null)
            {
                AudioManager.PlayLoop(assets.drumroll, 0.55f);
                AudioManager.DuckMusic(0.35f);
                if (Time.time >= announceUntil) Banner(human ? who + "  ·  THE FINAL SHOT?" : whoName + " TAKES AIM...");
            }
            while (!cannon.HasFired) yield return null;
            if (finalShot) { AudioManager.StopLoop(); AudioManager.DuckMusic(1f); }
            shotsByTeam[CurrentTeam]++;
            if (replay) replay.BeginRecording();
            if (CurrentTeam == 0) shotsFired++;
            turnNumber++;
            // follow the cannonball (the newest shot)
            if (Projectile.Active.Count > 0) cam.Follow(Projectile.Active[Projectile.Active.Count - 1].transform);

            yield return WaitForResolution();
            if (replay) replay.StopRecording();
            cam.ShowBattleAgain();
            powerUps.AfterTurn();
            if (levelMode && red.King && !red.King.IsDefeated && Shop.MedicPerTurn > 0f)
                red.King.Heal(red.King.maxHealth * Shop.MedicPerTurn);      // ROYAL MEDIC

            int winner;
            if (CheckWinner(out winner)) { yield return EndGame(winner); yield break; }
            CurrentTeam = 1 - CurrentTeam;
        }
    }

    int turnNumber;

    /// <summary>LEVELS: the upgrades bought in the Royal Shop make the Red army stronger.</summary>
    void ApplyShopUpgrades()
    {
        float bm = Shop.BlockHealthMul;
        if (bm > 1f)
            foreach (var b in red.GetComponentsInChildren<Block>())
                if (b.material == PieceMaterial.Stone || b.material == PieceMaterial.Metal) b.ScaleHealth(bm);
        if (red.King) red.King.ScaleHealth(Shop.KingHealthMul);
        redCannon.maxPower *= Shop.PowerMul;
        redCannon.shotDamage *= Shop.DamageMul;
        for (int i = 1; i < redCannon.ammo.Length; i++) redCannon.ammo[i] += Shop.ExtraAmmo;
        // supplies bought in the shop (used up now)
        var used = new System.Collections.Generic.List<string>();
        if (red.King && Shop.UseSupply(Shop.Supply.KingPotion)) { red.King.ScaleHealth(1.5f); used.Add("KING'S POTION"); }
        if (Shop.UseSupply(Shop.Supply.AmmoCrate)) { for (int i = 1; i < redCannon.ammo.Length; i++) redCannon.ammo[i] += 2; used.Add("AMMO CRATE"); }
        int lives = Shop.SuppliesActive ? Shop.Owned(Shop.Supply.ExtraLife) : 0;
        if (lives > 0) used.Add(lives + (lives == 1 ? " EXTRA LIFE" : " EXTRA LIVES") + " READY");
        if (used.Count > 0) Announce(string.Join("  ·  ", used.ToArray()), 3f);
    }

    /// <summary>ROYAL SHOP (Extra Life): the beaten Red King gets back up on top of what is left of his castle.</summary>
    bool TryExtraLife()
    {
        if (!levelMode || red.King == null || !red.King.IsDefeated) return false;
        if (blue.King == null || blue.King.IsDefeated) return false;           // both down: no need, you won/drew
        if (!Shop.UseSupply(Shop.Supply.ExtraLife)) return false;
        float x = red.Center.x, top = red.Origin.y + red.rows + 2f, y = red.Origin.y;
        foreach (var h in Physics2D.RaycastAll(new Vector2(x, top), Vector2.down, red.rows + 4f))
        {
            if (h.collider == null || h.collider.isTrigger || h.collider.GetComponentInParent<KingUnit>() != null) continue;
            y = h.point.y; break;
        }
        red.King.Revive(0.5f, new Vector2(x, y + 0.05f));
        Announce("EXTRA LIFE!  THE KING GETS BACK UP  ·  " + Shop.Owned(Shop.Supply.ExtraLife) + " LEFT", 3f);
        return true;
    }

    void ApplyWeapon(CannonController c, int team, float x)
    {
        Sprite frame = null, arm = null;
        if (assets != null)
        {
            if (weapons[team] == SiegeWeapon.Catapult) { frame = Pick(assets.catapultFrame, team); arm = Pick(assets.catapultArm, team); }
            if (weapons[team] == SiegeWeapon.Trebuchet) { frame = Pick(assets.trebuchetFrame, team); arm = Pick(assets.trebuchetArm, team); }
        }
        c.SetWeapon(weapons[team], frame, arm);
        c.PlaceOnGround(x);
    }

    static Sprite Pick(Sprite[] a, int i) => a != null && i < a.Length ? a[i] : null;

    IEnumerator Build(BuildManager bm, string text)
    {
        readyPressed = false;
        building = true;
        if (buildUI) buildUI.SetActive(false);
        cam.ShowBuild(bm);
        // first the siege weapon (not in the tutorial)
        if (chooser != null)
        {
            var res = new SiegeWeapon[1];
            if (controlsHelp) controlsHelp.SetActive(false);
            if (bannerRoot) bannerRoot.anchoredPosition = new Vector2(0f, -70f);
            Banner((bm.team == 0 ? "RED KING" : "BLUE KING") + "  ·  CHOOSE YOUR WEAPON");
            yield return chooser.Choose(bm.team, bm.team == 0 ? "RED KING" : "BLUE KING", res);
            weapons[bm.team] = res[0];
        }
        RefreshControlsHelp();
        if (buildUI) buildUI.SetActive(true);
        if (bannerRoot) bannerRoot.anchoredPosition = new Vector2(-470f, -70f);   // over the build area (left)
        if (customArmy) resourcePanel.ResetAll(MaxPieces(), MatchSettings.CopyCounts());
        else resourcePanel.ResetAll(MaxPieces());
        if (levelMode && bm == red)
        {
            string used = Shop.ApplyBuildSupplies(resourcePanel);      // ROYAL SHOP: material bundles, mason's pack
            if (used != "") Announce(used, 3f);
        }
        bm.BeginBuild(resourcePanel);
        cam.ShowBuild(bm);
        Banner(text);
        while (!readyPressed) yield return null;
        bm.EndBuild();
    }

    IEnumerator WaitForResolution()
    {
        float t = 0f;
        // shots still flying (and a catapult turret about to fire back)
        while ((Projectile.Active.Count > 0 || Time.time < DefenseTurret.BusyUntil) && t < 12f) { t += Time.deltaTime; yield return null; }
        float calm = 0f;
        t = 0f;
        while (t < 5f)
        {
            t += Time.deltaTime;
            calm = red.IsCalm() && blue.IsCalm() ? calm + Time.deltaTime : 0f;
            if (calm > 0.6f) break;
            yield return null;
        }
        yield return new WaitForSeconds(0.3f);
    }

    /// <summary>True if a King tipped over, fell off the map, or dropped down from where he was placed.</summary>
    internal static bool KingFell(KingUnit king, float startY)
    {
        if (king == null) return true;
        return king.IsKnockedOver || king.transform.position.y < startY - 1.2f;
    }

    bool CheckWinner(out int winner)
    {
        TryExtraLife();
        bool redDown = red.King == null || red.King.IsDefeated;
        bool blueDown = blue.King == null || blue.King.IsDefeated;
        winner = -1;
        if (!redDown && !blueDown) return false;
        winner = redDown && blueDown ? CurrentTeam : (redDown ? 1 : 0);
        return true;
    }

    IEnumerator EndGame(int winner, bool fellOff = false)
    {
        ending = true;
        if (pauseMenu) pauseMenu.canPause = false;
        if (aimPanel) aimPanel.Hide();
        if (guide != null) guide.Hide();
        AudioManager.StopLoop();
        AudioManager.DuckMusic(1f);
        var winKing = winner == 0 ? red.King : blue.King;
        var loseKing = winner == 0 ? blue.King : red.King;
        bool playerWon = mode == GameMode.TwoPlayers || winner == 0;

        // ---- REPLAY of the winning shot (slow motion, the camera rides along, kill cam at the end) ----
        bool replayed = false;
        if (!fellOff && replay != null && replay.HasKnockout)
        {
            if (battleUI) battleUI.SetActive(false);
            if (controlsHelp) controlsHelp.SetActive(false);
            if (bannerRoot) bannerRoot.gameObject.SetActive(false);
            yield return replay.Play(bannerText != null ? bannerText.font : null);
            replayed = true;
        }

        // ---- KILL CAM: the camera swoops in on the falling King ----
        if (battleUI) battleUI.SetActive(false);
        if (controlsHelp) controlsHelp.SetActive(false);
        if (loseKing)
        {
            loseKing.PlayLoss();
            cam.speedBoost = 1.8f;
            cam.Track(loseKing.transform, 4.4f, new Vector2(0f, 1.1f));
            if (!replayed && assets != null) AudioManager.Play(assets.killCam, 0.9f, 0f);
            // stay on him until his fall animation has finished, then a moment longer
            var kAnim = loseKing.GetComponent<KingAnimator>();
            float kt = 0f;
            while (kt < 7f && (kt < 2.5f || (kAnim != null && !kAnim.IsFinished))) { kt += Time.unscaledDeltaTime; yield return null; }
            yield return new WaitForSecondsRealtime(2.2f);
        }
        cam.ShowBattleAgain();
        if (bannerRoot) bannerRoot.gameObject.SetActive(true);
        if (winKing) winKing.PlayWin();
        if (assets != null) AudioManager.Play(assets.crowdCheer, playerWon ? 0.9f : 0.5f, 0.03f);
        if (!fellOff) announceUntil = 0f;

        // ---- statistics ----
        Stats.RecordBattle(playerWon, mode == GameMode.TwoPlayers || winner == 0);
        if (tutorial && winner == 0) MatchSettings.TutorialDone = true;

        int nextLevel = 0;
        bool quiet = QuietWin && playerWon;
        if (quiet) Banner("VICTORY!");
        else if (tutorial)
        {
            if (winner == 0) Banner("TUTORIAL COMPLETE!");
            else Banner("SO CLOSE!  TRY THE TUTORIAL AGAIN");
        }
        else if (levelMode && winner == 0)
        {
            MatchSettings.CompleteLevel(level);
            if (level < MatchSettings.LevelCount)
            {
                nextLevel = level + 1;                   // the win screen gets a NEXT LEVEL button
                Banner("LEVEL " + level + " CONQUERED!");
            }
            else Banner("ALL 30 LEVELS CONQUERED!");
        }
        else if (levelMode) Banner("LEVEL " + level + " LOST  ·  TRY AGAIN!");
        else Banner(winner == 0 ? "THE RED KING WINS!" : "THE BLUE KING WINS!");

        // ---- achievements ----
        if (IsHumanTeam(winner))
        {
            bool hardWin = !levelMode && !tutorial && mode == GameMode.VsComputer && MatchSettings.HasChoice && MatchSettings.Difficulty == Difficulty.Hard;
            Achievements.OnHumanWin(shotsByTeam[winner], blocksLost[winner], blocksLost[1 - winner],
                                    !fellOff && shotsByTeam[winner] == 1, hardWin, bossLevel, tutorial, weapons[winner]);
        }
        Achievements.OnBattleEnd();
        yield return new WaitForSeconds(2.2f);
        if (assets != null) AudioManager.Play(playerWon ? assets.victory : assets.defeat, 1f, 0f);
        if (battleUI) battleUI.SetActive(false);
        if (controlsHelp) controlsHelp.SetActive(false);
        if (quiet) { MatchOver = true; yield break; }      // story: no level screen, the story goes on
        if (resultScreen)
        {
            if (levelMode) MatchSettings.SetLevel(level);          // PLAY AGAIN replays this same level
            resultScreen.SetNextLevel(nextLevel);
            if (tutorial && winner == 0) resultScreen.SetTutorialFinished();   // tutorial won: just MAIN MENU / EXIT
            if (levelMode && winner == 0)
            {
                int stars = MatchSettings.StarsFor(level, Mathf.Max(1, shotsFired));
                bool firstWin = MatchSettings.Stars(level) == 0;
                bool best = MatchSettings.SaveStars(level, stars);
                resultScreen.SetStars(level, stars, Mathf.Max(1, shotsFired), best);
                // THE ROYAL SHOP: gold for the win
                bool scroll;
                int gold = Shop.FinalReward(level, stars, firstWin, out scroll);
                Shop.AddGold(gold);
                resultScreen.AddInfo("<color=#B8860B>+" + gold + " GOLD" + (scroll ? "  (GOLD SCROLL x2)" : "") + "</color>");
            }
            else resultScreen.SetStars(level, 0, 0, false);
            resultScreen.Show(playerWon, winner == 0 ? ResultScreen.Team.Red : ResultScreen.Team.Blue);
        }
        MatchOver = true;
    }
}
