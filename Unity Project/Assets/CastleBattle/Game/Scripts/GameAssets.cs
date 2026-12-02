using UnityEngine;

/// <summary>
/// Every sprite, prefab and sound the game code needs, in one place.
/// Created and filled automatically by "Tools > Castle Battle > 7. Create Game Prefabs + Assets".
/// </summary>
[CreateAssetMenu(menuName = "Castle Battle/Game Assets")]
public class GameAssets : ScriptableObject
{
    public static GameAssets I;

    [Header("Pieces")]
    public PieceCatalog redCatalog;
    public PieceCatalog blueCatalog;
    public GameObject kingRed, kingBlue;

    [Header("Grids (8x8, 12x12, 12x10, 16x16)")]
    public Sprite[] grids = new Sprite[4];

    [Header("Ammo (Cannonball, StoneBall, Fire, Explosive, Chain, Split, Boulder, Bouncy)")]
    public Sprite[] ammo = new Sprite[8];
    public Sprite splitPiece;

    [Header("Effects")]
    public Sprite dust, smoke, spark, explosion, shockwave, splash, hitStar;
    public Sprite[] fire;
    public Sprite debrisWood, debrisStone, debrisMetal, debrisGlass, debrisIce;

    [Header("Power-ups (Mega, Triple, Explosive, Shield, Ammo)")]
    public Sprite bubble;
    public Sprite[] powerUpIcons = new Sprite[5];

    [Header("Sounds")]
    public AudioClip cannon, explosionSfx, hitWood, hitStone, hitMetal, breakWood, breakStone, breakGlass,
                     splashSfx, fireSfx, place, kingHit, victory, defeat, music, powerUpSfx;
    public AudioClip boulderSfx, bounceSfx, crowdCheer, drumroll, killCam, catapultSfx, trebuchetSfx;

    [Header("Music: building, and the battle of each castle theme (Meadow, Desert, Snow Kingdom, Dark Castle)")]
    public AudioClip buildMusic;
    public AudioClip[] themeMusic = new AudioClip[4];

    [Header("Siege weapons (index 0 = Red, 1 = Blue)")]
    public Sprite[] catapultFrame = new Sprite[2], catapultArm = new Sprite[2];
    public Sprite[] trebuchetFrame = new Sprite[2], trebuchetArm = new Sprite[2];
    [Tooltip("Pictures for the weapon cards: Red cannon, catapult, trebuchet, then Blue.")]
    public Sprite[] weaponPictures = new Sprite[6];

    [Header("Tiny moving silhouettes behind the battle (Sil_Bird_1, Sil_Bird_2, ...)")]
    public Sprite[] silhouettes;

    [Header("Castle themes: battlefield pictures (Meadow, Desert, Snow Kingdom, Dark Castle)")]
    public Sprite[] themeBackgrounds = new Sprite[4];

    public Sprite Debris(PieceMaterial m)
    {
        switch (m)
        {
            case PieceMaterial.Stone: return debrisStone;
            case PieceMaterial.Metal: return debrisMetal;
            case PieceMaterial.Glass: return debrisGlass;
            case PieceMaterial.Ice: return debrisIce;
            default: return debrisWood;
        }
    }

    public AudioClip HitSound(PieceMaterial m)
    {
        switch (m)
        {
            case PieceMaterial.Stone: return hitStone;
            case PieceMaterial.Metal: return hitMetal;
            case PieceMaterial.Glass:
            case PieceMaterial.Ice: return breakGlass != null ? breakGlass : hitMetal;
            default: return hitWood;
        }
    }

    public AudioClip BreakSound(PieceMaterial m)
    {
        switch (m)
        {
            case PieceMaterial.Stone:
            case PieceMaterial.Metal: return breakStone;
            case PieceMaterial.Glass:
            case PieceMaterial.Ice: return breakGlass;
            default: return breakWood;
        }
    }
}
