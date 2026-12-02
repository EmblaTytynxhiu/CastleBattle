using UnityEngine;

/// <summary>
/// A small health bar that floats above a King during the battle (it does not tip over with him).
/// Green when healthy, yellow, then red. Gold while the ROYAL SHIELD is on. Warlord Kings get a wider bar.
/// KingUnit creates it by itself when the battle starts.
/// </summary>
public class KingHealthBar : MonoBehaviour
{
    public KingUnit king;
    public float width = 1.5f, height = 0.2f, above = 2.45f;

    static Sprite white;
    SpriteRenderer back, fill, frame, damageTrail;
    static readonly Color Healthy = new Color32(72, 229, 86, 255);
    static readonly Color Wounded = new Color32(255, 218, 53, 255);
    static readonly Color Critical = new Color32(242, 58, 58, 255);
    float shown = 1f, trail = 1f, previous = 1f, trailHold;

    public static KingHealthBar Create(KingUnit k, bool boss)
    {
        var go = new GameObject("HealthBar_" + k.name);
        var hb = go.AddComponent<KingHealthBar>();
        hb.king = k;
        if (boss) { hb.width = 2.3f; hb.height = 0.26f; }
        hb.Build(k.team);
        if (boss) hb.AddName("WARLORD");
        return hb;
    }

    static Sprite White()
    {
        if (white != null) return white;
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        var px = new Color[16];
        for (int i = 0; i < 16; i++) px[i] = Color.white;
        t.SetPixels(px);
        t.Apply();
        white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
        return white;
    }

    SpriteRenderer Bar(string n, Color c, int order)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = White();
        sr.color = c;
        sr.sortingOrder = order;
        return sr;
    }

    void Build(int team)
    {
        Color tc = team == 0 ? new Color32(200, 52, 44, 255) : new Color32(52, 104, 205, 255);
        frame = Bar("Frame", Color.Lerp(tc, Color.black, 0.35f), 80);
        back = Bar("Back", new Color(0.12f, 0.08f, 0.06f, 0.9f), 81);
        damageTrail = Bar("DamageTrail", new Color32(255, 245, 213, 255), 82);
        fill = Bar("Fill", Healthy, 83);
        const float pad = 0.05f;
        frame.transform.localPosition = new Vector3(-width * 0.5f - pad, 0f, 0f);
        frame.transform.localScale = new Vector3(width + pad * 2f, height + pad * 2f, 1f);
        back.transform.localPosition = new Vector3(-width * 0.5f, 0f, 0f);
        back.transform.localScale = new Vector3(width, height, 1f);
        fill.transform.localPosition = damageTrail.transform.localPosition = new Vector3(-width * 0.5f, 0f, 0f);
        fill.transform.localScale = damageTrail.transform.localScale = new Vector3(width, height, 1f);
    }

    /// <summary>A small name above the bar (the Warlord King on boss levels).</summary>
    void AddName(string text)
    {
        var go = new GameObject("Name");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0.42f, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = text;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontSize = 64;
        tm.characterSize = 0.06f;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(1f, 0.82f, 0.3f);
        Font f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f != null) { tm.font = f; go.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
        go.GetComponent<MeshRenderer>().sortingOrder = 84;
    }

    void LateUpdate()
    {
        if (king == null) { Destroy(gameObject); return; }
        transform.position = king.transform.position + Vector3.up * above;
        transform.rotation = Quaternion.identity;
        float r = Mathf.Clamp01(king.Health / Mathf.Max(1f, king.maxHealth));
        if (king.IsDefeated) r = 0f;
        if (r < previous) trailHold = Time.time + 0.2f;
        previous = r;
        shown = Mathf.MoveTowards(shown, r, Time.deltaTime * 3.5f);
        if (Time.time >= trailHold) trail = Mathf.MoveTowards(trail, shown, Time.deltaTime * 1.5f);
        trail = Mathf.Max(trail, shown);
        fill.transform.localScale = new Vector3(width * shown, height, 1f);
        damageTrail.transform.localScale = new Vector3(width * trail, height, 1f);
        fill.color = king.Shielded ? new Color(1f, 0.82f, 0.25f)
                   : shown >= 0.5f ? Color.Lerp(Wounded, Healthy, Mathf.InverseLerp(0.5f, 0.8f, shown))
                   : Color.Lerp(Critical, Wounded, Mathf.InverseLerp(0.25f, 0.5f, shown));
        bool show = !king.IsDefeated || trail > 0.01f;
        frame.enabled = back.enabled = show;
        fill.enabled = show && shown > 0f;
        damageTrail.enabled = show && trail > shown;
    }
}
