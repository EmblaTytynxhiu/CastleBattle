using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// THE ROYAL SHOP, rebuilt with three pages:
///   UPGRADES  - forever (3 levels each), the old six plus GOLD MINE and ROYAL MEDIC
///   MATERIALS - extra pieces for your next level (mason's pack, wood / stone / metal / special bundles)
///   SUPPLIES  - extra lives, potions, ammo crates and gold scrolls for your next level
/// The game's own gold counter, message line and back / close buttons are kept.
/// </summary>
public class ShopPlus : MonoBehaviour
{
    ShopPanel sp;
    MainMenuController menu;
    RectTransform pageRoot;
    readonly List<Button> tabButtons = new List<Button>();
    int page;
    readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    static readonly Color CardColor = new Color(1f, 0.95f, 0.82f, 1f);
    static readonly Color Brown = new Color(0.45f, 0.32f, 0.2f, 0.8f);
    static readonly Color TitleRed = new Color32(150, 40, 24, 255);
    static readonly Color Body = new Color32(70, 50, 40, 255);
    static readonly Color Green = new Color32(40, 110, 60, 255);
    static readonly string[] PageNames = { "UPGRADES", "MATERIALS", "SUPPLIES" };

    public static void Attach(MainMenuController m)
    {
        if (m == null || m.shopPanel == null) return;
        var panel = m.shopPanel.GetComponent<ShopPanel>();
        if (panel == null || m.shopPanel.GetComponent<ShopPlus>() != null) return;
        var plus = m.shopPanel.AddComponent<ShopPlus>();
        plus.sp = panel;
        plus.menu = m;
        plus.Build();
    }

    void Build()
    {
        // keep the pictures of the old six cards, then take the old cards away
        foreach (Transform child in AllChildren(sp.transform))
            if (child.name.StartsWith("Upgrade_"))
            {
                var ic = child.Find("Icon");
                var img = ic != null ? ic.GetComponent<Image>() : null;
                if (img != null && img.sprite != null) icons[child.name.Substring(8)] = img.sprite;
            }
        foreach (Transform child in AllChildren(sp.transform))
            if (child.name.StartsWith("Upgrade_")) Destroy(child.gameObject);
        sp.buyButtons = new Button[0];
        sp.buyLabels = new Text[0];
        sp.pips = new Image[0];

        icons["GoldMine"] = StoryUI.Art("shop_goldmine");
        icons["RoyalMedic"] = StoryUI.Art("shop_medic");
        icons["ExtraLife"] = StoryUI.Art("shop_life");
        icons["KingPotion"] = StoryUI.Art("shop_potion");
        icons["AmmoCrate"] = StoryUI.Art("shop_crate");
        icons["GoldScroll"] = StoryUI.Art("shop_scroll");
        icons["MasonPack"] = StoryUI.Art("shop_mason");
        var ap = menu.armyPanel;
        if (ap != null)
        {
            icons["WoodBundle"] = First(ap.woodIcons);
            icons["StoneBundle"] = First(ap.stoneIcons);
            icons["MetalBundle"] = First(ap.metalIcons);
            icons["SpecialBundle"] = First(ap.specialIcons);
        }

        var parent = sp.transform;
        // three tabs under the gold counter
        for (int i = 0; i < PageNames.Length; i++)
        {
            int k = i;
            var b = StoryUI.TextButton("ShopTab_" + PageNames[i], parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                       new Vector2(300f, 62f), PageNames[i], new Color(0.55f, 0.36f, 0.2f), Color.white, 32);
            ((RectTransform)b.transform).anchoredPosition = new Vector2(-330f + i * 330f, 188f);
            b.onClick.AddListener(() => ShowPage(k));
            tabButtons.Add(b);
        }
        pageRoot = StoryUI.Rect("ShopPage", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        pageRoot.sizeDelta = Vector2.zero;
        // keep the message line and the back / close buttons on top
        foreach (var n in new[] { "Message", "BackButton", "CloseButton" })
        {
            var t = sp.transform.Find(n);
            if (t != null) t.SetAsLastSibling();
        }
        ShowPage(0);
    }

    void OnEnable() { if (pageRoot != null) ShowPage(page); }

    static Sprite First(Sprite[] list)
    {
        if (list == null) return null;
        foreach (var s in list) if (s != null) return s;
        return null;
    }

    static List<Transform> AllChildren(Transform t)
    {
        var l = new List<Transform>();
        for (int i = 0; i < t.childCount; i++) l.Add(t.GetChild(i));
        return l;
    }

    void ShowPage(int p)
    {
        page = p;
        for (int i = 0; i < tabButtons.Count; i++)
        {
            var img = tabButtons[i].targetGraphic as Image;
            if (img) img.color = i == p ? new Color(0.85f, 0.25f, 0.15f) : new Color(0.55f, 0.36f, 0.2f);
        }
        for (int i = pageRoot.childCount - 1; i >= 0; i--) Destroy(pageRoot.GetChild(i).gameObject);
        int slot = 0;
        if (p == 0)
            for (int i = 0; i < Shop.All.Length; i++) UpgradeCard(Shop.All[i], slot++);
        else
            foreach (var d in Shop.Supplies)
                if (d.material == (p == 1)) SupplyCard(d, slot++);
        sp.Refresh();                                       // the gold counter
    }

    // 4 cards in a row, two rows
    RectTransform Card(string name, int slot)
    {
        var pos = new Vector2(-510f + (slot % 4) * 340f, 35f - (slot / 4) * 232f);
        var card = StoryUI.Box(name, pageRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(325f, 220f), pos);
        StoryUI.Img(card, null, CardColor);
        var ol = card.gameObject.AddComponent<Outline>();
        ol.effectColor = Brown; ol.effectDistance = new Vector2(3f, -3f);
        return card;
    }

    void Texts(RectTransform card, Sprite icon, string title, string info, string line, Color lineColor)
    {
        var ic = StoryUI.Box("Icon", card, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, 84f), new Vector2(10f, -10f));
        var img = StoryUI.Img(ic, icon, icon != null ? Color.white : new Color(0, 0, 0, 0));
        img.preserveAspect = true;
        var t = StoryUI.Txt("Title", card, new Vector2(0f, 1f), new Vector2(1f, 1f), title, 26, TitleRed, TextAnchor.MiddleLeft);
        t.rectTransform.offsetMin = new Vector2(102f, -46f); t.rectTransform.offsetMax = new Vector2(-8f, -8f);
        var inf = StoryUI.Txt("Info", card, new Vector2(0f, 1f), new Vector2(1f, 1f), info, 19, Body, TextAnchor.UpperLeft, FontStyle.Normal);
        inf.rectTransform.offsetMin = new Vector2(102f, -112f); inf.rectTransform.offsetMax = new Vector2(-8f, -48f);
        var l = StoryUI.Txt("Line", card, new Vector2(0f, 0f), new Vector2(1f, 0f), line, 20, lineColor, TextAnchor.MiddleLeft);
        l.rectTransform.offsetMin = new Vector2(12f, 66f); l.rectTransform.offsetMax = new Vector2(-8f, 96f);
    }

