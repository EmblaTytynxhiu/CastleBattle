using System.Collections.Generic;
using UnityEngine;

/// <summary>Simple sprite effects: dust, smoke, debris, explosions, splashes. No particle systems needed.</summary>
public static class Fx
{
    static readonly Stack<FxSprite> movingEffects = new Stack<FxSprite>();
    static readonly Stack<FxSprite> gravityEffects = new Stack<FxSprite>();
    static readonly Stack<FloatingNumber> damageNumbers = new Stack<FloatingNumber>();

    // Inactive objects belong to their scene. Unity destroys them during scene unload.
    static T Take<T>(Stack<T> pool) where T : Component
    {
        while (pool.Count > 0)
        {
            var item = pool.Pop();
            if (item != null) return item;
        }
        return null;
    }

    static void Return<T>(Stack<T> pool, T item, int limit) where T : Component
    {
        item.gameObject.SetActive(false);
        if (pool.Count < limit) pool.Push(item);
        else Object.Destroy(item.gameObject);
    }

    public static GameObject Show(Sprite s, Vector2 pos, float worldSize, float life, float grow = 1.5f,
                                    Vector2 vel = default, float spin = 0f, int order = 40, bool gravity = false)
    {
        if (s == null) return null;
        var fx = Take(gravity ? gravityEffects : movingEffects);
        if (fx == null)
        {
            var go = new GameObject("Fx", typeof(SpriteRenderer));
            go.SetActive(false);
            if (gravity) go.AddComponent<Rigidbody2D>();
            fx = go.AddComponent<FxSprite>();
            fx.CacheComponents();
        }
        fx.Play(s, pos, worldSize, life, grow, vel, spin, order);
        return fx.gameObject;
    }

    internal static void Recycle(FxSprite fx, SpriteRenderer renderer, bool gravity)
    {
        if (ShotReplay.I != null) ShotReplay.I.ForgetRenderer(renderer);
        renderer.sprite = null;
        Return(gravity ? gravityEffects : movingEffects, fx, gravity ? 64 : 96);
    }

    /// <summary>A quick flash and an expanding, material-tinted ring at the point of impact.</summary>
    public static void BlockImpact(Vector2 pos, PieceMaterial material, float damage)
    {
        var assets = GameAssets.I;
        if (assets == null || !GameSettings.HitEffects) return;

        float strength = Mathf.InverseLerp(6f, 110f, damage);
        Color tint = material switch
        {
            PieceMaterial.Wood or PieceMaterial.Light => new Color32(255, 193, 111, 255),
            PieceMaterial.Metal => new Color32(255, 223, 143, 255),
            PieceMaterial.Glass or PieceMaterial.Ice => new Color32(135, 228, 255, 255),
            _ => new Color32(222, 213, 195, 255)
        };

        var ring = Show(assets.shockwave, pos, Mathf.Lerp(0.35f, 0.75f, strength), 0.28f, 3f, order: 54);
        if (ring != null) ring.GetComponent<SpriteRenderer>().color = tint;
        if (strength >= 0.45f)
            Show(assets.spark, pos, Mathf.Lerp(0.28f, 0.65f, strength), 0.16f, 1.5f, order: 55);
    }

    public static void Dust(Vector2 pos, float size)
    {
        if (GameAssets.I == null) return;
        Show(GameAssets.I.dust, pos, size, 0.6f, 1.8f, new Vector2(Random.Range(-0.3f, 0.3f), 0.4f));
    }

    public static void Smoke(Vector2 pos, float size)
    {
        if (GameAssets.I == null) return;
        Show(GameAssets.I.smoke, pos, size, 1.2f, 2f, new Vector2(Random.Range(-0.2f, 0.2f), 0.8f));
    }

