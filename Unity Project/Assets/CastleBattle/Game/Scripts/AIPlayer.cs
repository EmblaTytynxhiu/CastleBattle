using System.Collections;
using UnityEngine;

/// <summary>
/// The computer opponent. Builds a castle around its King and aims at your King.
///   EASY    a flimsy wooden castle, wild shots, and sometimes it misses on purpose.
///   NORMAL  a sensible stone castle; gets a little better every turn.
///   HARD    a fortress (metal King box, thick front wall, turret, banner); aims accurately from the start,
///           learns from where each shot landed, lobs shots over walls and picks the right ammo.
/// </summary>
public class AIPlayer : MonoBehaviour
{
    [Range(0f, 0.4f)] public float startError = 0.14f;
    public float minError = 0.03f;
    public float improvePerTurn = 0.025f;
    public float thinkTime = 1.2f;
    [Range(0f, 1f)] public float specialAmmoChance = 0.55f;
    [Range(0f, 1f)] public float missOnPurposeChance = 0.08f;
    [Tooltip("How much it learns from where its last shot landed (0 = not at all, 1 = fully).")]
    [Range(0f, 1f)] public float learning = 0.5f;

    [Tooltip("TUTORIAL: always lands its shots in front of your castle.")]
    public bool gentle;

    public float Strength { get; private set; } = 0.5f;
    public bool IsEasy => Strength < 0.34f;
    public bool IsHard => Strength > 0.67f;

    float error = -1f;
    float speedCorrection = 1f;
    bool lobNext;
    int myTeam = 1;
    Vector2 lastMuzzle, lastTarget;
    bool waitingImpact;

    void OnEnable() { Projectile.OnFirstImpact += OnImpact; }
    void OnDisable() { Projectile.OnFirstImpact -= OnImpact; }

    /// <summary>0 = easy (wild shots, rarely special ammo) .. 1 = hard (accurate, smart ammo).</summary>
    public void SetStrength(float t)
    {
        t = Mathf.Clamp01(t);
        Strength = t;
        startError = Mathf.Lerp(0.30f, 0.025f, t);
        minError = Mathf.Lerp(0.14f, 0.006f, t);
        improvePerTurn = Mathf.Lerp(0.008f, 0.04f, t);
        specialAmmoChance = Mathf.Lerp(0.2f, 0.8f, t);
        missOnPurposeChance = t < 0.34f ? 0.35f : t < 0.67f ? 0.08f : 0f;
        learning = Mathf.Lerp(0.15f, 1f, t);
        thinkTime = Mathf.Lerp(1.5f, 1.0f, t);
        error = -1f;
        speedCorrection = 1f;
    }

    /// <summary>Where our last shot first hit something: adjust the power for the next one.</summary>
    void OnImpact(int team, Vector2 p)
    {
        if (team != myTeam || !waitingImpact) return;
        waitingImpact = false;
        float want = Mathf.Abs(lastTarget.x - lastMuzzle.x);
        float got = Mathf.Abs(p.x - lastMuzzle.x);
        if (got < 0.5f) return;
        bool blocked = p.y > lastTarget.y + 1f && got < want - 0.5f;     // hit a wall in front of the King
        if (blocked) { lobNext = !IsEasy; return; }
        // range grows with speed squared
        float k = Mathf.Sqrt(want / got);
        speedCorrection = Mathf.Clamp(speedCorrection * Mathf.Lerp(1f, k, learning), 0.85f, 1.2f);
    }

    // ------------------------------------------------------------ building
    // Catalog order (each tab): 0 Block1x1, 1 Block2x1, 2 Block3x1, 3 Block1x2, 4 Block2x2,
    // 5 Tri1x1, 6 Tri2x2, 7 Roof2x1, 8 Arch2x1, 9 Circle, 10 Battlement1x1, 11 Battlement2x1
    const int WOOD = 0, STONE = 1, METAL = 2;

    BuildManager target;
    int used, limit;
    int[][] stock;          // how many of each piece the computer may still use (null = unlimited)

    bool Has(int cat, int idx) => stock == null || (cat < stock.Length && stock[cat] != null && idx < stock[cat].Length && stock[cat][idx] > 0);

