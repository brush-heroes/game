using System;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Wraps ARFaceManager to expose simple face-detection state and events.
/// Attach this to the same GameObject that has ARFaceManager.
/// </summary>
[RequireComponent(typeof(ARFaceManager))]
public class FaceTrackingManager : MonoBehaviour
{
    ARFaceManager _faceManager;

    public bool IsFaceTracked { get; private set; }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
    float _arSessionStartTime;
    bool  _arInitReported;
    float _lastFacesChangedTime;
#endif

    /// <summary>Fired when at least one face transitions from untracked → tracked.</summary>
    public event Action OnFaceDetected;

    /// <summary>Fired when all tracked faces are lost.</summary>
    public event Action OnFaceLost;

    void Awake()
    {
        _faceManager = GetComponent<ARFaceManager>();
    }

    void OnEnable()
    {
        _faceManager.facesChanged += HandleFacesChanged;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        _arSessionStartTime  = Time.realtimeSinceStartup;
        _arInitReported      = false;
        _lastFacesChangedTime = 0f;
#endif
    }

    void OnDisable()
    {
        _faceManager.facesChanged -= HandleFacesChanged;
    }

    void HandleFacesChanged(ARFacesChangedEventArgs args)
    {
        // AR Foundation 5.x re-detects faces automatically when they return to view.
        // We just need to track the current state correctly.
        bool hasTracked = false;
        foreach (ARFace face in _faceManager.trackables)
        {
            if (face.trackingState == TrackingState.Tracking)
            {
                hasTracked = true;
                break;
            }
        }

        bool prev = IsFaceTracked;
        IsFaceTracked = hasTracked;

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        if (hasTracked)
        {
            float now = Time.realtimeSinceStartup;
            if (_lastFacesChangedTime > 0f)
                PerformanceMonitor.ReportARTrackingInterval((now - _lastFacesChangedTime) * 1000f);
            _lastFacesChangedTime = now;
        }
#endif

        if (!prev && hasTracked)
        {
            Debug.Log("[FaceTrackingManager] Face detected.");
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (!_arInitReported)
            {
                _arInitReported = true;
                PerformanceMonitor.ReportARInitTime((Time.realtimeSinceStartup - _arSessionStartTime) * 1000f);
            }
#endif
            OnFaceDetected?.Invoke();
        }
        else if (prev && !hasTracked)
        {
            Debug.Log("[FaceTrackingManager] Face lost — will re-detect automatically when face returns.");
            OnFaceLost?.Invoke();
        }
    }
}
