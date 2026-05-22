#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;

public class PerformanceMonitor : MonoBehaviour
{
    static PerformanceMonitor _instance;

    // ── Rolling FPS / frame-time ─────────────────────────────────────────────
    const int SAMPLE_COUNT = 60;
    readonly float[] _frameTimes = new float[SAMPLE_COUNT];
    int _frameIndex;
    int _frameCount;
    float _fpsAvg, _fpsMin, _fpsMax;
    float _frameAvgMs, _frameMinMs, _frameMaxMs;

    // ── Memory ───────────────────────────────────────────────────────────────
    float _totalAllocMB, _monoUsedMB, _totalReservedMB;

    // ── Reported metrics ─────────────────────────────────────────────────────
    float _startupMs            = -1f;
    float _arInitMs             = -1f;
    float _arTrackingIntervalMs = -1f;
    float _saveTimeMs           = -1f;
    float _inputLatencyMs       = -1f;

    static float _appStartTime;

    // ── Bootstrap ────────────────────────────────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void AutoCreate()
    {
        _appStartTime = Time.realtimeSinceStartup;
        var go = new GameObject("[PerformanceMonitor]");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<PerformanceMonitor>();
    }

    // ── Public static API (called by other scripts) ──────────────────────────

    public static void ReportStartupComplete()
    {
        if (_instance == null || _instance._startupMs >= 0f) return;
        _instance._startupMs = (Time.realtimeSinceStartup - _appStartTime) * 1000f;
        Debug.Log($"[PerfMonitor] Startup: {_instance._startupMs:F1}ms");
    }

    public static void ReportARInitTime(float ms)
    {
        if (_instance == null) return;
        _instance._arInitMs = ms;
        Debug.Log($"[PerfMonitor] AR init (first face): {ms:F1}ms");
    }

    public static void ReportARTrackingInterval(float ms)
    {
        if (_instance == null) return;
        _instance._arTrackingIntervalMs = ms;
    }

    public static void ReportSaveTime(float ms)
    {
        if (_instance == null) return;
        _instance._saveTimeMs = ms;
        Debug.Log($"[PerfMonitor] Save: {ms:F2}ms");
    }


    // ── Unity lifecycle ──────────────────────────────────────────────────────

    void OnEnable()
    {
        InputSystem.onEvent += OnInputEvent;
    }

    void OnDisable()
    {
        InputSystem.onEvent -= OnInputEvent;
    }

    void OnInputEvent(InputEventPtr eventPtr, InputDevice device)
    {
        if (!(device is Touchscreen)) return;
        double latency = InputState.currentTime - eventPtr.time;
        if (latency >= 0)
            _inputLatencyMs = (float)(latency * 1000.0);
    }

    void Start()
    {
        StartCoroutine(SampleMemoryLoop());
    }

    void Update()
    {
        _frameTimes[_frameIndex] = Time.unscaledDeltaTime;
        _frameIndex = (_frameIndex + 1) % SAMPLE_COUNT;
        _frameCount++;

        if (_frameCount % SAMPLE_COUNT == 0)
        {
            ComputeFrameStats();
            Debug.Log($"[PerfMonitor] FPS avg={_fpsAvg:F1} min={_fpsMin:F1} max={_fpsMax:F1} | Frame avg={_frameAvgMs:F1}ms min={_frameMinMs:F1}ms max={_frameMaxMs:F1}ms");
        }
    }

    void ComputeFrameStats()
    {
        float sum = 0f, min = float.MaxValue, max = float.MinValue;
        for (int i = 0; i < SAMPLE_COUNT; i++)
        {
            float t = _frameTimes[i];
            if (t <= 0f) continue;
            sum += t;
            if (t < min) min = t;
            if (t > max) max = t;
        }
        if (min == float.MaxValue) return;
        float avg = sum / SAMPLE_COUNT;
        _frameAvgMs = avg * 1000f;
        _frameMinMs = min * 1000f;
        _frameMaxMs = max * 1000f;
        _fpsAvg = avg  > 0f ? 1f / avg  : 0f;
        _fpsMin = max  > 0f ? 1f / max  : 0f;
        _fpsMax = min  > 0f ? 1f / min  : 0f;
    }

    IEnumerator SampleMemoryLoop()
    {
        var wait = new WaitForSecondsRealtime(5f);
        while (true)
        {
            yield return wait;
            _totalAllocMB    = Profiler.GetTotalAllocatedMemoryLong() / 1_048_576f;
            _monoUsedMB      = Profiler.GetMonoUsedSizeLong()         / 1_048_576f;
            _totalReservedMB = Profiler.GetTotalReservedMemoryLong()  / 1_048_576f;
            Debug.Log($"[PerfMonitor] Memory: Total={_totalAllocMB:F1}MB Mono={_monoUsedMB:F1}MB Reserved={_totalReservedMB:F1}MB");
        }
    }

    // ── On-screen overlay ────────────────────────────────────────────────────

    GUIStyle _boxStyle, _labelStyle, _buttonStyle;
    bool _stylesReady;

