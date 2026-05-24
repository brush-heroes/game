using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum MouthZone
{
    LowerExteriorLeft,    // 1
    LowerExteriorRight,   // 2
    UpperExteriorLeft,    // 3
    UpperExteriorRight,   // 4
    LowerInteriorLeft,    // 5
    LowerInteriorRight,   // 6
    UpperInteriorLeft,    // 7
    UpperInteriorRight,   // 8
    LowerSurface,         // 9
    UpperSurface,         // 10
    Tongue                // 11
}

[Serializable]
public struct SessionStep
{
    public MouthZone zone;
    public float duration;
    public string instructionText;
}

[Serializable]
public class SessionStepChangedEvent : UnityEvent<SessionStep, int> { }

public class SessionManager : MonoBehaviour
{
    [SerializeField] List<SessionStep> sessionSteps = new List<SessionStep>();
    [SerializeField] bool autoStart = false;
    [SerializeField] BacteriaSpawner bacteriaSpawner;

    [Header("Time Limit")]
    [Tooltip("Total seconds of active brushing time before the session fails. 0 = no limit (used in Guided mode). " +
             "Default is 11 zones × 18 s = 198 s. Sign phases (paused) do not count.")]
    [SerializeField] float totalTimeLimit = 198f;

    [Header("Zone Transition (sign phase)")]
    [Tooltip("Seconds during which the upcoming zone's sign is displayed and the brushing timer is paused.")]
    [SerializeField] float zoneTransitionDuration = 3f;

    [Header("Unity Events (optional)")]
    [SerializeField] SessionStepChangedEvent onStepChangedUnity;
    [SerializeField] UnityEvent onSessionStartedUnity;
    [SerializeField] UnityEvent onSessionEndedUnity;
    [SerializeField] UnityEvent onSessionFailedUnity;

    int currentStepIndex;
    float stepTimer;
    float totalSessionTime;
    bool completedAllSteps;
    bool _transitionPending;

    [Header("Debug")]
    [SerializeField] int debugCurrentStepIndex;
    [SerializeField] float debugTotalSessionTime;
    [SerializeField] float debugRemainingTime;

    public bool IsSessionRunning { get; private set; }
    public bool IsInTransition   { get; private set; }
    public bool IsPaused         { get; private set; }
    public int  CurrentStepIndex => currentStepIndex;
    public MouthZone CurrentActiveZone => GetCurrentStep().zone;
    public MouthZone CurrentZone       => CurrentActiveZone;
    public string    CurrentInstructionText => GetCurrentStep().instructionText;
    public float     RemainingTime => totalTimeLimit > 0 ? Mathf.Max(0f, totalTimeLimit - totalSessionTime) : 0f;
    public bool      IsSessionComplete { get; private set; }
    public float     TotalSessionTime  => totalSessionTime;

    // Settable at runtime so GuidedModeController can disable the timer.
    public float TotalTimeLimit { get => totalTimeLimit; set => totalTimeLimit = value; }

    public event Action<SessionStep, int> OnStepChanged;
    public event Action OnSessionStarted;
    public event Action OnSessionEnded;
    public event Action OnSessionFailed;
    // Fires with a step right before its sign phase begins (also fires for the very first step
    // so the sign is shown at session start). Subscribers update the sign overlay UI.
    public event Action<SessionStep> OnZoneComplete;

    public UnityEvent<string> OnInstructionChanged = new UnityEvent<string>();

    void Awake()   => EnsureBacteriaSpawnerReference();
    void Start()
    {
        EnsureBacteriaSpawnerReference();
        PopulateDefaultStepsIfEmpty();
        if (autoStart) StartSession();
    }

    void EnsureBacteriaSpawnerReference()
    {
        if (bacteriaSpawner != null) return;
        bacteriaSpawner = FindObjectOfType<BacteriaSpawner>();
        if (bacteriaSpawner == null)
            Debug.LogError("[SessionManager] No BacteriaSpawner found.");
    }

    void Update()
    {
        debugCurrentStepIndex = currentStepIndex;
        debugTotalSessionTime = totalSessionTime;
        debugRemainingTime    = RemainingTime;
    }

    void LateUpdate()
    {
        if (!IsSessionRunning) return;
        if (IsPaused) return;
        // Pause the brushing timer while the zone sign is being displayed.
        if (IsInTransition) return;

        totalSessionTime += Time.deltaTime;
        stepTimer        += Time.deltaTime;

        if (_transitionPending) return;

        // Time-based zone advance: each zone lasts `step.duration` seconds. The session ends
        // ONLY when all zones complete (no time-limit fail). Early completion (all bacteria
        // cleaned in this zone) also advances. Players can never fail by running out of time —
        // they simply get a lower score by not cleaning everything.
        SessionStep currentStep = GetCurrentStep();
        bool durationElapsed = currentStep.duration > 0 && stepTimer >= currentStep.duration;
        bool zoneFinishedEarly = bacteriaSpawner != null && bacteriaSpawner.IsZoneComplete(CurrentZone);

        if (durationElapsed || zoneFinishedEarly)
        {
            _transitionPending = true;
            StartCoroutine(AdvanceCoroutine());
        }
    }

    IEnumerator AdvanceCoroutine()
    {
        int nextIndex = currentStepIndex + 1;
        if (nextIndex >= sessionSteps.Count)
        {
            // Last zone finished — end the session successfully (no sign phase).
            completedAllSteps = true;
            _transitionPending = false;
            EndSession();
            yield break;
        }

        // Advance index now so OnZoneComplete reports the upcoming zone consistently.
        currentStepIndex = nextIndex;
        yield return ShowSignThenStartZone();
        _transitionPending = false;
    }

