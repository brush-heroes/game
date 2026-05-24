using UnityEngine;

/// <summary>
/// Bridges the Dental Floss minijuego to PlayerDataManager. Listens to GameManager.GameEnded
/// and records the session (score + duration) to the player's local progress file.
/// </summary>
public class FlossSessionRecorder : MonoBehaviour
{
    [SerializeField] GameManager gameManager;

    float _sessionStartTime;
    bool  _recorded;

    void Awake()
    {
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>(true);
        _sessionStartTime = Time.unscaledTime;
    }

    void OnEnable()
    {
        if (gameManager == null) return;
        gameManager.GameEnded += HandleGameEnded;
    }

    void OnDisable()
    {
        if (gameManager == null) return;
        gameManager.GameEnded -= HandleGameEnded;
    }

    void HandleGameEnded()
    {
        if (_recorded) return;
        _recorded = true;

        int score    = gameManager != null ? gameManager.totalScore : 0;
        int duration = Mathf.RoundToInt(Time.unscaledTime - _sessionStartTime);
        PlayerDataManager.Instance.RecordSession(MinigameTypes.Seda, score, duration, true);
    }
}
