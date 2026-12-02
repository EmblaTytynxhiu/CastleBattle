using UnityEngine;
using UnityEngine.UI;

/// <summary>ACHIEVEMENTS screen: one card per trophy, gold when earned, grey with a lock when not.
/// Lays the cards out in an even grid and sizes the wooden border so every card fits inside it.</summary>
public class AchievementsPanel : MonoBehaviour
{
    public Image[] cards;
    public Image[] icons;
    public Text[] titles, infos;
    public Text progress;
    public Sprite trophyGold, trophyLocked;

    [Header("Layout")]
    public int columns = 4;
    public Vector2 cardSize = new Vector2(325f, 124f);
    public Vector2 gap = new Vector2(22f, 16f);
    [Tooltip("Empty space between the cards and the inside of the frame.")]
    public float innerGap = 34f;
    public float panelCenterY = -35f;

    bool laidOut;

    void Awake() { Layout(); }
    void OnEnable() { Layout(); Refresh(); }

    public void Layout()
    {
        if (laidOut || cards == null || cards.Length == 0) return;
        laidOut = true;

        int n = cards.Length;
        int cols = Mathf.Max(1, columns);
        int rows = Mathf.CeilToInt(n / (float)cols);
        float gridW = cols * cardSize.x + (cols - 1) * gap.x;
        float gridH = rows * cardSize.y + (rows - 1) * gap.y;
        const float progressH = 40f, progressGap = 14f;

        // how thick the frame (shadow + blue rim + gold line) is on screen: left, bottom, right, top
        var panel = transform.Find("Panel") as RectTransform;
        var img = panel ? panel.GetComponent<Image>() : null;
        Vector4 frame = new Vector4(92f, 88f, 88f, 88f);
        if (img && img.sprite && img.sprite.border != Vector4.zero)
        {
            img.type = Image.Type.Sliced;                       // the frame keeps its thickness at any size
            frame = img.sprite.border / Mathf.Max(0.01f, img.pixelsPerUnitMultiplier);
        }

        // the wooden border, big enough for the grid + the "x / 16 TROPHIES" line
        float padL = frame.x + innerGap, padR = frame.z + innerGap, padT = frame.w + innerGap, padB = frame.y + innerGap;
        float halfW = gridW * 0.5f + Mathf.Max(padL, padR);
        float panelW = halfW * 2f;
        float panelH = padT + gridH + progressGap + progressH + padB;
        float top = panelCenterY + panelH * 0.5f, bottom = panelCenterY - panelH * 0.5f, right = halfW;

        if (panel)
        {
            panel.anchoredPosition = new Vector2(0f, panelCenterY);
            panel.sizeDelta = new Vector2(panelW, panelH);
        }

        // cards: an even grid, centred; a short last row is centred too
        float gridTop = top - padT;
        for (int i = 0; i < n; i++)
        {
            if (!cards[i]) continue;
            int row = i / cols, col = i % cols;
            int inRow = Mathf.Min(cols, n - row * cols);
            float rowW = inRow * cardSize.x + (inRow - 1) * gap.x;
            float x = -rowW * 0.5f + cardSize.x * 0.5f + col * (cardSize.x + gap.x);
            float y = gridTop - cardSize.y * 0.5f - row * (cardSize.y + gap.y);
            var rt = cards[i].rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = cardSize;
            rt.anchoredPosition = new Vector2(x, y);
            rt.localScale = Vector3.one;

            // inside the card: icon on the left, title + info on the right, all kept inside the card
            if (icons != null && i < icons.Length && icons[i])
            {
                var ir = icons[i].rectTransform;
                ir.sizeDelta = new Vector2(cardSize.y - 30f, cardSize.y - 30f);
                ir.anchoredPosition = new Vector2(-cardSize.x * 0.5f + 15f + ir.sizeDelta.x * 0.5f, 0f);
            }
            float textLeft = -cardSize.x * 0.5f + cardSize.y - 5f, textRight = cardSize.x * 0.5f - 12f;
            float textW = textRight - textLeft, textX = (textLeft + textRight) * 0.5f;
            if (titles != null && i < titles.Length && titles[i]) FitText(titles[i], new Vector2(textW, 34f), new Vector2(textX, 30f));
            if (infos != null && i < infos.Length && infos[i]) FitText(infos[i], new Vector2(textW, 64f), new Vector2(textX, -18f));
        }

        if (progress)
        {
            progress.rectTransform.anchoredPosition = new Vector2(0f, gridTop - gridH - progressGap - progressH * 0.5f);
            progress.rectTransform.sizeDelta = new Vector2(600f, progressH);
        }

        // ribbon, X and BACK sit on the frame's edges
        Move("Ribbon", null, top - 10f);
        Move("CloseButton", right - 45f, top - 45f);
        Move("BackButton", null, bottom + 10f);

        // if the window is too small for the bigger panel, shrink the whole screen evenly
        var area = ((RectTransform)transform).rect.size;
        if (area.x > 1f && area.y > 1f)
        {
            float s = Mathf.Min(1f, (area.x * 0.5f - 15f) / (halfW + 10f),
                                    (area.y * 0.5f - 10f) / Mathf.Max(top + 75f, -(bottom - 65f)));
            if (s < 0.999f)
                foreach (Transform c in transform)
                {
                    var r = c as RectTransform;
                    if (r == null || r.anchorMin != r.anchorMax) continue;   // not the full-screen Dim
                    r.anchoredPosition *= s;
                    r.localScale *= s;
                }
        }
    }

    static void FitText(Text t, Vector2 size, Vector2 pos)
    {
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = pos;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        if (t.resizeTextMaxSize < t.fontSize) t.resizeTextMaxSize = t.fontSize;
        t.resizeTextMinSize = 11;
    }

    void Move(string child, float? x, float y)
    {
        var r = transform.Find(child) as RectTransform;
        if (!r) return;
        r.anchoredPosition = new Vector2(x ?? r.anchoredPosition.x, y);
    }

    public void Refresh()
    {
        var all = Achievements.All;
        for (int i = 0; i < all.Length && i < cards.Length; i++)
        {
            bool has = Achievements.Has(all[i].id);
            if (icons[i]) icons[i].sprite = has ? trophyGold : trophyLocked;
            if (titles[i]) { titles[i].text = all[i].title; titles[i].color = has ? new Color32(150, 40, 24, 255) : new Color32(120, 110, 100, 255); }
            if (infos[i]) { infos[i].text = all[i].info; infos[i].color = has ? new Color32(70, 46, 26, 255) : new Color32(130, 120, 110, 255); }
            if (cards[i]) cards[i].color = has ? new Color(1f, 0.93f, 0.7f, 1f) : new Color(0.86f, 0.83f, 0.78f, 0.8f);
        }
        if (progress) progress.text = Achievements.Count + " / " + all.Length + " TROPHIES";
    }
}
