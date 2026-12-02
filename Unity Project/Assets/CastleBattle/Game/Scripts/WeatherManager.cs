using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum WeatherKind { Clear, Night, Snow, Rain }

/// <summary>
/// Battle weather (WEATHER in Settings picks one at random for each match):
///   CLEAR  the normal sunny day
///   NIGHT  dark blue sky, twinkling stars
///   SNOW   snowfall, and ICE pieces become very slippery
///   RAIN   rainfall, and FIRE shots fizzle out instead of setting wood alight
/// GameManager adds this component and calls Apply().
/// </summary>
public class WeatherManager : MonoBehaviour
{
    public static WeatherKind Current { get; private set; } = WeatherKind.Clear;
    public static bool IsRain => Current == WeatherKind.Rain;
    public static bool IsSnow => Current == WeatherKind.Snow;

    static Sprite dot, streak;
    Transform[] drops;
    Vector2[] dropVel;
    SpriteRenderer[] stars;
    Camera cam;

    /// <summary>Choose a random weather (or CLEAR when WEATHER is off in Settings).</summary>
    public static WeatherKind Pick()
    {
        if (!GameSettings.Weather) return WeatherKind.Clear;
        float r = Random.value;
        return r < 0.4f ? WeatherKind.Clear : r < 0.6f ? WeatherKind.Night : r < 0.8f ? WeatherKind.Snow : WeatherKind.Rain;
    }

    public static string Describe(WeatherKind w)
    {
        switch (w)
        {
            case WeatherKind.Night: return "NIGHT BATTLE";
            case WeatherKind.Snow: return "SNOW  ·  ICE IS SLIPPERY";
            case WeatherKind.Rain: return "RAIN  ·  FIRE SHOTS FIZZLE";
            default: return "";
        }
    }

    public void Apply(WeatherKind w)
    {
        Current = w;
        cam = Camera.main;
        Color bgTint = Color.white, lightColor = Color.white;
        float lightIntensity = 1f;
        switch (w)
        {
            case WeatherKind.Night: bgTint = new Color(0.33f, 0.38f, 0.62f); lightColor = new Color(0.62f, 0.7f, 1f); lightIntensity = 0.62f; break;
            case WeatherKind.Snow: bgTint = new Color(0.86f, 0.91f, 1f); lightColor = new Color(0.92f, 0.95f, 1f); lightIntensity = 0.95f; break;
            case WeatherKind.Rain: bgTint = new Color(0.6f, 0.66f, 0.76f); lightColor = new Color(0.8f, 0.85f, 0.95f); lightIntensity = 0.78f; break;
        }
        foreach (var n in new[] { "Background", "GroundFill" })
        {
            var bg = GameObject.Find(n);
            if (bg == null || bg.GetComponent<SpriteRenderer>() == null) continue;
            var sr = bg.GetComponent<SpriteRenderer>();
            sr.color = n == "GroundFill" ? sr.color * bgTint : bgTint;
        }
        if (cam != null) cam.backgroundColor = cam.backgroundColor * bgTint;
        foreach (var l in FindCompat.All<Light2D>())
        {
            if (l.lightType != Light2D.LightType.Global) continue;
            l.color = lightColor;
            l.intensity = lightIntensity;
        }

        if (w == WeatherKind.Snow) MakeDrops(140, Dot(), new Color(1f, 1f, 1f, 0.85f), 0.12f, 0.2f);
        if (w == WeatherKind.Rain) MakeDrops(170, Streak(), new Color(0.75f, 0.85f, 1f, 0.55f), 0.06f, 0.5f);
        if (w == WeatherKind.Night) MakeStars(45);
    }

