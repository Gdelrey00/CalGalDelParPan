using System.Collections;
using UnityEngine;

public enum Sfx
{
    Shoot, Reload, Empty, EnemyHit, EnemyDie, PlayerHurt, Pickup, PowerUp, UiHover, UiClick,
    Fireball, EnemyShot, Explosion, BossRoar, DashWarn, LevelClear, GameOver, Victory, LevelStart, Typewriter,
    Heal, Reinforce, CompanionDown, Revive
}

// Persistent audio player: one music track (cross-faded) and a small pool of SFX voices.
// Lives across scenes; a duplicate in a newly loaded scene removes itself.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Tooltip("One clip per Sfx enum value, in enum order.")]
    public AudioClip[] sfxClips;
    public AudioClip menuMusic;
    public AudioClip bossMusic;
    public int voices = 12;

    AudioSource musicA, musicB;
    AudioSource[] pool;
    int next;
    float[] lastPlayed;
    Coroutine fade;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicA = gameObject.AddComponent<AudioSource>();
        musicB = gameObject.AddComponent<AudioSource>();
        foreach (var m in new[] { musicA, musicB })
        {
            m.loop = true;
            m.playOnAwake = false;
            m.volume = 0f;
        }
        pool = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            pool[i] = gameObject.AddComponent<AudioSource>();
            pool[i].playOnAwake = false;
        }
        lastPlayed = new float[System.Enum.GetValues(typeof(Sfx)).Length];
    }

    public static void Play(Sfx sfx, float volume = 1f, float pitchVariance = 0.06f)
    {
        if (Instance != null) Instance.PlayInternal(sfx, volume, pitchVariance);
    }

    void PlayInternal(Sfx sfx, float volume, float pitchVariance)
    {
        int id = (int)sfx;
        if (sfxClips == null || id >= sfxClips.Length || sfxClips[id] == null) return;
        // avoid machine-gun stacking of the same clip in one frame
        if (Time.unscaledTime - lastPlayed[id] < 0.035f) return;
        lastPlayed[id] = Time.unscaledTime;

        var src = pool[next];
        next = (next + 1) % pool.Length;
        src.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        src.volume = volume * GameSettings.SfxVolume;
        src.clip = sfxClips[id];
        src.Play();
    }

    public static void PlayMusic(AudioClip clip, float fadeTime = 0.8f)
    {
        if (Instance != null) Instance.PlayMusicInternal(clip, fadeTime);
    }

    void PlayMusicInternal(AudioClip clip, float fadeTime)
    {
        if (clip != null && musicA.clip == clip && musicA.isPlaying) return;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(CrossFade(clip, fadeTime));
    }

    IEnumerator CrossFade(AudioClip clip, float time)
    {
        // musicA is always the "current" source; swap roles
        var from = musicA;
        var to = musicB;
        musicA = to;
        musicB = from;
        to.clip = clip;
        to.volume = 0f;
        if (clip != null) to.Play();
        float startFrom = from.volume;
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, time));
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            to.volume = Mathf.Lerp(0f, GameSettings.MusicVolume, k);
            yield return null;
        }
        from.Stop();
        to.volume = clip != null ? GameSettings.MusicVolume : 0f;
        fade = null;
    }

    public static void StopMusic(float fadeTime = 0.6f) => PlayMusic(null, fadeTime);

    public void ApplyVolumes()
    {
        if (fade == null && musicA != null) musicA.volume = musicA.clip != null ? GameSettings.MusicVolume : 0f;
    }
}
