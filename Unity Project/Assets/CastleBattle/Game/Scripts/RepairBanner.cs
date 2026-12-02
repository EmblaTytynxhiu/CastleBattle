using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// REPAIR BANNER (Special tab). At the start of each of its team's turns it mends nearby pieces a little.
/// Only works when DEFENSIVE SPECIALS is on in Settings.
/// </summary>
public class RepairBanner : MonoBehaviour
{
    public static readonly List<RepairBanner> All = new List<RepairBanner>();

    public float radius = 2.6f;
    [Tooltip("Part of each piece's health mended per turn.")]
    public float healPercent = 0.15f;

    Block block;

    void Awake() { block = GetComponent<Block>(); }
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    /// <summary>Start of a team's turn: every banner of that team mends the pieces around it. Returns how many.</summary>
    public static int TickAll(int team)
    {
        if (!GameSettings.DefensiveSpecials) return 0;
        int healed = 0;
        foreach (var b in All.ToArray())
            if (b != null && b.block != null && b.block.team == team && b.block.Health > 0f) healed += b.Tick();
        return healed;
    }

    int Tick()
    {
        int n = 0;
        var seen = new HashSet<Block>();
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, radius))
        {
            var b = col.GetComponentInParent<Block>();
            if (b == null || b.team != block.team || !seen.Add(b)) continue;
            if (b.Heal(Mathf.Max(8f, b.maxHealth * healPercent)))
            {
                n++;
                if (GameAssets.I != null && GameAssets.I.spark != null)
                {
                    var fx = Fx.Show(GameAssets.I.spark, (Vector2)b.transform.position, 0.45f, 0.8f, 0.5f, Vector2.up * 0.8f, 0f, 62);
                    if (fx) fx.GetComponent<SpriteRenderer>().color = new Color(0.4f, 1f, 0.45f);
                }
            }
        }
        return n;
    }
}
