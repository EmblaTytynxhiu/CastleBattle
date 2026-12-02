using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// HOW TO PLAY as a book: each page is a spread (left half + right half).
/// NEXT / PREVIOUS, the arrow keys (or A / D), the mouse wheel, or clicking the left or right page
/// turns the page with a page-turn animation and sound.
/// "Tools > Castle Battle > 2. Build Main Menu" builds the pages and fills this in.
/// </summary>
public class HowToPlayBook : MonoBehaviour
{
    public GameObject[] pages;          // one spread per page
    public RectTransform[] lefts;       // left half of each spread (pivot on the spine)
    public RectTransform[] rights;      // right half of each spread (pivot on the spine)
    public Button prevButton, nextButton;
    public Text nextLabel;
    public Image[] dots;
    public AudioClip flipSound;
    public MainMenuController menu;
    public float halfTime = 0.17f;

    public Color dotOn = new Color32(150, 40, 24, 255);
    public Color dotOff = new Color(0.45f, 0.32f, 0.2f, 0.4f);

    int page;
    bool flipping;
    float wheelCooldown;

    public int Page => page;
    public int PageCount => pages != null ? pages.Length : 0;

    void OnEnable()
    {
        StopAllCoroutines();
        flipping = false;
        page = 0;
        for (int i = 0; i < PageCount; i++)
        {
            if (pages[i]) pages[i].SetActive(i == 0);
            ResetHalf(Half(lefts, i));
            ResetHalf(Half(rights, i));
        }
        Refresh();
    }

    void Update()
    {
        wheelCooldown -= Time.unscaledDeltaTime;
        if (flipping) return;
        if (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D)) { Clear(); Next(); }
        else if (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A)) { Clear(); Prev(); }
        else if (wheelCooldown <= 0f)
        {
            float w = GameInput.Scroll;
            if (w < -0.01f && page < PageCount - 1) { wheelCooldown = 0.3f; Next(); }
            else if (w > 0.01f) { wheelCooldown = 0.3f; Prev(); }
        }
    }

    static void Clear()
    {
        // keyboard page turns should not also move the button highlight
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    /// <summary>NEXT button (DONE on the last page).</summary>
    public void Next()
    {
        if (flipping) return;
        if (page >= PageCount - 1) { if (menu) menu.ShowMain(); return; }
        StartCoroutine(Flip(page + 1));
    }

    /// <summary>PREVIOUS button.</summary>
    public void Prev()
    {
        if (flipping || page <= 0) return;
        StartCoroutine(Flip(page - 1));
    }

    /// <summary>Clicking a page half: right half = next, left half = previous.</summary>
    public void PageClicked(bool rightHalf)
    {
        if (rightHalf) { if (page < PageCount - 1) Next(); }
        else Prev();
    }

    IEnumerator Flip(int to)
    {
        flipping = true;
        int from = page;
        bool forward = to > from;
        page = to;
        Refresh();
        if (flipSound) AudioSource.PlayClipAtPoint(flipSound, Camera.main ? Camera.main.transform.position : Vector3.zero, MainMenuController.SfxVolume);

        var oldPage = pages[from];
        var newPage = pages[to];
        RectTransform turning = forward ? Half(rights, from) : Half(lefts, from);
        RectTransform landing = forward ? Half(lefts, to) : Half(rights, to);

        // 1) the new spread lies underneath, the old page lifts and folds onto the spine
        newPage.SetActive(true);
        newPage.transform.SetSiblingIndex(oldPage.transform.GetSiblingIndex());
        SetScale(landing, 0f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / halfTime)
        {
            SetScale(turning, 1f - t * t);                 // speeds up as it lifts
            yield return null;
        }
        SetScale(turning, 0f);

        // 2) the page comes down on the other side, showing the new page
        newPage.transform.SetAsLastSibling();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / halfTime)
        {
            float k = 1f - t;
            SetScale(landing, 1f - k * k);                 // slows down as it lands
            yield return null;
        }
        SetScale(landing, 1f);

        oldPage.SetActive(false);
        ResetHalf(turning);
        flipping = false;
    }

    static RectTransform Half(RectTransform[] a, int i) => a != null && i >= 0 && i < a.Length ? a[i] : null;

    static void ResetHalf(RectTransform r) { SetScale(r, 1f); }

    static void SetScale(RectTransform r, float x)
    {
        if (!r) return;
        r.localScale = new Vector3(Mathf.Clamp01(x), 1f, 1f);
        // a page gets darker as it turns away from you
        var img = r.GetComponent<Image>();
        if (img)
        {
            float shade = Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(x));
            img.color = new Color(shade, shade, shade, 1f) * PaperColor;
        }
    }

    public static readonly Color PaperColor = new Color32(248, 239, 214, 255);

    void Refresh()
    {
        if (prevButton) prevButton.interactable = page > 0;
        if (nextLabel) nextLabel.text = page >= PageCount - 1 ? "DONE" : "NEXT";
        if (dots != null)
            for (int i = 0; i < dots.Length; i++)
            {
                if (!dots[i]) continue;
                bool on = i == page;
                dots[i].color = on ? dotOn : dotOff;
                dots[i].rectTransform.localScale = Vector3.one * (on ? 1.45f : 1f);
            }
    }
}
