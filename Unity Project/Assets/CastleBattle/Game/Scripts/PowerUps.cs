using System.Collections.Generic;
using UnityEngine;

public enum PowerUpType { None, MegaBall, TripleShot, ExplosiveShot, RoyalShield, ExtraAmmo }

/// <summary>
/// Power-up bubbles float in the middle of the battlefield. Hit one with a cannon shot and its
/// power-up is yours on your NEXT turn:
///   MEGA BALL       your next shot is huge, heavy and hits much harder
///   TRIPLE SHOT     your next shot fires three cannonballs at once
///   EXPLOSIVE SHOT  your next shot explodes when it hits, whatever ammo you use
///   ROYAL SHIELD    your King takes no damage during the enemy's next turn
///   EXTRA AMMO      +1 of every special ammo
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager I;

    [Header("Bubbles")]
    public int startBubbles = 3;
    public int maxBubbles = 4;
    [Range(0f, 1f)] public float respawnChance = 0.6f;
    public float bubbleSize = 1.3f;

    Rect area;
    /// <summary>Where bubbles may drift (the open space between the cannons).</summary>
    public static Rect Area => I != null ? I.area : new Rect(-5f, 3f, 10f, 4f);
    readonly List<PowerUpBubble> bubbles = new List<PowerUpBubble>();
    readonly PowerUpType[] pending = { PowerUpType.None, PowerUpType.None };
    readonly bool[] shieldOn = { false, false };

    void Awake() { I = this; }

    public static string Name(PowerUpType t)
    {
        switch (t)
        {
            case PowerUpType.MegaBall: return "MEGA BALL";
            case PowerUpType.TripleShot: return "TRIPLE SHOT";
            case PowerUpType.ExplosiveShot: return "EXPLOSIVE SHOT";
            case PowerUpType.RoyalShield: return "ROYAL SHIELD";
            case PowerUpType.ExtraAmmo: return "EXTRA AMMO";
            default: return "";
        }
    }

    public static Sprite Icon(PowerUpType t)
    {
        var ga = GameAssets.I;
        int i = (int)t - 1;
        return ga != null && ga.powerUpIcons != null && i >= 0 && i < ga.powerUpIcons.Length ? ga.powerUpIcons[i] : null;
    }

    /// <summary>The space between the castles where bubbles may float.</summary>
    public void Setup(float minX, float maxX, float minY, float maxY)
    {
        area = Rect.MinMaxRect(minX, minY, maxX, maxY);
        for (int i = 0; i < startBubbles; i++) Spawn();
    }

    /// <summary>Called after every shot has settled: maybe float in a new bubble.</summary>
    public void AfterTurn()
    {
        bubbles.RemoveAll(b => b == null);
        if (bubbles.Count < maxBubbles && Random.value < respawnChance) Spawn();
    }

    void Spawn()
    {
        if (area.width <= 0.5f) return;
        Vector2 pos = Vector2.zero;
        bool found = false;
        for (int tries = 0; tries < 20 && !found; tries++)
        {
            pos = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
            found = true;
            foreach (var b in bubbles)
                if (b != null && Vector2.Distance(b.transform.position, pos) < bubbleSize * 2.2f) { found = false; break; }
        }
        if (!found) return;
        var type = (PowerUpType)Random.Range(1, 6);
        bubbles.Add(PowerUpBubble.Create(type, pos, bubbleSize));
    }

    /// <summary>A shot popped a bubble.</summary>
    public void Collect(int team, PowerUpType type, Vector2 where)
    {
        pending[team] = type;
        if (GameManager.I != null && GameManager.I.IsHumanTeam(team)) Achievements.OnBubblePopped();
        Fx.Sparks(where, 10);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.powerUpSfx, 1f, 0.05f);
        if (GameManager.I != null)
            GameManager.I.Announce((team == 0 ? "RED" : "BLUE") + " KING WON " + Name(type) + "!");
    }

    public PowerUpType Pending(int team) => pending[team];

    /// <summary>Start of a team's turn: their old shield ends and a power-up they won is switched on.</summary>
    public PowerUpType BeginTurn(int team, CannonController cannon, KingUnit king)
    {
        if (shieldOn[team]) { shieldOn[team] = false; if (king) king.SetShield(false); }
        var t = pending[team];
        pending[team] = PowerUpType.None;
        switch (t)
        {
            case PowerUpType.ExtraAmmo:
                for (int i = 1; i < cannon.ammo.Length; i++) cannon.ammo[i]++;
                break;
            case PowerUpType.RoyalShield:
                shieldOn[team] = true;
                if (king) king.SetShield(true);
                break;
            case PowerUpType.MegaBall:
            case PowerUpType.TripleShot:
            case PowerUpType.ExplosiveShot:
                cannon.SetShotPowerUp(t);
                break;
        }
        return t;
    }
}

