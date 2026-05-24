using UnityEngine;

// Central audio controller for the AR brushing game.
// Place on any persistent GO in the AR scene.
public class ARGameAudioManager : MonoBehaviour
{
    public static ARGameAudioManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] SessionManager sessionManager;
    [SerializeField] VirtualBrushController brushController;

    [Header("Soundtrack")]
    [Tooltip("Background music. Starts on session start, pauses on pause, stops on session end.")]
    [SerializeField] AudioClip soundtrackClip;
    [Range(0f, 1f)] [SerializeField] float soundtrackVolume = 0.5f;

    [Header("Bacteria Sounds")]
    [SerializeField] AudioClip bacteriaDeathClip;
    [SerializeField] AudioClip bacteriaBornClip;
    [Tooltip("Probability that the BORN sound actually plays (0..1). The death/impact sound " +
             "always plays so the brush feels responsive; this gate only thins the born sound.")]
    [Range(0f, 1f)] [SerializeField] float bornPlayChance = 0.2f;
    [Tooltip("Minimum seconds between consecutive bacteria-sound plays (per sound type).")]
    [SerializeField] float bacteriaSoundCooldown = 0.08f;

    [Header("Brushing Loop")]
    [SerializeField] AudioClip brushingClip;
    [SerializeField] float brushingVolume = 0.7f;

    AudioSource _sfxSource;
    AudioSource _brushSource;
    AudioSource _musicSource;
    float _deathTimer;
    float _bornTimer;
    bool  _musicPausedExplicitly;

    void Awake()
    {
        Instance = this;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.spatialBlend = 0f;
        _sfxSource.playOnAwake = false;

        _brushSource = gameObject.AddComponent<AudioSource>();
        _brushSource.spatialBlend = 0f;
        _brushSource.loop = true;
        _brushSource.playOnAwake = false;
        _brushSource.volume = brushingVolume;
        if (brushingClip != null) _brushSource.clip = brushingClip;

        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.spatialBlend = 0f;
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;
        _musicSource.volume = soundtrackVolume;
        if (soundtrackClip != null) _musicSource.clip = soundtrackClip;
    }

    void OnEnable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnSessionStarted += HandleSessionStarted;
            sessionManager.OnSessionEnded   += HandleSessionEndedOrFailed;
            sessionManager.OnSessionFailed  += HandleSessionEndedOrFailed;
        }
    }

    void OnDisable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnSessionStarted -= HandleSessionStarted;
            sessionManager.OnSessionEnded   -= HandleSessionEndedOrFailed;
            sessionManager.OnSessionFailed  -= HandleSessionEndedOrFailed;
        }
        _brushSource?.Stop();
        _musicSource?.Stop();
    }

    void Update()
    {
        if (_deathTimer > 0) _deathTimer -= Time.unscaledDeltaTime;
        if (_bornTimer  > 0) _bornTimer  -= Time.unscaledDeltaTime;

        // Brushing loop: play whenever brush animation is active.
        bool sessionOn  = sessionManager != null && sessionManager.IsSessionRunning;
        bool transition = sessionManager != null && sessionManager.IsInTransition;
        bool paused     = sessionManager != null && sessionManager.IsPaused;
        bool manualPause = Time.timeScale == 0f;
        bool isBrushing = sessionOn && !transition && !paused && !manualPause && brushController != null
            && (brushController.IsMoving || brushController.GuidedMode);

        if (isBrushing && !_brushSource.isPlaying)
            _brushSource.Play();
        else if (!isBrushing && _brushSource.isPlaying)
            _brushSource.Stop();

        // Soundtrack: pause whenever the game is paused (face-loss or manual) and resume otherwise.
        if (_musicSource.clip != null && sessionOn)
        {
            bool shouldPlay = !paused && !manualPause;
            if (shouldPlay && !_musicSource.isPlaying)
            {
                _musicSource.UnPause();
                if (!_musicSource.isPlaying) _musicSource.Play();
            }
            else if (!shouldPlay && _musicSource.isPlaying)
            {
                _musicSource.Pause();
            }
        }
    }

    // ── Session lifecycle ───────────────────────────────────────────────────

    void HandleSessionStarted()
    {
        if (_musicSource != null && _musicSource.clip != null)
        {
            _musicSource.time = 0f;
            _musicSource.Play();
        }
    }

    void HandleSessionEndedOrFailed()
    {
        if (_musicSource != null) _musicSource.Stop();
        if (_brushSource != null) _brushSource.Stop();
    }

    // ── Bacteria sounds (called by Bacteria.cs and BacteriaSpawner.cs) ───────

    public void PlayBacteriaDeath()
    {
        if (bacteriaDeathClip == null) return;
        if (_deathTimer > 0) return;
        // The brush impact sound always plays — players need consistent feedback when they
        // successfully clean a bacteria. Only the short cooldown limits stacking.
        _deathTimer = bacteriaSoundCooldown;
        _sfxSource.PlayOneShot(bacteriaDeathClip);
    }

    public void PlayBacteriaBorn()
    {
        if (bacteriaBornClip == null) return;
        if (_bornTimer > 0) return;
        // Spawn sound thinned by probability — bacteria born can be very chatty otherwise.
        if (Random.value > bornPlayChance) return;
        _bornTimer = bacteriaSoundCooldown;
        _sfxSource.PlayOneShot(bacteriaBornClip);
    }
}
