using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Story special attacks. They ride on a normal cannon shot: the shot looks, sounds and hits like the special
/// (extra blast on impact, piercing ones also cut a line through the castle). Used on your turn, and by the enemy.
/// </summary>
public static class StorySpecial
{
    public enum Kind
    {
        Rasengan, GiantFist, SteelBall, SoulPunisher, CrescentSlash, GreenBomb, IronSword,     // yours
        Chidori, Lava, DeathDisc, Supernova, PurpleBlast, ControllerBomb, FeatherSlash,        // the enemy's
        DirtyDeeds                                                                              // Valentine's
    }

    public static readonly Kind[] PlayerKinds =
        { Kind.Rasengan, Kind.GiantFist, Kind.SteelBall, Kind.SoulPunisher, Kind.CrescentSlash, Kind.GreenBomb, Kind.IronSword };

    public class Def
    {
        public string name, icon, burst, shout, launch, fly, blast;
        public Color color;
        public float size, damage, radius, force, pierce;
    }

    static Def D(string name, string icon, string burst, string shout, Color color, string launch, string fly, string blast,
                 float size, float damage, float radius, float force, float pierce = 0f)
        => new Def { name = name, icon = icon, burst = burst, shout = shout, color = color, launch = launch, fly = fly, blast = blast,
                     size = size, damage = damage, radius = radius, force = force, pierce = pierce };

    public static Def Get(Kind k)
    {
        switch (k)
        {
            case Kind.Rasengan:       return D("RASENGAN", "ammo_rasengan", "impact_rasengan", "RASENGAN!", new Color(0.35f, 0.8f, 1f), "rasengan_launch", "rasengan_spin", "rasengan_blast", 1.3f, 120f, 2.6f, 26f);
            case Kind.GiantFist:      return D("GIANT FIST", "ammo_giant_fist", "impact_giant_fist", "GOMU GOMU NO... GIANT FIST!", new Color(1f, 0.75f, 0.3f), "fist_launch", null, "fist_impact", 2.4f, 150f, 3.0f, 40f);
            case Kind.SteelBall:      return D("STEEL BALL", "ammo_steel_ball", "impact_steel_ball", "STEEL BALL!", new Color(0.85f, 0.9f, 1f), "steel_launch", "steel_spin", "steel_hit", 1.2f, 90f, 1.8f, 20f, 5f);
            case Kind.SoulPunisher:   return D("SOUL PUNISHER", "ammo_soul_punisher", "impact_soul_punisher", "SOUL PUNISHER!", new Color(1f, 0.45f, 0.85f), "soul_launch", "soul_fly", "soul_blast", 1.8f, 170f, 3.8f, 36f);
            case Kind.CrescentSlash:  return D("CRESCENT SLASH", "ammo_crescent_slash", "impact_crescent_slash", "GETSUGA TENSHO!", new Color(1f, 0.25f, 0.2f), "slash_launch", "slash_fly", "slash_hit", 2.0f, 110f, 2.0f, 22f, 7f);
            case Kind.GreenBomb:      return D("POWER BOMB", "ammo_green_bomb", "impact_green_bomb", "POWER BOMB!", new Color(0.4f, 1f, 0.45f), "green_launch", "green_fly", "green_blast", 1.9f, 150f, 3.6f, 40f);
            case Kind.IronSword:      return D("IRON SWORD", "ammo_iron_sword", "impact_iron_sword", "DRAGON SLAYER!", new Color(0.8f, 0.8f, 0.85f), "sword_launch", "sword_spin", "sword_hit", 2.8f, 150f, 2.6f, 36f, 6f);
            case Kind.Chidori:        return D("CHIDORI", "ammo_chidori", "impact_chidori", "CHIDORI!", new Color(0.75f, 0.85f, 1f), "chidori_launch", "chidori_crackle", "chidori_blast", 1.2f, 80f, 1.8f, 16f, 5f);
            case Kind.Lava:           return D("MAGMA", "ammo_lava", "impact_lava", "GREAT ERUPTION!", new Color(1f, 0.45f, 0.1f), "lava_launch", "lava_fly", "lava_blast", 1.4f, 100f, 2.4f, 22f);
            case Kind.DeathDisc:      return D("DEATH DISC", "ammo_death_disc", "impact_death_disc", "DEATH SAUCER!", new Color(0.8f, 0.5f, 1f), "disc_launch", "disc_fly", "disc_hit", 1.3f, 85f, 1.5f, 14f, 5f);
            case Kind.Supernova:      return D("SUPERNOVA", "ammo_supernova", "impact_supernova", "SUPERNOVA!", new Color(1f, 0.55f, 0.15f), "nova_launch", "nova_fly", "nova_blast", 2.2f, 140f, 3.6f, 38f);
            case Kind.PurpleBlast:    return D("PURPLE BLAST", "ammo_purple_blast", "impact_purple_blast", "HADO #90!", new Color(0.7f, 0.4f, 1f), "purple_launch", "purple_fly", "purple_blast", 1.6f, 120f, 3.0f, 30f);
            case Kind.ControllerBomb: return D("CONTROLLER BOMB", "ammo_controller", "impact_controller", "CONTROLLER BOMB!", new Color(1f, 0.4f, 0.4f), "controller_launch", null, "controller_blast", 1.3f, 95f, 2.2f, 22f);
            case Kind.DirtyDeeds:     return D("DIRTY DEEDS", "ammo_d4c", "impact_d4c", "DIRTY DEEDS DONE DIRT CHEAP!", new Color(1f, 0.4f, 0.6f), "purple_launch", "purple_fly", "purple_blast", 1.5f, 110f, 2.6f, 26f);
            default:                  return D("FEATHER SLASH", "ammo_feather_slash", "impact_feather_slash", "FEATHER SLASH!", new Color(0.95f, 0.97f, 1f), "feather_launch", "slash_fly", "slash_hit", 1.7f, 100f, 2.0f, 20f, 6f);
        }
    }

