using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Castle Battle – Victory / Defeat screen.
/// From your game code call:   resultScreen.ShowVictory(ResultScreen.Team.Red);
///                             resultScreen.ShowDefeat(ResultScreen.Team.Blue);   // the team that WON
/// "Tools > Castle Battle > 3. Build Result Screen" creates and wires everything.
/// </summary>
public class ResultScreen : MonoBehaviour
{
    public enum Team { Red, Blue }

    [Header("Scenes")]
    [Tooltip("Leave empty to reload the scene you are in.")]
    public string playAgainSceneName = "";
    public string mainMenuSceneName = "MainMenu";

    [Header("Parts (filled in by the builder)")]
    public GameObject screenRoot;
    public Image dim, rays, title, winnerRibbon, winnerKing;
    public GameObject confetti;

    [Header("Buttons (filled in by the builder)")]
    [Tooltip("Shown only after winning a level.")]
    public RectTransform nextLevelButton;
    public RectTransform playAgainButton, mainMenuButton, exitButton, buttonPanel;

    [Header("Level stars card (filled in by the builder)")]
    public GameObject starsCard;
    public Image[] starImages = new Image[3];
    public Sprite starFull, starEmpty;
    public Text starsTitle, starsInfo;
    int starsShown;

    [Header("Sprites")]
    public Sprite victoryTitle, defeatTitle, raysVictory, raysDefeat;
    public Sprite ribbonRedWins, ribbonBlueWins, kingRed, kingBlue;

    [Header("Winner King cheer animation (optional)")]
    public Sprite[] cheerRed;
    public Sprite[] cheerBlue;
    public float kingFps = 10f;
    Sprite[] kingFrames;

    [Header("Look")]
    public Color victoryDim = new Color(0.16f, 0.08f, 0f, 0.2f);
    public Color defeatDim = new Color(0.04f, 0.06f, 0.13f, 0.6f);
    public float raySpeed = 10f;
    public bool hideOnStart = true;

    bool victory;
    float timer;
    float titleBaseScale = 1f;
    int nextLevel;
    Vector2[] homePos, homeSize;
    Vector3 panelScale = Vector3.one;
    Vector2 panelSize;

    void Awake()
    {
        if (title) titleBaseScale = title.rectTransform.localScale.x;
        if (hideOnStart && screenRoot) screenRoot.SetActive(false);
        var row = Row();
        homePos = new Vector2[row.Length];
        homeSize = new Vector2[row.Length];
        for (int i = 0; i < row.Length; i++)
            if (row[i]) { homePos[i] = row[i].anchoredPosition; homeSize[i] = row[i].sizeDelta; }
        if (buttonPanel) { panelScale = buttonPanel.localScale; panelSize = buttonPanel.sizeDelta; }
        SetNextLevel(0);
        if (starsCard) starsCard.SetActive(false);
    }

    RectTransform[] Row() => new[] { playAgainButton, mainMenuButton, exitButton };

    /// <summary>
    /// After winning a level: pass the next level's number to show NEXT LEVEL next to PLAY AGAIN
    /// (PLAY AGAIN then replays the level you just beat). Pass 0 to hide it.
    /// </summary>
    public void SetNextLevel(int level)
    {
        nextLevel = level;
        bool on = level > 0 && nextLevelButton != null;
        if (nextLevelButton) nextLevelButton.gameObject.SetActive(on);
        var row = Row();
        if (homePos == null) return;
        if (on)
        {
            // four buttons:  NEXT LEVEL · PLAY AGAIN · MAIN MENU · EXIT
            float[] x = { -190f, 185f, 555f };
            for (int i = 0; i < row.Length; i++)
                if (row[i]) { row[i].anchoredPosition = new Vector2(x[i], homePos[i].y); row[i].sizeDelta = homeSize[i] * 0.8f; }
            nextLevelButton.anchoredPosition = new Vector2(-565f, homePos[0].y);
            if (buttonPanel) buttonPanel.localScale = new Vector3(panelScale.x * 1.06f, panelScale.y, panelScale.z);
        }
        else
        {
            for (int i = 0; i < row.Length; i++)
                if (row[i]) { row[i].anchoredPosition = homePos[i]; row[i].sizeDelta = homeSize[i]; }
            if (buttonPanel) buttonPanel.localScale = panelScale;
        }
        if (playAgainButton) playAgainButton.gameObject.SetActive(true);
        if (buttonPanel && panelSize != Vector2.zero) buttonPanel.sizeDelta = panelSize;
    }

    /// <summary>
    /// After the TUTORIAL is won: no PLAY AGAIN / NEXT LEVEL, only MAIN MENU and EXIT (centred).
    /// Call after SetNextLevel().
    /// </summary>
    public void SetTutorialFinished()
    {
        SetNextLevel(0);
        if (nextLevelButton) nextLevelButton.gameObject.SetActive(false);
        if (playAgainButton) playAgainButton.gameObject.SetActive(false);
        if (homePos == null) return;

        // MAIN MENU and EXIT side by side in the middle, same gap as the normal row
        float spacing = Mathf.Abs(homePos[1].x - homePos[0].x);          // 470 between button centres
        float y = homePos[1].y;
        if (mainMenuButton) mainMenuButton.anchoredPosition = new Vector2(-spacing * 0.5f, y);
        if (exitButton)     exitButton.anchoredPosition     = new Vector2( spacing * 0.5f, y);

        // the wooden bar behind them shrinks to fit two buttons (same margin at the ends as before)
        if (buttonPanel)
        {
            var img = buttonPanel.GetComponent<Image>();
            if (img && img.sprite && img.sprite.border != Vector4.zero) img.type = Image.Type.Sliced;   // corners keep their shape
            float edge = homePos[2].x + homeSize[2].x * 0.5f;                 // outer edge of the last button
            float margin = panelSize.x * 0.5f - edge;                          // space left at the ends
            float half = spacing * 0.5f + homeSize[1].x * 0.5f + Mathf.Max(margin, 40f);
            buttonPanel.sizeDelta = new Vector2(half * 2f, panelSize.y);
            buttonPanel.localScale = panelScale;
        }
    }

