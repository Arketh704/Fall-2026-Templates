using System.Collections;
using UnityEngine;

/// <summary>
/// Persistent background music player with crossfading.
/// Add to a GameObject in your first scene. It survives scene loads.
/// </summary>
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance { get; private set; }

    [Header("Music")]
    [SerializeField] private AudioClip[] playlist;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool shuffle = false;

    [Header("Settings")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
    [SerializeField] private float fadeDuration = 1.5f;

    private AudioSource sourceA;
    private AudioSource sourceB;
    private AudioSource active;
    private Coroutine fadeRoutine;
    private int index = -1;

    private void Awake()
    {
        // Singleton: keep only one music player across scenes
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        sourceA = CreateSource();
        sourceB = CreateSource();
        active = sourceA;
    }

    private void Start()
    {
        if (playOnStart && playlist.Length > 0) PlayNext();
    }

    private void Update()
    {
        // Advance to the next track when the current one finishes
        if (active.clip != null && !active.isPlaying && fadeRoutine == null)
            PlayNext();
    }

    private AudioSource CreateSource()
    {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = false;
        src.spatialBlend = 0f; // 2D sound
        src.volume = 0f;
        return src;
    }

    /// <summary>Play the next track in the playlist.</summary>
    public void PlayNext()
    {
        if (playlist.Length == 0) return;
        index = shuffle ? Random.Range(0, playlist.Length) : (index + 1) % playlist.Length;
        Play(playlist[index]);
    }

    /// <summary>Crossfade to a specific clip (e.g. boss music, menu music).</summary>
    public void Play(AudioClip clip)
    {
        if (clip == null || (active.clip == clip && active.isPlaying)) return;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(clip));
    }

    /// <summary>Fade out and stop.</summary>
    public void Stop()
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Crossfade(null));
    }

    /// <summary>Set music volume (0-1). Hook this to a settings slider.</summary>
    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
        if (fadeRoutine == null) active.volume = volume;
    }

    private IEnumerator Crossfade(AudioClip newClip)
    {
        AudioSource from = active;
        AudioSource to = (active == sourceA) ? sourceB : sourceA;

        if (newClip != null)
        {
            to.clip = newClip;
            to.volume = 0f;
            to.Play();
        }

        float startVolume = from.volume;
        for (float t = 0f; t < fadeDuration; t += Time.unscaledDeltaTime)
        {
            float k = t / fadeDuration;
            from.volume = Mathf.Lerp(startVolume, 0f, k);
            if (newClip != null) to.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }

        from.Stop();
        from.clip = null;
        from.volume = 0f;

        if (newClip != null)
        {
            to.volume = volume;
            active = to;
        }
        fadeRoutine = null;
    }
}