    /// <summary>Turns a cannon shot that just left the barrel into a special attack.</summary>
    public static void Attach(Projectile shot, Kind kind)
    {
        if (shot == null || shot.GetComponent<StorySpecialRider>() != null) return;
        shot.gameObject.AddComponent<StorySpecialRider>().Init(kind, shot.team);
    }

    /// <summary>The newest shot fired by a team (or null).</summary>
    public static Projectile NewestShot(int team)
    {
        for (int i = Projectile.Active.Count - 1; i >= 0; i--)
            if (Projectile.Active[i] != null && Projectile.Active[i].team == team) return Projectile.Active[i];
        return null;
    }

    // ---------------------------------------------------------------- the big name on screen

    static RectTransform shoutPanel;
    static Text shoutText, shoutSpeaker;
    static Image shoutPortrait;
    static Coroutine shoutRoutine;

    public static void ShowShout(string words, Color color, string speaker = null, Sprite portrait = null, float hold = 1.18f)
    {
        if (shoutText == null)
        {
            shoutRoutine = null;
            var canvas = StoryUI.MakeCanvas("StoryShout", 350);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            shoutPanel = StoryUI.Box("AttackCallout", canvas.transform, new Vector2(0.5f, 0.82f),
                                     new Vector2(0.5f, 0.5f), new Vector2(1120f, 156f));
            StoryUI.Img(shoutPanel, null, new Color(0.035f, 0.05f, 0.1f, 0.9f));
            shoutPortrait = StoryUI.Img(StoryUI.Box("Portrait", shoutPanel, new Vector2(0f, 0.5f),
                                         new Vector2(0f, 0.5f), new Vector2(135f, 146f), new Vector2(15f, 0f)), null);
            shoutPortrait.preserveAspect = true;
            shoutSpeaker = StoryUI.Txt("Speaker", shoutPanel, new Vector2(0.15f, 0.71f), new Vector2(0.97f, 0.98f),
                                       "", 30, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            shoutText = StoryUI.Txt("Shout", shoutPanel, new Vector2(0.15f, 0.03f), new Vector2(0.97f, 0.75f),
                                    "", 83, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            shoutText.resizeTextForBestFit = true;
            shoutText.resizeTextMinSize = 24;
            shoutText.resizeTextMaxSize = 83;
        }
        var host = shoutText.canvas.GetComponent<StoryShoutHost>();
        if (host == null) host = shoutText.canvas.gameObject.AddComponent<StoryShoutHost>();
        if (shoutRoutine != null) host.StopCoroutine(shoutRoutine);
        shoutSpeaker.text = speaker ?? "";
        shoutSpeaker.color = color;
        shoutPortrait.sprite = portrait;
        shoutPortrait.enabled = portrait != null;
        var textRect = shoutText.rectTransform;
        textRect.anchorMin = new Vector2(portrait != null ? 0.15f : 0.03f, 0.03f);
        textRect.anchorMax = new Vector2(0.97f, string.IsNullOrEmpty(speaker) ? 0.97f : 0.75f);
        shoutRoutine = host.StartCoroutine(Pop(words, color, hold));
    }

    static IEnumerator Pop(string words, Color color, float hold)
    {
        shoutText.text = words;
        shoutPanel.gameObject.SetActive(true);
        var tr = shoutPanel;
        var fade = shoutPanel.GetComponent<CanvasGroup>();
        if (fade == null) fade = shoutPanel.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 1f;
        fade.blocksRaycasts = false;
        for (float t = 0; t < 0.18f; t += Time.unscaledDeltaTime)
        {
            tr.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t / 0.18f);
            tr.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-12f, -4f, t / 0.18f));
            shoutText.color = color;
            yield return null;
        }
        tr.localScale = Vector3.one;
        for (float t = 0; t < hold; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { fade.alpha = 1f - t / 0.25f; yield return null; }
        shoutPanel.gameObject.SetActive(false);
    }

