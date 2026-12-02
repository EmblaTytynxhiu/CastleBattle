using UnityEngine;
using UnityEngine.UI;

/// <summary>THE ROYAL SHOP screen (from the LEVELS screen): buy upgrades with the gold won in the levels.</summary>
public class ShopPanel : MonoBehaviour
{
    public Text goldText;
    public Button[] buyButtons;
    public Text[] buyLabels;
    public Image[] pips;              // 3 per upgrade
    public Text message;
    public Sprite pipOn, pipOff;
    public AudioClip buySound, failSound;
    float msgUntil;

    void OnEnable() { if (message) message.text = ""; Refresh(); }

    public void Buy(int index)
    {
        if (index < 0 || index >= Shop.All.Length) return;
        var d = Shop.All[index];
        int cost = Shop.NextCost(d.id);
        if (cost < 0) { Say("Already at the top level!"); return; }
        if (Shop.Buy(d.id))
        {
            Say(d.title + " is now level " + Shop.LevelOf(d.id) + "!");
            if (buySound) AudioSource.PlayClipAtPoint(buySound, Camera.main ? Camera.main.transform.position : Vector3.zero, MainMenuController.SfxVolume);
        }
        else
        {
            Say("Not enough gold - win more levels (3 stars pay best)!");
            if (failSound) AudioSource.PlayClipAtPoint(failSound, Camera.main ? Camera.main.transform.position : Vector3.zero, MainMenuController.SfxVolume);
        }
        Refresh();
    }

    public void Say(string s) { if (message) message.text = s; msgUntil = Time.unscaledTime + 3f; }

    void Update()
    {
        if (message && message.text != "" && Time.unscaledTime > msgUntil) message.text = "";
    }

    public void Refresh()
    {
        if (goldText) goldText.text = Shop.Gold + " GOLD";
        for (int i = 0; i < Shop.All.Length; i++)
        {
            var d = Shop.All[i];
            int lvl = Shop.LevelOf(d.id);
            int cost = Shop.NextCost(d.id);
            if (buyLabels != null && i < buyLabels.Length && buyLabels[i])
                buyLabels[i].text = cost < 0 ? "MAX" : "BUY  " + cost;
            if (buyButtons != null && i < buyButtons.Length && buyButtons[i])
            {
                var img = buyButtons[i].targetGraphic as Image;
                bool afford = cost >= 0 && Shop.Gold >= cost;
                if (img) img.color = cost < 0 ? new Color(0.75f, 0.75f, 0.8f) : afford ? Color.white : new Color(0.7f, 0.6f, 0.6f);
            }
            for (int k = 0; k < Shop.MaxLevel; k++)
            {
                int pi = i * Shop.MaxLevel + k;
                if (pips != null && pi < pips.Length && pips[pi])
                {
                    pips[pi].sprite = k < lvl ? pipOn : pipOff;
                    pips[pi].color = Color.white;
                }
            }
        }
    }
}