    /// <summary>Snow makes ice pieces very slippery. Call once the castles are built.</summary>
    public static void ApplyPhysics()
    {
        if (Current != WeatherKind.Snow) return;
        var slippery = new PhysicsMaterial2D("SnowIce") { friction = 0.02f, bounciness = 0f };
        foreach (var b in FindCompat.All<Block>())
        {
            if (b.material != PieceMaterial.Ice) continue;
            if (b.Body) b.Body.sharedMaterial = slippery;
            foreach (var c in b.GetComponentsInChildren<Collider2D>()) c.sharedMaterial = slippery;
        }
    }

    // ------------------------------------------------------------------ falling snow / rain

    void MakeDrops(int n, Sprite s, Color c, float w, float h)
    {
        drops = new Transform[n];
        dropVel = new Vector2[n];
        bool rain = Current == WeatherKind.Rain;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject(rain ? "Rain" : "Snow");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.color = c;
            sr.sortingOrder = 95;
            float k = Random.Range(0.6f, 1.2f);
            go.transform.localScale = new Vector3(w * k * 10f, h * k * 10f, 1f);
            if (rain) go.transform.rotation = Quaternion.Euler(0f, 0f, -12f);
            drops[i] = go.transform;
            dropVel[i] = rain ? new Vector2(-4f, -24f) * k : new Vector2(Random.Range(-0.4f, 0.4f), -Random.Range(1.4f, 2.6f));
            drops[i].position = RandomInView(true);
        }
    }

    void MakeStars(int n)
    {
        stars = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("Star");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Dot();
            sr.sortingOrder = -99;                  // just in front of the background
            float k = Random.Range(0.6f, 1.4f);
            go.transform.localScale = Vector3.one * k;
            Vector2 p = RandomInView(true);
            go.transform.position = new Vector3(p.x, Mathf.Abs(p.y) + 6f, 0f);
            stars[i] = sr;
        }
    }

    Vector2 RandomInView(bool anywhere)
    {
        if (cam == null) cam = Camera.main;
        float hs = cam != null ? cam.orthographicSize : 15f;
        float hw = hs * (cam != null ? cam.aspect : 1.78f);
        Vector2 c = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
        float y = anywhere ? Random.Range(-hs, hs) : hs + Random.Range(0f, 2f);
        return c + new Vector2(Random.Range(-hw - 3f, hw + 3f), y);
    }

    void Update()
    {
        if (drops != null)
        {
            if (cam == null) cam = Camera.main;
            float hs = cam != null ? cam.orthographicSize : 15f;
            float bottom = (cam != null ? cam.transform.position.y : 0f) - hs - 1f;
            float sway = Current == WeatherKind.Snow ? Mathf.Sin(Time.time * 1.3f) * 0.4f : 0f;
            for (int i = 0; i < drops.Length; i++)
            {
                Vector3 p = drops[i].position + (Vector3)((dropVel[i] + new Vector2(sway, 0f)) * Time.deltaTime);
                if (p.y < bottom || p.y < -1f) p = RandomInView(false);
                drops[i].position = p;
            }
        }
        if (stars != null)
            for (int i = 0; i < stars.Length; i++)
            {
                if (stars[i] == null) continue;
                var c = stars[i].color;
                c.a = 0.55f + 0.45f * Mathf.Sin(Time.time * (1.5f + i % 5) + i);
                stars[i].color = c;
            }
    }

    void OnDestroy() { Current = WeatherKind.Clear; }

    // ------------------------------------------------------------------ tiny generated sprites

    static Sprite Dot()
    {
        if (dot != null) return dot;
        var t = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(7.5f - d)));
            }
        t.Apply();
        dot = Sprite.Create(t, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 100f);
        return dot;
    }

    static Sprite Streak()
    {
        if (streak != null) return streak;
        var t = new Texture2D(4, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 4; x++)
                t.SetPixel(x, y, new Color(1f, 1f, 1f, (x == 1 || x == 2 ? 1f : 0.3f) * Mathf.Sin(y / 31f * Mathf.PI)));
        t.Apply();
        streak = Sprite.Create(t, new Rect(0, 0, 4, 32), new Vector2(0.5f, 0.5f), 100f);
        return streak;
    }
}