    public static void PlaySound(string name, float volume = 1f)
    {
        var clip = StoryUI.Sfx(name);
        if (clip != null) AudioManager.Play(clip, volume, 0f);
    }
}

public class StoryShoutHost : MonoBehaviour { }

/// <summary>Rides on a cannon shot: the special's look, sound, and its blast when the shot hits.</summary>
public class StorySpecialRider : MonoBehaviour
{
    StorySpecial.Kind kind;
    StorySpecial.Def d;
    int team;
    Transform vis, aura;
    SpriteRenderer powerArt, auraArt;
    static Material trailMaterial;
    float nextFlare;
    Rigidbody2D rb;
    Vector2 lastVel;
    AudioSource loop;
    bool blasted;

    public void Init(StorySpecial.Kind k, int shooterTeam)
    {
        kind = k;
        d = StorySpecial.Get(k);
        team = shooterTeam;
        rb = GetComponent<Rigidbody2D>();

        // hide the normal ball, show the special instead
        var original = GetComponent<SpriteRenderer>();
        var icon = StoryUI.Art(d.icon);
        if (icon != null && original != null) original.enabled = false;
        var go = new GameObject("Special", typeof(SpriteRenderer));
        go.transform.SetParent(transform, false);
        var vr = go.GetComponent<SpriteRenderer>();
        vr.sprite = icon;
        powerArt = vr;
        vr.sortingOrder = 31;
        float spriteSize = vr.sprite != null ? Mathf.Max(vr.sprite.bounds.size.x, vr.sprite.bounds.size.y) : 1f;
        float parentScale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
        go.transform.localScale = Vector3.one * (d.size / Mathf.Max(0.01f, spriteSize)) / parentScale;
        vis = go.transform;
        var assets = GameAssets.I;
        if (assets != null && assets.shockwave != null && GameSettings.HitEffects)
        {
            var halo = new GameObject("EnergyHalo", typeof(SpriteRenderer));
            aura = halo.transform;
            aura.SetParent(transform, false);
            auraArt = halo.GetComponent<SpriteRenderer>();
            auraArt.sprite = assets.shockwave;
            auraArt.sortingOrder = 30;
            float width = Mathf.Max(0.01f, assets.shockwave.bounds.size.x);
            aura.localScale = Vector3.one * (d.size * 1.25f / (width * parentScale));
            auraArt.color = new Color(d.color.r, d.color.g, d.color.b, 0.5f);
            PowerFlash(transform.position, d.size, false);
        }

        var trailShader = Shader.Find("Sprites/Default");
        if (trailMaterial == null && trailShader != null)
            trailMaterial = new Material(trailShader) { hideFlags = HideFlags.HideAndDontSave };
        TrailRenderer tr = null;
        if (trailMaterial != null && GameSettings.HitEffects)
        {
            var trailGo = new GameObject("Trail");          // a renderer of its own (one renderer per object)
            trailGo.transform.SetParent(transform, false);
            tr = trailGo.AddComponent<TrailRenderer>();
        }
        if (tr != null) SetUpTrail(tr);
        PlaySounds();
    }

