using System.Collections;
using UnityEngine;

/// <summary>The siege weapon a player picks before the battle.</summary>
public enum SiegeWeapon { Cannon, Catapult, Trebuchet }

/// <summary>
/// A team's cannon (or catapult / trebuchet, see SetWeapon). It stands on the ground in front of its castle.
///
/// The cannon always has an ANGLE (0-80 degrees) and a POWER (0-100 %). On a human turn you can set them
/// three ways, and the dotted arc always shows where the shot will go:
///   1. MOUSE  - press ON / NEAR YOUR CANNON, drag back away from the enemy like a slingshot, let go to fire
///               (right click while dragging cancels and puts the old aim back).
///   2. PANEL  - the ANGLE / POWER buttons and sliders under your castle, then press FIRE.
///   3. KEYS   - W/S or Up/Down = angle, A/D or Left/Right = power, Space = fire, 1-6 = ammo.
/// The computer player calls AimBarrel() + Fire() itself.
/// </summary>
public class CannonController : MonoBehaviour
{
    public int team;
    public bool faceLeft;
    public Transform barrel;
    public Transform muzzle;

    [Header("Power (launch speed)")]
    public float minPower = 7f;
    public float maxPower = 27f;
    public float maxDrag = 4.5f;
    [Tooltip("How close to the cannon (world units) you must press to start a mouse drag.")]
    public float grabRadius = 3f;
    [Tooltip("The mouse must move this far before a drag changes the aim (stops tiny accidental shots).")]
    public float dragDeadZone = 0.5f;

    [Header("Aim limits")]
    public float minAngle = 0f;
    public float maxAngle = 80f;
    [Tooltip("Degrees per second when holding an angle button / key.")]
    public float angleSpeed = 35f;
    [Tooltip("Power % per second when holding a power button / key.")]
    public float powerSpeed = 45f;

    [Tooltip("The barrel turns smoothly toward the aim.")]
    public bool barrelSmoothing = true;
    float barrelTarget, angleHold, powerHold, angleVel, powerVel;

    [Header("Current aim (changes while you play)")]
    [Range(0f, 80f)] public float angle = 35f;
    [Range(0f, 100f)] public float powerPercent = 60f;

    [Header("Ammo (Cannonball, StoneBall, Fire, Explosive, Chain, Split, Boulder, Bouncy)")]
    public AmmoType selectedAmmo = AmmoType.Cannonball;
    public int[] ammo = { 99, 4, 2, 2, 2, 2, 1, 2 };

    [Header("Siege weapon (set by SetWeapon)")]
    public SiegeWeapon weapon = SiegeWeapon.Cannon;
    [Tooltip("Gravity on the shots (catapult shots float, < 1).")]
    public float shotGravity = 1f;
    public float shotDamage = 1f, shotMass = 1f;
    bool swingArm;                       // catapult / trebuchet: the arm swings over when firing
    float cockedAngle;                   // where the arm rests while aiming (local degrees)
    bool swinging;
    Sprite cannonCarriage, cannonBarrel;
    Vector3 cannonBarrelPos, cannonMuzzlePos;

    public bool HasFired { get; private set; }
    /// <summary>The ammo of the last shot fired.</summary>
    public AmmoType LastShotAmmo { get; private set; }
    public bool IsMyTurn { get; private set; }
    public bool IsHumanTurn => IsMyTurn && human;
    /// <summary>Where a shot leaves: the cannon's mouth, or the arm's tip at the release angle.</summary>
    public Vector2 MuzzlePos
    {
        get
        {
            if (muzzle == null) return transform.position;
            if (barrel == null) return muzzle.position;
            if (!swingArm)                // where the mouth WILL be at the aim (the barrel may still be turning)
            {
                if (muzzle.parent != barrel || barrel.parent == null) return muzzle.position;
                Vector3 local = barrel.localPosition + Quaternion.Euler(0f, 0f, angle) * Vector3.Scale(muzzle.localPosition, barrel.localScale);
                return barrel.parent.TransformPoint(local);
            }
            Vector3 localTip = barrel.localPosition + Quaternion.Euler(0f, 0f, angle) * Vector3.Scale(muzzle.localPosition, barrel.localScale);
            return muzzle.parent == barrel && barrel.parent ? barrel.parent.TransformPoint(localTip) : muzzle.position;
        }
    }

