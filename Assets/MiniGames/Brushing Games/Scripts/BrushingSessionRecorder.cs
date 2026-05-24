using UnityEngine;

/// <summary>
/// Bridges the brushing minijuego to PlayerDataManager so each finished session is saved
/// to the player's local progress file. Plug-in style — adding a similar recorder is the
/// only step needed to integrate a new minigame into the global progress system.
/// </summary>
public class BrushingSessionRecorder : MonoBehaviour
{
    [SerializeField] TongueGameManager tongueGameManager;

    float _sessionStartTime;
    bool  _recorded;

    void Awake()
    {
        if (tongueGameManager == null)
            tongueGameManager = FindObjectOfType<TongueGameManager>(true);
        _sessionStartTime = Time.unscaledTime;
    }

    void OnEnable()
    {
        if (tongueGameManager == null) return;
        // TongueGameCompleted fires after the full brushing sequence (including the second
        // tongue-cleaning level). That's the canonical "session finished" signal.
        tongueGameManager.TongueGameCompleted += HandleSessionCompleted;
    }

    void OnDisable()
    {
        if (tongueGameManager == null) return;
        tongueGameManager.TongueGameCompleted -= HandleSessionCompleted;
    }

    void HandleSessionCompleted()
    {
        if (_recorded) return;
        _recorded = true;

        int score    = BrushingScoreManager.Instance != null ? BrushingScoreManager.Instance.CurrentScore : 0;
        int duration = Mathf.RoundToInt(Time.unscaledTime - _sessionStartTime);
        PlayerDataManager.Instance.RecordSession(MinigameTypes.Cepillado, score, duration, true);
    }
}
