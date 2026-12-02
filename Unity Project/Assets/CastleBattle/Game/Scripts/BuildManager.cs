using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// One team's build area. The object's position is the bottom-left corner of the grid (on the ground).
/// 1 grid square = 1 Unity unit. While building:
///   pick a piece in the RESOURCES panel -> a see-through preview follows the mouse and snaps to the squares
///   green = allowed, red = not allowed (outside the grid, overlapping, or floating in the air)
///   left click = place,  right click on a piece = take it back (only if nothing rests on top of it)
///   R / E / mouse wheel / middle click / the ROTATE button = turn the piece a quarter turn (Q = back)
/// When the battle starts, pieces that touch each other are GLUED together (breakable joints), so rows and
/// overhangs hold until a cannonball smashes them apart.
/// The King starts in the middle of the bottom row. Click him to pick him up, then click where he should
/// stand (green = allowed). Right click while carrying him puts him back where he was.
/// </summary>
public class BuildManager : MonoBehaviour
{
    public int team;                   // 0 = Red, 1 = Blue
    public int cols = 12, rows = 10;
    public PieceCatalog catalog;
    public GameObject kingPrefab;
    public SpriteRenderer gridRenderer;
    public bool faceLeft;

    public KingUnit King { get; private set; }
    public bool IsBuilding { get; private set; }
    public bool IsCarryingKing { get; private set; }
    public int KingX { get; private set; }
    public int KingY { get; private set; }
    public Vector2 Origin => transform.position;
    /// <summary>How many times the player moved the King to a new square (the tutorial watches this).</summary>
    public int KingMoves { get; private set; }
    /// <summary>Pieces in the square that were placed turned (the tutorial watches this).</summary>
    public int RotatedPieces { get { int n = 0; foreach (var p in placed) if (p.go != null && p.rot % 4 != 0) n++; return n; } }
    public Vector2 Center => Origin + new Vector2(cols * 0.5f, rows * 0.5f);
    public Vector2 KingTarget => King != null ? (Vector2)King.transform.position + Vector2.up * 0.9f : Origin + new Vector2(cols * 0.5f, 1f);

    class Placed { public GameObject go; public int cat, idx, x, y, w, h, rot; public bool flip; public Placed PreviewCopy() => (Placed)MemberwiseClone(); }

    [Header("Glue between touching pieces")]
    [Tooltip("Force a glued joint can take before it snaps (multiplied by the weaker material's strength).")]
    public float glueForce = 420f;
    [Tooltip("Twist a glued joint can take before it snaps.")]
    public float glueTorque = 320f;
    readonly List<FixedJoint2D> glue = new List<FixedJoint2D>();

    int[,] owner;                      // -1 empty, -2 king, otherwise index into placed
    readonly List<Placed> placed = new List<Placed>();
    ResourcePanel panel;
    Camera cam;
    GameObject ghost;
    SpriteRenderer ghostSr;
    GameObject ghostPrefab;
    int carryFromX, carryFromY, carryStartFrame;

    public void Init(int c, int r, Sprite gridSprite)
    {
        cols = c; rows = r;
        owner = new int[c, r];
        for (int x = 0; x < c; x++) for (int y = 0; y < r; y++) owner[x, y] = -1;
        if (gridRenderer != null)
        {
            gridRenderer.sprite = gridSprite;
            gridRenderer.transform.localPosition = new Vector3(c * 0.5f, r * 0.5f, 0f);
            if (gridSprite != null)
            {
                Vector2 s = gridSprite.bounds.size;
                gridRenderer.transform.localScale = new Vector3(c / Mathf.Max(0.01f, s.x), r / Mathf.Max(0.01f, s.y), 1f);
            }
            gridRenderer.enabled = false;
        }
        PlaceKing();
    }