    public static void Debris(Vector2 pos, PieceMaterial m, int count)
    {
        if (GameAssets.I == null) return;
        var s = GameAssets.I.Debris(m);
        for (int i = 0; i < count; i++)
        {
            Vector2 v = new Vector2(Random.Range(-4f, 4f), Random.Range(2f, 7f));
            Show(s, pos + Random.insideUnitCircle * 0.4f, Random.Range(0.25f, 0.5f), 1.6f, 1f, v, Random.Range(-500f, 500f), 45, true);
        }
    }

    /// <summary>Small wood splinters / stone chips flying off a hit piece.</summary>
    public static void Chips(Vector2 pos, PieceMaterial m, int count)
    {
        if (GameAssets.I == null) return;
        var s = GameAssets.I.Debris(m);
        for (int i = 0; i < count; i++)
        {
            Vector2 v = new Vector2(Random.Range(-3.5f, 3.5f), Random.Range(1.5f, 5f));
            Show(s, pos + Random.insideUnitCircle * 0.15f, Random.Range(0.12f, 0.24f), 0.9f, 0.8f, v, Random.Range(-700f, 700f), 46, true);
        }
    }

    static Font numberFont;
    public static int LiveNumbers;

    /// <summary>A damage number that pops up and floats away ("-37"). King damage is red and bigger.</summary>
    public static void BattleCaption(Vector2 pos, string caption)
    {
        var go = new GameObject("Ammo advantage");
        go.transform.position = pos;
        var text = go.AddComponent<TextMesh>();
        text.text = caption;
        text.anchor = TextAnchor.MiddleCenter;
        text.characterSize = 0.08f;
        text.fontSize = 48;
        text.color = new Color32(255, 213, 115, 255);
        go.GetComponent<MeshRenderer>().sortingOrder = 55;
        Object.Destroy(go, 1.3f);
    }

    public static void DamageNumber(Vector2 pos, float amount, bool king)
    {
        int n = Mathf.RoundToInt(amount);
        if (n < 3 || LiveNumbers > 24) return;
        if (numberFont == null) { try { numberFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { } }
        var number = Take(damageNumbers);
        if (number == null)
        {
            var go = new GameObject("DamageNumber");
            go.SetActive(false);
            number = go.AddComponent<FloatingNumber>();
            number.CreateText(numberFont);
        }
        number.Play(pos, amount, n, king);
    }

    internal static void Recycle(FloatingNumber number) => Return(damageNumbers, number, 25);

    public static void Explosion(Vector2 pos, float radius)
    {
        CameraController.Shake(0.25f + radius * 0.08f, 0.45f);     // HIT EFFECTS (Settings)
        if (GameAssets.I == null) return;
        Show(GameAssets.I.explosion, pos, radius * 1.4f, 0.45f, 1.6f, default, 0f, 60);
        Show(GameAssets.I.shockwave, pos, radius * 0.8f, 0.4f, 3f, default, 0f, 59);
        for (int i = 0; i < 4; i++) Smoke(pos + Random.insideUnitCircle * radius * 0.4f, radius * 0.7f);
        for (int i = 0; i < 6; i++)
            Show(GameAssets.I.spark, pos, 0.35f, 0.5f, 0.6f, Random.insideUnitCircle.normalized * Random.Range(5f, 9f), 0f, 61);
    }

    public static void Splash(Vector2 pos)
    {
        if (GameAssets.I == null) return;
        Show(GameAssets.I.splash, pos + Vector2.up * 0.4f, 1.6f, 0.6f, 1.4f, default, 0f, 50);
    }

    public static void Sparks(Vector2 pos, int n)
    {
        if (GameAssets.I == null) return;
        for (int i = 0; i < n; i++)
            Show(GameAssets.I.spark, pos, 0.25f, 0.35f, 0.5f, Random.insideUnitCircle.normalized * Random.Range(3f, 6f), 0f, 61);
    }
}

/// <summary>Fades, grows, moves and then returns an effect sprite to the pool.</summary>
public class FxSprite : MonoBehaviour
{
    float life, grow, spin, t;
    Vector2 velocity;
    SpriteRenderer sr;
    Rigidbody2D body;
    Vector3 baseScale;

