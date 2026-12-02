using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

/// <summary>
/// Castle Battle – the RESOURCES panel on the castle building screen.
/// Tabs (Wood / Stone / Metal / Special), 12 piece slots with counts, the big counter badge (pieces left) and READY.
///
/// Hook it to your building code:
///   onPieceSelected(category, index)  -> start dragging / previewing that piece on the grid
///   UseSelected()                     -> call when the player places the piece (counts go down)
///   ReturnPiece(category, index)      -> call when the player removes a placed piece (counts go up)
///   onReady                           -> start the battle
/// </summary>
public class ResourcePanel : MonoBehaviour
{
    [System.Serializable]
    public class Category
    {
        public string name;
        [TextArea] public string description;
        public Sprite[] icons;
        public string[] pieceNames;
        public int[] counts;
    }

    [System.Serializable] public class PieceEvent : UnityEvent<int, int> { }

    [Header("Data")]
    public Category[] categories;
    [Tooltip("Total pieces the player may still place (the big round badge).")]
    public int piecesLeft = 11;

    [Header("UI (filled in by the builder)")]
    public Image[] tabs;
    public Sprite[] tabActive, tabInactive;
    public Image[] slots;
    public Image[] slotIcons;
    public GameObject[] slotBadges;
    public Text[] slotCounts;
    public Sprite slotNormal, slotSelected, slotLocked;
    public Text counterText, infoTitle, infoText;

    [Header("Events")]
    public PieceEvent onPieceSelected = new PieceEvent();
    public UnityEvent onReady = new UnityEvent();

    /// <summary>The castle being built right now (set by BuildManager.BeginBuild). The tool buttons act on it.</summary>
    [System.NonSerialized] public BuildManager builder;

    public int CurrentCategory { get; private set; }
    public int SelectedSlot { get; private set; } = -1;
    public Sprite SelectedIcon => SelectedSlot >= 0 ? categories[CurrentCategory].icons[SelectedSlot] : null;

    int[][] startCounts;

    void Awake()
    {
        if (categories == null) return;
        startCounts = new int[categories.Length][];
        for (int i = 0; i < categories.Length; i++)
            startCounts[i] = categories[i].counts != null ? (int[])categories[i].counts.Clone() : new int[0];
    }

    void Start()
    {
        SelectTab(0);
    }

    /// <summary>Refill every piece count (e.g. for the second player) and set how many pieces may be placed.</summary>
    public void ResetAll(int pieces)
    {
        if (startCounts != null)
            for (int i = 0; i < categories.Length && i < startCounts.Length; i++)
                categories[i].counts = (int[])startCounts[i].Clone();
        piecesLeft = pieces;
        Rotation = 0;
        SelectTab(0);
    }

    /// <summary>Same, but with your own number of each piece ([tab][slot]) from the ARMY SETUP screen.</summary>
    public void ResetAll(int pieces, int[][] counts)
    {
        if (counts == null) { ResetAll(pieces); return; }
        for (int i = 0; i < categories.Length; i++)
        {
            int n = categories[i].icons != null ? categories[i].icons.Length : 0;
            var c = new int[n];
            for (int j = 0; j < n; j++) c[j] = i < counts.Length && counts[i] != null && j < counts[i].Length ? counts[i][j] : 0;
            categories[i].counts = c;
        }
        piecesLeft = pieces;
        Rotation = 0;
        SelectTab(0);
    }

    /// <summary>Shop supplies: n more of every piece in a tab (pieces that exist in it).</summary>
    public void AddToCategory(int c, int n)
    {
        if (categories == null || c < 0 || c >= categories.Length) return;
        var cat = categories[c];
        int len = cat.icons != null ? cat.icons.Length : 0;
        if (cat.counts == null || cat.counts.Length < len) { var nc = new int[len]; if (cat.counts != null) System.Array.Copy(cat.counts, nc, cat.counts.Length); cat.counts = nc; }
        for (int i = 0; i < len; i++) if (cat.icons[i] != null) cat.counts[i] += n;
    }

    /// <summary>Redraws the counts and the pieces-left badge.</summary>
    public void RefreshAll() { Refresh(); }

    // ---------------- rotating the selected piece ----------------
    /// <summary>0..3 = how many quarter turns (clockwise) the next piece is rotated.</summary>
    public int Rotation { get; private set; }

    /// <summary>The ROTATE button (and the R key / mouse wheel) call this.</summary>
    public void Rotate() { Rotation = (Rotation + 1) % 4; }
    public void RotateBack() { Rotation = (Rotation + 3) % 4; }

