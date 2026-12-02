using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Castle Battle – the ARMY SETUP screen shown after picking a grid in 1 V 1 or SKIRMISH.
///
///   PIECES YOU CAN PLACE IN THE SQUARE   [ - ]  30  [ + ]
///   [ WOOD ] [ STONE ] [ METAL ] [ SPECIAL ]
///   12 piece slots, each with  [ - ]  count  [ + ]
///   [ RESET ]        army: 120 pieces        [ START BATTLE ]
///
/// The numbers are stored in MatchSettings (and remembered in PlayerPrefs) and used by the game:
/// the RESOURCES panel gets these counts and the computer builds with the same army.
/// "Tools > Castle Battle > 2. Build Main Menu" builds and wires this screen.
/// </summary>
public class ArmySetupPanel : MonoBehaviour
{
    [Header("Filled in by the builder")]
    public Text title;
    public Text maxValue;
    public Text maxHint;
    public Text summary;
    public Button maxMinus, maxPlus;
    public Image[] tabs = new Image[4];
    public Sprite[] tabActive = new Sprite[4], tabInactive = new Sprite[4];
    public Image[] slots = new Image[12];
    public Image[] slotIcons = new Image[12];
    public Text[] slotCounts = new Text[12];
    [Tooltip("Each slot with its - count + buttons; hidden when the tab has no piece in that slot.")]
    public GameObject[] slotGroups = new GameObject[12];
    public Sprite slotNormal, slotEmpty;
    public Sprite[] woodIcons, stoneIcons, metalIcons, specialIcons;

    GridSize grid = GridSize.Grid12x10;
    int tab;

    void Awake()
    {
        // hold - / + to keep counting
        Hold(maxMinus, -1);
        Hold(maxPlus, 1);
    }

    void Hold(Button b, int dir)
    {
        if (b == null) return;
        var h = b.GetComponent<HoldRepeat>();
        if (h == null) h = b.gameObject.AddComponent<HoldRepeat>();
        h.button = b;
        float acc = 0f;
        h.onTap = () => { acc = 0f; ChangeMax(dir); };
        h.onHold = dt =>
        {
            acc += dt * 12f;
            while (acc >= 1f) { acc -= 1f; ChangeMax(dir); }
        };
    }

    // ------------------------------------------------------------------ called by the menu

    public void Open(GridSize g, string heading)
    {
        grid = g;
        MatchSettings.LoadArmy(g);
        if (title) title.text = heading;
        SelectTab(0);
    }

    public void Save() { MatchSettings.SaveArmy(grid); }

    // ------------------------------------------------------------------ buttons

    public void SelectTab(int t)
    {
        tab = Mathf.Clamp(t, 0, 3);
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i] && tabActive.Length > i && tabInactive.Length > i)
                tabs[i].sprite = i == tab ? tabActive[i] : tabInactive[i];
        Refresh();
    }

    public void Increase(int slot) { ChangeCount(slot, 1); }
    public void Decrease(int slot) { ChangeCount(slot, -1); }

    void ChangeCount(int slot, int d)
    {
        if (MatchSettings.Counts == null || slot < 0 || slot >= 12) return;
        var c = MatchSettings.Counts[tab];
        c[slot] = Mathf.Clamp(c[slot] + d, 0, MatchSettings.MaxPerPiece);
        Refresh();
    }

    void ChangeMax(int d)
    {
        MatchSettings.MaxPieces = Mathf.Clamp(MatchSettings.MaxPieces + d, 1, MatchSettings.MaxPiecesCap(grid));
        Refresh();
    }

    /// <summary>Every count in the open tab to 0 (handy for "stone only" battles).</summary>
    public void ClearTab()
    {
        if (MatchSettings.Counts == null) return;
        for (int i = 0; i < 12; i++) MatchSettings.Counts[tab][i] = 0;
        Refresh();
    }

    public void ResetDefaults()
    {
        MatchSettings.ResetArmy(grid);
        Refresh();
    }

    // ------------------------------------------------------------------ display

    Sprite[] Icons(int t) => t == 0 ? woodIcons : t == 1 ? stoneIcons : t == 2 ? metalIcons : specialIcons;

    void Refresh()
    {
        if (MatchSettings.Counts == null) MatchSettings.LoadArmy(grid);
        var icons = Icons(tab);
        var counts = MatchSettings.Counts[tab];
        for (int i = 0; i < 12; i++)
        {
            bool has = icons != null && i < icons.Length && icons[i] != null;
            int n = counts[i];
            if (slotGroups != null && i < slotGroups.Length && slotGroups[i]) slotGroups[i].SetActive(has);
            if (slotIcons[i])
            {
                slotIcons[i].enabled = has;
                if (has) slotIcons[i].sprite = icons[i];
                slotIcons[i].color = n > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }
            if (slots[i]) slots[i].sprite = n > 0 || slotEmpty == null ? slotNormal : slotEmpty;
            if (slotCounts[i]) slotCounts[i].text = n.ToString();
        }

        int total = 0;
        for (int t = 0; t < 4; t++)
        {
            var ic = Icons(t);
            for (int i = 0; i < 12; i++)
                if (ic != null && i < ic.Length && ic[i] != null) total += MatchSettings.Counts[t][i];
        }
        if (maxValue) maxValue.text = MatchSettings.MaxPieces.ToString();
        if (maxHint)
        {
            var d = GameManager.Dimensions(grid);
            maxHint.text = MatchSettings.GridName(grid) + " square  ·  normal: " + MatchSettings.DefaultMaxPieces(grid) +
                           "  ·  most: " + (d.x * d.y);
        }
        if (summary)
        {
            summary.text = "Army: " + total + " pieces";
            summary.color = total >= MatchSettings.MaxPieces ? new Color32(58, 36, 20, 255) : new Color32(170, 40, 30, 255);
        }
    }
}
