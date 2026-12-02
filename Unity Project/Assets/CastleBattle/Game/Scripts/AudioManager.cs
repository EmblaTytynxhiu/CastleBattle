using System.Collections;
using UnityEngine;

/// <summary>
/// Plays sound effects, the music (with a smooth cross-fade between tracks) and one looping effect
/// (the drumroll before a final shot). Created automatically the first time a sound plays.
/// </summary>
public class AudioManager : MonoBehaviour
{
    static AudioManager inst;
    AudioSource[] sfx;
    AudioSource music, musicB, loop;
    int next;
    float duck = 1f, duckTarget = 1f;
    Coroutine fadeRoutine;

    /// <summary>Every sound effect played (clip, volume): the shot replay records these.</summary>
    public static System.Action<AudioClip, float> OnPlayed;

    static float MusicBase => PlayerPrefs.GetFloat("CB_MusicVolume", 0.8f) * 0.6f;

    static void Ensure()
    {
        if (inst != null) return;
        var go = new GameObject("AudioManager");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<AudioManager>();
        inst.sfx = new AudioSource[12];
        for (int i = 0; i < inst.sfx.Length; i++)
        {
            inst.sfx[i] = go.AddComponent<AudioSource>();
            inst.sfx[i].playOnAwake = false;
        }
        inst.music = MakeMusicSource(go);
        inst.musicB = MakeMusicSource(go);
        inst.loop = go.AddComponent<AudioSource>();
        inst.loop.loop = true;
        inst.loop.playOnAwake = false;
        inst.music.volume = MusicBase;
    }

    static AudioSource MakeMusicSource(GameObject go)
    {
        var s = go.AddComponent<AudioSource>();
        s.loop = true;
        s.playOnAwake = false;
        s.volume = 0f;
        return s;
    }

    public static void Play(AudioClip clip, float volume = 1f, float pitchVariation = 0.08f)
    {
        if (clip == null) return;
        Ensure();
        OnPlayed?.Invoke(clip, volume);
        PlayPitched(clip, volume, 1f + Random.Range(-pitchVariation, pitchVariation));
    }

    /// <summary>Plays an effect at an exact pitch (the slow-motion replay plays sounds deeper).</summary>
    public static void PlayPitched(AudioClip clip, float volume, float pitch)
    {
        if (clip == null) return;
        Ensure();
        var s = inst.sfx[inst.next];
        inst.next = (inst.next + 1) % inst.sfx.Length;
        s.pitch = pitch;
        s.PlayOneShot(clip, Mathf.Clamp01(volume) * MainMenuController.SfxVolume);
    }

    /// <summary>Starts a music track, fading out the old one (fade = 0: switch at once).</summary>
    public static void PlayMusic(AudioClip clip, float fade = 1.2f)
    {
        if (clip == null) return;
        Ensure();
        if (inst.music.clip == clip && inst.music.isPlaying) return;
        if (inst.fadeRoutine != null) inst.StopCoroutine(inst.fadeRoutine);
        inst.fadeRoutine = inst.StartCoroutine(inst.CrossFade(clip, fade));
    }

    IEnumerator CrossFade(AudioClip clip, float fade)
    {
        var old = music;
        music = musicB;
        musicB = old;
        music.clip = clip;
        music.time = 0f;
        music.volume = 0f;
        music.Play();
        float startOld = old.volume;
        for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
        {
            float k = t / fade;
            music.volume = MusicBase * duck * k;
            old.volume = startOld * (1f - k);
            yield return null;
        }
        music.volume = MusicBase * duck;
        old.Stop();
        old.volume = 0f;
        fadeRoutine = null;
    }

    public static void SetMusicVolume(float v)
    {
        if (inst != null && inst.fadeRoutine == null) inst.music.volume = v * 0.6f * inst.duck;
    }

    /// <summary>Makes the music quieter (0..1) for a moment, e.g. during the drumroll or the replay. 1 = normal.</summary>
    public static void DuckMusic(float level)
    {
        Ensure();
        inst.duckTarget = Mathf.Clamp01(level);
    }

    /// <summary>One looping effect (the drumroll). Starting another replaces it.</summary>
    public static void PlayLoop(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        Ensure();
        if (inst.loop.clip == clip && inst.loop.isPlaying) return;
        inst.loop.clip = clip;
        inst.loop.volume = volume * MainMenuController.SfxVolume;
        inst.loop.Play();
    }

    public static void StopLoop()
    {
        if (inst != null && inst.loop.isPlaying) inst.loop.Stop();
    }

    void Update()
    {
        if (Mathf.Approximately(duck, duckTarget)) return;
        duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 1.5f);
        if (fadeRoutine == null && music != null) music.volume = MusicBase * duck;
    }
}
