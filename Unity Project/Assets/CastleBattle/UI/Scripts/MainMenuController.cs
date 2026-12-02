using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Castle Battle – main menu logic.
/// START opens the mode screen:  1 V 1 (player vs player)  ·  LEVELS (1-30)  ·  SKIRMISH (player vs computer).
/// 1 V 1 and SKIRMISH then show the four grids (SKIRMISH also the difficulty); LEVELS shows the 30 levels.
/// HOW TO PLAY / SETTINGS open their panels, EXIT quits.
/// "Tools > Castle Battle > Build Main Menu" creates the whole menu and wires these up for you.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Scene loaded by START (add it in File > Build Settings / Build Profiles)")]
    public string gameSceneName = "Game";

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject howToPlayPanel;
    public GameObject settingsPanel;
    public GameObject modePanel;
    public GameObject gridPanel;
    public GameObject levelPanel;
    [Tooltip("ARMY SETUP: number of each piece + pieces allowed in the square (1 V 1 and SKIRMISH).")]
    public ArmySetupPanel armyPanel;
    public GameObject statsPanel;
    public GameObject achievementsPanel;
    public GameObject shopPanel;
    public GameObject battlefieldPanel;

    [Header("Grid screen")]
    public Text gridTitle;
    [Tooltip("The four grid cards (moved to the middle for 1 V 1, which has no difficulty row).")]
    public RectTransform gridCards;
    public GameObject difficultyRow;
    public RectTransform[] difficultyButtons = new RectTransform[3];
    public RectTransform difficultyGlow;

    [Header("Level screen")]
    public Button[] levelButtons;
    public Image[] levelImages;
    public Text[] levelNumbers;
    public Text[] levelGrids;
    public Sprite levelOpenSprite, levelLockedSprite;
    [Tooltip("3 small stars per level (level 1 = items 0-2, level 2 = 3-5, ...).")]
    public Image[] levelStars;
    public Sprite starFull, starEmpty;
    public Text levelProgress;

    [Header("Settings widgets")]
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle fullscreenToggle;

    [Header("Audio (optional)")]
    public AudioSource musicSource;
    [Tooltip("Played in the menu and carried on into the game.")]
    public AudioClip menuMusic;

    /// <summary>Read this from your game code to scale sound-effect volume (0..1).</summary>
    public static float SfxVolume { get; set; } = 1f;

    MatchMode picking = MatchMode.Skirmish;
    bool pickingSandbox;                                     // the grid screen was opened by the SANDBOX card
    GridSize pickedGrid = GridSize.Grid12x10;
    Difficulty difficulty = Difficulty.Normal;
    static readonly GridSize[] GridOrder = { GridSize.Grid8x8, GridSize.Grid12x10, GridSize.Grid12x12, GridSize.Grid16x16 };

    const string MusicKey = "CB_MusicVolume";
    const string SfxKey = "CB_SfxVolume";

    void Start()
    {
        float music = PlayerPrefs.GetFloat(MusicKey, 0.8f);
        float sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
        if (musicSlider) musicSlider.SetValueWithoutNotify(music);
        if (sfxSlider) sfxSlider.SetValueWithoutNotify(sfx);
        if (fullscreenToggle) fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        SetMusicVolume(music);
        SetSfxVolume(sfx);
        if (menuMusic != null && musicSource == null) AudioManager.PlayMusic(menuMusic);
        if (mainPanel && mainPanel.transform.Find("TutorialButton") is RectTransform tutorial &&
            mainPanel.transform.Find("HowToPlayButton") is RectTransform howToPlay)
            tutorial.anchoredPosition = new Vector2(tutorial.anchoredPosition.x, howToPlay.anchoredPosition.y);
        ShowMain();
    }

    void Update()
    {
        bool esc = false;
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) esc = true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) esc = true;
#endif
        if (GameInput.PadBackDown) esc = true;            // controller: CIRCLE = back
        if (!esc) return;
        if (battlefieldPanel && battlefieldPanel.activeSelf) BackToArmy();
        else if (armyPanel && armyPanel.gameObject.activeSelf) BackToGrids();
        else if (shopPanel && shopPanel.activeSelf) ChooseLevels();
        else if ((gridPanel && gridPanel.activeSelf) || (levelPanel && levelPanel.activeSelf)) ShowModes();
        else if (mainPanel && !mainPanel.activeSelf) ShowMain();
    }

    // ---------------- buttons ----------------
    /// <summary>START: show the three modes (1 V 1 / LEVELS / SKIRMISH).</summary>
    public void StartGame()
    {
        if (modePanel == null) { LoadGame(); return; }   // old menus without the mode screen
        ShowModes();
    }

    public void ShowModes() { Show(modePanel); }

    /// <summary>STATISTICS button.</summary>
    public void OpenStats() { Show(statsPanel); }

    /// <summary>SHOP button on the LEVELS screen.</summary>
    public void OpenShop() { Show(shopPanel); }

    /// <summary>ACHIEVEMENTS button.</summary>
    public void OpenAchievements() { Show(achievementsPanel); }

    /// <summary>TUTORIAL button: a guided first battle.</summary>
    public void StartTutorial()
    {
        MatchSettings.SetTutorial();
        LoadGame();
    }

    public void ChooseOneVsOne()
    {
        pickingSandbox = false;
        picking = MatchMode.OneVsOne;
        if (gridTitle) gridTitle.text = "1 V 1  ·  CHOOSE A GRID";
        if (difficultyRow) difficultyRow.SetActive(false);
        if (gridCards) gridCards.anchoredPosition = new Vector2(0f, -75f);
        Show(gridPanel);
    }

    public void ChooseSkirmish()
    {
        pickingSandbox = false;
        picking = MatchMode.Skirmish;
        if (gridTitle) gridTitle.text = "SKIRMISH  ·  CHOOSE A GRID";
        if (difficultyRow) difficultyRow.SetActive(true);
        if (gridCards) gridCards.anchoredPosition = Vector2.zero;
        SetDifficulty((int)difficulty);
        Show(gridPanel);
    }

    public void ChooseLevels()
    {
        RefreshLevels();
        Show(levelPanel);
    }

    /// <summary>0 = 8x8, 1 = 12x10, 2 = 12x12, 3 = 16x16</summary>
    /// <summary>SANDBOX: pick a grid, then build castles just for fun.</summary>
    public void ChooseSandbox()
    {
        pickingSandbox = true;
        picking = MatchMode.OneVsOne;
        if (gridTitle) gridTitle.text = "SANDBOX  ·  CHOOSE A GRID";
        if (difficultyRow) difficultyRow.SetActive(false);
        if (gridCards) gridCards.anchoredPosition = new Vector2(0f, -75f);
        Show(gridPanel);
    }

    public void PickGrid(int index)
    {
        pickedGrid = GridOrder[Mathf.Clamp(index, 0, 3)];
        if (pickingSandbox) { MatchSettings.SetSandbox(pickedGrid); LoadGame(); return; }
        if (armyPanel == null) { StartCustomMatch(); return; }      // old menus without ARMY SETUP
        string mode = picking == MatchMode.OneVsOne ? "1 V 1" : "SKIRMISH";
        armyPanel.Open(pickedGrid, mode + "  ·  ARMY SETUP  ·  " + MatchSettings.GridName(pickedGrid));
        Show(armyPanel.gameObject);
    }

    /// <summary>START BATTLE on the ARMY SETUP screen.</summary>
    public void StartCustomMatch()
    {
        if (picking == MatchMode.OneVsOne) MatchSettings.SetOneVsOne(pickedGrid);
        else MatchSettings.SetSkirmish(pickedGrid, difficulty);
        if (armyPanel != null)
        {
            armyPanel.Save();
            MatchSettings.CustomArmy = true;
        }
        else MatchSettings.CustomArmy = false;
        LoadGame();
    }

    /// <summary>NEXT on the ARMY SETUP screen: choose the land and the weather.</summary>
    public void OpenBattlefield()
    {
        if (armyPanel != null) armyPanel.Save();
        if (battlefieldPanel == null) { StartCustomMatch(); return; }
        var bp = battlefieldPanel.GetComponent<BattlefieldPanel>();
        if (bp) bp.Open((picking == MatchMode.OneVsOne ? "1 V 1" : "SKIRMISH") + "  ·  BATTLEFIELD");
        Show(battlefieldPanel);
    }

    /// <summary>Back from the BATTLEFIELD screen to ARMY SETUP.</summary>
    public void BackToArmy()
    {
        if (armyPanel != null) Show(armyPanel.gameObject); else BackToGrids();
    }

    /// <summary>Back from ARMY SETUP to the grid choice.</summary>
    public void BackToGrids() { Show(gridPanel); }

    /// <summary>0 = Easy, 1 = Normal, 2 = Hard</summary>
    public void SetDifficulty(int d)
    {
        difficulty = (Difficulty)Mathf.Clamp(d, 0, 2);
        for (int i = 0; i < difficultyButtons.Length; i++)
            if (difficultyButtons[i]) difficultyButtons[i].localScale = Vector3.one * (i == d ? 1.08f : 0.92f);
        if (difficultyGlow && difficultyButtons.Length > d && difficultyButtons[d])
            difficultyGlow.anchoredPosition = difficultyButtons[d].anchoredPosition;
    }

    /// <summary>Level buttons call this with 1..30.</summary>
    public void PlayLevel(int level)
    {
        if (!MatchSettings.IsUnlocked(level)) return;
        MatchSettings.SetLevel(level);
        LoadGame();
    }

    void RefreshLevels()
    {
        int unlocked = MatchSettings.UnlockedLevels;
        if (levelButtons == null) return;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool open = i + 1 <= unlocked;
            if (levelButtons[i]) levelButtons[i].interactable = open;
            if (levelImages != null && i < levelImages.Length && levelImages[i])
                levelImages[i].sprite = open ? levelOpenSprite : levelLockedSprite;
            if (levelNumbers != null && i < levelNumbers.Length && levelNumbers[i]) levelNumbers[i].enabled = open;
            if (levelGrids != null && i < levelGrids.Length && levelGrids[i]) levelGrids[i].enabled = open;
            int stars = MatchSettings.Stars(i + 1);
            for (int k = 0; k < 3; k++)
            {
                int j = i * 3 + k;
                if (levelStars == null || j >= levelStars.Length || levelStars[j] == null) continue;
                levelStars[j].enabled = open;
                levelStars[j].sprite = k < stars ? starFull : starEmpty;
            }
        }
        if (levelProgress)
            levelProgress.text = "Levels: " + unlocked + " / " + MatchSettings.LevelCount +
                                 "     Stars: " + MatchSettings.TotalStars + " / " + (MatchSettings.LevelCount * 3) +
                                 "     Gold: " + Shop.Gold;
    }

    /// <summary>Lock every level except the first again.</summary>
    public void ResetLevelProgress()
    {
        MatchSettings.UnlockedLevels = 1;
        for (int i = 1; i <= MatchSettings.LevelCount; i++) PlayerPrefs.DeleteKey("CB_Stars_" + i);
        RefreshLevels();
    }

    void LoadGame()
    {
        if (Application.CanStreamedLevelBeLoaded(gameSceneName))
            SceneManager.LoadScene(gameSceneName);
        else
            Debug.LogError($"[Castle Battle] Scene '{gameSceneName}' is not in the build list. " +
                           "Add your game scene in File > Build Settings, or change 'Game Scene Name' on MainMenuController.");
    }

    public void OpenHowToPlay() { Show(howToPlayPanel); }
    public void OpenSettings()  { Show(settingsPanel); }
    public void ShowMain()      { Show(mainPanel); }

    public void ExitGame()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------------- settings ----------------
    public void SetMusicVolume(float v)
    {
        if (musicSource) musicSource.volume = v;
        AudioManager.SetMusicVolume(v);
        PlayerPrefs.SetFloat(MusicKey, v);
    }

    public void SetSfxVolume(float v)
    {
        SfxVolume = v;
        PlayerPrefs.SetFloat(SfxKey, v);
    }

    public void SetFullscreen(bool on) { Screen.fullScreen = on; }

    void Show(GameObject panel)
    {
        foreach (var p in new[] { mainPanel, howToPlayPanel, settingsPanel, modePanel, gridPanel, levelPanel, armyPanel != null ? armyPanel.gameObject : null, statsPanel, achievementsPanel, shopPanel, battlefieldPanel })
            if (p) p.SetActive(p == panel);
        // the main menu stays visible behind the pop-up screens
        if (mainPanel && panel != mainPanel && panel != null) mainPanel.SetActive(false);
    }
}
