using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "CHOOSE YOUR SIEGE WEAPON": three cards (Cannon, Catapult, Trebuchet) shown before a player builds.
/// Mouse: click a card.  Keys: 1 / 2 / 3, or LEFT / RIGHT and ENTER.  Controller: D-pad and CROSS.
/// </summary>
public class SiegeChooser : MonoBehaviour
{
    GameObject root;
    Text header;
    readonly Image[] cards = new Image[3];
    readonly Image[] pictures = new Image[3];
    readonly Outline[] glows = new Outline[3];
    int current = -1, chosen = -1;
    Sprite[] pics;

    static readonly string[] Names = { "CANNON", "CATAPULT", "TREBUCHET" };
    static readonly string[] Info =
    {
        "Flat and fast shots.\nGreat for smashing walls head-on.",
        "A floaty lob over low walls.\nThe easiest to aim.",
        "Huge, high throws that come\ncrashing down hard (+50% damage).",
    };

    public static SiegeChooser Create(Transform hud, Font titleFont, Font bodyFont, Sprite panelSprite, Sprite[] weaponPictures)
    {
        var go = new GameObject("SiegeChooser", typeof(RectTransform));
        go.transform.SetParent(hud, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var c = go.AddComponent<SiegeChooser>();
        c.pics = weaponPictures;
        c.Build(titleFont, bodyFont, panelSprite);
        return c;
    }

    void Build(Font titleFont, Font bodyFont, Sprite panelSprite)
    {
        root = gameObject;
        var dim = gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.05f, 0.12f, 0.72f);
        dim.raycastTarget = true;

        // a parchment board with a gold rim
        var rim = NewImage("Rim", transform, null, new Vector2(1364f, 664f), new Vector2(0f, -10f));
        rim.color = new Color32(196, 146, 60, 255);
        var frame = NewImage("Frame", transform, null, new Vector2(1352f, 652f), new Vector2(0f, -10f));
        frame.color = new Color32(54, 70, 120, 255);
        var panel = NewImage("Panel", transform, null, new Vector2(1320f, 620f), new Vector2(0f, -10f));
        panel.color = new Color32(244, 232, 204, 255);

        header = NewText("Header", transform, titleFont, 44, new Color32(150, 40, 24, 255), new Vector2(1200f, 60f), new Vector2(0f, 250f));
        var sub = NewText("Sub", transform, bodyFont, 24, new Color32(110, 80, 50, 255), new Vector2(1200f, 34f), new Vector2(0f, 206f));
        sub.text = "Click a card  ·  keys 1 / 2 / 3  ·  controller: D-pad + CROSS";

        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 400f;
            var card = NewImage("Card_" + Names[i], transform, null, new Vector2(372f, 410f), new Vector2(x, -58f));
            card.color = new Color(0.98f, 0.94f, 0.84f);
            card.raycastTarget = true;
            var ol = card.gameObject.AddComponent<Outline>();
            ol.effectDistance = new Vector2(5f, -5f);
            glows[i] = ol;
            cards[i] = card;
            int idx = i;
            var b = card.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Pick(idx));

            var pic = NewImage("Picture", card.transform, null, new Vector2(310f, 210f), new Vector2(0f, 80f));
            pic.preserveAspect = true;
            pictures[i] = pic;
            var n = NewText("Name", card.transform, titleFont, 38, new Color32(150, 40, 24, 255), new Vector2(340f, 50f), new Vector2(0f, -58f));
            n.text = (i + 1) + "  " + Names[i];
            var d = NewText("Info", card.transform, bodyFont, 23, new Color32(70, 46, 26, 255), new Vector2(340f, 96f), new Vector2(0f, -140f));
            d.text = Info[i];
        }
        root.SetActive(false);
    }

    Image NewImage(string name, Transform parent, Sprite s, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = s;
        img.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return img;
    }

    Text NewText(string name, Transform parent, Font f, int size, Color c, Vector2 rect, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<Text>();
        t.font = f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size; t.color = c;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = 12;
        t.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = rect;
        rt.anchoredPosition = pos;
        return t;
    }

    void Pick(int i) { if (root.activeSelf) chosen = i; }

    void Highlight(int i)
    {
        current = i;
        for (int k = 0; k < 3; k++)
        {
            bool on = k == i;
            glows[k].effectColor = on ? new Color(1f, 0.78f, 0.2f) : new Color(0.45f, 0.32f, 0.2f, 0.6f);
            cards[k].rectTransform.localScale = Vector3.one * (on ? 1.06f : 1f);
            cards[k].color = on ? new Color(1f, 0.97f, 0.86f) : new Color(0.93f, 0.88f, 0.78f);
        }
    }

    /// <summary>Shows the cards for a team and waits for a choice. result[0] receives the weapon.</summary>
    public IEnumerator Choose(int team, string who, SiegeWeapon[] result)
    {
        header.text = who + "  ·  CHOOSE YOUR SIEGE WEAPON";
        for (int i = 0; i < 3; i++)
        {
            int pi = team * 3 + i;
            pictures[i].sprite = pics != null && pi < pics.Length ? pics[pi] : null;
            pictures[i].enabled = pictures[i].sprite != null;
        }
        chosen = -1;
        root.SetActive(true);
        transform.SetAsLastSibling();
        Highlight(Mathf.Clamp(PlayerPrefs.GetInt("CB_Weapon_" + team, 0), 0, 2));
        yield return null;
        while (chosen < 0)
        {
            for (int k = 1; k <= 3; k++) if (GameInput.NumberDown(k)) chosen = k - 1;
            if (GameInput.KeyDown(KeyCode.LeftArrow) || GameInput.KeyDown(KeyCode.A)) Highlight((current + 2) % 3);
            if (GameInput.KeyDown(KeyCode.RightArrow) || GameInput.KeyDown(KeyCode.D)) Highlight((current + 1) % 3);
            if (GameInput.KeyDown(KeyCode.Return) || GameInput.KeyDown(KeyCode.Space)) chosen = current;
            yield return null;
        }
        Highlight(chosen);
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.place, 0.9f);
        PlayerPrefs.SetInt("CB_Weapon_" + team, chosen);
        result[0] = (SiegeWeapon)chosen;
        yield return new WaitForSecondsRealtime(0.25f);
        root.SetActive(false);
    }
}
