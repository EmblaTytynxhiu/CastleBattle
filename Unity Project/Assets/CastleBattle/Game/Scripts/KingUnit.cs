using UnityEngine;

/// <summary>
/// The King in the castle. He loses when his health runs out, when he is knocked over (tilted too far)
/// or when he falls off the map. Uses KingAnimator for Idle / Cheer / Fall.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class KingUnit : MonoBehaviour
{
    public int team;                    // 0 = Red, 1 = Blue
    public float maxHealth = 100f;
    public float knockOverAngle = 65f;

    public float Health { get; private set; }

    [Tooltip("Story: health never drops below this (0 = off).")]
    public float minHealth = 0f;
    [Tooltip("Story: being knocked over doesn't count as a defeat while this is on.")]
    public bool cannotFall;
    public bool IsDefeated { get; private set; }
    /// <summary>Boss levels (10, 20, 30): the Warlord King has much more health.</summary>
    public bool IsWarlord { get; private set; }
    KingHealthBar healthBar;
    /// <summary>ROYAL SHIELD power-up: no damage while this is on (he can still be knocked over).</summary>
    public bool Shielded { get; private set; }
    SpriteRenderer shieldBubble;

    Rigidbody2D rb;
    KingAnimator anim;
    float lastHurtSound;

    /// <summary>Every King's health is multiplied by this (2 = twice as tough as before).</summary>
    public static float HealthBoost = 2f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<KingAnimator>();
        maxHealth *= HealthBoost;
        Health = maxHealth;
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (!Block.DamageEnabled || IsDefeated) return;
        float impulse = 0f;
        for (int i = 0; i < c.contactCount; i++) impulse += c.GetContact(i).normalImpulse;
        float dmg = impulse * 5f * (c.collider.GetComponentInParent<Projectile>() != null ? 1.5f : 1f);
        if (dmg >= 5f) TakeDamage(dmg);
    }

    /// <summary>True if he is knocked over (tilted past knockOverAngle) or has fallen off the map.</summary>
    public bool IsKnockedOver
    {
        get
        {
            float tilt = Mathf.Abs(Mathf.DeltaAngle(0f, transform.eulerAngles.z));
            return tilt > knockOverAngle || transform.position.y < -4f;
        }
    }

    /// <summary>He fell off his own castle before the fighting started: he loses.</summary>
    public void ForceDefeat() { IsDefeated = true; }

    public void SetShield(bool on)
    {
        Shielded = on;
        if (on && shieldBubble == null && GameAssets.I != null && GameAssets.I.bubble != null)
        {
            var go = new GameObject("RoyalShield");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            shieldBubble = go.AddComponent<SpriteRenderer>();
            shieldBubble.sprite = GameAssets.I.bubble;
            shieldBubble.color = new Color(1f, 0.85f, 0.35f, 0.75f);
            shieldBubble.sortingOrder = 7;
            float sz = Mathf.Max(0.01f, shieldBubble.sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (2.4f / sz) / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
        }
        if (shieldBubble) shieldBubble.gameObject.SetActive(on);
    }

    public void TakeDamage(float amount)
    {
        if (IsDefeated) return;
        if (Shielded)
        {
            Fx.Sparks((Vector2)transform.position + Vector2.up, 4);
            return;
        }
        Fx.DamageNumber((Vector2)transform.position + Vector2.up * 2.3f, Mathf.Min(amount, Mathf.Max(0f, Health)), true);
        Health -= amount;
        if (minHealth > 0f && Health < minHealth) Health = minHealth;
        if (Time.time - lastHurtSound > 0.3f && GameAssets.I != null)
        {
            lastHurtSound = Time.time;
            AudioManager.Play(GameAssets.I.kingHit, 0.9f);
            Fx.Show(GameAssets.I.hitStar, (Vector2)transform.position + Vector2.up * 2f, 0.5f, 0.6f, 1.2f, Vector2.up);
        }
        if (Health <= 0f) Defeat();
    }

    /// <summary>He is beaten: the knockout shot plays in slow motion (HIT EFFECTS in Settings).</summary>
    void Defeat()
    {
        if (IsDefeated) return;
        IsDefeated = true;
        if (Block.DamageEnabled)
        {
            // the crowd goes wild
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.crowdCheer, 0.8f, 0.04f);
            CameraController.SlowMotion(0.3f, 0.7f);
            CameraController.Shake(0.35f, 0.4f);
        }
    }

    /// <summary>Gives back health (never above the maximum).</summary>
    public void Heal(float amount)
    {
        if (IsDefeated || amount <= 0f) return;
        Health = Mathf.Min(maxHealth, Health + amount);
    }

    /// <summary>Story: puts a knocked-over King back on his feet (so he doesn't lose the moment protection ends).</summary>
    public void StandUp()
    {
        if (IsDefeated) return;
        if (rb) { rb.SetVel(Vector2.zero); rb.angularVelocity = 0f; }
        transform.rotation = Quaternion.identity;
        if (transform.position.y < -3f) transform.position = new Vector3(transform.position.x, 1f, 0f);
    }

    /// <summary>ROYAL SHOP (Extra Life): back from defeat with part of his health, standing at 'spot'.</summary>
    public void Revive(float healthPart, Vector2 spot)
    {
        IsDefeated = false;
        Health = Mathf.Max(1f, maxHealth * Mathf.Clamp01(healthPart));
        if (rb) { rb.SetVel(Vector2.zero); rb.angularVelocity = 0f; }
        transform.rotation = Quaternion.identity;
        transform.position = new Vector3(spot.x, spot.y, transform.position.z);
        var anim = GetComponent<KingAnimator>();
        if (anim != null) anim.enabled = true;
        if (GameAssets.I != null) Fx.Show(GameAssets.I.hitStar, (Vector2)transform.position + Vector2.up * 2f, 0.8f, 1f, 1.6f, Vector2.up);
    }

    /// <summary>ROYAL SHOP (Royal Armour): more health.</summary>
    public void ScaleHealth(float m)
    {
        if (m <= 1f) return;
        maxHealth *= m;
        Health = maxHealth;
    }

    /// <summary>The battle starts: show the health bar above him.</summary>
    public void ShowHealthBar()
    {
        if (healthBar == null) healthBar = KingHealthBar.Create(this, IsWarlord);
    }

    /// <summary>
    /// BOSS LEVEL: turns this King into the Warlord King: three times the health, a dark red
    /// aura and a wider health bar. (His cannon gets stronger in GameManager.)
    /// </summary>
    public void MakeWarlord()
    {
        IsWarlord = true;
        maxHealth *= 3f;
        Health = maxHealth;
        name = "Warlord_King";
        foreach (var r in GetComponentsInChildren<SpriteRenderer>()) r.color = new Color(1f, 0.86f, 0.78f);
        if (GameAssets.I != null && GameAssets.I.bubble != null)
        {
            var go = new GameObject("WarlordAura");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            var aura = go.AddComponent<SpriteRenderer>();
            aura.sprite = GameAssets.I.bubble;
            aura.color = new Color(0.85f, 0.15f, 0.1f, 0.35f);
            aura.sortingOrder = 4;
            float sz = Mathf.Max(0.01f, aura.sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (2.6f / sz) / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
            go.AddComponent<WarlordPulse>();
        }
    }

    void Update()
    {
        if (IsDefeated || !Block.DamageEnabled || cannotFall) return;
        float tilt = Mathf.Abs(Mathf.DeltaAngle(0f, transform.eulerAngles.z));
        if (tilt > knockOverAngle || transform.position.y < -4f) Defeat();
    }

    void Freeze()
    {
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.SetVel(Vector2.zero);
        rb.angularVelocity = 0f;
        transform.rotation = Quaternion.identity;
        if (transform.position.y < 0f) transform.position = new Vector3(transform.position.x, 0f, 0f);
    }

    /// <summary>Puts his feet on whatever is under him (a piece or the ground), so he never hangs in the air.</summary>
    void StandOnSurface()
    {
        Vector2 from = (Vector2)transform.position + Vector2.up * 1.2f;
        float best = 0f;
        foreach (var h in Physics2D.RaycastAll(from, Vector2.down, 60f))
        {
            if (h.collider.isTrigger || h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<Projectile>() != null) continue;
            best = h.point.y;
            break;
        }
        transform.position = new Vector3(transform.position.x, Mathf.Max(0f, best), transform.position.z);
    }

    public void PlayLoss()
    {
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;   // nothing bumps him mid-fall
        Freeze();
        StandOnSurface();
        if (shieldBubble) shieldBubble.gameObject.SetActive(false);
        if (anim) anim.PlayFall();
        StartCoroutine(LandDust());
    }

    System.Collections.IEnumerator LandDust()
    {
        float t = anim != null && anim.fall != null && anim.fall.Length > 0 ? (anim.fall.Length - 2) / Mathf.Max(1f, anim.fallFps) : 0.5f;
        yield return new WaitForSeconds(Mathf.Max(0.2f, t));
        Vector2 p = transform.position;
        Fx.Dust(p + Vector2.right * (anim != null && anim.faceLeft ? 0.9f : -0.9f), 1.3f);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.kingHit, 0.6f);
    }

    public void PlayWin()
    {
        Freeze();
        if (anim) anim.PlayCheer();
    }

    public void SetFacing(bool left)
    {
        if (anim) anim.faceLeft = left;
    }
}

/// <summary>Makes the Warlord King's aura throb slowly.</summary>
public class WarlordPulse : MonoBehaviour
{
    Vector3 baseScale;
    SpriteRenderer sr;
    void Start() { baseScale = transform.localScale; sr = GetComponent<SpriteRenderer>(); }
    void Update()
    {
        float k = 1f + Mathf.Sin(Time.time * 3f) * 0.06f;
        transform.localScale = baseScale * k;
        if (sr) { var c = sr.color; c.a = 0.28f + Mathf.Sin(Time.time * 3f) * 0.08f; sr.color = c; }
    }
}