    void SetUpTrail(TrailRenderer tr)
    {
        tr.sharedMaterial = trailMaterial;
        tr.numCapVertices = 4;
        tr.minVertexDistance = 0.12f;
        tr.time = kind == StorySpecial.Kind.Chidori ? 0.13f : 0.29f;
        tr.startWidth = d.size * (d.pierce > 0f ? 0.26f : 0.53f);
        tr.endWidth = 0f;
        tr.startColor = new Color(d.color.r, d.color.g, d.color.b, 0.75f);
        tr.endColor = new Color(d.color.r, d.color.g, d.color.b, 0f);
        tr.sortingOrder = 29;
        if (kind == StorySpecial.Kind.SoulPunisher)
        {
            // a rainbow tail
            var g = new Gradient();
            var ck = new GradientColorKey[6];
            for (int i = 0; i < 6; i++) ck[i] = new GradientColorKey(Color.HSVToRGB(i / 6f, 0.85f, 1f), i / 5f);
            g.SetKeys(ck, new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.time = 0.4f;
        }
    }

    void PlaySounds()
    {
        var fly = string.IsNullOrEmpty(d.fly) ? null : StoryUI.Sfx(d.fly);
        if (fly != null)
        {
            loop = gameObject.AddComponent<AudioSource>();
            loop.clip = fly;
            loop.loop = true;
            loop.spatialBlend = 0f;
            loop.volume = 0.32f * MainMenuController.SfxVolume;
            loop.Play();
        }
        string portrait = kind switch
        {
            StorySpecial.Kind.GiantFist => "luffy", StorySpecial.Kind.SteelBall => "gyro",
            StorySpecial.Kind.SoulPunisher => "gogeta", StorySpecial.Kind.CrescentSlash => "ichigo",
            StorySpecial.Kind.GreenBomb => "broly", StorySpecial.Kind.IronSword => "guts",
            StorySpecial.Kind.Chidori => "sasuke", StorySpecial.Kind.Lava => "akainu",
            StorySpecial.Kind.DeathDisc => "frieza", StorySpecial.Kind.Supernova => "cooler",
            StorySpecial.Kind.PurpleBlast => "aizen", StorySpecial.Kind.DirtyDeeds => "valentine",
            StorySpecial.Kind.FeatherSlash => "griffith", StorySpecial.Kind.Rasengan => "naruto",
            _ => null
        };
        var voice = StoryUI.Sfx("voice_" + d.icon.Substring("ammo_".Length));
        StorySpecial.PlaySound(d.launch, voice != null ? 0.42f : 0.9f);
        if (voice != null) AudioManager.Play(voice, 1f, 0f);
        StorySpecial.ShowShout(d.shout, d.color, AnimePowers.Owner(kind),
                              portrait != null ? StoryUI.Character(portrait) : null,
                              voice != null ? Mathf.Max(1.18f, voice.length) : 1.18f);
    }

    void FixedUpdate() { if (rb != null) lastVel = rb.Vel(); }

    void Update()
    {
        if (vis == null) return;
        if (aura != null)
        {
            aura.rotation = Quaternion.Euler(0f, 0f, age * 370f);
            var c = auraArt.color;
            c.a = 0.38f + 0.19f * Mathf.Sin(age * 24f);
            auraArt.color = c;
            if (age >= nextFlare && lastVel.sqrMagnitude > 1f)
            {
                nextFlare = age + 0.075f;
                var spark = Fx.Show(GameAssets.I != null ? GameAssets.I.spark : null, transform.position,
                                    d.size * 0.2f, 0.18f, 0.4f, -lastVel.normalized * 2f, 135f, 31);
                if (spark != null) spark.GetComponent<SpriteRenderer>().color = d.color;
            }
        }
        switch (kind)
        {
            case StorySpecial.Kind.GiantFist:
            case StorySpecial.Kind.CrescentSlash:
            case StorySpecial.Kind.FeatherSlash:
                if (lastVel.sqrMagnitude > 0.1f) vis.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(lastVel.y, lastVel.x) * Mathf.Rad2Deg);
                break;
            case StorySpecial.Kind.Chidori:
                vis.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                break;
            case StorySpecial.Kind.SoulPunisher:
                vis.Rotate(0, 0, -300f * Time.deltaTime);
                powerArt.color = Color.Lerp(Color.white, Color.HSVToRGB((Time.time * 0.8f) % 1f, 0.5f, 1f), 0.35f);
                break;
            case StorySpecial.Kind.SteelBall:
            case StorySpecial.Kind.DeathDisc:
            case StorySpecial.Kind.IronSword:
                vis.Rotate(0, 0, -1200f * Time.deltaTime);
                break;
            default:
                vis.Rotate(0, 0, -300f * Time.deltaTime);
                break;
        }
    }

