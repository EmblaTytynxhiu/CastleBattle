using System.Collections;
using UnityEngine;

/// <summary>
/// CATAPULT TURRET (Special tab). The first time an enemy shot hits it, it fires one cannonball back
/// at the enemy King. Only works when DEFENSIVE SPECIALS is on in Settings (otherwise it is a plain block).
/// </summary>
public class DefenseTurret : MonoBehaviour
{
    public Transform barrel;
    [Tooltip("How far off its aim can be (0.08 = up to 8 % too short or too long).")]
    public float inaccuracy = 0.08f;

    /// <summary>A fire-back is about to happen until this time (the turn waits for it).</summary>
    public static float BusyUntil { get; private set; }

    Block block;
    bool fired;

    void Awake() { block = GetComponent<Block>(); }

    void OnCollisionEnter2D(Collision2D c)
    {
        if (fired || !Block.DamageEnabled || !GameSettings.DefensiveSpecials || block == null) return;
        var p = c.collider.GetComponentInParent<Projectile>();
        if (p == null || p.team == block.team) return;
        fired = true;
        BusyUntil = Mathf.Max(BusyUntil, Time.time + 0.8f);
        StartCoroutine(FireBack());
    }

    IEnumerator FireBack()
    {
        {
            yield return new WaitForSeconds(0.5f);
            if (this == null || GameManager.I == null || block == null || block.Health <= 0f) yield break;
            var enemy = block.team == 0 ? GameManager.I.blue : GameManager.I.red;
            if (enemy == null) yield break;
            Vector2 from = (Vector2)transform.position + Vector2.up * 0.6f;
            Vector2 to = enemy.KingTarget;
            bool faceLeft = to.x < from.x;
            Vector2 v = AIPlayer.Solve(from, to, faceLeft, 26f);
            v *= 1f + Random.Range(-inaccuracy, inaccuracy);
            if (barrel != null)
                barrel.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg + (faceLeft ? 180f : 0f));
            Projectile.Spawn(AmmoType.Cannonball, from, v, block.team, false);
            Fx.Smoke(from, 1f);
            Fx.Sparks(from, 6);
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.cannon, 0.8f, 0.1f);
            if (GameManager.I != null) GameManager.I.Announce((block.team == 0 ? "RED" : "BLUE") + " TURRET FIRES BACK!", 1.8f);
            var sr = barrel != null ? barrel.GetComponent<SpriteRenderer>() : null;
            if (sr) sr.color = new Color(0.6f, 0.6f, 0.6f);              // used up
        }
    }
}

