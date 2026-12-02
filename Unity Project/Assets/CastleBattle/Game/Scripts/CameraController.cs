using System.Collections;
using UnityEngine;

/// <summary>
/// Smoothly moves/zooms the orthographic camera:
///   building   close-up of the build grid
///   battle     both castles and the field between them
///   in flight  follows the cannonball, then glides back to the whole field
/// Also does the HIT EFFECTS (Settings): a short shake on explosions and slow motion on the knockout.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public static CameraController I;

    public float smooth = 3f;
    [Tooltip("How much closer the camera gets while following a shot (0.55 = a bit more than half the battle view).")]
    public float followZoom = 0.55f;

    Camera cam;
    Vector3 targetPos;
    float targetSize;

    // battle view (the camera returns here after following a shot)
    Vector3 battlePos;
    float battleSize;
    bool hasBattleView;
    Rect battleBounds;

    Transform follow;
    Transform track;                 // cinematic tracking (replay, kill cam): no limits, any zoom
    float trackSize;
    Vector2 trackOffset;
    /// <summary>How quickly the camera moves (1 = normal). The replay and kill cam make it snappier.</summary>
    public float speedBoost = 1f;
    float shakeTime, shakeAmount;
    Vector3 shakeOffset;
    Coroutine slowMo;

    void Awake()
    {
        I = this;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        targetPos = transform.position;
        targetSize = cam.orthographicSize;
    }

    /// <summary>Frame a build grid on the LEFT part of the screen (the RESOURCES panel sits on the right).</summary>
    public void ShowBuild(BuildManager bm)
    {
        follow = null;
        // room under the grid for the controls box, and above it for the banner
        const float below = 2.1f;
        float size = Mathf.Max(bm.rows * 0.5f + 1.9f, (bm.rows + below + 3.2f) * 0.5f, (bm.cols + 2f) / (cam.aspect * 0.9f));
        float viewW = size * 2f * cam.aspect;
        Vector2 c = bm.Center;
        targetPos = new Vector3(c.x + viewW * 0.24f, size - below, -10f);
        targetSize = size;
    }

    /// <summary>Show both castles and the field between them.</summary>
    public void ShowBattle(BuildManager left, BuildManager right)
    {
        follow = null;
        float minX = left.Origin.x - 2f, maxX = right.Origin.x + right.cols + 2f;
        float width = maxX - minX;
        float tallest = Mathf.Max(left.rows, right.rows) + 6f;
        // keep the bottom quarter of the screen as ground, so the aiming panel and ammo bar
        // never cover the castles (ground line at about 26 % of the screen height)
        const float groundShare = 0.26f;
        float size = Mathf.Max(width / (2f * cam.aspect), tallest / (2f * (1f - groundShare)));
        float below = size * 2f * groundShare;
        battlePos = new Vector3((minX + maxX) * 0.5f, size - below, -10f);
        battleSize = size;
        battleBounds = Rect.MinMaxRect(minX, -below, maxX, size * 2f - below);
        hasBattleView = true;
        targetPos = battlePos;
        targetSize = battleSize;
    }

    /// <summary>Back to the whole battlefield (after a shot).</summary>
    public void ShowBattleAgain()
    {
        follow = null;
        track = null;
        speedBoost = 1f;
        if (!hasBattleView) return;
        targetPos = battlePos;
        targetSize = battleSize;
    }

    /// <summary>Follow a flying cannonball until it is gone.</summary>
    public void Follow(Transform t)
    {
        if (!hasBattleView || t == null) return;
        track = null;
        follow = t;
    }

    /// <summary>Cinematic: look at a point with a zoom (orthographic size).</summary>
    public void FocusOn(Vector2 p, float size)
    {
        follow = null;
        track = null;
        targetPos = new Vector3(p.x, Mathf.Max(p.y, size * 0.55f - 1f), -10f);
        targetSize = size;
    }

    /// <summary>Cinematic: keep a moving object in view at this zoom (replay of the winning shot, kill cam).</summary>
    public void Track(Transform t, float size, Vector2 offset = default)
    {
        follow = null;
        track = t;
        trackSize = size;
        trackOffset = offset;
    }

    public bool IsTracking => track != null;

    public void SnapNow()
    {
        transform.position = targetPos;
        cam.orthographicSize = targetSize;
    }

    // ------------------------------------------------------------------ hit effects

    /// <summary>A short camera shake (explosions, big breaks). Off when HIT EFFECTS is off in Settings.</summary>
    public static void Shake(float amount, float duration = 0.35f)
    {
        if (I == null || !GameSettings.HitEffects) return;
        I.shakeAmount = I.shakeTime > 0f ? Mathf.Max(I.shakeAmount, amount) : amount;
        I.shakeTime = Mathf.Max(I.shakeTime, duration);
    }

    /// <summary>Slow motion for a moment (the shot that knocks a King over).</summary>
    public static void SlowMotion(float scale = 0.3f, float realSeconds = 0.6f)
    {
        if (I == null || !GameSettings.HitEffects) return;
        if (I.slowMo != null) I.StopCoroutine(I.slowMo);
        I.slowMo = I.StartCoroutine(I.SlowRoutine(scale, realSeconds));
    }

    IEnumerator SlowRoutine(float scale, float seconds)
    {
        if (Time.timeScale == 0f) yield break;          // paused
        Time.timeScale = scale;
        Time.fixedDeltaTime = 0.02f * scale;
        float t = 0f;
        while (t < seconds)
        {
            if (Time.timeScale == 0f) { yield return null; continue; }   // paused meanwhile: wait
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        if (Time.timeScale != 0f) Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
        slowMo = null;
    }

    void OnDestroy()
    {
        if (slowMo != null && Time.timeScale != 0f) Time.timeScale = 1f;
        Time.fixedDeltaTime = 0.02f;
    }

    // ------------------------------------------------------------------ update

    void LateUpdate()
    {
        if (track != null)
        {
            Vector2 p = (Vector2)track.position + trackOffset;
            targetPos = new Vector3(p.x, Mathf.Max(p.y, trackSize * 0.55f - 1f), -10f);
            targetSize = trackSize;
        }
        else if (follow != null)
        {
            float size = Mathf.Max(7f, battleSize * followZoom);
            float halfW = size * cam.aspect;
            Vector3 p = follow.position;
            // keep the view inside the battle area (never show below the ground strip)
            float x = Mathf.Clamp(p.x, battleBounds.xMin + halfW, battleBounds.xMax - halfW);
            float y = Mathf.Clamp(p.y, battleBounds.yMin + size, Mathf.Max(battleBounds.yMin + size, battleBounds.yMax - size));
            if (battleBounds.width < halfW * 2f) x = battleBounds.center.x;
            targetPos = new Vector3(x, y, -10f);
            targetSize = size;
        }

        float k = 1f - Mathf.Exp(-(follow != null ? smooth * 1.6f : smooth) * speedBoost * Time.unscaledDeltaTime);
        Vector3 basePos = transform.position - shakeOffset;
        basePos = Vector3.Lerp(basePos, targetPos, k);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, k);

        if (shakeTime > 0f && Time.timeScale > 0f)
        {
            shakeTime -= Time.unscaledDeltaTime;
            float a = shakeAmount * Mathf.Clamp01(shakeTime / 0.35f);
            shakeOffset = (Vector3)(Random.insideUnitCircle * a);
            if (shakeTime <= 0f) { shakeOffset = Vector3.zero; shakeAmount = 0f; }
        }
        else shakeOffset = Vector3.zero;
        transform.position = basePos + shakeOffset;
    }

}