    float age;

    void LateUpdate() { age += Time.deltaTime; }

    // the special goes off the first time the shot hits something (not its own castle) ...
    void OnCollisionEnter2D(Collision2D c)
    {
        if (blasted || age < 0.08f) return;
        var own = c.collider.GetComponentInParent<Block>();
        if (own != null && own.team == team) return;
        blasted = true;
        Vector2 v = lastVel.sqrMagnitude > 0.01f ? lastVel : (rb != null ? rb.Vel() : Vector2.zero);
        Blast(c.contactCount > 0 ? c.GetContact(0).point : (Vector2)transform.position, v);
        if (loop) loop.Stop();
    }

    // ... or when the shot disappears without hitting anything
    void OnDestroy()
    {
        if (blasted || !Application.isPlaying || !gameObject.scene.isLoaded) return;
        blasted = true;
        Blast(transform.position, lastVel);
    }

    void Blast(Vector2 at, Vector2 vel)
    {
        StorySpecial.PlaySound(d.blast, 1f);
        Fx.Show(StoryUI.Art(d.burst), at, d.radius * 1.4f, 0.45f, 2.4f, spin: 200f, order: 60);
        if (GameSettings.HitEffects)
        {
            PowerFlash(at, d.radius * 1.2f, true);
            CameraController.Shake(Mathf.Clamp(d.radius * 0.08f, 0.12f, 0.32f), 0.32f);
        }
        var hitBlocks = new HashSet<Block>();
        var hitKings = new HashSet<KingUnit>();

        foreach (var col in Physics2D.OverlapCircleAll(at, d.radius))
        {
            float k = 1f - Mathf.Clamp01(Vector2.Distance(at, col.transform.position) / d.radius);
            Hit(col, at, 0.4f + 0.6f * k, hitBlocks, hitKings);
        }
        // piercing specials also cut a line through the castle
        if (d.pierce > 0f && vel.sqrMagnitude > 0.01f)
            foreach (var h in Physics2D.CircleCastAll(at, 0.5f, vel.normalized, d.pierce))
                Hit(h.collider, at, 0.7f, hitBlocks, hitKings);
    }

    void PowerFlash(Vector2 at, float size, bool impact)
    {
        var assets = GameAssets.I;
        if (assets == null) return;
        var ring = Fx.Show(assets.shockwave, at, size * 0.58f, impact ? 0.43f : 0.25f, 3.3f, order: 61);
        if (ring != null) ring.GetComponent<SpriteRenderer>().color = d.color;
        if (!impact) return;
        int rays = d.pierce > 0f ? 6 : 10;
        for (int i = 0; i < rays; i++)
        {
            Vector2 direction = Quaternion.Euler(0f, 0f, i * (360f / rays)) * Vector2.right;
            var spark = Fx.Show(assets.spark, at, size * 0.14f, 0.35f, 0.45f,
                                direction * (size + 4f), 250f, 62);
            if (spark != null) spark.GetComponent<SpriteRenderer>().color = d.color;
        }
    }

    void Hit(Collider2D col, Vector2 from, float k, HashSet<Block> blocks, HashSet<KingUnit> kings)
    {
        if (col == null) return;
        var block = col.GetComponentInParent<Block>();
        if (block != null && block.team != team && !blocks.Contains(block))
        {
            blocks.Add(block);
            if (Block.DamageEnabled) block.TakeDamage(d.damage * k);
        }
        var king = col.GetComponentInParent<KingUnit>();
        if (king != null && king.team != team && !kings.Contains(king))
        {
            kings.Add(king);
            if (Block.DamageEnabled) king.TakeDamage(d.damage * 0.45f * k);
        }
        var body = col.attachedRigidbody;
        if (body != null && body.bodyType == RigidbodyType2D.Dynamic && (block == null || block.team != team))
        {
            Vector2 dir = ((Vector2)col.transform.position - from).normalized + Vector2.up * 0.25f;
            body.AddForce(dir * d.force * k, ForceMode2D.Impulse);
        }
    }
}