    public void SelectTab(int c)
    {
        if (categories == null || c < 0 || c >= categories.Length) return;
        CurrentCategory = c;
        SelectedSlot = -1;
        for (int i = 0; i < tabs.Length; i++)
            if (tabs[i]) tabs[i].sprite = i == c ? tabActive[i] : tabInactive[i];
        Refresh();
    }

    public void SelectSlot(int i)
    {
        var cat = categories[CurrentCategory];
        if (i < 0 || i >= cat.icons.Length || Count(cat, i) <= 0 || piecesLeft <= 0) return;
        if (i != SelectedSlot) Rotation = 0;            // a new piece starts the right way up
        SelectedSlot = i;
        Refresh();
        onPieceSelected?.Invoke(CurrentCategory, i);
    }

    /// <summary>Call when the selected piece is placed on the grid. Returns false if nothing is left.</summary>
    public bool UseSelected()
    {
        if (SelectedSlot < 0 || piecesLeft <= 0) return false;
        var cat = categories[CurrentCategory];
        if (Count(cat, SelectedSlot) <= 0) return false;
        cat.counts[SelectedSlot]--;
        piecesLeft--;
        if (cat.counts[SelectedSlot] <= 0) SelectedSlot = -1;
        Refresh();
        return true;
    }

    public void ReturnPiece(int category, int index)
    {
        var cat = categories[category];
        if (index < 0 || index >= cat.counts.Length) return;
        cat.counts[index]++;
        piecesLeft++;
        Refresh();
    }

    public void Ready() { onReady?.Invoke(); }

    // ---------------- tool buttons ----------------
    public void Undo() { if (builder) builder.UndoLast(); }
    public void ClearCastle() { if (builder) builder.ClearAll(); }
    public void SaveCastle() { if (builder) builder.SaveBlueprint(); }
    public void LoadCastle() { if (builder) builder.LoadBlueprint(); }
    /// <summary>FLIP: mirrors the castle being built (left becomes right).</summary>
    public void FlipCastle() { if (builder) builder.MirrorCastle(); }

    /// <summary>Keyboard: select the next (dir 1) or previous (dir -1) piece that is still available in this tab.</summary>
    public void SelectNext(int dir)
    {
        var cat = categories[CurrentCategory];
        int n = cat.icons != null ? cat.icons.Length : 0;
        if (n == 0) return;
        int start = SelectedSlot < 0 ? (dir > 0 ? -1 : 0) : SelectedSlot;
        for (int k = 1; k <= n; k++)
        {
            int i = ((start + dir * k) % n + n) % n;
            if (Count(cat, i) > 0 && cat.icons[i] != null) { SelectSlot(i); return; }
        }
    }

    /// <summary>Uses up one specific piece (loading a saved castle). False if none are left.</summary>
    public bool UseSpecific(int category, int index)
    {
        if (category < 0 || category >= categories.Length || piecesLeft <= 0) return false;
        var cat = categories[category];
        if (Count(cat, index) <= 0) return false;
        cat.counts[index]--;
        piecesLeft--;
        if (category == CurrentCategory && SelectedSlot == index && cat.counts[index] <= 0) SelectedSlot = -1;
        Refresh();
        return true;
    }

    static int Count(Category c, int i) => c.counts != null && i < c.counts.Length ? c.counts[i] : 0;

    void Refresh()
    {
        var cat = categories[CurrentCategory];
        for (int i = 0; i < slots.Length; i++)
        {
            bool has = cat.icons != null && i < cat.icons.Length && cat.icons[i] != null;
            int n = has ? Count(cat, i) : 0;
            if (slotIcons[i])
            {
                slotIcons[i].enabled = has;
                if (has) { slotIcons[i].sprite = cat.icons[i]; slotIcons[i].SetNativeSize(); }
                slotIcons[i].color = n > 0 ? Color.white : new Color(1, 1, 1, 0.35f);
            }
            if (slots[i]) slots[i].sprite = !has || n <= 0 ? slotLocked : (i == SelectedSlot ? slotSelected : slotNormal);
            if (slots[i]) slots[i].gameObject.SetActive(has);          // no piece in this slot (e.g. the 12th Special)
            if (slotBadges[i]) slotBadges[i].SetActive(has);
            if (slotCounts[i]) slotCounts[i].text = n.ToString();
        }
        if (counterText) counterText.text = piecesLeft.ToString();
        if (infoTitle) infoTitle.text = SelectedSlot >= 0 ? cat.pieceNames[SelectedSlot] : cat.name.ToUpper();
        if (infoText) infoText.text = cat.description;
    }
}
