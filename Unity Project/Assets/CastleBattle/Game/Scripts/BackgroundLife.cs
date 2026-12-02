using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiny moving silhouettes far behind the battle, so the world feels alive:
///   MEADOW  knights riding, soldiers marching, sheep, a cart, birds
///   DESERT  a camel caravan, a rider, soldiers, birds
///   SNOW    deer, soldiers, a cart, birds
///   DARK    bats, a dark army marching, knights
/// They walk along the far hills (in front of the background picture, behind everything else)
/// and wrap around when they leave the battlefield. GameManager adds this after the theme is set.
/// </summary>
public class BackgroundLife : MonoBehaviour
{
    class Mover
    {
        public Transform t;
        public SpriteRenderer sr;
        public Sprite[] frames;
        public float speed, fps, phase, baseY, bob;
        public bool flying;
    }

    readonly List<Mover> movers = new List<Mover>();
    Sprite[] all;
    Color tint, skyTint;
    const float MinX = -50f, MaxX = 50f;

    public void Begin(CastleTheme theme, Sprite[] silhouettes)
    {
        all = silhouettes;
        if (all == null || all.Length == 0) return;
        switch (theme)
        {
            case CastleTheme.Desert:
                tint = new Color32(150, 92, 58, 150); skyTint = new Color32(110, 70, 50, 170);
                Group("Camel", 4, 1.0f, 0.55f, 0.45f, 1.4f);
                Group("Knight", 1, 1.6f, 0.5f, 0.9f, 0f);
                Group("Soldier", 3, 2.3f, 0.42f, 0.4f, 0.6f);
                Birds("Bird", 4, 0.32f);
                break;
            case CastleTheme.Snow:
                tint = new Color32(70, 92, 134, 140); skyTint = new Color32(60, 76, 110, 170);
                Group("Deer", 3, 1.3f, 0.5f, 0.7f, 1.6f);
                Group("Soldier", 5, 2.2f, 0.42f, 0.38f, 0.55f);
                Group("Cart", 1, 1.0f, 0.55f, 0.6f, 0f);
                Birds("Bird", 4, 0.3f);
                break;
            case CastleTheme.Dark:
                tint = new Color32(22, 10, 28, 200); skyTint = new Color32(20, 8, 26, 220);
                Group("Soldier", 6, 1.2f, 0.45f, 0.35f, 0.55f);
                Group("Knight", 2, 2.0f, 0.5f, 0.6f, 2.2f);
                Birds("Bat", 8, 0.34f);
                break;
            default:
                tint = new Color32(46, 86, 130, 140); skyTint = new Color32(40, 60, 90, 170);
                Group("Knight", 2, 1.4f, 0.52f, 0.8f, 2.4f);
                Group("Soldier", 5, 2.3f, 0.42f, 0.4f, 0.6f);
                Group("Sheep", 4, 1.0f, 0.4f, 0.12f, 1.1f);
                Group("Cart", 1, 2.0f, 0.5f, 0.55f, 0f);
                Birds("Bird", 6, 0.3f);
                break;
        }
    }

    Sprite[] Frames(string kind)
    {
        var f = new List<Sprite>();
        for (int i = 1; i <= 2; i++)
            foreach (var s in all)
                if (s != null && s.name == "Sil_" + kind + "_" + i) f.Add(s);
        return f.ToArray();
    }

    /// <summary>A group walking along the far hills (count of them, one behind the other).</summary>
    void Group(string kind, int count, float y, float height, float speed, float spacing)
    {
        var frames = Frames(kind);
        if (frames.Length == 0) return;
        float dir = Random.value < 0.5f ? -1f : 1f;
        float x0 = Random.Range(MinX, MaxX);
        // further away (higher up the hills) = smaller and fainter
        float depth = Mathf.InverseLerp(0.8f, 2.6f, y);
        for (int i = 0; i < count; i++)
        {
            var m = Make(kind, frames, height * Mathf.Lerp(1f, 0.75f, depth), Color.Lerp(tint, new Color(tint.r, tint.g, tint.b, tint.a * 0.6f), depth));
            m.speed = speed * dir * Random.Range(0.92f, 1.08f);
            if (Mathf.Abs(speed) < 0.2f) m.speed = speed * dir;                     // sheep amble together
            m.fps = Mathf.Clamp(Mathf.Abs(speed) * 7f, 2.5f, 7f);
            m.baseY = y + Random.Range(-0.05f, 0.05f);
            float x = x0 - dir * i * (spacing > 0f ? spacing : 1f) + (spacing == 0f ? Random.Range(-20f, 20f) : 0f);
            m.t.position = new Vector3(Wrap(x), m.baseY, 4f);
            m.sr.flipX = dir < 0f;
        }
    }

    /// <summary>Birds or bats flying across the sky.</summary>
    void Birds(string kind, int count, float size)
    {
        var frames = Frames(kind);
        if (frames.Length == 0) return;
        for (int i = 0; i < count; i++)
        {
            var m = Make(kind, frames, size * Random.Range(0.8f, 1.2f), skyTint);
            float dir = Random.value < 0.5f ? -1f : 1f;
            m.speed = dir * Random.Range(1.3f, 2.4f);
            m.fps = kind == "Bat" ? 9f : Random.Range(4.5f, 6.5f);
            m.flying = true;
            m.bob = Random.Range(0.15f, 0.4f);
            m.baseY = Random.Range(8.5f, 15f);
            m.t.position = new Vector3(Random.Range(MinX, MaxX), m.baseY, 4f);
            m.sr.flipX = dir < 0f;
        }
    }

    Mover Make(string kind, Sprite[] frames, float height, Color c)
    {
        var go = new GameObject("Silhouette_" + kind);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.color = c;
        sr.sortingOrder = -98;                 // just in front of the battlefield picture
        float h = Mathf.Max(0.01f, frames[0].bounds.size.y);
        go.transform.localScale = Vector3.one * (height * 1.45f / h);
        var m = new Mover { t = go.transform, sr = sr, frames = frames, phase = Random.value * 10f };
        movers.Add(m);
        return m;
    }

    static float Wrap(float x)
    {
        float w = MaxX - MinX;
        while (x > MaxX) x -= w;
        while (x < MinX) x += w;
        return x;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        foreach (var m in movers)
        {
            m.phase += dt;
            Vector3 p = m.t.position;
            p.x = Wrap(p.x + m.speed * dt);
            p.y = m.baseY + (m.flying ? Mathf.Sin(m.phase * 1.7f) * m.bob : Mathf.Abs(Mathf.Sin(m.phase * m.fps * 1.6f)) * 0.025f);
            m.t.position = p;
            if (m.frames.Length > 1) m.sr.sprite = m.frames[Mathf.FloorToInt(m.phase * m.fps) % m.frames.Length];
        }
    }
}
