using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// SANDBOX: the MY CASTLES button and screen - a little picture of every castle you saved for this grid size,
/// with LOAD and DELETE for each one.
/// </summary>
public class SandboxCastles : MonoBehaviour
{
    GameManager gm;
    Canvas canvas;
    RectTransform screen, row;
    Text title;
    int armedDelete;                     // the castle whose DELETE was pressed once (press again to really delete)

    static readonly Color Gold = new Color(1f, 0.84f, 0.35f);
    static readonly Color Cream = new Color(1f, 0.96f, 0.87f);
    static readonly Color Navy = new Color(0.08f, 0.1f, 0.2f, 0.96f);
    static readonly Color Sky = new Color(0.62f, 0.78f, 0.93f, 1f);

    public static void Begin(GameManager gm)
    {
        var s = new GameObject("SandboxCastles").AddComponent<SandboxCastles>();
        s.gm = gm;
    }

    BuildManager Builder => gm != null ? gm.red : null;

    void Start()
    {
        canvas = StoryUI.MakeCanvas("SandboxCastlesCanvas", 160);
        var open = StoryUI.TextButton("MyCastlesButton", canvas.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                                      new Vector2(300f, 80f), "MY CASTLES", new Color(0.15f, 0.3f, 0.75f), Cream, 36);
        ((RectTransform)open.transform).anchoredPosition = new Vector2(30f, -150f);
        open.onClick.AddListener(Open);

        screen = StoryUI.Rect("MyCastles", canvas.transform, Vector2.zero, Vector2.one);
        StoryUI.Img(screen, null, new Color(0f, 0f, 0f, 0.6f), true);           // dims the game and blocks clicks
        var frame = StoryUI.Box("Frame", screen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1820f, 700f));
        StoryUI.Img(frame, null, Navy);
        var o = frame.gameObject.AddComponent<Outline>();
        o.effectColor = Gold; o.effectDistance = new Vector2(5f, -5f);
        title = StoryUI.Txt("Title", frame, new Vector2(0f, 1f), new Vector2(1f, 1f), "MY CASTLES", 52, Gold, TextAnchor.MiddleCenter, FontStyle.Bold, true);
        title.rectTransform.offsetMin = new Vector2(0f, -100f);
        title.rectTransform.offsetMax = new Vector2(0f, -10f);
        var close = StoryUI.TextButton("Close", frame, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(80f, 80f), "X",
                                       new Color(0.7f, 0.15f, 0.15f), Cream, 44);
        ((RectTransform)close.transform).anchoredPosition = new Vector2(-20f, -20f);
        close.onClick.AddListener(Close);
        row = StoryUI.Rect("Cards", frame, Vector2.zero, Vector2.one);
        screen.gameObject.SetActive(false);
    }

    void Update()
    {
        if (screen != null && screen.gameObject.activeSelf && (GameInput.KeyDown(KeyCode.Escape) || GameInput.PadBackDown)) Close();
    }

    void Open()
    {
        if (Builder == null || !Builder.IsBuilding) return;
        armedDelete = 0;
        Refresh();
        screen.gameObject.SetActive(true);
    }

    void Close()
    {
        if (screen != null) screen.gameObject.SetActive(false);
    }

    void Refresh()
    {
        var b = Builder;
        for (int i = row.childCount - 1; i >= 0; i--) Destroy(row.GetChild(i).gameObject);
        int saved = 0;
        for (int n = 1; n <= BuildManager.BlueprintSlots; n++) if (b.HasSlot(n)) saved++;
        title.text = "MY CASTLES  ·  " + b.cols + " x " + b.rows + "  ·  " + saved + " / " + BuildManager.BlueprintSlots + " SAVED";
        for (int n = 1; n <= BuildManager.BlueprintSlots; n++) MakeCard(n, (n - 3) * 350f);
    }

    void MakeCard(int n, float x)
    {
        var b = Builder;
        bool has = b.HasSlot(n);
        var card = StoryUI.Box("Castle" + n, row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(330f, 520f), new Vector2(x, -40f));
        StoryUI.Img(card, null, new Color(0.16f, 0.19f, 0.32f, 1f));
        var o = card.gameObject.AddComponent<Outline>();
        o.effectColor = b.LoadedSlot == n ? Gold : new Color(0.45f, 0.5f, 0.7f); o.effectDistance = new Vector2(3f, -3f);

        var head = StoryUI.Txt("Name", card, new Vector2(0f, 1f), new Vector2(1f, 1f), "CASTLE " + n + (b.LoadedSlot == n ? "  (BUILDING)" : ""),
                               30, b.LoadedSlot == n ? Gold : Cream);
        head.rectTransform.offsetMin = new Vector2(8f, -54f);
        head.rectTransform.offsetMax = new Vector2(-8f, -6f);

        // the picture
        var pic = StoryUI.Box("Picture", card, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(300f, 300f), new Vector2(0f, -60f));
        StoryUI.Img(pic, null, Sky);
        int pieces = 0;
        if (has) pieces = DrawCastle(pic, n);
        else StoryUI.Txt("Empty", pic, Vector2.zero, Vector2.one, "EMPTY\n\nBuild something and\npress SAVE", 26, new Color(0.2f, 0.25f, 0.4f));

        var info = StoryUI.Txt("Info", card, new Vector2(0f, 0f), new Vector2(1f, 0f), has ? pieces + " PIECES" : "", 24, Cream);
        info.rectTransform.offsetMin = new Vector2(8f, 112f);
        info.rectTransform.offsetMax = new Vector2(-8f, 150f);

        if (!has) return;
        var load = StoryUI.TextButton("Load", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(290f, 54f), "LOAD",
                                      new Color(0.15f, 0.55f, 0.25f), Cream, 32);
        ((RectTransform)load.transform).anchoredPosition = new Vector2(0f, 60f);
        load.onClick.AddListener(() => { b.LoadSlot(n); Close(); });
        bool armed = armedDelete == n;
        var del = StoryUI.TextButton("Delete", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(290f, 44f),
                                     armed ? "SURE? PRESS AGAIN" : "DELETE", new Color(0.6f, 0.15f, 0.15f), Cream, 26);
        ((RectTransform)del.transform).anchoredPosition = new Vector2(0f, 10f);
        del.onClick.AddListener(() =>
        {
            if (armedDelete == n) { b.DeleteSlot(n); armedDelete = 0; }
            else armedDelete = n;
            Refresh();
        });
    }

    /// <summary>Draws saved castle n into the picture box. Returns how many pieces it has.</summary>
    int DrawCastle(RectTransform pic, int n)
    {
        var b = Builder;
        int kx, ky;
        var list = b.Preview(n, out kx, out ky);
        float cell = Mathf.Min(290f / b.cols, 290f / b.rows);
        var area = StoryUI.Box("Grid", pic, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(cell * b.cols, cell * b.rows), new Vector2(0f, 5f));
        StoryUI.Img(area, null, new Color(1f, 1f, 1f, 0.18f));
        foreach (var p in list)
        {
            int fw = p.rot % 2 == 1 ? p.h : p.w, fh = p.rot % 2 == 1 ? p.w : p.h;
            var rt = StoryUI.Box("Piece", area, Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(p.w * cell, p.h * cell),
                                 new Vector2((p.x + fw * 0.5f) * cell, (p.y + fh * 0.5f) * cell));
            var img = StoryUI.Img(rt, p.sprite, p.sprite != null ? Color.white : new Color(0.55f, 0.5f, 0.45f));
            rt.localRotation = Quaternion.Euler(0f, 0f, -90f * p.rot);
            if (p.flip) rt.localScale = new Vector3(-1f, 1f, 1f);
        }
        if (kx >= 0)
        {
            var king = StoryUI.Box("King", area, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(cell * 1.2f, cell * 2f), new Vector2((kx + 0.5f) * cell, ky * cell));
            var sr = b.King != null ? b.King.GetComponentInChildren<SpriteRenderer>() : null;
            var img = StoryUI.Img(king, sr != null ? sr.sprite : null, sr != null ? Color.white : Gold);
            img.preserveAspect = true;
        }
        return list.Count;
    }
}