/// <summary>One floating power-up bubble. Pops when a cannon shot touches it.</summary>
public class PowerUpBubble : MonoBehaviour
{
    public PowerUpType type;
    public Vector2 Home { get; private set; }
    float phase;
    bool popped;
    Transform icon;

    [Tooltip("How fast the bubble drifts around (world units per second).")]
    public float driftSpeed = 1.1f;
    Vector2 target, vel;
    float retarget;

    public static PowerUpBubble Create(PowerUpType type, Vector2 pos, float size)
    {
        var go = new GameObject("PowerUp_" + type);
        go.transform.position = pos;
        var b = go.AddComponent<PowerUpBubble>();
        b.type = type;
        b.Home = pos;
        b.phase = Random.value * 10f;

        var ga = GameAssets.I;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ga != null ? ga.bubble : null;
        sr.sortingOrder = 41;
        float baseSize = sr.sprite != null ? Mathf.Max(sr.sprite.bounds.size.x, 0.01f) : 1f;
        go.transform.localScale = Vector3.one * (size / baseSize);

        var ic = new GameObject("Icon");
        ic.transform.SetParent(go.transform, false);
        var isr = ic.AddComponent<SpriteRenderer>();
        isr.sprite = PowerUpManager.Icon(type);
        isr.sortingOrder = 40;
        if (isr.sprite != null)
            ic.transform.localScale = Vector3.one * (0.62f * baseSize / Mathf.Max(isr.sprite.bounds.size.x, 0.01f));
        b.icon = ic.transform;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = baseSize * 0.5f;
        return b;
    }

    Vector3 baseScale;

    void Start()
    {
        baseScale = transform.localScale;
        driftSpeed *= Random.Range(0.7f, 1.3f);
        PickTarget();
    }

    /// <summary>A new random spot to wander towards, somewhere in the open middle of the battlefield.</summary>
    void PickTarget()
    {
        var a = PowerUpManager.Area;
        target = new Vector2(Random.Range(a.xMin, a.xMax), Random.Range(a.yMin, a.yMax));
        retarget = Random.Range(2.5f, 5.5f);
    }

    void Update()
    {
        float t = Time.time + phase;
        // wander: steer smoothly towards a random spot, pick a new one every few seconds
        retarget -= Time.deltaTime;
        if (retarget <= 0f || Vector2.Distance(Home, target) < 0.3f) PickTarget();
        Vector2 want = (target - Home).normalized * driftSpeed;
        vel = Vector2.Lerp(vel, want, Time.deltaTime * 1.5f);
        Home += vel * Time.deltaTime;
        var a = PowerUpManager.Area;
        Home = new Vector2(Mathf.Clamp(Home.x, a.xMin, a.xMax), Mathf.Clamp(Home.y, a.yMin, a.yMax));
        transform.position = Home + new Vector2(Mathf.Sin(t * 0.7f) * 0.15f, Mathf.Sin(t * 1.3f) * 0.2f);
        transform.localScale = baseScale * (1f + Mathf.Sin(t * 2.1f) * 0.05f);
        if (icon) icon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 10f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (popped) return;
        var p = other.GetComponentInParent<Projectile>();
        if (p == null) return;
        popped = true;
        if (GameAssets.I != null && GameAssets.I.splash != null)
            Fx.Show(GameAssets.I.splash, transform.position, 1.2f, 0.4f, 0f);
        if (PowerUpManager.I != null) PowerUpManager.I.Collect(p.team, type, transform.position);
        Destroy(gameObject);
    }
}