    /// <summary>Launch speed for the current power %.</summary>
    public float LaunchSpeed => Mathf.Lerp(minPower, maxPower, powerPercent / 100f);

    /// <summary>World-space direction of the current angle (mirrored for the cannon that faces left).</summary>
    public Vector2 AimDirection
    {
        get
        {
            float r = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r) * (faceLeft ? -1f : 1f), Mathf.Sin(r));
        }
    }

    public Vector2 AimVelocity => AimDirection * LaunchSpeed;

    /// <summary>Power-up that changes this turn's shot (Mega / Triple / Explosive).</summary>
    public PowerUpType ShotPowerUp { get; private set; }
    SpriteRenderer powerUpBadge;

    bool human, dragging, dragAimed;
    Vector2 pressWorld;
    float dragStartAngle, dragStartPower;

    /// <summary>True while the player is dragging the mouse slingshot (the panel ignores its buttons then).</summary>
    public bool IsDragging => dragging;
    TrajectoryDots dots;
    Camera cam;
    float recoil;
    Vector3 barrelBase;

    void Awake()
    {
        // new ammo types: make room for them (the scene may still hold the older, shorter list)
        int kinds = Projectile.TypeCount;
        if (ammo == null || ammo.Length < kinds)
        {
            int[] defaults = { 99, 4, 2, 2, 2, 2, 1, 2, 2, 1, 1 };
            var bigger = new int[kinds];
            for (int i = 0; i < kinds; i++) bigger[i] = ammo != null && i < ammo.Length ? ammo[i] : (i < defaults.Length ? defaults[i] : 1);
            ammo = bigger;
        }
        dots = gameObject.AddComponent<TrajectoryDots>();
        if (barrel) barrelBase = barrel.localPosition;
        var car = transform.Find("Carriage");
        if (car && car.GetComponent<SpriteRenderer>()) cannonCarriage = car.GetComponent<SpriteRenderer>().sprite;
        if (barrel && barrel.GetComponent<SpriteRenderer>()) cannonBarrel = barrel.GetComponent<SpriteRenderer>().sprite;
        if (barrel) cannonBarrelPos = barrel.localPosition;
        if (muzzle) cannonMuzzlePos = muzzle.localPosition;
    }

    // ------------------------------------------------------------------ siege weapons

    public static string WeaponName(SiegeWeapon w) => w == SiegeWeapon.Catapult ? "CATAPULT" : w == SiegeWeapon.Trebuchet ? "TREBUCHET" : "CANNON";

    /// <summary>
    /// Turns this into a CANNON (flat and fast), CATAPULT (a floaty lob) or TREBUCHET (huge high, heavy throws).
    /// frame / arm are the team's pictures (null for the cannon). Call PlaceOnGround afterwards.
    /// </summary>
    public void SetWeapon(SiegeWeapon w, Sprite frame, Sprite arm)
    {
        weapon = w;
        var car = transform.Find("Carriage");
        var csr = car ? car.GetComponent<SpriteRenderer>() : null;
        var bsr = barrel ? barrel.GetComponent<SpriteRenderer>() : null;
        switch (w)
        {
            case SiegeWeapon.Catapult:
                minAngle = 25f; maxAngle = 80f; minPower = 6f; maxPower = 21f;
                shotGravity = 0.7f; shotDamage = 1.15f; shotMass = 1.3f;
                if (csr && frame) csr.sprite = frame;
                if (bsr && arm) bsr.sprite = arm;
                if (barrel) barrel.localPosition = new Vector3(-0.45f, -0.17f, 0f);     // the axle on the frame
                if (muzzle) muzzle.localPosition = new Vector3(1.64f, 0f, 0f);          // the bucket
                cockedAngle = 188f;
                break;
            case SiegeWeapon.Trebuchet:
                minAngle = 40f; maxAngle = 85f; minPower = 9f; maxPower = 25.5f;
                shotGravity = 0.95f; shotDamage = 1.5f; shotMass = 1.8f;
                if (csr && frame) csr.sprite = frame;
                if (bsr && arm) bsr.sprite = arm;
                if (barrel) barrel.localPosition = new Vector3(0f, 0.77f, 0f);          // the axle at the top
                if (muzzle) muzzle.localPosition = new Vector3(1.91f, 0f, 0f);          // the sling
                cockedAngle = 238f;
                break;
            default:
                minAngle = 0f; maxAngle = 80f; minPower = 7f; maxPower = 27f;
                shotGravity = 1f; shotDamage = 1f; shotMass = 1f;
                if (csr && cannonCarriage) csr.sprite = cannonCarriage;
                if (bsr && cannonBarrel) bsr.sprite = cannonBarrel;
                if (barrel) barrel.localPosition = cannonBarrelPos;
                if (muzzle) muzzle.localPosition = cannonMuzzlePos;
                break;
        }
        swingArm = w != SiegeWeapon.Cannon;
        if (bsr) bsr.sortingOrder = swingArm ? 10 : 8;      // the arm in front of its frame
        if (barrel) barrelBase = barrel.localPosition;
        angle = Mathf.Clamp(Mathf.Max(angle, minAngle + 10f), minAngle, maxAngle);
        AimBarrel(AimDirection);
        if (dots) dots.SetStyle(w);
        RefreshLoaded();
    }


    void Start()
    {
        AimBarrel(AimDirection);
    }

    // ------------------------------------------------------------------ turn

    public void BeginTurn(bool isHuman)
    {
        IsMyTurn = true;
        human = isHuman;
        HasFired = false;
        dragging = false;
        dragAimed = false;
        if (!HasAmmo(selectedAmmo)) selectedAmmo = AmmoType.Cannonball;
        AimBarrel(AimDirection);
    }

    public void SetShotPowerUp(PowerUpType t)
    {
        ShotPowerUp = t;
        if (powerUpBadge == null)
        {
            var go = new GameObject("PowerUpBadge");
            go.transform.SetParent(transform, false);
            powerUpBadge = go.AddComponent<SpriteRenderer>();
            powerUpBadge.sortingOrder = 60;
        }
        var icon = PowerUpManager.Icon(t);
        powerUpBadge.sprite = icon;
        powerUpBadge.enabled = icon != null && t != PowerUpType.None;
        if (icon != null)
        {
            float sz = Mathf.Max(0.01f, icon.bounds.size.y);
            powerUpBadge.transform.localScale = Vector3.one * (0.9f / sz);
            powerUpBadge.transform.position = transform.position + Vector3.up * 2.2f;
        }
    }

    public bool HasAmmo(AmmoType t) => t == AmmoType.Cannonball || ((int)t < ammo.Length && ammo[(int)t] > 0);

    public void SelectAmmo(int i)
    {
        if (i < 0 || i >= ammo.Length) return;
        if (HasAmmo((AmmoType)i)) selectedAmmo = (AmmoType)i;
    }

    // ------------------------------------------------------------------ aim controls (used by the panel, keys and mouse)

    public void SetAngle(float a)
    {
        angle = Mathf.Clamp(a, minAngle, maxAngle);
        AimBarrel(AimDirection);
    }

    public void SetPower(float percent)
    {
        powerPercent = Mathf.Clamp(percent, 0f, 100f);
    }

    public void AdjustAngle(float delta) { SetAngle(angle + delta); }
    public void AdjustPower(float delta) { SetPower(powerPercent + delta); }

    /// <summary>Fires with the current angle and power (the panel's FIRE button and the Space key).</summary>
    public bool RequireTutorialStoneBall { get; set; }

    internal const AmmoType TutorialAmmo = AmmoType.StoneBall;

    public void FireCurrent()
    {
        if (!IsHumanTurn || Time.timeScale == 0f || dragging) return;
        dragging = false;
        dots.Hide();
        Fire(AimVelocity);
    }

    // ------------------------------------------------------------------ update

    void Update()
    {
        if (swingArm && !swinging && loaded != null && loadedType != selectedAmmo) RefreshLoaded();
        if (barrel && recoil > 0f && !swingArm)
        {
            recoil = Mathf.Max(0f, recoil - Time.deltaTime * 2f);
            barrel.localPosition = barrelBase - barrel.localRotation * Vector3.right * recoil * 0.4f;
        }

        if (!IsMyTurn || !human)
        {
            if (dots) dots.Hide();
            return;
        }
        if (Time.timeScale == 0f) return;
        if (cam == null) cam = Camera.main;

        // ammo keys
        for (int i = 1; i <= ammo.Length && i <= 9; i++) if (GameInput.NumberDown(i)) SelectAmmo(i - 1);
        int cyc = GameInput.AmmoCycle;                 // controller: L1 / R1
        if (cyc != 0)
            for (int k = 1; k <= ammo.Length; k++)
            {
                int idx = (((int)selectedAmmo + cyc * k) % ammo.Length + ammo.Length) % ammo.Length;
                if (HasAmmo((AmmoType)idx)) { selectedAmmo = (AmmoType)idx; break; }
            }

        bool keyboard = GameSettings.Keyboard;          // CONTROLS in Settings: MOUSE, KEYBOARD or BOTH
        bool mouse = GameSettings.Mouse;

        // keyboard aim
        if (keyboard)
        {
            // smooth aiming: a tap moves a tiny bit, holding speeds up gently, SHIFT / L2 = slow and precise
            float aKey = GameInput.AngleAxis, pKey = GameInput.PowerAxis;
            bool fine = GameInput.FineAim;
            angleHold = aKey != 0f ? angleHold + Time.deltaTime : 0f;
            powerHold = pKey != 0f ? powerHold + Time.deltaTime : 0f;
            float aVel = aKey * angleSpeed * Ramp(angleHold) * (fine ? 0.25f : 1f);
            float pVel = pKey * powerSpeed * Ramp(powerHold) * (fine ? 0.25f : 1f);
            // ease in and out so the aim glides instead of jerking
            angleVel = Mathf.Lerp(angleVel, aVel, 1f - Mathf.Exp(-14f * Time.deltaTime));
            powerVel = Mathf.Lerp(powerVel, pVel, 1f - Mathf.Exp(-14f * Time.deltaTime));
            if (aKey == 0f && Mathf.Abs(angleVel) < 0.5f) angleVel = 0f;
            if (pKey == 0f && Mathf.Abs(powerVel) < 0.5f) powerVel = 0f;
            if (angleVel != 0f) AdjustAngle(angleVel * Time.deltaTime);
            if (powerVel != 0f) AdjustPower(powerVel * Time.deltaTime);
        }

        // the panel's - / + buttons or sliders are being used: the mouse slingshot stays out of the way
        bool panelBusy = AimPanel.PointerBusy || AimPanel.IsPointerOverPanel(GameInput.MouseScreen);

        // mouse slingshot aim: only when you grab your own cannon
        if (mouse && !dragging && GameInput.LeftDown && !GameInput.OverUI && !panelBusy)
        {
            Vector2 mw = GameInput.MouseWorld(cam);
            Vector2 grab = (Vector2)transform.position + Vector2.up * 0.8f;
            if (Vector2.Distance(mw, grab) <= grabRadius)
            {
                dragging = true;
                dragAimed = false;
                pressWorld = mw;
                dragStartAngle = angle;
                dragStartPower = powerPercent;
            }
        }
        if (dragging)
        {
            Vector2 drag = pressWorld - GameInput.MouseWorld(cam);
            float d = Mathf.Min(drag.magnitude, maxDrag);
            if (!dragAimed && drag.magnitude > dragDeadZone) dragAimed = true;
            if (dragAimed)
            {
                float f = faceLeft ? -1f : 1f;
                float k = 1f - Mathf.Exp(-22f * Time.deltaTime);       // a light glide takes the shake out of the hand
                SetAngle(Mathf.Lerp(angle, Mathf.Clamp(Mathf.Atan2(drag.y, drag.x * f) * Mathf.Rad2Deg, minAngle, maxAngle), k));
                SetPower(Mathf.Lerp(powerPercent, d / maxDrag * 100f, k));
            }
            if (GameInput.RightDown)                    // cancel: put the panel's aim back
            {
                dragging = false;
                SetAngle(dragStartAngle);
                SetPower(dragStartPower);
            }
            else if (GameInput.LeftUp)
            {
                dragging = false;
                if (dragAimed)
                {
                    if (drag.magnitude > dragDeadZone)
                    {
                        SetAngle(Mathf.Atan2(drag.y, drag.x * (faceLeft ? -1f : 1f)) * Mathf.Rad2Deg);
                        SetPower(d / maxDrag * 100f);
                        Fire(AimVelocity);
                        return;
                    }
                    SetAngle(dragStartAngle);
                    SetPower(dragStartPower);
                }
            }
        }

        // keyboard fire
        if (keyboard && (GameInput.FireDown || GameInput.KeyDown(KeyCode.Return)) && !dragging) { Fire(AimVelocity); return; }

        // always show where the current aim will land
        dots.Show(MuzzlePos, AimVelocity * Projectile.SpeedFactor(selectedAmmo), shotGravity * Projectile.GravityFactor(selectedAmmo), RequireTutorialStoneBall);
    }

    /// <summary>Points the barrel along a world direction (the cannon root is mirrored when facing left).</summary>
    public void AimBarrel(Vector2 dir)
    {
        if (!barrel || swinging) return;
        if (swingArm) { barrel.localRotation = Quaternion.Euler(0f, 0f, cockedAngle); return; }   // the arm waits, cocked
        barrelTarget = Mathf.Atan2(dir.y, dir.x * (faceLeft ? -1f : 1f)) * Mathf.Rad2Deg;
        if (!barrelSmoothing) barrel.localRotation = Quaternion.Euler(0f, 0f, barrelTarget);
    }

    /// <summary>Holding a key: starts slow (fine taps), reaches full speed after about a second, then a bit faster.</summary>
    static float Ramp(float held)
    {
        float t = Mathf.Clamp01(held / 1f);
        return Mathf.Lerp(0.35f, 1.5f, t * t * (3f - 2f * t));
    }

    void LateUpdate()
    {
        // the cannon barrel turns smoothly to the aim instead of snapping
        if (!barrel || swingArm || swinging || !barrelSmoothing) return;
        float cur = barrel.localEulerAngles.z;
        float next = Mathf.LerpAngle(cur, barrelTarget, 1f - Mathf.Exp(-18f * Time.deltaTime));
        barrel.localRotation = Quaternion.Euler(0f, 0f, next);
    }

    public void Fire(Vector2 velocity)
    {
        if (human && RequireTutorialStoneBall && selectedAmmo != TutorialAmmo) return;
        if (!IsMyTurn) return;

        // keep the panel numbers in step with the shot (useful for the computer's turn too)
        float f = faceLeft ? -1f : 1f;
        angle = Mathf.Clamp(Mathf.Atan2(velocity.y, velocity.x * f) * Mathf.Rad2Deg, minAngle, maxAngle);
        powerPercent = Mathf.Clamp01(Mathf.InverseLerp(minPower, maxPower, velocity.magnitude)) * 100f;
        AimBarrel(velocity);
        if (barrel && !swingArm) barrel.localRotation = Quaternion.Euler(0f, 0f, barrelTarget);   // fire exactly where aimed

        if (!HasAmmo(selectedAmmo)) selectedAmmo = AmmoType.Cannonball;
        var type = selectedAmmo;
        if (type != AmmoType.Cannonball) ammo[(int)type]--;
        if (human) Stats.RecordShot(type);
        LastShotAmmo = type;
        velocity *= Projectile.SpeedFactor(type);
        dots.Hide();
        IsMyTurn = false;                      // no more aiming; HasFired comes when the shot really leaves
        if (!HasAmmo(selectedAmmo)) selectedAmmo = AmmoType.Cannonball;

        if (swingArm) StartCoroutine(SwingThrow(type, velocity));
        else
        {
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.cannon, 1f, 0.06f);
            recoil = 1f;
            Fx.Smoke(MuzzlePos, 1.4f);
            Fx.Sparks(MuzzlePos, 5);
            Launch(type, MuzzlePos, velocity);
        }
    }

    /// <summary>The shot (and a power-up's extra balls) leave from 'from'.</summary>
    void Launch(AmmoType type, Vector2 from, Vector2 velocity)
    {
        var info = new ShotInfo { team = team, human = human, origin = from };
        var shot = Projectile.Spawn(type, from, velocity, team, human);
        shot.info = info;
        shot.SetWeaponStats(shotGravity, shotDamage, shotMass);
        switch (ShotPowerUp)
        {
            case PowerUpType.MegaBall: shot.MakeMega(); break;
            case PowerUpType.ExplosiveShot: shot.explodeOnHit = true; break;
            case PowerUpType.TripleShot:
                for (int k = -1; k <= 1; k += 2)
                {
                    var extra = Projectile.Spawn(type == AmmoType.Split ? AmmoType.Cannonball : type,
                                                 from, (Vector2)(Quaternion.Euler(0f, 0f, k * 6f) * velocity) * (1f - 0.04f * k), team, false);
                    if (extra != null) { extra.name += "_Triple"; extra.info = info; extra.SetWeaponStats(shotGravity, shotDamage, shotMass); }
                }
                break;
        }
        SetShotPowerUp(PowerUpType.None);
        HasFired = true;
    }

    /// <summary>
    /// CATAPULT / TREBUCHET: the arm whips over with the shot sitting in its bucket (or sling), and the shot
    /// lets go exactly where the arm points at the aim angle, so it leaves smoothly from the bucket.
    /// </summary>
    IEnumerator SwingThrow(AmmoType type, Vector2 velocity)
    {
        swinging = true;
        bool treb = weapon == SiegeWeapon.Trebuchet;
        if (GameAssets.I != null) AudioManager.Play(treb ? GameAssets.I.trebuchetSfx : GameAssets.I.catapultSfx, 1f, 0.05f);
        if (loaded) loaded.enabled = true;
        float from = cockedAngle, release = angle;
        float wind = treb ? 0.42f : 0.24f;              // the trebuchet is heavier and slower
        // a little pull back first (the arm is cocked), then accelerate over the top
        for (float t = 0f; t < 1f; t += Time.deltaTime / (treb ? 0.18f : 0.08f))
        {
            barrel.localRotation = Quaternion.Euler(0f, 0f, from + 4f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / wind)
        {
            float k = t * t * t;                         // speeds up like a real throwing arm
            barrel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from, release, k));
            yield return null;
        }
        barrel.localRotation = Quaternion.Euler(0f, 0f, release);
        // let go: the shot leaves from the bucket
        Vector2 at = MuzzlePos;
        if (loaded) loaded.enabled = false;
        Fx.Dust((Vector2)transform.position, treb ? 1.6f : 1.1f);
        if (treb) CameraController.Shake(0.15f, 0.3f);
        Launch(type, at, velocity);
        // follow-through, a bounce, then back down
        float over = release - (treb ? 38f : 26f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            barrel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(release, over, 1f - (1f - t) * (1f - t)));
            yield return null;
        }
        yield return new WaitForSeconds(0.45f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / (treb ? 1.1f : 0.75f))
        {
            float e = t * t * (3f - 2f * t);
            barrel.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(over, from, e));
            yield return null;
        }
        barrel.localRotation = Quaternion.Euler(0f, 0f, from);
        swinging = false;
        RefreshLoaded();
    }

    /// <summary>The ball waiting in the catapult's bucket / the trebuchet's sling shows the chosen ammo.</summary>
    SpriteRenderer loaded;
    AmmoType loadedType = (AmmoType)(-1);

    void RefreshLoaded()
    {
        if (!swingArm || muzzle == null) { if (loaded) loaded.enabled = false; return; }
        if (loaded == null)
        {
            var go = new GameObject("LoadedShot");
            go.transform.SetParent(muzzle, false);
            loaded = go.AddComponent<SpriteRenderer>();
            loaded.sortingOrder = 11;
        }
        if (swinging) return;
        loaded.enabled = true;
        if (loadedType == selectedAmmo && loaded.sprite != null) return;
        loadedType = selectedAmmo;
        
        Sprite s = Projectile.Icon(selectedAmmo);
        loaded.sprite = s;
        if (s != null)
        {
            float sz = Mathf.Max(s.bounds.size.x, s.bounds.size.y);
            float world = Projectile.VisualSize(selectedAmmo);
            float parent = Mathf.Abs(muzzle.lossyScale.x);
            loaded.transform.localScale = Vector3.one * (world / Mathf.Max(0.01f, sz) / Mathf.Max(0.01f, parent));
        }
    }

    // ------------------------------------------------------------------ placement

    /// <summary>
    /// Stands the cannon on the ground at world x: the bottom of its wheels touches the ground surface.
    /// Uses a raycast so it works even if you move or resize the Ground object.
    /// </summary>
    public void PlaceOnGround(float x, float fallbackGroundY = 0f)
    {
        float groundY = fallbackGroundY;
        var hits = Physics2D.RaycastAll(new Vector2(x, 50f), Vector2.down, 200f);
        foreach (var h in hits)
        {
            if (h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<Block>() != null) continue;      // ignore castle pieces
            if (h.collider.GetComponentInParent<KingUnit>() != null) continue;
            groundY = h.point.y;
            break;
        }

        // how far below the cannon's pivot its wheels reach (the Carriage sprite, or every sprite if there is none)
        float bottomOffset = 0f;
        var carriage = transform.Find("Carriage");
        var renderers = carriage != null ? carriage.GetComponentsInChildren<SpriteRenderer>()
                                         : GetComponentsInChildren<SpriteRenderer>();
        float bottom = float.MaxValue;
        foreach (var r in renderers)
        {
            if (r.sprite == null || r.name.StartsWith("AimDot")) continue;
            bottom = Mathf.Min(bottom, r.bounds.min.y);
        }
        if (bottom != float.MaxValue) bottomOffset = transform.position.y - bottom;

        transform.position = new Vector3(x, groundY + bottomOffset, transform.position.z);
    }
}