    /// <summary>
    /// After a level: show the stars card (level number, 1-3 stars, how many shots).
    /// Call before Show(). Pass stars = 0 to hide the card.
    /// </summary>
    public void SetStars(int level, int stars, int shots, bool newBest)
    {
        starsShown = stars;
        if (starsCard) starsCard.SetActive(stars > 0);
        if (stars <= 0) return;
        if (starsTitle) starsTitle.text = "LEVEL " + level;
        if (starsInfo) starsInfo.text = shots + (shots == 1 ? " SHOT" : " SHOTS") + (newBest ? "\n<color=#B8860B>NEW BEST!</color>" : "");
        for (int i = 0; i < starImages.Length; i++)
            if (starImages[i]) { starImages[i].sprite = starEmpty; starImages[i].rectTransform.localScale = Vector3.one; }
    }

    /// <summary>Adds a line under the shots on the stars card (e.g. the gold earned).</summary>
    public void AddInfo(string line)
    {
        if (starsInfo) starsInfo.text += "\n" + line;
    }

    public void ShowVictory(Team winner) { Show(true, winner); }
    public void ShowDefeat(Team winner)  { Show(false, winner); }

    public void Show(bool playerWon, Team winner)
    {
        victory = playerWon;
        timer = 0f;
        if (title) { title.sprite = playerWon ? victoryTitle : defeatTitle; title.SetNativeSize(); }
        if (rays) rays.sprite = playerWon ? raysVictory : raysDefeat;
        if (dim) dim.color = playerWon ? victoryDim : defeatDim;
        if (winnerRibbon) winnerRibbon.sprite = winner == Team.Red ? ribbonRedWins : ribbonBlueWins;
        if (winnerKing) winnerKing.sprite = winner == Team.Red ? kingRed : kingBlue;
        kingFrames = winner == Team.Red ? cheerRed : cheerBlue;
        if (confetti) confetti.SetActive(playerWon);
        if (screenRoot) screenRoot.SetActive(true);
    }

    void Update()
    {
        if (screenRoot && !screenRoot.activeSelf) return;
        timer += Time.unscaledDeltaTime;
        if (rays) rays.rectTransform.Rotate(0f, 0f, -raySpeed * Time.unscaledDeltaTime);
        if (winnerKing && kingFrames != null && kingFrames.Length > 0)
            winnerKing.sprite = kingFrames[Mathf.FloorToInt(timer * kingFps) % kingFrames.Length];
        if (title)
        {
            // pop in, then a gentle pulse (victory) or a slow sag (defeat)
            float pop = Mathf.Min(1f, timer * 3f);
            float s = Mathf.LerpUnclamped(0.3f, 1f, EaseOutBack(pop));
            s *= (victory ? 1f + 0.03f * Mathf.Sin(timer * 3f) : 1f) * titleBaseScale;
            title.rectTransform.localScale = new Vector3(s, s, 1f);
        }
        // the stars pop in one after another
        if (starsCard && starsCard.activeSelf)
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                float st = timer - 0.6f - i * 0.35f;
                bool full = i < starsShown && st > 0f;
                starImages[i].sprite = full ? starFull : starEmpty;
                float sc = full ? Mathf.LerpUnclamped(1.6f, 1f, EaseOutBack(Mathf.Clamp01(st * 3f))) : 1f;
                starImages[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
            }
        if (confetti && confetti.activeSelf)
        {
            var rt = (RectTransform)confetti.transform;
            rt.anchoredPosition = new Vector2(Mathf.Sin(timer * 0.7f) * 12f, -Mathf.Repeat(timer * 40f, 1080f));
        }
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    // ---------------- buttons ----------------
    public void PlayAgain()
    {
        Time.timeScale = 1f;
        string scene = string.IsNullOrEmpty(playAgainSceneName) ? SceneManager.GetActiveScene().name : playAgainSceneName;
        SceneManager.LoadScene(scene);
    }

    /// <summary>NEXT LEVEL (only after winning a level).</summary>
    public void NextLevel()
    {
        if (nextLevel <= 0) { PlayAgain(); return; }
        MatchSettings.SetLevel(nextLevel);
        PlayAgain();
    }

    public void MainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            SceneManager.LoadScene(mainMenuSceneName);
        else
            Debug.LogError($"[Castle Battle] Main menu scene '{mainMenuSceneName}' is not in Build Settings.");
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Right-click the component header in the Inspector (Play Mode) to test each screen.
    [ContextMenu("Test: Victory – Red wins")]  void T1() { Show(true, Team.Red); }
    [ContextMenu("Test: Victory – Blue wins")] void T2() { Show(true, Team.Blue); }
    [ContextMenu("Test: Defeat – Blue wins")]  void T3() { Show(false, Team.Blue); }
    [ContextMenu("Test: Defeat – Red wins")]   void T4() { Show(false, Team.Red); }
    [ContextMenu("Test: Level won – NEXT LEVEL")] void T5() { SetNextLevel(2); SetStars(1, 2, 4, true); Show(true, Team.Red); }
}