    bool P(int cat, int idx, int x, int y)
    {
        if (used >= limit || !Has(cat, idx)) return false;
        if (target.TryPlace(cat, idx, x, y))
        {
            used++;
            if (stock != null) stock[cat][idx]--;
            return true;
        }
        return false;
    }

    /// <param name="counts">Pieces available ([tab][slot]) from the ARMY SETUP screen, or null for no limit.</param>
    public void BuildCastle(BuildManager bm, int pieces, int[][] counts = null)
    {
        target = bm; used = 0; limit = pieces; stock = counts;
        if (IsHard) BuildFortress(bm);
        else if (IsEasy) BuildFlimsy(bm);
        else BuildNormal(bm);
        FillUp(bm);
    }

    /// <summary>A piece at a distance from the FRONT edge (the side facing the enemy). w = the piece's width.</summary>
    bool F(int cat, int idx, int fromFront, int y, int w)
    {
        int x = target.faceLeft ? fromFront : target.cols - fromFront - w;
        return P(cat, idx, x, y);
    }

    /// <summary>EASY: a flimsy wooden shack, few pieces, some glass.</summary>
    void BuildFlimsy(BuildManager bm)
    {
        int c = bm.cols, k = c / 2;
        limit = Mathf.Max(5, Mathf.RoundToInt(limit * 0.55f));
        P(WOOD, 3, k - 1, 0); P(WOOD, 3, k + 1, 0);
        if (!P(WOOD, 2, k - 1, 2)) P(WOOD, 1, k - 1, 2);
        P(3, 0, k - 1, 3);                                  // a glass block on the roof
        for (int x = 0; x < c && used < limit; x += 2)
        {
            if (Mathf.Abs(x - k) <= 2) continue;
            if (Random.value < 0.6f) P(WOOD, Random.value < 0.5f ? 0 : 3, x, 0);
            else P(3, Random.value < 0.5f ? 0 : 1, x, 0);   // glass
        }
    }

    /// <summary>HARD: a fortress. Metal King box with a stone roof, a thick front wall with a deflector,
    /// a turret and a repair banner, a water barrel against fire.</summary>
    void BuildFortress(BuildManager bm)
    {
        int c = bm.cols, r = bm.rows, k = c / 2;
        // 1. the King's armoured box (he stands at k)
        if (!P(METAL, 3, k - 1, 0)) P(STONE, 3, k - 1, 0);
        if (!P(METAL, 3, k + 1, 0)) P(STONE, 3, k + 1, 0);
        if (!P(METAL, 2, k - 1, 2)) P(STONE, 2, k - 1, 2);
        if (!P(STONE, 2, k - 1, 3)) P(STONE, 1, k - 1, 3);
        P(3, 11, k, 4);                                     // repair banner on the roof
        // 2. thick front wall: two columns of 2x2 stone, a deflector on top
        int wallH = Mathf.Clamp(r - 4, 2, 6);
        for (int y = 0; y + 1 < wallH + 1; y += 2) { if (!F(STONE, 4, 0, y, 2)) F(METAL, 4, 0, y, 2); }
        int top = ((wallH + 1) / 2) * 2;
        if (!F(3, 5, 0, top, 2)) F(STONE, 11, 0, top, 2);
        for (int y = 0; y < wallH; y += 2) F(STONE, 3, 2, y, 1);   // a second layer of pillars
        F(3, 4, 2, wallH - (wallH % 2), 1);                           // small deflector
        // 3. back tower with the turret
        for (int y = 0; y < 4 && y < r - 2; y += 2) { if (!F(STONE, 4, c - 2, y, 2)) F(STONE, 3, c - 1, y, 1); }
        if (!F(3, 7, c - 2, 4, 1)) F(3, 7, c - 1, 4, 1);
        // 4. walls between, water barrel near the wood
        for (int i = 3; i < c - 2; i++)
        {
            int x = bm.faceLeft ? i : c - 1 - i;
            if (x >= k - 1 && x <= k + 1) continue;
            if (!P(STONE, 3, x, 0)) P(STONE, 0, x, 0);
        }
        F(3, 9, 3, 2, 1);
        for (int i = 3; i + 1 < c - 2; i += 2)
        {
            int x = bm.faceLeft ? i : c - 2 - i;
            if (x + 1 >= k - 1 && x <= k + 1) continue;
            P(STONE, 11, x, 2);
        }
    }