    void EnsureStyles()
    {
        if (_stylesReady) return;
        _stylesReady = true;

        var bg = new Texture2D(1, 1);
        bg.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.65f));
        bg.Apply();

        _boxStyle = new GUIStyle(GUI.skin.box);
        _boxStyle.normal.background = bg;

        int fs = Mathf.Max(22, Screen.height / 50);
        _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = fs };
        _labelStyle.normal.textColor = Color.white;

        _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = fs };
    }

    void OnGUI()
    {
        EnsureStyles();

        int fs     = _labelStyle.fontSize;
        int lineH  = fs + 8;
        int pad    = 12;
        int w      = fs * 20;
        int h      = pad * 2 + lineH * 9;

        GUI.Box(new Rect(pad, pad, w, h), GUIContent.none, _boxStyle);

        int x = pad * 2, y = pad + 4;

        DrawLine(ref y, lineH, x, w, $"FPS: {_fpsAvg:F1}  Frame: {_frameAvgMs:F1}ms  (min {_frameMinMs:F1} / max {_frameMaxMs:F1})");
        DrawLine(ref y, lineH, x, w, $"Mem: {_totalAllocMB:F1}MB  Mono: {_monoUsedMB:F1}MB  Rsv: {_totalReservedMB:F1}MB");
        DrawLine(ref y, lineH, x, w, $"Startup:       {Fmt(_startupMs)}");
        DrawLine(ref y, lineH, x, w, $"AR Init:       {Fmt(_arInitMs)}");
        DrawLine(ref y, lineH, x, w, $"AR Track upd:  {Fmt(_arTrackingIntervalMs)}");
        DrawLine(ref y, lineH, x, w, $"Save:          {FmtMs(_saveTimeMs, "F2")}");
        DrawLine(ref y, lineH, x, w, $"Input latency: {Fmt(_inputLatencyMs)}");

        y += 4;
        if (GUI.Button(new Rect(x, y, w - pad * 2, lineH + 4), "Share Report", _buttonStyle))
            ShareReport();
    }

    void DrawLine(ref int y, int lineH, int x, int w, string text)
    {
        GUI.Label(new Rect(x, y, w, lineH), text, _labelStyle);
        y += lineH;
    }

    static string Fmt(float ms)    => ms >= 0f ? $"{ms:F1}ms" : "—";
    static string FmtMs(float ms, string fmt) => ms >= 0f ? $"{ms.ToString(fmt)}ms" : "—";

    // ── Report & sharing ─────────────────────────────────────────────────────

    string BuildReport()
    {
        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine($"  \"timestamp\": \"{DateTime.UtcNow:o}\",");
        sb.AppendLine($"  \"device\": \"{SystemInfo.deviceModel}\",");
        sb.AppendLine($"  \"os\": \"{SystemInfo.operatingSystem}\",");
        sb.AppendLine($"  \"fps_avg\": {_fpsAvg:F2},");
        sb.AppendLine($"  \"fps_min\": {_fpsMin:F2},");
        sb.AppendLine($"  \"fps_max\": {_fpsMax:F2},");
        sb.AppendLine($"  \"frame_avg_ms\": {_frameAvgMs:F2},");
        sb.AppendLine($"  \"frame_min_ms\": {_frameMinMs:F2},");
        sb.AppendLine($"  \"frame_max_ms\": {_frameMaxMs:F2},");
        sb.AppendLine($"  \"memory_total_mb\": {_totalAllocMB:F2},");
        sb.AppendLine($"  \"memory_mono_mb\": {_monoUsedMB:F2},");
        sb.AppendLine($"  \"memory_reserved_mb\": {_totalReservedMB:F2},");
        sb.AppendLine($"  \"startup_ms\": {JsonNum(_startupMs)},");
        sb.AppendLine($"  \"ar_init_ms\": {JsonNum(_arInitMs)},");
        sb.AppendLine($"  \"ar_tracking_interval_ms\": {JsonNum(_arTrackingIntervalMs)},");
        sb.AppendLine($"  \"save_time_ms\": {JsonNum(_saveTimeMs)},");
        sb.AppendLine($"  \"input_latency_ms\": {JsonNum(_inputLatencyMs)}");
        sb.AppendLine("}");
        return sb.ToString();
    }

    static string JsonNum(float v) => v >= 0f ? v.ToString("F2") : "null";

    void ShareReport()
    {
        string report = BuildReport();

#if UNITY_ANDROID && !UNITY_EDITOR
        using var intent = new AndroidJavaObject("android.content.Intent");
        intent.Call<AndroidJavaObject>("setAction", "android.intent.action.SEND");
        intent.Call<AndroidJavaObject>("setType", "text/plain");
        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.SUBJECT", "BrushHeroes Perf Report");
        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", report);
        using var intentClass = new AndroidJavaClass("android.content.Intent");
        using var chooser = intentClass.CallStatic<AndroidJavaObject>("createChooser", intent, "Share Performance Report");
        using var player   = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        activity.Call("startActivity", chooser);
#else
        GUIUtility.systemCopyBuffer = report;
        Debug.Log("[PerfMonitor] Report copied to clipboard.");
#endif
        Debug.Log($"[PerfMonitor] Shared report:\n{report}");
    }

    void OnApplicationQuit()
    {
        Debug.Log($"[PerfMonitor] Final report:\n{BuildReport()}");
    }
}
#endif