    internal void CacheComponents()
    {
        sr = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
    }

    internal void Play(Sprite sprite, Vector2 pos, float size, float duration, float growth,
                       Vector2 initialVelocity, float initialSpin, int order)
    {
        gameObject.name = "Fx_" + sprite.name;
        transform.SetPositionAndRotation(pos, Quaternion.identity);
        float bounds = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        baseScale = Vector3.one * (size / Mathf.Max(0.01f, bounds));
        transform.localScale = baseScale;
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = order;
        t = 0f;
        life = duration;
        grow = growth;
        velocity = body == null ? initialVelocity : Vector2.zero;
        spin = body == null ? initialSpin : 0f;
        gameObject.SetActive(true);
        if (body != null)
        {
            body.position = pos;
            body.rotation = 0f;
            body.SetVel(initialVelocity);
            body.angularVelocity = initialSpin;
            body.WakeUp();
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / life);
        transform.localScale = baseScale * Mathf.Lerp(1f, grow, k);
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (spin != 0f) transform.Rotate(0f, 0f, spin * Time.deltaTime);
        var c = sr.color;
        c.a = 1f - k * k;
        sr.color = c;
        if (t >= life) Fx.Recycle(this, sr, body != null);
    }
}

/// <summary>Pops in, floats up and fades out (damage numbers).</summary>
public class FloatingNumber : MonoBehaviour
{
    static readonly Color ShadowColor = new Color(0.15f, 0.06f, 0.03f, 0.85f);
    TextMesh text, shadow;
    Color baseColor;
    float t;

    internal void CreateText(Font font)
    {
        text = AddText(gameObject, font, 90);
        var outline = new GameObject("Shadow");
        outline.transform.SetParent(transform, false);
        outline.transform.localPosition = new Vector3(0.05f, -0.05f, 0.01f);
        shadow = AddText(outline, font, 89);
    }

    static TextMesh AddText(GameObject go, Font font, int order)
    {
        var mesh = go.AddComponent<TextMesh>();
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.fontSize = 64;
        mesh.fontStyle = FontStyle.Bold;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sortingOrder = order;
        if (font != null)
        {
            mesh.font = font;
            renderer.sharedMaterial = font.material;
        }
        return mesh;
    }

    internal void Play(Vector2 pos, float amount, int damage, bool king)
    {
        transform.position = (Vector3)(pos + new Vector2(Random.Range(-0.3f, 0.3f), 0.2f)) + Vector3.back;
        transform.localScale = Vector3.one;
        text.text = shadow.text = "-" + damage;
        float big = Mathf.Clamp01(amount / 120f);
        text.characterSize = shadow.characterSize = (king ? 0.075f : 0.045f) + big * 0.03f;
        baseColor = king ? new Color(1f, 0.28f, 0.22f) : Color.Lerp(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.55f, 0.15f), big);
        text.color = baseColor;
        shadow.color = ShadowColor;
        t = 0f;
        gameObject.SetActive(true);
    }

    void OnEnable() { Fx.LiveNumbers++; }
    void OnDisable() { Fx.LiveNumbers--; }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        float pop = t < 0.12f ? Mathf.Lerp(0.4f, 1.35f, t / 0.12f) : Mathf.Lerp(1.35f, 1f, Mathf.Clamp01((t - 0.12f) / 0.15f));
        transform.localScale = Vector3.one * pop;
        transform.position += Vector3.up * Time.unscaledDeltaTime * 1.4f;
        float a = 1f - Mathf.Clamp01((t - 0.6f) / 0.5f);
        var c = baseColor;
        c.a *= a;
        text.color = c;
        c = ShadowColor;
        c.a *= a;
        shadow.color = c;
        if (t > 1.1f) Fx.Recycle(this);
    }
}
