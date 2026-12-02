using UnityEngine;
using UnityEngine.UI;

/// <summary>Plays a list of sprites on a UI Image (used for the moving Kings in HOW TO PLAY).</summary>
[RequireComponent(typeof(Image))]
public class UIFrameAnimation : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;
    [Tooltip("Seconds to hold the last frame before starting again (for one-shot animations like the fall).")]
    public float holdAtEnd;

    Image img;
    float timer;

    void Awake() { img = GetComponent<Image>(); }

    void OnEnable() { timer = 0f; Apply(); }

    void Update()
    {
        timer += Time.unscaledDeltaTime;
        Apply();
    }

    void Apply()
    {
        if (img == null || frames == null || frames.Length == 0) return;
        float cycle = frames.Length / Mathf.Max(0.1f, fps) + holdAtEnd;
        float t = timer % cycle;
        int i = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(t * fps));
        if (frames[i]) img.sprite = frames[i];
    }
}