    /// <summary>
    /// Pauses the brushing timer, shows the sign for the current step for
    /// <see cref="zoneTransitionDuration"/> seconds, then starts that zone's brushing phase.
    /// </summary>
    IEnumerator ShowSignThenStartZone()
    {
        IsInTransition = true;

        SessionStep step = GetCurrentStep();
        OnZoneComplete?.Invoke(step);

        if (zoneTransitionDuration > 0f)
            yield return new WaitForSeconds(zoneTransitionDuration);

        IsInTransition = false;
        stepTimer = 0f;
        NotifyCurrentStepChanged();
    }

    // ── Session lifecycle ────────────────────────────────────────────────────

    public void StartSession()
    {
        PopulateDefaultStepsIfEmpty();
        if (sessionSteps == null || sessionSteps.Count == 0)
        {
            Debug.LogWarning("[SessionManager] Cannot start: no steps defined.");
            return;
        }
        if (IsSessionRunning) return;

        ScoreManager.instance?.ResetSession();
        IsSessionRunning  = true;
        IsSessionComplete = false;
        completedAllSteps = false;
        IsInTransition    = false;
        IsPaused          = false;
        _transitionPending = false;
        currentStepIndex  = 0;
        totalSessionTime  = 0f;
        stepTimer         = 0f;

        Debug.Log("[SessionManager] Session started.");
        OnSessionStarted?.Invoke();
        onSessionStartedUnity?.Invoke();

        // Show the sign for the first zone before brushing starts.
        StartCoroutine(ShowSignThenStartZone());
    }

    /// <summary>
    /// Manually skip to the next step (used by guided mode or tests). Bypasses the sign phase.
    /// </summary>
    public void AdvanceToNextStep()
    {
        if (!IsSessionRunning) return;

        currentStepIndex++;
        if (currentStepIndex >= sessionSteps.Count)
        {
            currentStepIndex  = sessionSteps.Count - 1;
            completedAllSteps = true;
            EndSession();
            return;
        }
        NotifyCurrentStepChanged();
    }

    public void Pause()
    {
        if (!IsSessionRunning || IsPaused) return;
        IsPaused = true;
        Debug.Log("[SessionManager] Session paused.");
    }

    public void Resume()
    {
        if (!IsSessionRunning || !IsPaused) return;
        IsPaused = false;
        Debug.Log("[SessionManager] Session resumed.");
    }

    public void EndSession()
    {
        if (!IsSessionRunning) return;
        IsSessionRunning  = false;
        IsSessionComplete = completedAllSteps;
        stepTimer         = 0f;
        if (!IsSessionComplete) currentStepIndex = -1;
        Debug.Log($"[SessionManager] Session ended. Complete: {IsSessionComplete}");
        OnSessionEnded?.Invoke();
        onSessionEndedUnity?.Invoke();
    }

    public void FailSession()
    {
        if (!IsSessionRunning) return;
        IsSessionRunning  = false;
        IsSessionComplete = false;
        completedAllSteps = false;
        stepTimer         = 0f;
        Debug.Log("[SessionManager] Session FAILED — time limit exceeded.");
        OnSessionFailed?.Invoke();
        onSessionFailedUnity?.Invoke();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    void NotifyCurrentStepChanged()
    {
        SessionStep step = GetCurrentStep();
        stepTimer = 0f;
        Debug.Log($"[SessionManager] Step {currentStepIndex}: {step.zone} — \"{step.instructionText}\"");
        OnStepChanged?.Invoke(step, currentStepIndex);
        onStepChangedUnity?.Invoke(step, currentStepIndex);
        string instruction = EnsureNonEmptyInstruction(step.instructionText, step.zone);
        OnInstructionChanged?.Invoke(instruction);
    }

    public SessionStep GetCurrentStep()
    {
        if (sessionSteps == null || sessionSteps.Count == 0 ||
            currentStepIndex < 0 || currentStepIndex >= sessionSteps.Count)
            return default;
        return sessionSteps[currentStepIndex];
    }

    static string EnsureNonEmptyInstruction(string text, MouthZone zone)
        => string.IsNullOrEmpty(text) ? $"¡Sigue cepillando — {zone}!" : text;

    void PopulateDefaultStepsIfEmpty()
    {
        if (sessionSteps != null && sessionSteps.Count > 0) return;
        sessionSteps = new List<SessionStep>
        {
            NewStep(MouthZone.LowerExteriorLeft,  "¡Cepilla los dientes inferiores izquierdos por fuera!"),
            NewStep(MouthZone.LowerExteriorRight, "¡Cepilla los dientes inferiores derechos por fuera!"),
            NewStep(MouthZone.UpperExteriorLeft,  "¡Cepilla los dientes superiores izquierdos por fuera!"),
            NewStep(MouthZone.UpperExteriorRight, "¡Cepilla los dientes superiores derechos por fuera!"),
            NewStep(MouthZone.LowerInteriorLeft,  "¡Cepilla los dientes inferiores izquierdos por dentro!"),
            NewStep(MouthZone.LowerInteriorRight, "¡Cepilla los dientes inferiores derechos por dentro!"),
            NewStep(MouthZone.UpperInteriorLeft,  "¡Cepilla los dientes superiores izquierdos por dentro!"),
            NewStep(MouthZone.UpperInteriorRight, "¡Cepilla los dientes superiores derechos por dentro!"),
            NewStep(MouthZone.LowerSurface,       "¡Cepilla la superficie de los dientes inferiores!"),
            NewStep(MouthZone.UpperSurface,       "¡Cepilla la superficie de los dientes superiores!"),
            NewStep(MouthZone.Tongue,             "¡Cepilla la lengua!")
        };
    }

    static SessionStep NewStep(MouthZone zone, string instruction)
        => new SessionStep { zone = zone, duration = 18f, instructionText = instruction };
}