/// <summary>
/// The dotted arc that shows where a shot will go. Each siege weapon has its own look:
///   CANNON     short, tight white dots (a flat, fast shot)
///   CATAPULT   soft amber dots, spaced out (a floaty lob)
///   TREBUCHET  big red-orange rings, far apart (a huge, heavy throw)
/// </summary>
public class TrajectoryDots : MonoBehaviour
{
    [Tooltip("How many dots the aiming arc shows (fewer = shorter arc).")]
    public int count = 7;
    public float step = 0.075f;
    const int MaxDots = 10;
    SpriteRenderer[] dots;
    static Sprite dotSprite, ringSprite;
    Color color = Color.white;
    float bigSize = 0.32f, smallSize = 0.12f;

    void Awake()
    {
        if (dotSprite == null) dotSprite = MakeSprite(false);
        if (ringSprite == null) ringSprite = MakeSprite(true);
        dots = new SpriteRenderer[MaxDots];
        for (int i = 0; i < MaxDots; i++)
        {
            var go = new GameObject("AimDot" + i);
            go.transform.SetParent(transform, false);
            dots[i] = go.AddComponent<SpriteRenderer>();
            dots[i].sprite = dotSprite;
            dots[i].sortingOrder = 70;
            dots[i].enabled = false;
        }
    }

