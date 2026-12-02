using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// TUTORIAL: a box with step-by-step instructions. GameManager starts it in the tutorial match;
/// each step waits until the player has done it (placed pieces, turned one, moved the King, aimed, fired...).
/// </summary>
public class TutorialGuide : MonoBehaviour
{
    public bool BuildDone { get; private set; }

    GameManager gm;
    RectTransform box;
    Text stepText, bodyText;
    Image boxImage;
    float pulse;


    public static TutorialGuide Create(GameManager gm, Transform hud, Font font, Sprite boxSprite)
    {
        var go = new GameObject("TutorialGuide", typeof(RectTransform));
        go.transform.SetParent(hud, false);
        var g = go.AddComponent<TutorialGuide>();
        g.gm = gm;
        g.Build(font, boxSprite);
        return g;
    }

    void Build(Font font, Sprite boxSprite)
    {
        box = (RectTransform)transform;
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 1f);
        box.sizeDelta = new Vector2(880f, 132f);
        boxImage = gameObject.AddComponent<Image>();
        boxImage.sprite = boxSprite;
        boxImage.type = boxSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        boxImage.pixelsPerUnitMultiplier = 3f;
        boxImage.color = boxSprite != null ? new Color(0.3f, 0.2f, 0.12f, 0.93f) : new Color(0.2f, 0.13f, 0.08f, 0.9f);
        boxImage.raycastTarget = false;
        stepText = MakeText("Step", font, 22, new Color(1f, 0.82f, 0.4f), new Vector2(0f, 42f), new Vector2(840f, 28f));
        bodyText = MakeText("Body", font, 27, new Color(1f, 0.97f, 0.9f), new Vector2(0f, -14f), new Vector2(840f, 84f));
        gameObject.SetActive(false);
    }

    Text MakeText(string name, Font font, int size, Color c, Vector2 pos, Vector2 rect)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(transform, false);
        var t = go.GetComponent<Text>();
        t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.color = c;
        t.alignment = TextAnchor.MiddleCenter;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMaxSize = size;
        t.resizeTextMinSize = 14;
        t.raycastTarget = false;
        go.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = rect;
        rt.anchoredPosition = pos;
        return t;
    }

    const int Steps = 7;

    void Show(int step, string text, bool building)
    {
        gameObject.SetActive(true);
        // building: over the build grid on the left; battle: centred under the banner
        box.anchoredPosition = building ? new Vector2(-470f, -200f) : new Vector2(0f, -205f);
        stepText.text = step > 0 ? "TUTORIAL  ·  STEP " + step + " OF " + Steps : "TUTORIAL";
        bodyText.text = text;
        pulse = 1f;
        if (GameAssets.I != null) AudioManager.Play(GameAssets.I.powerUpSfx, 0.35f, 0f);
    }

    public void Hide() { gameObject.SetActive(false); }

    void Update()
    {
        if (pulse <= 0f) return;
        pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 2.5f);
        float s = 1f + 0.06f * Mathf.Sin(pulse * Mathf.PI);
        box.localScale = new Vector3(s, s, 1f);
    }

    static string K(string s) => "<color=#FFD15C><b>" + s + "</b></color>";

    /// <summary>The build steps (the player's castle is 'bm').</summary>
    public IEnumerator BuildSteps(BuildManager bm)
    {
        int start = bm.PieceCount;
        while (bm.PieceCount < start + 3)
        {
            Show(1, "Let's build! Pick a piece in " + K("RESOURCES") + " on the right, then click inside your square to place it.  " +
                    K((bm.PieceCount - start) + " / 3") + " pieces", true);
            int n = bm.PieceCount;
            while (bm.PieceCount == n) yield return null;
        }
        Show(2, "Pieces can turn! Pick a long piece, press " + K("R") + " or roll the " + K("MOUSE WHEEL") + " to turn it, then place it.", true);
        int rot = bm.RotatedPieces;
        while (bm.RotatedPieces == rot) yield return null;
        Show(3, "Now hide your King. " + K("CLICK HIM") + " (or press " + K("K") + "), then click where he should stand - behind your wall.", true);
        int moves = bm.KingMoves;
        while (bm.KingMoves == moves) yield return null;
        BuildDone = true;
        Show(4, "Great castle! Add more pieces if you like, then press " + K("READY") + ".", true);
    }

    /// <summary>Called when READY is pressed too early.</summary>
    public void NotYet()
    {
        if (bodyText && !bodyText.text.StartsWith("<color=#FF9B7A>"))
            bodyText.text = "<color=#FF9B7A>Not yet!</color>  " + bodyText.text;
        pulse = 1f;
    }

    /// <summary>The first battle turn: aim, pick ammo, fire.</summary>
    public IEnumerator BattleSteps(CannonController cannon, Transform support)
    {
        cannon.RequireTutorialStoneBall = cannon.HasAmmo(CannonController.TutorialAmmo);
        TextMesh targetMarker = null;
        if (support)
        {
            var marker = new GameObject("Tutorial support target");
            marker.transform.SetParent(support, false);
            marker.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            targetMarker = marker.AddComponent<TextMesh>();
            targetMarker.text = "▼";
            targetMarker.anchor = TextAnchor.MiddleCenter;
            targetMarker.fontSize = 90;
            targetMarker.characterSize = 0.12f;
            targetMarker.color = new Color32(255, 212, 92, 255);
            marker.GetComponent<MeshRenderer>().sortingOrder = 50;
        }
        while (!cannon.HasFired)
        {
            bool needsAmmo = cannon.RequireTutorialStoneBall && cannon.selectedAmmo != CannonController.TutorialAmmo;
            if (needsAmmo)
                Show(5, "Select the " + K("STONE BALL") + " in the ammo bar" +
                    (GameSettings.Controls == ControlScheme.Gamepad ? " with L1 / R1." : " or press 2.") + " It hits wood harder.", false);
            else
            {
                string aim = GameSettings.Controls == ControlScheme.Gamepad ? "Use the D-pad to aim and CROSS to fire." :
                    GameSettings.Keyboard && !GameSettings.Mouse ? "Use W/S for angle, A/D for power, then SPACE to fire." :
                    "Drag back from your cannon and release, or use the aim panel and FIRE.";
                Show(6, "Aim at the marked wooden support. " + aim, false);
            }
            do { yield return null; }
            while (!cannon.HasFired && needsAmmo ==
                (cannon.RequireTutorialStoneBall && cannon.selectedAmmo != CannonController.TutorialAmmo));
        }
        cannon.RequireTutorialStoneBall = false;
        if (targetMarker) Destroy(targetMarker.gameObject);
        Show(7, "Watch the tower settle after the shot. Your walls will protect your King on the enemy's turn.", false);
    }

    public IEnumerator FinalTip()
    {
        Show(0, "Keep firing until the enemy King " + K("FALLS") + " or his health bar is empty. Pop the bubbles for power-ups!", false);
        yield return new WaitForSeconds(6f);
        Hide();
    }
}
