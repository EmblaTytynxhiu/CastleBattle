using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BATTLEFIELD screen (1 V 1 and SKIRMISH, after ARMY SETUP): pick the LAND and the WEATHER.
///   LAND     RANDOM, GREEN MEADOW, DESERT, SNOW KINGDOM, DARK CASTLE
///   WEATHER  RANDOM, CLEAR, NIGHT, SNOW, RAIN
/// The choice is remembered for next time. A preview shows the picked battlefield.
/// </summary>
public class BattlefieldPanel : MonoBehaviour
{
    public Text title;
    public RectTransform[] landButtons = new RectTransform[5];      // RANDOM + the 4 lands
    public RectTransform[] weatherButtons = new RectTransform[5];   // RANDOM + the 4 kinds
    public RectTransform landGlow, weatherGlow;
    public Image preview;
    public Image weatherTint;
    public Text previewLabel;
    public Text info;
    public Sprite[] landPictures = new Sprite[4];
    public Sprite randomPicture;

    static readonly string[] LandNames = { "GREEN MEADOW", "DESERT KINGDOM", "SNOW KINGDOM", "DARK CASTLE" };
    static readonly string[] WeatherNames = { "CLEAR SKIES", "NIGHT", "SNOWFALL", "RAIN" };
    static readonly string[] WeatherInfo =
    {
        "Clear skies: a fair fight.",
        "Night battle: dark skies and stars.",
        "Snow: ice blocks are slippery.",
        "Rain: fire shots fizzle out."
    };

    float spin;

    public void Open(string heading)
    {
        if (title) title.text = heading;
        Refresh();
    }

    /// <summary>-1 = random, 0..3 = a land (the buttons pass 0..4).</summary>
    public void PickLand(int button) { MatchSettings.LandChoice = button - 1; Refresh(); }
    public void PickWeather(int button) { MatchSettings.WeatherChoice = button - 1; Refresh(); }

    void Update()
    {
        // RANDOM: the preview flicks through the lands
        if (MatchSettings.LandChoice >= 0 || preview == null) return;
        spin += Time.unscaledDeltaTime;
        int i = (int)(spin / 0.6f) % 4;
        if (landPictures != null && i < landPictures.Length && landPictures[i] != null) preview.sprite = landPictures[i];
    }

    void Refresh()
    {
        int land = MatchSettings.LandChoice, sky = MatchSettings.WeatherChoice;
        Mark(landButtons, landGlow, land + 1);
        Mark(weatherButtons, weatherGlow, sky + 1);

        if (preview)
        {
            if (land >= 0 && landPictures != null && land < landPictures.Length && landPictures[land] != null)
                preview.sprite = landPictures[land];
            else if (randomPicture != null) preview.sprite = randomPicture;
            preview.color = Color.white;
        }
        if (weatherTint)
        {
            Color c = new Color(0f, 0f, 0f, 0f);
            if (sky == (int)WeatherKind.Night && land != (int)CastleTheme.Dark) c = new Color(0.05f, 0.07f, 0.25f, 0.5f);
            if (sky == (int)WeatherKind.Snow) c = new Color(0.9f, 0.94f, 1f, 0.28f);
            if (sky == (int)WeatherKind.Rain) c = new Color(0.2f, 0.25f, 0.35f, 0.38f);
            weatherTint.color = c;
        }
        string l = land >= 0 ? LandNames[land] : "RANDOM LAND";
        string w = sky >= 0 ? WeatherNames[sky] : "RANDOM WEATHER";
        if (previewLabel) previewLabel.text = l + "  ·  " + w;
        if (info)
        {
            string t = sky >= 0 ? WeatherInfo[sky] : (GameSettings.Weather ? "The weather is a surprise." : "Random weather is OFF in Settings, so it will be clear.");
            if (land == (int)CastleTheme.Dark && sky == (int)WeatherKind.Night) t = "The Dark Castle is always at night.";
            info.text = t;
        }
    }

    static void Mark(RectTransform[] buttons, RectTransform glow, int sel)
    {
        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i]) buttons[i].localScale = Vector3.one * (i == sel ? 1.08f : 0.94f);
        if (glow && sel >= 0 && sel < buttons.Length && buttons[sel]) glow.anchoredPosition = buttons[sel].anchoredPosition;
    }
}