    static Sprite MakeSprite(bool ring)
    {
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f));
                float a = Mathf.Clamp01(15f - d);
                bool rim = d > 11.5f;
                Color c = rim ? new Color(0.15f, 0.1f, 0.08f, a) : new Color(1f, 1f, 1f, a);
                if (ring && d < 7.5f) c = new Color(0.15f, 0.1f, 0.08f, Mathf.Clamp01(d - 6.5f) * a);   // hollow middle
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
    }

    public void SetStyle(SiegeWeapon w)
    {
        Sprite s = dotSprite;
        switch (w)
        {
            case SiegeWeapon.Catapult:
                count = 8; step = 0.12f; color = new Color(1f, 0.84f, 0.42f); bigSize = 0.28f; smallSize = 0.14f; break;
            case SiegeWeapon.Trebuchet:
                count = 7; step = 0.17f; color = new Color(1f, 0.55f, 0.38f); bigSize = 0.40f; smallSize = 0.2f; s = ringSprite; break;
            default:
                count = 7; step = 0.075f; color = Color.white; bigSize = 0.32f; smallSize = 0.12f; break;
        }
        count = Mathf.Clamp(count, 1, MaxDots);
        if (dots == null) return;
        foreach (var d in dots) { d.sprite = s; d.color = color; }
    }

    public void Show(Vector2 start, Vector2 velocity, float gravityScale = 1f, bool showFullArc = false)
    {
        Vector2 g = Physics2D.gravity * gravityScale;
        int visibleCount = showFullArc ? MaxDots : count;
        float spacing = step;
        if (showFullArc && g.y < 0f && start.y > 0f)
            spacing = (velocity.y + Mathf.Sqrt(velocity.y * velocity.y - 2f * g.y * start.y)) / (-g.y * visibleCount);
        float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
        for (int i = 0; i < dots.Length; i++)
        {
            if (i >= visibleCount) { dots[i].enabled = false; continue; }
            float t = (i + 1) * spacing;
            Vector2 p = start + velocity * t + 0.5f * g * t * t;
            dots[i].transform.position = p;
            float s = Mathf.Lerp(bigSize, smallSize, i / (float)Mathf.Max(1, visibleCount)) * (i == 0 ? pulse : 1f);
            dots[i].transform.localScale = Vector3.one * s / Mathf.Abs(transform.lossyScale.y);
            dots[i].enabled = p.y > -1f;          // don't draw dots under the ground
        }
    }

    public void Hide()
    {
        if (dots == null) return;
        foreach (var d in dots) d.enabled = false;
    }
}