    /// <summary>NORMAL: a sensible stone castle.</summary>
    void BuildNormal(BuildManager bm)
    {
        int c = bm.cols, r = bm.rows, k = c / 2;

        // 1. a strong box around the King
        P(STONE, 3, k - 1, 0); P(STONE, 3, k + 1, 0);
        if (!P(METAL, 2, k - 1, 2)) P(STONE, 2, k - 1, 2);
        P(STONE, 11, k - 1, 3);
        // 2. outer towers
        int towerH = Mathf.Clamp(r - 3, 2, 8);
        for (int y = 0; y + 1 < towerH; y += 2) { P(STONE, 4, 0, y); P(STONE, 4, c - 2, y); }
        int ty = (towerH / 2) * 2;
        P(STONE, 11, 0, ty); P(STONE, 11, c - 2, ty);
        // 3. walls between towers and the King box
        for (int x = 2; x < c - 2; x++)
        {
            if (x >= k - 1 && x <= k + 1) continue;
            if (!P(WOOD, 3, x, 0)) P(WOOD, 0, x, 0);
        }
        for (int x = 2; x < c - 2; x += 2)
        {
            if (x + 1 >= k - 1 && x <= k + 1) continue;
            if (!P(STONE, 1, x, 2)) P(WOOD, 1, x, 2);
        }
        // 4. defenses on top (deflectors face the enemy side)
        P(3, 4, bm.faceLeft ? 2 : c - 3, 3);
        for (int x = 2; x < c - 2; x += 2) P(STONE, 11, x, 3);
        // 5. spend what is left on extra layers
        for (int y = 4; y < r && used < limit; y++)
            for (int x = 0; x < c && used < limit; x++)
                if (Random.value < 0.35f) P(Random.value < 0.5f ? STONE : WOOD, Random.value < 0.6f ? 0 : 1, x, y);
    }

    /// <summary>A custom army may not have the pieces above: if the castle came out small, use whatever is left.</summary>
    void FillUp(BuildManager bm)
    {
        int c = bm.cols, r = bm.rows, k = c / 2;
        int goal = Mathf.Min(limit, Mathf.Max(6, limit / 2));
        for (int y = 0; y < r && used < goal; y++)
            for (int x = 0; x < c && used < goal; x++)
            {
                if (Mathf.Abs(x - k) <= 1 && y <= 2) continue;      // keep the King's spot free
                for (int cat = 0; cat < 4 && used < goal; cat++)
                    for (int i = 0; i < 12; i++)
                        if (Has(cat, i) && P(cat, i, x, y)) { cat = 4; break; }
            }
    }

