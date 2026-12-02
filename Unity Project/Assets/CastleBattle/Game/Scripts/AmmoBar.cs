using UnityEngine;
using UnityEngine.UI;

/// <summary>Ammo buttons at the bottom of the screen during the battle (also keys 1–9).</summary>
public class AmmoBar : MonoBehaviour
{
    public Image[] slots;
    public Image[] icons;
    public Text[] counts;
    public Sprite slotNormal, slotSelected, slotLocked;

    CannonController cannon;

    Text ammoHint;
    bool laidOut;

    public void Bind(CannonController c)
    {
        cannon = c;
        if (!laidOut)
        {
            EnsureSlots();
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i]) continue;
                var rect = slots[i].rectTransform;
                rect.sizeDelta = new Vector2(66f, 66f);
                rect.anchoredPosition = new Vector2((i - (slots.Length - 1) * 0.5f) * 69f, rect.anchoredPosition.y);
                if (icons[i]) icons[i].rectTransform.sizeDelta = new Vector2(44f, 44f);
                if (counts[i])
                {
                    counts[i].fontSize = 17;
                    counts[i].rectTransform.anchoredPosition = new Vector2(21f, -21f);
                }
                if (rect.Find("Key") is RectTransform key)
                {
                    key.anchoredPosition = new Vector2(-22f, 21f);
                    if (key.GetComponent<Text>() is Text text) text.fontSize = 16;
                }
            }
            laidOut = true;
        }
        if (!ammoHint && counts != null && counts.Length > 0 && counts[0])
        {
            ammoHint = new GameObject("Selected ammo hint", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var rect = ammoHint.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 133f);
            rect.sizeDelta = new Vector2(900f, 34f);
            ammoHint.font = counts[0].font;
            ammoHint.alignment = TextAnchor.MiddleCenter;
            ammoHint.fontSize = 21;
            ammoHint.color = new Color32(255, 224, 160, 255);
            ammoHint.raycastTarget = false;
            var shadow = ammoHint.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        }
    }

    /// <summary>The scene was built with fewer slots than there are ammo types now: add the missing ones.</summary>
    void EnsureSlots()
    {
        int kinds = Projectile.TypeCount;
        if (slots == null || slots.Length == 0 || slots.Length >= kinds || slots[slots.Length - 1] == null) return;
        int old = slots.Length;
        System.Array.Resize(ref slots, kinds);
        System.Array.Resize(ref icons, kinds);
        System.Array.Resize(ref counts, kinds);
        var model = slots[old - 1];
        for (int i = old; i < kinds; i++)
        {
            var copy = Instantiate(model.gameObject, model.transform.parent, false);
            copy.name = "Ammo_" + i;
            var img = copy.GetComponent<Image>();
            var b = copy.GetComponent<Button>();
            int idx = i;
            if (b != null) { b.onClick = new Button.ButtonClickedEvent(); b.onClick.AddListener(() => Select(idx)); }
            var icon = copy.transform.Find("Icon");
            var count = copy.transform.Find("Count");
            var key = copy.transform.Find("Key");
            slots[i] = img;
            icons[i] = icon != null ? icon.GetComponent<Image>() : null;
            if (icons[i] != null) icons[i].sprite = Projectile.Icon((AmmoType)i);
            counts[i] = count != null ? count.GetComponent<Text>() : null;
            var kt = key != null ? key.GetComponent<Text>() : null;
            if (kt != null) kt.text = i < 9 ? (i + 1).ToString() : "";
        }
    }

    public void Select(int i)
    {
        if (cannon != null && cannon.IsMyTurn) cannon.SelectAmmo(i);
    }

    void Update()
    {
        if (cannon == null) return;
        if (ammoHint)
        {
            ammoHint.enabled = cannon.IsHumanTurn;
            if (ammoHint.enabled) ammoHint.text = Projectile.AmmoHint(cannon.selectedAmmo);
        }
        for (int i = 0; i < slots.Length; i++)
        {
            bool has = cannon.HasAmmo((AmmoType)i);
            if (slots[i]) slots[i].sprite = !has ? slotLocked : ((int)cannon.selectedAmmo == i ? slotSelected : slotNormal);
            if (icons[i]) icons[i].color = has ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            if (counts[i])
            {
                counts[i].text = i == 0 ? "∞" : (i < cannon.ammo.Length ? cannon.ammo[i].ToString() : "0");
            }
        }
    }
}