    Button BuyButton(RectTransform card, string label, bool can)
    {
        var b = StoryUI.TextButton("Buy", card, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(290f, 50f), label,
                                   can ? new Color(0.2f, 0.6f, 0.3f) : new Color(0.55f, 0.5f, 0.5f), Color.white, 28);
        ((RectTransform)b.transform).anchoredPosition = new Vector2(0f, 10f);
        return b;
    }

    void UpgradeCard(Shop.Def d, int slot)
    {
        var card = Card("Upgrade_" + d.id, slot);
        int lvl = Shop.LevelOf(d.id), cost = Shop.NextCost(d.id);
        Sprite icon; icons.TryGetValue(d.id.ToString(), out icon);
        Texts(card, icon, d.title, d.info, "LEVEL " + lvl + "/" + Shop.MaxLevel + "  ·  " + d.per, lvl >= Shop.MaxLevel ? TitleRed : Green);
        var b = BuyButton(card, cost < 0 ? "MAX" : "BUY  " + cost + " GOLD", cost >= 0 && Shop.Gold >= cost);
        int index = System.Array.IndexOf(Shop.All, d);
        b.onClick.AddListener(() =>
        {
            int before = Shop.LevelOf(d.id);
            sp.Buy(index);                                  // the game's own buy (gold, sounds, message)
            if (Shop.LevelOf(d.id) != before || cost < 0) ShowPage(page); else sp.Refresh();
        });
    }

    void SupplyCard(Shop.SupplyDef d, int slot)
    {
        var card = Card("Supply_" + d.id, slot);
        int owned = Shop.Owned(d.id);
        Sprite icon; icons.TryGetValue(d.id.ToString(), out icon);
        Texts(card, icon, d.title, d.info, "OWNED: " + owned + (owned >= Shop.MaxStock ? "  (FULL)" : ""), owned > 0 ? Green : Body);
        bool full = owned >= Shop.MaxStock;
        var b = BuyButton(card, full ? "FULL" : "BUY  " + d.cost + " GOLD", !full && Shop.Gold >= d.cost);
        b.onClick.AddListener(() =>
        {
            if (Shop.BuySupply(d.id)) Say(d.title + " bought!  You have " + Shop.Owned(d.id) + "  ·  used in your next level", true);
            else if (full) Say("You can carry " + Shop.MaxStock + " at most - use some in a level first!", false);
            else Say("Not enough gold - win more levels (3 stars pay best)!", false);
            ShowPage(page);
        });
    }

    void Say(string s, bool good)
    {
        sp.Say(s);
        var clip = good ? sp.buySound : sp.failSound;
        if (clip) AudioSource.PlayClipAtPoint(clip, Camera.main ? Camera.main.transform.position : Vector3.zero, MainMenuController.SfxVolume);
    }
}
