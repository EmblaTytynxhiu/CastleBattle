using System.Collections.Generic;
using UnityEngine;

public enum AmmoType { Cannonball, StoneBall, Fire, Explosive, Chain, Split, Boulder, Bouncy, GrapeShot, Bolt, Anvil }

/// <summary>One cannon shot (all its balls: TRIPLE SHOT, split pieces). Used for the statistics and the computer's aim.</summary>
public class ShotInfo
{
    public int team;
    public bool human;
    public Vector2 origin;
    public bool hitEnemy, impactReported;
}

/// <summary>
/// A cannon shot. Behaviour by ammo type:
///  Cannonball – normal.   StoneBall – heavy, strong against wood.   Fire – sets wood on fire.
///  Explosive – blows up on impact (area damage + push).   Chain – spinning, shreds thin pieces.
///  Split – click while it flies to split into 3 (like the yellow bird).
///  Boulder – big and slow (flies 20 % slower), smashes stone.   Bouncy – ricochets off walls a few times.
///  Chain – also CUTS straight through wooden beams (up to 3) and keeps flying.
///  GrapeShot – bursts into 6 small balls in the air (a spread, good against wide walls).
///  Bolt – a ballista bolt: flies flat and fast and PIERCES through up to 3 pieces of any material.
///  Anvil – heavy; click (or SPACE) while it flies and it SLAMS straight down for a huge hit.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile : MonoBehaviour
{
    public static readonly List<Projectile> Active = new List<Projectile>();

    public AmmoType type;
    public int team;
    public bool canSplit;          // true when a human fired a Split shot
    public bool explodeOnHit;      // EXPLOSIVE SHOT power-up
    public float damageBonus = 1f; // MEGA BALL power-up
    [System.NonSerialized] public ShotInfo info;          // the shot this ball belongs to

    /// <summary>The first thing a shot hits (team, point): the computer uses it to correct its aim.</summary>
    public static System.Action<int, Vector2> OnFirstImpact;

    /// <summary>The Boulder is heavy: it leaves the cannon slower (the aiming dots know this).</summary>
    public static float VisualSize(AmmoType type) => type switch
    {
        AmmoType.Chain or AmmoType.Bolt => 1.25f,
        AmmoType.Boulder => 1.0f,
        AmmoType.Anvil => 0.85f,
        AmmoType.Fire or AmmoType.Explosive or AmmoType.GrapeShot => 0.7f,
        AmmoType.StoneBall or AmmoType.Bouncy => 0.55f,
        _ => 0.5f
    };

    public static float SpeedFactor(AmmoType t) => t == AmmoType.Boulder ? 0.8f : t == AmmoType.Anvil ? 0.9f : 1f;

    /// <summary>The ballista bolt flies flatter (less gravity); the aiming dots know this.</summary>
    public static float GravityFactor(AmmoType t) => t == AmmoType.Bolt ? 0.55f : 1f;

    /// <summary>Total number of ammo types (the ammo bar and the cannons size themselves to this).</summary>
    public static int TypeCount => System.Enum.GetValues(typeof(AmmoType)).Length;

    /// <summary>File names of the ammo pictures (Resources/Ammo/&lt;name&gt;), in AmmoType order.</summary>
    public static readonly string[] IconNames =
        { "Cannonball", "StoneBall", "FireShot", "ExplosiveBarrel", "ChainShot", "SplitShot", "Boulder", "BouncyBall", "GrapeShot", "BallistaBolt", "Anvil" };

    public static Sprite Icon(AmmoType t)
    {
        var ga = GameAssets.I;
        int i = (int)t;
        if (ga != null && ga.ammo != null && i < ga.ammo.Length && ga.ammo[i] != null) return ga.ammo[i];
        return i < IconNames.Length ? Resources.Load<Sprite>("Ammo/" + IconNames[i]) : null;
    }

    static PhysicsMaterial2D bouncyMat;
    int cutsLeft = 3, bounces;
    public bool canSlam;           // ANVIL: a human can slam it down mid-air
    bool slammed;
    float lastBoing;
    Vector2 lastVel;

    Rigidbody2D rb;
    float life, slowTime, nextAmmoFlare;
    Color ammoAccent;
    bool hasAmmoStyle, ammoCuePlayed;
    bool hitSomething, done;

    // ------------------------------------------------------------ spawning
    public static Projectile Spawn(AmmoType type, Vector2 pos, Vector2 velocity, int team, bool humanShot)
    {
        var ga = GameAssets.I;
        var go = new GameObject("Shot_" + type);
        go.transform.position = pos;
        go.layer = 0;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 30;
        Sprite s = Icon(type);
        if (s == null && ga != null && ga.ammo != null && ga.ammo.Length > 0) s = ga.ammo[0];
        sr.sprite = s;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        float worldSize = VisualSize(type), mass = 2f;
        switch (type)
        {
            case AmmoType.StoneBall: mass = 3.5f; break;
            case AmmoType.Fire: mass = 1.5f; break;
            case AmmoType.Explosive: mass = 2f; break;
            case AmmoType.Chain: mass = 2.5f; break;
            case AmmoType.Split: mass = 1.8f; break;
            case AmmoType.Boulder: mass = 8f; break;
            case AmmoType.Bouncy: mass = 1.4f; break;
            case AmmoType.GrapeShot: mass = 2.5f; break;
            case AmmoType.Bolt: mass = 1.6f; break;
            case AmmoType.Anvil: mass = 7f; break;
        }
        if (s != null)
        {
            float sz = Mathf.Max(s.bounds.size.x, s.bounds.size.y);
            go.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.01f, sz));
        }
        float scale = go.transform.localScale.x;
        if (type == AmmoType.Chain)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.85f, 0.4f) / scale;
            rb.angularVelocity = 720f;
        }
        else if (type == AmmoType.Bolt)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.6f, 0.22f) / scale;
            rb.gravityScale = GravityFactor(type);
        }
        else if (type == AmmoType.Anvil)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.85f, 0.6f) / scale;
        }
        else
        {
            var cc = go.AddComponent<CircleCollider2D>();
            cc.radius = (type == AmmoType.Fire ? 0.2f : worldSize * 0.46f) / scale;
            if (type == AmmoType.Fire) cc.offset = new Vector2(0.24f, 0f) / scale;
            if (type == AmmoType.Bouncy)
            {
                if (bouncyMat == null) bouncyMat = new PhysicsMaterial2D("Bouncy") { bounciness = 0.82f, friction = 0.05f };
                cc.sharedMaterial = bouncyMat;
                rb.sharedMaterial = bouncyMat;
            }
        }
        rb.mass = mass;
        rb.SetVel(velocity);

        var p = go.AddComponent<Projectile>();
        p.type = type;
        p.team = team;
        p.canSplit = type == AmmoType.Split && humanShot;
        p.canSlam = type == AmmoType.Anvil && humanShot;
        p.ammoAccent = type switch
        {
            AmmoType.Fire or AmmoType.Explosive => new Color32(255, 126, 43, 255),
            AmmoType.Chain or AmmoType.Bolt => new Color32(135, 228, 255, 255),
            AmmoType.Split or AmmoType.GrapeShot => new Color32(255, 225, 118, 255),
            AmmoType.Boulder or AmmoType.Anvil => new Color32(238, 170, 105, 255),
            AmmoType.Bouncy => new Color32(133, 255, 152, 255),
            _ => Color.clear
        };
        p.hasAmmoStyle = p.ammoAccent.a > 0f;
        if (type == AmmoType.Bolt) p.cutsLeft = 3;

        // shots fired together (TRIPLE SHOT, split pieces) never bump into each other
        var myCol = go.GetComponent<Collider2D>();
        foreach (var other in Active)
        {
            if (other == null || other == p || other.team != team) continue;
            var oc = other.GetComponent<Collider2D>();
            if (myCol != null && oc != null) Physics2D.IgnoreCollision(myCol, oc);
        }
        return p;
    }

    void Awake() { rb = GetComponent<Rigidbody2D>(); }
    void FixedUpdate() { if (rb) lastVel = rb.Vel(); }
    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void Update()
    {
        life += Time.deltaTime;
        if (hasAmmoStyle && life >= 0.09f) ShowAmmoEffects();
        Vector2 v = rb.Vel();
        if (type == AmmoType.Fire && v.sqrMagnitude > 1f)
        {
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            if (Random.value < 0.4f && GameAssets.I != null)
                Fx.Show(GameAssets.I.fire != null && GameAssets.I.fire.Length > 0 ? GameAssets.I.fire[0] : null, transform.position, 0.4f, 0.3f, 0.4f);
        }
        if (canSplit && !hitSomething && life > 0.15f && Time.timeScale > 0f
            && ((GameSettings.Mouse && GameInput.LeftDown) || (GameSettings.Keyboard && GameInput.FireDown))) DoSplit();   // click or SPACE
        // GRAPE SHOT bursts by itself a moment after leaving the barrel
        if (type == AmmoType.GrapeShot && !hitSomething && life > 0.3f && !done) { DoGrape(); return; }
        // BOLT points where it flies
        if (type == AmmoType.Bolt && v.sqrMagnitude > 1f)
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
        // ANVIL: click / SPACE = slam straight down
        if (canSlam && !hitSomething && life > 0.15f && Time.timeScale > 0f
            && ((GameSettings.Mouse && GameInput.LeftDown) || (GameSettings.Keyboard && GameInput.FireDown))) Slam();

        slowTime = v.magnitude < 0.3f ? slowTime + Time.deltaTime : 0f;
        Vector3 pos = transform.position;
        if (slowTime > 1f || life > 9f || pos.y < -12f || Mathf.Abs(pos.x) > 90f) Finish();
    }

    void ShowAmmoEffects()
    {
        if (life < nextAmmoFlare) return;
        var assets = GameAssets.I;
        if (assets == null || TryGetComponent<StorySpecialRider>(out _))
        {
            hasAmmoStyle = false;
            return;
        }

        bool first = !ammoCuePlayed;
        if (first)
        {
            ammoCuePlayed = true;
            AudioClip cue = type switch
            {
                AmmoType.Fire => assets.fireSfx,
                AmmoType.Explosive => assets.place,
                AmmoType.Chain or AmmoType.Anvil => assets.hitMetal,
                AmmoType.Bolt => StoryUI.Sfx("sword_launch"),
                AmmoType.Boulder => assets.boulderSfx,
                AmmoType.Bouncy => assets.bounceSfx,
                _ => StoryUI.Sfx("steel_launch")
            };
            AudioManager.Play(cue, 0.45f, 0.07f);
        }

        nextAmmoFlare = life + 0.065f;
        if (!GameSettings.HitEffects || hitSomething || Time.timeScale <= 0f) return;
        Vector2 v = rb.Vel();
        if (v.sqrMagnitude < 4f) return;
        bool heavy = type == AmmoType.Boulder || type == AmmoType.Anvil;
        var sprite = first ? assets.shockwave : heavy ? assets.dust : assets.spark;
        var flare = Fx.Show(sprite, transform.position, first ? 0.75f : heavy ? 0.45f : 0.28f,
                            first ? 0.27f : 0.2f, first ? 2.5f : 0.55f,
                            -v.normalized * 2.2f, order: 28);
        if (flare != null)
        {
            flare.GetComponent<SpriteRenderer>().color = ammoAccent;
            if (!first && (type == AmmoType.Chain || type == AmmoType.Bolt))
            {
                flare.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg);
            }
        }
    }

    /// <summary>The siege weapon's throw: gravity on the shot (catapult floats), harder and heavier hits (trebuchet).</summary>
    public void SetWeaponStats(float gravity, float damage, float mass)
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravity * GravityFactor(type);
        damageBonus *= damage;
        rb.mass *= mass;
    }

    /// <summary>MEGA BALL power-up: twice the size, much heavier, hits harder.</summary>
    public void MakeMega()
    {
        transform.localScale *= 2f;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        rb.mass *= 2.5f;
        damageBonus *= 1.6f;
        var sr = GetComponent<SpriteRenderer>();
        if (sr) sr.color = new Color(1f, 0.85f, 0.6f);
    }

    public float DamageMultiplier(Block b) => BaseMultiplier(b) * damageBonus;

    internal string AdvantageAgainst(Block block) => type switch
    {
        AmmoType.StoneBall when block.material == PieceMaterial.Wood => "WOOD BONUS",
        AmmoType.Chain when block.cols == 1 || block.rows == 1 => "THIN BLOCK BONUS",
        AmmoType.Boulder when block.material == PieceMaterial.Stone => "STONE BONUS",
        _ => null
    };

    internal static string AmmoHint(AmmoType ammo) => ammo switch
    {
        AmmoType.StoneBall => "STONE BALL  ·  Bonus damage against wood",
        AmmoType.Fire => "FIRE SHOT  ·  Ignites wood",
        AmmoType.Explosive => "EXPLOSIVE BARREL  ·  Blast nearby pieces",
        AmmoType.Chain => "CHAIN SHOT  ·  Bonus damage to one-cell-wide or one-cell-tall pieces",
        AmmoType.Split => "SPLIT SHOT  ·  Breaks into several projectiles",
        AmmoType.Boulder => "BOULDER  ·  Heavy shot with bonus damage against stone",
        AmmoType.Bouncy => "BOUNCY BALL  ·  Ricochets off surfaces",
        AmmoType.GrapeShot => "GRAPESHOT  ·  Fires a spread of pellets",
        AmmoType.Bolt => "BOLT  ·  Fast, low arc",
        AmmoType.Anvil => "ANVIL  ·  Fire again in flight to slam down",
        _ => "CANNONBALL  ·  Unlimited standard shot"
    };

    float BaseMultiplier(Block b)
    {
        switch (type)
        {
            case AmmoType.StoneBall: return b.material == PieceMaterial.Wood ? 1.6f : 1.15f;
            case AmmoType.Fire: return 0.6f;
            case AmmoType.Explosive: return 0.5f;
            case AmmoType.Chain: return (b.cols == 1 || b.rows == 1) ? 1.9f : 1f;
            case AmmoType.Split: return 0.8f;
            case AmmoType.Boulder:
                switch (b.material)
                {
                    case PieceMaterial.Stone: return 2.3f;
                    case PieceMaterial.Metal: return 1.7f;
                    case PieceMaterial.Wood: return 1.3f;
                    default: return 1.5f;
                }
            case AmmoType.Bouncy: return 0.9f;
            case AmmoType.GrapeShot: return 0.9f;
            case AmmoType.Bolt: return 1.2f;
            case AmmoType.Anvil: return slammed ? 2.6f : 1.6f;
            default: return 1f;
        }
    }

    /// <summary>
    /// Right after leaving the barrel a shot can graze the ground or its own castle; an explosive
    /// must not go off then. It only explodes once it has flown a moment, or when it hits the enemy.
    /// </summary>
    const float ArmTime = 0.35f;

    bool IsOwnSide(Collider2D col)
    {
        var b = col.GetComponentInParent<Block>();
        if (b != null) return b.team == team;
        var k = col.GetComponentInParent<KingUnit>();
        if (k != null) return k.team == team;
        if (col.GetComponentInParent<CannonController>() != null) return true;
        if (col.GetComponentInParent<Projectile>() != null) return true;
        return col.attachedRigidbody == null;            // the ground
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (done) return;
        if (life < ArmTime && IsOwnSide(c.collider)) return;   // still leaving the cannon: not armed yet
        bool first = !hitSomething;
        hitSomething = true;
        Vector2 p = c.contactCount > 0 ? c.GetContact(0).point : (Vector2)transform.position;
        if (first) Fx.Dust(p, 0.9f);
        var block = c.collider.GetComponentInParent<Block>();
        var king = c.collider.GetComponentInParent<KingUnit>();
        ReportHit(p, block != null ? block.team : king != null ? king.team : -1);

        // CHAIN: cuts straight through wooden beams and keeps flying
        if (type == AmmoType.Chain && block != null && !block.Broken && Block.DamageEnabled && cutsLeft > 0 &&
            block.material == PieceMaterial.Wood && !block.isWaterBarrel && (block.cols == 1 || block.rows == 1))
        {
            cutsLeft--;
            if (cutsLeft == 0 && info != null && info.human) Achievements.OnChainCuts(3);
            Fx.Sparks(p, 5);
            block.Break();
            rb.SetVel(lastVel * 0.82f);
            return;
        }
        // BOLT: pierces through up to 3 pieces of anything (wood and glass break, stone and metal get hurt)
        if (type == AmmoType.Bolt && block != null && !block.Broken && Block.DamageEnabled && cutsLeft > 0 && block.team != team)
        {
            cutsLeft--;
            Fx.Sparks(p, 5);
            if (block.material == PieceMaterial.Wood || block.material == PieceMaterial.Glass || block.material == PieceMaterial.Ice) block.Break();
            else block.TakeDamage(90f * damageBonus);
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.hitMetal, 0.6f, 0.15f);
            rb.SetVel(lastVel * 0.88f);
            return;
        }
        // ANVIL: a crushing thud
        if (type == AmmoType.Anvil && first)
        {
            CameraController.Shake(slammed ? 0.45f : 0.25f, slammed ? 0.5f : 0.3f);
            Fx.Dust(p, slammed ? 2.4f : 1.4f);
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.hitMetal, 1f, 0.05f);
        }
        // BOULDER: a heavy thud
        if (type == AmmoType.Boulder && first)
        {
            CameraController.Shake(0.3f, 0.35f);
            Fx.Dust(p, 1.8f);
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.boulderSfx != null ? GameAssets.I.boulderSfx : GameAssets.I.hitStone, 1f);
        }
        // BOUNCY: boing!
        if (type == AmmoType.Bouncy)
        {
            if (bounces >= 1 && king != null && king.team != team && info != null && info.human) Achievements.OnBouncyKingHit();
            bounces++;
            if (GameAssets.I != null && Time.time - lastBoing > 0.08f) { lastBoing = Time.time; AudioManager.Play(GameAssets.I.bounceSfx, 0.7f, 0.15f); }
            if (bounces > 6) Finish();
        }
        if (type == AmmoType.Fire && first && WeatherManager.IsRain)
        {
            Fx.Smoke(p, 1.1f);                   // RAIN: the flames hiss out
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.splashSfx, 0.5f);
        }
        else if (type == AmmoType.Fire && first)
        {
            if (block != null) block.Ignite();
            foreach (var col in Physics2D.OverlapCircleAll(p, 1.2f))
            {
                var b = col.GetComponentInParent<Block>();
                if (b != null && Random.value < 0.5f) b.Ignite();
            }
        }
        if (type == AmmoType.Explosive || explodeOnHit) Explode(p);
        if (type == AmmoType.Chain && first) Fx.Sparks(p, 6);
    }

    /// <summary>Statistics (a hit on the enemy, how far) and the computer's aim correction.</summary>
    void ReportHit(Vector2 p, int hitTeam)
    {
        if (info == null) return;
        if (!info.impactReported)
        {
            info.impactReported = true;
            OnFirstImpact?.Invoke(team, p);
        }
        if (!info.hitEnemy && hitTeam >= 0 && hitTeam != team)
        {
            info.hitEnemy = true;
            if (info.human) Stats.RecordHit(Mathf.Abs(p.x - info.origin.x));
        }
    }

    public void Explode(Vector2 p)
    {
        if (done) return;
        const float radius = 2.8f;
        Fx.Explosion(p, radius);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.explosionSfx, 1f, 0.05f);
        foreach (var col in Physics2D.OverlapCircleAll(p, radius))
        {
            var body = col.attachedRigidbody;
            if (body == null || body == rb) continue;
            Vector2 d = body.position - p;
            float k = 1f - Mathf.Clamp01(d.magnitude / radius);
            if (body.bodyType == RigidbodyType2D.Dynamic)
                body.AddForce(d.normalized * 30f * k + Vector2.up * 6f * k, ForceMode2D.Impulse);
            var b = col.GetComponentInParent<Block>();
            if (b != null && Block.DamageEnabled && !b.Broken)
            {
                if (130f * k > 8f) Fx.DamageNumber((Vector2)b.transform.position + Vector2.up * 0.5f, Mathf.Min(130f * k, b.Health), false);
                b.TakeDamage(130f * k);
            }
            var king = col.GetComponentInParent<KingUnit>();
            if (king != null && Block.DamageEnabled) king.TakeDamage(60f * k);
        }
        Finish();
    }

    /// <summary>GRAPE SHOT: six small balls in a spread.</summary>
    void DoGrape()
    {
        Vector2 v = rb.Vel();
        for (int i = 0; i < 6; i++)
        {
            float a = (i - 2.5f) * 7f + Random.Range(-2f, 2f);
            Vector2 nv = Quaternion.Euler(0f, 0f, a) * (v * Random.Range(0.92f, 1.06f));
            var piece = Spawn(AmmoType.Cannonball, (Vector2)transform.position + Random.insideUnitCircle * 0.2f, nv, team, false);
            var prb = piece.GetComponent<Rigidbody2D>();
            prb.mass = 0.9f;
            prb.gravityScale = rb.gravityScale;
            piece.damageBonus = damageBonus * 0.75f;
            piece.info = info;
            var sr = piece.GetComponent<SpriteRenderer>();
            float sz = sr.sprite != null ? Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y) : 1f;
            piece.transform.localScale = Vector3.one * (0.3f / Mathf.Max(0.01f, sz));
            var cc = piece.GetComponent<CircleCollider2D>();
            if (cc) cc.radius = 0.14f / piece.transform.localScale.x;
        }
        Fx.Smoke(transform.position, 0.6f);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.cannon, 0.35f, 0.25f);
        Finish();
    }

    /// <summary>ANVIL: drops like a stone.</summary>
    void Slam()
    {
        canSlam = false;
        slammed = true;
        rb.SetVel(new Vector2(rb.Vel().x * 0.1f, -30f));
        rb.angularVelocity = 0f;
        Fx.Sparks(transform.position, 6);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.cannon, 0.3f, 0.3f);
    }

    void DoSplit()
    {
        canSplit = false;
        Vector2 v = rb.Vel();
        for (int i = -1; i <= 1; i++)
        {
            Vector2 nv = Quaternion.Euler(0f, 0f, i * 12f) * (v * 1.05f);
            var piece = Spawn(AmmoType.Cannonball, (Vector2)transform.position + (Vector2)(Quaternion.Euler(0, 0, 90) * v.normalized) * i * 0.3f, nv, team, false);
            piece.GetComponent<Rigidbody2D>().mass = 1f;
            piece.GetComponent<Rigidbody2D>().gravityScale = rb.gravityScale;
            piece.damageBonus = damageBonus;
            piece.info = info;
            if (GameAssets.I != null && GameAssets.I.splitPiece != null)
            {
                var sr = piece.GetComponent<SpriteRenderer>();
                sr.sprite = GameAssets.I.splitPiece;
                float sz = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                piece.transform.localScale = Vector3.one * (0.35f / Mathf.Max(0.01f, sz));
                piece.GetComponent<CircleCollider2D>().radius = 0.16f / piece.transform.localScale.x;
            }
        }
        Fx.Sparks(transform.position, 8);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.cannon, 0.4f, 0.2f);
        Finish();
    }

    void Finish()
    {
        if (done) return;
        done = true;
        Destroy(gameObject);
    }
}