    void PlaceKing()
    {
        if (King != null || kingPrefab == null) return;
        int kx = cols / 2;
        var go = Instantiate(kingPrefab, Origin + new Vector2(kx + 0.5f, 0f), Quaternion.identity, transform);
        go.name = team == 0 ? "King_Red" : "King_Blue";
        King = go.GetComponent<KingUnit>();
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb) rb.bodyType = RigidbodyType2D.Kinematic;
        if (King) { King.team = team; King.SetFacing(faceLeft); }
        KingX = -1;
        MoveKingTo(kx, 0, false);
    }

    /// <summary>True if the King (1 wide, 2 tall) may stand with his feet on square (x, y).</summary>
    public bool KingFits(int x, int y, bool requireSupport = true)
    {
        if (owner == null || x < 0 || y < 0 || x >= cols || y + 2 > rows) return false;
        for (int j = 0; j < 2; j++)
        {
            int o = owner[x, y + j];
            if (o != -1 && o != -2) return false;
        }
        if (!requireSupport || y == 0) return true;
        return owner[x, y - 1] >= 0;                   // standing on a piece
    }

    /// <summary>Moves the King to grid square (x, y) (his feet). Used by the player and by the level designs.</summary>
    public bool MoveKingTo(int x, int y, bool requireSupport = true)
    {
        if (King == null) return false;
        if (KingX >= 0) ClearKingCells();
        if (!KingFits(x, y, requireSupport))
        {
            if (KingX >= 0) SetKingCells(KingX, KingY);
            return false;
        }
        SetKingCells(x, y);
        King.transform.position = Origin + new Vector2(x + 0.5f, y);
        return true;
    }

    void ClearKingCells()
    {
        for (int j = 0; j < 2; j++)
            if (KingY + j < rows && owner[KingX, KingY + j] == -2) owner[KingX, KingY + j] = -1;
    }

    void SetKingCells(int x, int y)
    {
        KingX = x; KingY = y;
        owner[x, y] = -2;
        if (y + 1 < rows) owner[x, y + 1] = -2;
    }

    void TintKing(Color c)
    {
        if (King == null) return;
        foreach (var r in King.GetComponentsInChildren<SpriteRenderer>()) r.color = c;
    }

    void StartCarry()
    {
        // can't lift him while something is standing on his head
        if (KingY + 2 < rows && owner[KingX, KingY + 2] >= 0) { if (GameAssets.I != null) AudioManager.Play(GameAssets.I.hitStone, 0.4f); return; }
        IsCarryingKing = true;
        carryFromX = KingX; carryFromY = KingY;
        carryStartFrame = Time.frameCount;
        ClearKingCells();
        if (ghost) ghost.SetActive(false);
    }

    void UpdateCarry(Vector2 m, bool confirm, bool cancel, bool keyboard)
    {
        int cx = Mathf.FloorToInt(m.x - Origin.x);
        int cy = keyboard ? Mathf.FloorToInt(m.y - Origin.y) : Mathf.FloorToInt(m.y - Origin.y - 0.5f);
        bool ok = KingFits(cx, cy);
        King.transform.position = Origin + new Vector2(Mathf.Clamp(cx, 0, cols - 1) + 0.5f, Mathf.Clamp(cy, 0, rows - 2));
        TintKing(ok ? new Color(0.6f, 1f, 0.6f, 0.85f) : new Color(1f, 0.45f, 0.45f, 0.75f));
        if (Time.frameCount == carryStartFrame) return;
        if (confirm && ok)
        {
            IsCarryingKing = false;
            TintKing(Color.white);
            MoveKingTo(cx, cy);
            if (cx != carryFromX || cy != carryFromY) KingMoves++;
            Fx.Dust(King.transform.position, 0.8f);
            if (GameAssets.I != null) AudioManager.Play(GameAssets.I.place, 0.8f);
        }
        else if (cancel) CancelCarry();
    }

    void CancelCarry()
    {
        if (!IsCarryingKing) return;
        IsCarryingKing = false;
        TintKing(Color.white);
        SetKingCells(carryFromX, carryFromY);
        King.transform.position = Origin + new Vector2(carryFromX + 0.5f, carryFromY);
    }

    bool IsKingCell(Vector2 world)
    {
        int gx = Mathf.FloorToInt(world.x - Origin.x), gy = Mathf.FloorToInt(world.y - Origin.y);
        return gx == KingX && (gy == KingY || gy == KingY + 1);
    }

    public Transform TutorialSupport()
    {
        Placed target = null;
        foreach (var piece in placed)
            if (piece.go && piece.y == 0 && piece.cat == 0 &&
                (target == null || (faceLeft ? piece.x < target.x : piece.x > target.x)))
                target = piece;
        return target?.go.transform;
    }

    public string TestStability(GameObject ground, bool snowy)
    {
        if (!IsBuilding || !King || !ground) return "Stability test is unavailable.";
        CancelCarry();
        var scene = SceneManager.CreateScene("Castle stability preview", new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        var previewRoot = new GameObject("Stability preview");
        SceneManager.MoveGameObjectToScene(previewRoot, scene);
        previewRoot.SetActive(false);
        PhysicsMaterial2D ice = null;
        try
        {
            if (snowy) ice = new PhysicsMaterial2D("Preview snow") { friction = 0.02f };
            Instantiate(ground, ground.transform.position, ground.transform.rotation, previewRoot.transform);
            var castle = new GameObject("Preview castle", typeof(BuildManager)).GetComponent<BuildManager>();
            castle.transform.SetParent(previewRoot.transform, false);
            castle.transform.position = transform.position;
            castle.cols = cols;
            castle.rows = rows;
            castle.owner = owner;
            castle.King = Instantiate(King, King.transform.position, King.transform.rotation, castle.transform);
            foreach (var piece in placed)
            {
                var copy = piece.PreviewCopy();
                if (piece.go)
                {
                    copy.go = Instantiate(piece.go, piece.go.transform.position, piece.go.transform.rotation, castle.transform);
                    var block = copy.go.GetComponent<Block>();
                    if (block)
                    {
                        block.StabilityPreview = true;
                        if (ice && block.material == PieceMaterial.Ice)
                        {
                            block.GetComponent<Rigidbody2D>().sharedMaterial = ice;
                            foreach (var collider in block.GetComponentsInChildren<Collider2D>()) collider.sharedMaterial = ice;
                        }
                    }
                }
                castle.placed.Add(copy);
            }
            previewRoot.SetActive(true);
            castle.ActivatePhysics();
            var simulation = scene.GetPhysicsScene2D();
            float elapsed = 0f, calm = 0f;
            float step = Time.fixedDeltaTime;
            while (elapsed < 5f)
            {
                simulation.Simulate(step);
                elapsed += step;
                calm = castle.IsCalm() ? calm + step : 0f;
                if (elapsed >= 2f && calm > 0.5f) break;
            }

            int shifted = 0;
            for (int i = 0; i < placed.Count; i++)
            {
                if (!placed[i].go || !MovedInPreview(placed[i].go.transform, castle.placed[i].go.transform)) continue;
                shifted++;
                MarkPreviewShift(placed[i].go);
            }
            if (GameManager.KingFell(castle.King, King.transform.position.y))
            {
                MarkPreviewShift(King.gameObject);
                return "Your King fell. Move him lower or reinforce his platform.";
            }
            if (shifted > 0) return "King stayed upright. Highlighted pieces shifted during settling.";
            return calm <= 0.5f ? "King stayed upright, but the castle was still moving." : "Stable. Your King stayed upright.";
        }
        finally
        {
            previewRoot.SetActive(false);
            SceneManager.UnloadSceneAsync(scene);
            if (ice) Destroy(ice);
        }
    }

    static bool MovedInPreview(Transform original, Transform preview)
    {
        return Vector2.Distance(original.position, preview.position) > 0.2f ||
            Quaternion.Angle(original.rotation, preview.rotation) > 8f;
    }

    static void MarkPreviewShift(GameObject piece)
    {
        var sprite = piece.GetComponentInChildren<SpriteRenderer>();
        if (sprite)
        {
            var highlight = Fx.Show(sprite.sprite, sprite.bounds.center, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y),
                2.8f, 1f, Vector2.zero, order: sprite.sortingOrder + 1);
            if (highlight)
            {
                highlight.transform.rotation = sprite.transform.rotation;
                highlight.GetComponent<SpriteRenderer>().color = new Color(1f, 0.65f, 0.2f, 0.75f);
            }
        }
    }

    public void BeginBuild(ResourcePanel p)
    {
        currentSlot = 0;
        panel = p;
        p.builder = this;
        curX = KingX >= 0 ? Mathf.Clamp(KingX + 1, 0, cols - 1) : 0;
        curY = 0;
        cam = Camera.main;
        IsBuilding = true;
        if (gridRenderer) gridRenderer.enabled = true;
    }

    public void EndBuild()
    {
        CancelCarry();
        IsBuilding = false;
        if (gridRenderer) gridRenderer.enabled = false;
        if (ghost) Destroy(ghost);
        if (cursor) Destroy(cursor);
        ghostPrefab = null;
    }

    // ------------------------------------------------------------------ keyboard cursor
    int curX, curY;
    float repeatTimer;
    GameObject cursor;
    static Sprite cursorSprite;

    bool keysActive;                 // BOTH controls: the keyboard was used last (else the mouse)
    Vector2 lastMouse;

    /// <summary>Moves the keyboard cursor with the arrow keys / WASD (holding a key keeps it moving). True if it moved.</summary>
    bool MoveCursor()
    {
        int dx = 0, dy = 0;
        bool l = GameInput.KeyHeld(KeyCode.LeftArrow) || GameInput.KeyHeld(KeyCode.A);
        bool r = GameInput.KeyHeld(KeyCode.RightArrow) || GameInput.KeyHeld(KeyCode.D);
        bool u = GameInput.KeyHeld(KeyCode.UpArrow) || GameInput.KeyHeld(KeyCode.W);
        bool d = GameInput.KeyHeld(KeyCode.DownArrow) || GameInput.KeyHeld(KeyCode.S);
        bool fresh = GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A) || GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D)
                  || GameInput.KeyDown(KeyCode.UpArrow) || GameInput.KeyDown(KeyCode.W) || GameInput.KeyDown(KeyCode.DownArrow) || GameInput.KeyDown(KeyCode.S);
        if (l) dx--; if (r) dx++; if (u) dy++; if (d) dy--;
        if (dx == 0 && dy == 0) { repeatTimer = 0f; return false; }
        if (fresh) repeatTimer = 0.28f;
        else
        {
            repeatTimer -= Time.unscaledDeltaTime;
            if (repeatTimer > 0f) return true;
            repeatTimer = 0.07f;
        }
        curX = Mathf.Clamp(curX + dx, 0, cols - 1);
        curY = Mathf.Clamp(curY + dy, 0, rows - 1);
        return true;
    }

    void ShowCursor(bool on)
    {
        if (cursor == null)
        {
            cursor = new GameObject("KeyboardCursor");
            var sr = cursor.AddComponent<SpriteRenderer>();
            sr.sprite = CursorSprite();
            sr.sortingOrder = 21;
            sr.color = new Color(1f, 0.92f, 0.35f, 0.95f);
        }
        cursor.SetActive(on);
        if (on) cursor.transform.position = Origin + new Vector2(curX + 0.5f, curY + 0.5f);
    }

    static Sprite CursorSprite()
    {
        if (cursorSprite != null) return cursorSprite;
        var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                bool edge = x < 3 || y < 3 || x > 28 || y > 28;
                t.SetPixel(x, y, edge ? Color.white : new Color(1f, 1f, 1f, 0.12f));
            }
        t.Apply();
        cursorSprite = Sprite.Create(t, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
        return cursorSprite;
    }

    // ------------------------------------------------------------------ update

    void Update()
    {
        if (!IsBuilding || panel == null || Time.timeScale == 0f) return;
        if (cam == null) cam = Camera.main;
        bool useKeys = GameSettings.Keyboard, useMouse = GameSettings.Mouse;   // CONTROLS in Settings
        GameObject prefab = panel.SelectedSlot >= 0 && catalog != null ? catalog.Get(panel.CurrentCategory, panel.SelectedSlot) : null;
        bool overUI = useMouse && GameInput.OverUI;
        Vector2 mouseWorld = GameInput.MouseWorld(cam);

        // keyboard part
        bool enter = false, del = false, kKey = false;
        if (useKeys)
        {
            if (MoveCursor()) keysActive = true;
            enter = GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.KeypadEnter) || GameInput.KeyDown(KeyCode.Space);
            del = GameInput.KeyDown(KeyCode.Delete);
            kKey = GameInput.KeyDown(KeyCode.K);
            if (enter || del || kKey) keysActive = true;
            int tab = GameInput.TabStep;                // TAB / R2 forward, L2 back
            if (tab != 0) panel.SelectTab((panel.CurrentCategory + tab + 4) % 4);
            if (GameInput.KeyDown(KeyCode.X)) panel.SelectNext(1);
            if (GameInput.KeyDown(KeyCode.Z)) panel.SelectNext(-1);
            if (GameInput.KeyDown(KeyCode.Backspace) && !IsCarryingKing) UndoLast();
            if (GameInput.KeyDown(KeyCode.F)) { panel.Ready(); return; }
        }
        // mouse part: moving or clicking the mouse hands control back to it
        bool click = false, rclick = false;
        if (useMouse)
        {
            Vector2 ms = GameInput.MouseScreen;
            click = GameInput.LeftDown && !overUI;
            rclick = GameInput.RightDown && !overUI;
            if ((ms - lastMouse).sqrMagnitude > 9f || click || rclick)
            {
                if (lastMouse != Vector2.zero || click || rclick) keysActive = false;
                lastMouse = ms;
            }
            if (!keysActive)
            {
                curX = Mathf.Clamp(Mathf.FloorToInt(mouseWorld.x - Origin.x), 0, cols - 1);
                curY = Mathf.Clamp(Mathf.FloorToInt(mouseWorld.y - Origin.y), 0, rows - 1);
            }
        }
        if (!useMouse) keysActive = true;
        if (!useKeys) keysActive = false;

        bool keyboard = keysActive;
        Vector2 m = keyboard ? Origin + new Vector2(curX + 0.5f, curY + 0.5f) : mouseWorld;
        bool place = keyboard ? enter : click;
        bool remove = keyboard ? del : rclick;
        bool pickKing = keyboard ? (kKey || (enter && prefab == null && IsKingCell(m))) : (click && King != null && IsKingCell(m));
        if (keyboard) ShowCursor(!IsCarryingKing);
        else if (cursor) cursor.SetActive(false);
        if (!keyboard && overUI && ghost) ghost.SetActive(false);

        // moving the King
        if (IsCarryingKing)
        {
            bool confirm = keyboard ? (place || kKey) : place;
            bool cancel = keyboard ? remove || (useKeys && GameInput.KeyDown(KeyCode.Backspace)) : rclick;
            UpdateCarry(m, confirm, cancel, keyboard);
            return;
        }
        if (pickKing && King != null && (IsKingCell(m) || keyboard)) { if (keyboard) { curX = KingX; curY = KingY; } StartCarry(); return; }

        if (prefab != null)
        {
            int step = GameInput.RotateStep;
            if (step > 0) panel.Rotate(); else if (step < 0) panel.RotateBack();
            int rot = panel.Rotation;
            var blk = prefab.GetComponent<Block>();
            int w = blk ? blk.cols : 1, h = blk ? blk.rows : 1;
            if (rot % 2 == 1) { int t = w; w = h; h = t; }            // a quarter turn swaps width and height
            int cx = keyboard ? Mathf.Clamp(curX, 0, Mathf.Max(0, cols - w)) : Mathf.FloorToInt(m.x - Origin.x - w * 0.5f + 0.5f);
            int cy = keyboard ? Mathf.Clamp(curY, 0, Mathf.Max(0, rows - h)) : Mathf.FloorToInt(m.y - Origin.y - h * 0.5f + 0.5f);
            bool ok = CanPlace(cx, cy, w, h);
            ShowGhost(prefab, cx, cy, w, h, rot, ok, keyboard || !overUI);
            int cat = panel.CurrentCategory, idx = panel.SelectedSlot;
            if (place && ok && panel.UseSelected())
                Place(prefab, cat, idx, cx, cy, w, h, rot);
        }
        else if (ghost) ghost.SetActive(false);

        if (remove) TryRemoveAt(m);
    }

    static Quaternion RotFor(int rot) => Quaternion.Euler(0f, 0f, -90f * rot);

    void ShowGhost(GameObject prefab, int cx, int cy, int w, int h, int rot, bool ok, bool visible)
    {
        if (ghost == null)
        {
            ghost = new GameObject("PlacementPreview");
            ghostSr = ghost.AddComponent<SpriteRenderer>();
            ghostSr.sortingOrder = 20;
        }
        if (ghostPrefab != prefab)
        {
            ghostPrefab = prefab;
            var psr = prefab.GetComponent<SpriteRenderer>();
            ghostSr.sprite = psr ? psr.sprite : null;
            ghost.transform.localScale = prefab.transform.localScale;
        }
        ghost.SetActive(visible);
        ghost.transform.rotation = RotFor(rot);
        ghost.transform.position = Origin + new Vector2(cx + w * 0.5f, cy + h * 0.5f);
        ghostSr.color = ok ? new Color(0.6f, 1f, 0.6f, 0.75f) : new Color(1f, 0.45f, 0.45f, 0.6f);
    }

    public bool CanPlace(int x, int y, int w, int h)
    {
        if (owner == null || x < 0 || y < 0 || x + w > cols || y + h > rows) return false;
        for (int i = 0; i < w; i++)
            for (int j = 0; j < h; j++)
                if (owner[x + i, y + j] != -1) return false;
        if (y == 0) return true;                       // standing on the ground
        for (int i = 0; i < w; i++)
            if (owner[x + i, y - 1] != -1) return true;  // something underneath
        return false;                                  // would float in the air
    }

    /// <param name="w">width ON THE GRID (already swapped if the piece is turned sideways)</param>
    /// <param name="rot">quarter turns clockwise (0-3)</param>
    /// <param name="flip">mirrored left-right (a castle saved on the other King's side)</param>
    public GameObject Place(GameObject prefab, int cat, int idx, int x, int y, int w, int h, int rot = 0, bool flip = false)
    {
        var go = Instantiate(prefab, Origin + new Vector2(x + w * 0.5f, y + h * 0.5f), RotFor(rot), transform);
        if (flip)
        {
            var ls = go.transform.localScale;
            go.transform.localScale = new Vector3(-ls.x, ls.y, ls.z);
        }
        var rb = go.GetComponent<Rigidbody2D>();
        if (rb) rb.bodyType = RigidbodyType2D.Kinematic;
        var blk = go.GetComponent<Block>();
        if (blk) blk.team = team;
        int id = placed.Count;
        placed.Add(new Placed { go = go, cat = cat, idx = idx, x = x, y = y, w = w, h = h, rot = rot, flip = flip });
        for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) owner[x + i, y + j] = id;
        Fx.Dust(go.transform.position + Vector3.down * h * 0.5f, 0.6f + w * 0.2f);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.place, 0.8f);
        return go;
    }

    /// <summary>Used by the computer player and the levels: place a catalog piece at a grid square if the rules allow it.</summary>
    public bool TryPlace(int cat, int idx, int x, int y, int rot = 0)
    {
        var prefab = catalog != null ? catalog.Get(cat, idx) : null;
        if (prefab == null) return false;
        var blk = prefab.GetComponent<Block>();
        int w = blk ? blk.cols : 1, h = blk ? blk.rows : 1;
        if (rot % 2 == 1) { int t = w; w = h; h = t; }
        if (!CanPlace(x, y, w, h)) return false;
        Place(prefab, cat, idx, x, y, w, h, rot);
        return true;
    }

    void TryRemoveAt(Vector2 world)
    {
        int gx = Mathf.FloorToInt(world.x - Origin.x), gy = Mathf.FloorToInt(world.y - Origin.y);
        if (gx < 0 || gy < 0 || gx >= cols || gy >= rows) return;
        int id = owner[gx, gy];
        if (id < 0) return;
        RemovePlaced(id, false);
    }

    /// <summary>Takes a placed piece back (its count goes back up). Not allowed while something rests on it.</summary>
    bool RemovePlaced(int id, bool force)
    {
        var p = placed[id];
        if (p.go == null) return false;
        if (!force && p.y + p.h < rows)
            for (int i = 0; i < p.w; i++)
            {
                int above = owner[p.x + i, p.y + p.h];
                if (above != -1 && above != id) return false;   // something rests on it
            }
        for (int i = 0; i < p.w; i++) for (int j = 0; j < p.h; j++) owner[p.x + i, p.y + j] = -1;
        Destroy(p.go);
        p.go = null;
        if (panel != null) panel.ReturnPiece(p.cat, p.idx);
        return true;
    }

    // ------------------------------------------------------------------ UNDO / CLEAR

    /// <summary>UNDO: takes back the last piece you placed.</summary>
    public void UndoLast()
    {
        if (!IsBuilding || IsCarryingKing) return;
        for (int id = placed.Count - 1; id >= 0; id--)
        {
            if (placed[id].go == null) continue;
            if (RemovePlaced(id, false)) { if (GameAssets.I != null) AudioManager.Play(GameAssets.I.place, 0.5f, 0.2f); }
            else if (GameManager.I != null) GameManager.I.Announce("THE KING IS STANDING ON IT  ·  MOVE HIM FIRST", 1.8f);
            return;
        }
    }

    /// <summary>CLEAR: takes back every piece; the King goes back down to the ground.</summary>
    public void ClearAll()
    {
        if (!IsBuilding) return;
        CancelCarry();
        for (int id = placed.Count - 1; id >= 0; id--) RemovePlaced(id, true);
        if (King != null && KingY > 0) MoveKingTo(KingX, 0, false);
        Fx.Dust(Center, 2f);
    }

    // ------------------------------------------------------------------ blueprints (SAVE / LOAD)

    // Up to 5 saved castles per grid size. SAVE: a castle you just LOADED is saved over that slot, otherwise into the
    // first free slot (when all 5 are full, the oldest one is replaced). LOAD: each press loads the next saved castle.
    public const int BlueprintSlots = 5;
    string BlueprintKey => "CB_Blueprint_" + cols + "x" + rows;              // the old single save (= slot 1)
    string SlotKey(int n) => BlueprintKey + "_" + n;
    string NextKey => BlueprintKey + "_Next";
    int currentSlot;
    bool importing;                                                        // the slot loaded / saved in this build (0 = none)

    void MigrateOldSave()
    {
        if (PlayerPrefs.HasKey(BlueprintKey) && !PlayerPrefs.HasKey(SlotKey(1)))
            PlayerPrefs.SetString(SlotKey(1), PlayerPrefs.GetString(BlueprintKey));
    }

    public bool HasBlueprint
    {
        get
        {
            MigrateOldSave();
            for (int n = 1; n <= BlueprintSlots; n++) if (PlayerPrefs.HasKey(SlotKey(n))) return true;
            return false;
        }
    }

    int SavedCount { get { int c = 0; for (int n = 1; n <= BlueprintSlots; n++) if (PlayerPrefs.HasKey(SlotKey(n))) c++; return c; } }

    /// <summary>SAVE: remembers this castle (and which side it was built on) in one of 5 slots for this grid size.</summary>
    public void SaveBlueprint()
    {
        if (!IsBuilding) return;
        MigrateOldSave();
        int slot = currentSlot;
        if (slot <= 0)
            for (int n = 1; n <= BlueprintSlots; n++) if (!PlayerPrefs.HasKey(SlotKey(n))) { slot = n; break; }
        if (slot <= 0)
        {
            slot = Mathf.Clamp(PlayerPrefs.GetInt(NextKey, 1), 1, BlueprintSlots);      // all full: replace the oldest
            PlayerPrefs.SetInt(NextKey, slot % BlueprintSlots + 1);
        }
        int count = 0;
        foreach (var p in placed) if (p.go != null) count++;
        PlayerPrefs.SetString(SlotKey(slot), ExportLayout());
        PlayerPrefs.Save();
        currentSlot = slot;
        if (GameManager.I != null) GameManager.I.Announce("SAVED AS CASTLE " + slot + "  (" + count + " PIECES)", 2f);
    }

    /// <summary>This castle as text (pieces + King), e.g. to rebuild it exactly in the next fight.</summary>
    public string ExportLayout()
    {
        var list = new List<Placed>();
        foreach (var p in placed) if (p.go != null) list.Add(p);
        list.Sort((a, b) => a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));   // bottom row first
        var sb = new System.Text.StringBuilder();
        foreach (var p in list) sb.Append(p.cat).Append(',').Append(p.idx).Append(',').Append(p.x).Append(',').Append(p.y).Append(',').Append(p.rot).Append(',').Append(p.flip ? 1 : 0).Append(';');
        sb.Append("S,").Append(faceLeft ? 1 : 0).Append(';');                // which side it was built on
        sb.Append("K,").Append(KingX).Append(',').Append(KingY);
        return sb.ToString();
    }

    /// <summary>
    /// One piece of a saved castle. Castles remember which side they were built on: loaded on the other
    /// King's side they are mirrored (positions, turns and the pieces themselves), so they face the right way.
    /// </summary>
    struct SavedPiece { public int cat, idx, x, y, rot; public bool flip; }

    void ReadLayout(string data, List<SavedPiece> pieces, out int kx, out int ky, bool forceMirror = false)
    {
        kx = -1; ky = -1;
        int side = 0;                                    // older saves have no side: they were made on the left (RED)
        foreach (var entry in data.Split(';'))
        {
            var f = entry.Split(',');
            if (f.Length == 3 && f[0] == "K") { int.TryParse(f[1], out kx); int.TryParse(f[2], out ky); continue; }
            if (f.Length == 2 && f[0] == "S") { int.TryParse(f[1], out side); continue; }
            if (f.Length != 5 && f.Length != 6) continue;
            int cat, idx, x, y, rot, fl = 0;
            if (!int.TryParse(f[0], out cat) || !int.TryParse(f[1], out idx) || !int.TryParse(f[2], out x) ||
                !int.TryParse(f[3], out y) || !int.TryParse(f[4], out rot)) continue;
            if (f.Length == 6) int.TryParse(f[5], out fl);
            pieces.Add(new SavedPiece { cat = cat, idx = idx, x = x, y = y, rot = ((rot % 4) + 4) % 4, flip = fl == 1 });
        }
        bool mirror = forceMirror || (side == 1) != faceLeft;
        if (!mirror) return;
        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            var prefab = catalog != null ? catalog.Get(p.cat, p.idx) : null;
            var blk = prefab != null ? prefab.GetComponent<Block>() : null;
            int w = blk ? blk.cols : 1, h = blk ? blk.rows : 1;
            if (p.rot % 2 == 1) { int t = w; w = h; h = t; }
            p.x = cols - p.x - w;                        // the same spot seen in a mirror
            p.rot = (4 - p.rot) % 4;                     // a turn the other way round
            p.flip = !p.flip;                            // and the piece itself mirrored
            pieces[i] = p;
        }
        if (kx >= 0) kx = cols - 1 - kx;
    }

    /// <summary>Rebuilds a castle from ExportLayout() text while building (uses up the pieces). Returns pieces placed.</summary>
    public int ImportLayout(string data)
    {
        if (string.IsNullOrEmpty(data)) return 0;
        int done;
        importing = true;                              // a rebuild: uses up the pieces it can, but places every one
        try { BuildFrom(data, false, true, out done); }
        finally { importing = false; }
        return done;
    }

    /// <summary>
    /// LOAD: rebuilds a saved castle with the pieces you still have - each press loads the next one of your saved castles.
    /// A castle built on the other King's side is mirrored so it faces the right way.
    /// </summary>
    public void LoadBlueprint()
    {
        if (!IsBuilding) return;
        if (!HasBlueprint) { if (GameManager.I != null) GameManager.I.Announce("NO SAVED CASTLE FOR THIS GRID YET  ·  PRESS SAVE FIRST", 2f); return; }
        int slot = 0;
        for (int k = 1; k <= BlueprintSlots; k++)
        {
            int n = (currentSlot + k - 1) % BlueprintSlots + 1;
            if (PlayerPrefs.HasKey(SlotKey(n))) { slot = n; break; }
        }
        if (slot == 0) return;
        ClearAll();
        int missing = BuildFrom(PlayerPrefs.GetString(SlotKey(slot)), false, true);
        currentSlot = slot;
        if (GameManager.I != null)
            GameManager.I.Announce("CASTLE " + slot + " LOADED  (" + SavedCount + " SAVED)" + (missing == 0 ? "" : "  ·  " + missing + " PIECES MISSING"), 2.2f);
    }

    // ---------------------------------------------------------------- MY CASTLES (the saved castles screen)

    public bool HasSlot(int n) { MigrateOldSave(); return PlayerPrefs.HasKey(SlotKey(n)); }
    public int LoadedSlot => currentSlot;

    /// <summary>Loads saved castle number n (1..5).</summary>
    public void LoadSlot(int n)
    {
        if (!IsBuilding || !HasSlot(n)) return;
        ClearAll();
        int missing = BuildFrom(PlayerPrefs.GetString(SlotKey(n)), false, true);
        currentSlot = n;
        if (GameManager.I != null)
            GameManager.I.Announce("CASTLE " + n + " LOADED" + (missing == 0 ? "" : "  ·  " + missing + " PIECES MISSING"), 2f);
    }

    /// <summary>Deletes saved castle number n (1..5).</summary>
    public void DeleteSlot(int n)
    {
        MigrateOldSave();
        PlayerPrefs.DeleteKey(SlotKey(n));
        if (n == 1) PlayerPrefs.DeleteKey(BlueprintKey);
        PlayerPrefs.Save();
        if (currentSlot == n) currentSlot = 0;
    }

    public struct PreviewPiece { public int x, y, w, h, rot, cat, idx; public bool flip; public Sprite sprite; }

    /// <summary>The pieces of saved castle n as they would stand on this side (for a little picture). King cell in kx, ky.</summary>
    public List<PreviewPiece> Preview(int n, out int kx, out int ky)
    {
        var list = new List<PreviewPiece>();
        kx = -1; ky = -1;
        if (!HasSlot(n)) return list;
        var pieces = new List<SavedPiece>();
        ReadLayout(PlayerPrefs.GetString(SlotKey(n)), pieces, out kx, out ky);
        foreach (var p in pieces)
        {
            var prefab = catalog != null ? catalog.Get(p.cat, p.idx) : null;
            var blk = prefab != null ? prefab.GetComponent<Block>() : null;
            int w = blk ? blk.cols : 1, h = blk ? blk.rows : 1;
            var sr = prefab != null ? prefab.GetComponentInChildren<SpriteRenderer>() : null;
            list.Add(new PreviewPiece { x = p.x, y = p.y, w = w, h = h, rot = p.rot, cat = p.cat, idx = p.idx, flip = p.flip, sprite = sr != null ? sr.sprite : null });
        }
        return list;
    }

    /// <summary>FLIP: mirrors the castle you are building (left becomes right).</summary>
    public void MirrorCastle()
    {
        if (!IsBuilding || IsCarryingKing) return;
        string now = ExportLayout();
        ClearAll();
        BuildFrom(now, true, true);
        if (GameManager.I != null) GameManager.I.Announce("CASTLE FLIPPED", 1.5f);
    }

    /// <summary>Places a saved castle. Returns how many pieces could not be placed.</summary>
    int BuildFrom(string data, bool forceMirror, bool usePanel) { int placedCount; return BuildFrom(data, forceMirror, usePanel, out placedCount); }

    int BuildFrom(string data, bool forceMirror, bool usePanel, out int placedCount)
    {
        placedCount = 0;
        var pieces = new List<SavedPiece>();
        int kx, ky;
        ReadLayout(data, pieces, out kx, out ky, forceMirror);
        // the King goes to his spot FIRST - otherwise he stands in the middle of the ground row and blocks the pieces there
        if (kx >= 0 && King != null) MoveKingTo(kx, ky, false);
        // then the pieces, in passes: a piece that can't stand yet (nothing under it) is tried again after the others
        var left = new List<SavedPiece>(pieces);
        int missing = 0;
        bool progress = true;
        while (left.Count > 0 && progress)
        {
            progress = false;
            for (int k = 0; k < left.Count; k++)
            {
                var p = left[k];
                var prefab = catalog != null ? catalog.Get(p.cat, p.idx) : null;
                if (prefab == null) { missing++; left.RemoveAt(k--); continue; }
                var blk = prefab.GetComponent<Block>();
                int w = blk ? blk.cols : 1, h = blk ? blk.rows : 1;
                if (p.rot % 2 == 1) { int t = w; w = h; h = t; }
                if (!CanPlace(p.x, p.y, w, h)) continue;
                if (usePanel && panel != null && !panel.UseSpecific(p.cat, p.idx) && !importing) { missing++; left.RemoveAt(k--); continue; }
                Place(prefab, p.cat, p.idx, p.x, p.y, w, h, p.rot, p.flip);
                placedCount++;
                left.RemoveAt(k--);
                progress = true;
            }
        }
        missing += left.Count;
        // if the King's spot was taken after all, find him the nearest free spot on his column
        if (kx >= 0 && King != null && (KingX != kx || KingY != ky)) MoveKingTo(kx, ky, false);
        return missing;
    }

    /// <summary>READY was pressed: turn on real physics for every piece and the King, and glue touching pieces.</summary>
    public void ActivatePhysics()
    {
        foreach (var p in placed)
        {
            if (p.go == null) continue;
            var rb = p.go.GetComponent<Rigidbody2D>();
            if (rb) { rb.bodyType = RigidbodyType2D.Dynamic; rb.WakeUp(); }
        }
        GluePieces();
        if (King != null)
        {
            var rb = King.GetComponent<Rigidbody2D>();
            if (rb) { rb.bodyType = RigidbodyType2D.Dynamic; rb.WakeUp(); }
        }
    }

    // ------------------------------------------------------------------ glue

    /// <summary>
    /// Every pair of pieces that share an edge on the grid gets one FixedJoint2D. While the castle settles
    /// the glue can't break; ArmGlue() (called when the fighting starts) gives it its real strength.
    /// </summary>
    void GluePieces()
    {
        glue.Clear();
        if (owner == null) return;
        var done = new HashSet<long>();
        for (int x = 0; x < cols; x++)
            for (int y = 0; y < rows; y++)
            {
                int a = owner[x, y];
                if (a < 0) continue;
                TryGlue(a, x + 1, y, new Vector2(x + 1f, y + 0.5f), done);     // right neighbour, shared vertical edge
                TryGlue(a, x, y + 1, new Vector2(x + 0.5f, y + 1f), done);     // neighbour above, shared horizontal edge
            }
    }

    void TryGlue(int a, int bx, int by, Vector2 edgeLocal, HashSet<long> done)
    {
        if (bx >= cols || by >= rows) return;
        int b = owner[bx, by];
        if (b < 0 || b == a) return;
        long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
        if (!done.Add(key)) return;                    // one joint per pair is enough
        var pa = placed[a]; var pb = placed[b];
        if (pa.go == null || pb.go == null) return;
        var ra = pa.go.GetComponent<Rigidbody2D>(); var rbB = pb.go.GetComponent<Rigidbody2D>();
        var ba = pa.go.GetComponent<Block>(); var bb = pb.go.GetComponent<Block>();
        if (ra == null || rbB == null || ba == null || bb == null) return;

        var j = pa.go.AddComponent<FixedJoint2D>();
        j.connectedBody = rbB;
        j.enableCollision = false;
        j.autoConfigureConnectedAnchor = true;
        j.anchor = pa.go.transform.InverseTransformPoint(Origin + edgeLocal);
        j.dampingRatio = 1f;
        j.frequency = 0f;                              // rigid
        j.breakForce = Mathf.Infinity;                 // can't break while the castle settles
        j.breakTorque = Mathf.Infinity;
        float s = Mathf.Min(GlueStrength(ba.material), GlueStrength(bb.material));
        glue.Add(j);
        ba.AddGlue(j, s); bb.AddGlue(j, s);
    }

    static float GlueStrength(PieceMaterial m)
    {
        switch (m)
        {
            case PieceMaterial.Stone: return 1.6f;
            case PieceMaterial.Metal: return 2.4f;
            case PieceMaterial.Glass: return 0.4f;
            case PieceMaterial.Ice: return 0.5f;
            case PieceMaterial.Light: return 0.5f;
            default: return 1f;
        }
    }

    /// <summary>The fighting starts: from now on a hard enough hit snaps the glue.</summary>
    public void ArmGlue()
    {
        foreach (var p in placed)
        {
            if (p.go == null) continue;
            var b = p.go.GetComponent<Block>();
            if (b) b.ArmGlue(glueForce, glueTorque);
        }
    }

    /// <summary>True when nothing in this castle is still moving.</summary>
    public bool IsCalm(float speed = 0.25f)
    {
        foreach (var p in placed)
        {
            if (p.go == null) continue;
            var rb = p.go.GetComponent<Rigidbody2D>();
            if (rb && rb.bodyType == RigidbodyType2D.Dynamic && (rb.Vel().magnitude > speed || Mathf.Abs(rb.angularVelocity) > 25f)) return false;
        }
        if (King != null)
        {
            var rb = King.GetComponent<Rigidbody2D>();
            if (rb && rb.bodyType == RigidbodyType2D.Dynamic && rb.Vel().magnitude > speed) return false;
        }
        return true;
    }

    public int PieceCount
    {
        get { int n = 0; foreach (var p in placed) if (p.go != null) n++; return n; }
    }
}
