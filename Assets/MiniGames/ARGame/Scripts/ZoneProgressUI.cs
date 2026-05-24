using UnityEngine;
using UnityEngine.UI;

// Shows one dot per mouth zone in the HUD (11 zones in current configuration).
// Green = completed, yellow = active, gray = pending.
public class ZoneProgressUI : MonoBehaviour
{
    [SerializeField] SessionManager sessionManager;
    [Tooltip("One Image dot per zone, in session step order.")]
    [SerializeField] Image[] dots;

    [SerializeField] Color completedColor = new Color(0.20f, 0.85f, 0.20f, 1f);
    [SerializeField] Color activeColor    = new Color(1.00f, 0.85f, 0.10f, 1f);
    [SerializeField] Color pendingColor   = new Color(0.35f, 0.35f, 0.35f, 0.55f);

    int _currentStep = -1;
    bool[] _completed;

    void OnEnable()
    {
        if (sessionManager == null) return;
        sessionManager.OnSessionStarted += HandleStarted;
        sessionManager.OnStepChanged   += HandleStepChanged;
        sessionManager.OnSessionEnded  += HandleEnded;
        sessionManager.OnSessionFailed += HandleFailed;
    }

    void OnDisable()
    {
        if (sessionManager == null) return;
        sessionManager.OnSessionStarted -= HandleStarted;
        sessionManager.OnStepChanged   -= HandleStepChanged;
        sessionManager.OnSessionEnded  -= HandleEnded;
        sessionManager.OnSessionFailed -= HandleFailed;
    }

    void HandleStarted()
    {
        // Size the completion tracker to the number of dots wired in the inspector.
        int len = dots != null ? dots.Length : 0;
        if (_completed == null || _completed.Length != len)
            _completed = new bool[len];
        else
            System.Array.Clear(_completed, 0, _completed.Length);
        _currentStep = 0;
        Refresh();
    }

    void HandleStepChanged(SessionStep step, int stepIndex)
    {
        if (_completed != null && _currentStep >= 0 && _currentStep < _completed.Length)
            _completed[_currentStep] = true;
        _currentStep = stepIndex;
        Refresh();
    }

    void HandleEnded()
    {
        if (_completed != null && _currentStep >= 0 && _currentStep < _completed.Length)
            _completed[_currentStep] = true;
        _currentStep = -1;
        Refresh();
    }

    void HandleFailed()
    {
        _currentStep = -1;
        Refresh();
    }

    void Refresh()
    {
        if (dots == null) return;
        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == null) continue;
            if (_completed != null && i < _completed.Length && _completed[i])
                dots[i].color = completedColor;
            else if (i == _currentStep)
                dots[i].color = activeColor;
            else
                dots[i].color = pendingColor;
        }
    }
}