    // ------------------------------------------------------------ shooting
    public IEnumerator TakeTurn(CannonController cannon, Vector2 target)
    {
        myTeam = cannon.team;
        if (error < 0f) error = startError;
        yield return new WaitForSeconds(thinkTime);

        if (gentle) target.x += cannon.faceLeft ? 6f : -6f;     // lands short, in front of your castle
        int pick = gentle ? 0 : ChooseAmmo(cannon, target);
        cannon.SelectAmmo(pick);

        bool lob = lobNext;
        lobNext = false;
        float minDeg = Mathf.Max(cannon.minAngle + 2f, lob ? 58f : 35f);
        Vector2 v = Solve(cannon.MuzzlePos, target, cannon.faceLeft, cannon.maxPower, Mathf.Min(minDeg, cannon.maxAngle - 5f),
                          cannon.shotGravity, cannon.maxAngle - 2f);
        v *= speedCorrection;
        // the cannon fires a Boulder slower: aim harder so it still arrives
        float factor = Projectile.SpeedFactor((AmmoType)pick);
        if (factor < 1f)
        {
            if (v.magnitude / factor > cannon.maxPower * 1.05f) { pick = 0; cannon.SelectAmmo(0); }
            else v /= factor;
        }
        v *= 1f + Random.Range(-error, error);
        v = Quaternion.Euler(0f, 0f, Random.Range(-error, error) * 20f) * v;
        // EASY: now and then it fires short or long on purpose
        if (!gentle && Random.value < missOnPurposeChance)
            v *= Random.value < 0.5f ? Random.Range(0.76f, 0.86f) : Random.Range(1.13f, 1.22f);

        // swing the barrel into position
        float t = 0f;
        Vector2 from = cannon.faceLeft ? Vector2.left : Vector2.right;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            cannon.AimBarrel(Vector2.Lerp(from, v.normalized, t / 0.7f).normalized);
            yield return null;
        }
        lastMuzzle = cannon.MuzzlePos;
        lastTarget = target;
        waitingImpact = true;
        cannon.Fire(v);
        error = Mathf.Max(minError, error - improvePerTurn);
    }

    /// <summary>The computer's siege weapon: EASY likes the cannon, HARD often brings a trebuchet.</summary>
    public SiegeWeapon ChooseWeapon()
    {
        float r = Random.value;
        if (IsHard) return r < 0.45f ? SiegeWeapon.Trebuchet : r < 0.75f ? SiegeWeapon.Catapult : SiegeWeapon.Cannon;
        if (IsEasy) return r < 0.6f ? SiegeWeapon.Cannon : r < 0.85f ? SiegeWeapon.Catapult : SiegeWeapon.Trebuchet;
        return (SiegeWeapon)Random.Range(0, 3);
    }

    /// <summary>EASY/NORMAL: random special ammo now and then. HARD: looks at what protects your King.</summary>
    int ChooseAmmo(CannonController cannon, Vector2 target)
    {
        if (Random.value >= specialAmmoChance) return 0;
        if (IsHard)
        {
            int wood = 0, stone = 0, total = 0;
            foreach (var col in Physics2D.OverlapCircleAll(target, 3.5f))
            {
                var b = col.GetComponentInParent<Block>();
                if (b == null || b.team == cannon.team || b.Broken) continue;
                total++;
                if (b.material == PieceMaterial.Wood) wood++;
                else if (b.material == PieceMaterial.Stone || b.material == PieceMaterial.Metal) stone++;
            }
            int[] order;
            if (total <= 1) order = new[] { 1, 6, 0 };                                   // exposed: heavy hits
            else if (wood * 2 >= total) order = WeatherManager.IsRain ? new[] { 4, 3, 1 } : new[] { 2, 4, 3 };
            else order = new[] { 6, 3, 1, 7 };                                            // stone / metal: boulder, barrel
            foreach (int o in order) if (cannon.HasAmmo((AmmoType)o)) return o;
            return 0;
        }
        int[] choices = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        int c = choices[Random.Range(0, choices.Length)];
        if (c == 5) c = 1;                         // the computer can't click to split
        return cannon.HasAmmo((AmmoType)c) ? c : 0;
    }

    /// <summary>Launch velocity that lands a shot from 'from' on 'to' (also used by the catapult turret).</summary>
    public static Vector2 Solve(Vector2 from, Vector2 to, bool faceLeft, float maxPower, float minDegrees = 35f,
                                float gravityScale = 1f, float maxDegrees = 78f)
    {
        float g = -Physics2D.gravity.y * Mathf.Max(0.05f, gravityScale);
        float dx = Mathf.Abs(to.x - from.x);
        float dy = to.y - from.y;
        float f = faceLeft ? -1f : 1f;
        for (float deg = minDegrees; deg <= maxDegrees; deg += 5f)
        {
            float a = deg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(a), tan = Mathf.Tan(a);
            float denom = 2f * cos * cos * (dx * tan - dy);
            if (denom <= 0f) continue;
            float speed = Mathf.Sqrt(g * dx * dx / denom);
            if (speed <= maxPower) return new Vector2(Mathf.Cos(a) * f, Mathf.Sin(a)) * speed;
        }
        float r = Mathf.Clamp(45f, minDegrees, maxDegrees) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(r) * f, Mathf.Sin(r)) * maxPower;
    }
}
