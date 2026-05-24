using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Per-minigame history overlay shown inside MenuScene. Lists every saved session for a
/// given <see cref="MinigameTypes"/> with a top summary (streak, totals, average, best,
/// rating). Built around a row prefab that is cloned per session.
/// </summary>
public class HistoryPanel : MonoBehaviour
{
    [Header("Roots")]
    [SerializeField] GameObject panelRoot;   // Full overlay (background + content)
    [SerializeField] TMP_Text   titleText;

    [Header("Summary")]
    [SerializeField] TMP_Text streakValue;
    [SerializeField] TMP_Text totalValue;
    [SerializeField] TMP_Text averageValue;
    [SerializeField] TMP_Text bestValue;
    [SerializeField] TMP_Text sessionsValue;
    [SerializeField] Image    ratingIcon;
    [SerializeField] TMP_Text ratingLabel;

    [Header("Rating Sprites")]
    [SerializeField] Sprite ratingExcellent;
    [SerializeField] Sprite ratingGood;
    [SerializeField] Sprite ratingAverage;
    [SerializeField] Sprite ratingNeedsWork;

    [Header("List")]
    [SerializeField] Transform listContent;        // ScrollView content
    [SerializeField] GameObject sessionRowPrefab;  // Row prefab (cloned per session)
    [SerializeField] GameObject emptyState;        // Shown when no sessions exist

    string _currentType;
    readonly List<GameObject> _spawnedRows = new List<GameObject>();

    void Awake()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    /// <summary>Opens the history panel filtered to the given minigame type.</summary>
    public void OpenFor(string minigameType)
    {
        _currentType = minigameType;
        if (panelRoot != null) panelRoot.SetActive(true);
        Refresh();
    }

    /// <summary>Closes the history panel.</summary>
    public void Close()
    {
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    // ── Bindings used from UI Buttons in the menu cards ──────────────────────
    public void OpenAR()    => OpenFor(MinigameTypes.AR);
    public void OpenBrush() => OpenFor(MinigameTypes.Cepillado);
    public void OpenFloss() => OpenFor(MinigameTypes.Seda);

    // ── Population ───────────────────────────────────────────────────────────

    void Refresh()
    {
        ClearList();

        PlayerData data = PlayerDataManager.Instance?.Data;
        if (data == null || data.sesiones == null) return;

        // Title + rating context per minigame
        if (titleText != null) titleText.text = TitleFor(_currentType);

        // Filter sessions for this minigame and sort by date desc.
        var sessions = new List<PlayerSession>();
        for (int i = 0; i < data.sesiones.Count; i++)
        {
            if (data.sesiones[i].tipo == _currentType)
                sessions.Add(data.sesiones[i]);
        }
        sessions.Sort((a, b) => string.Compare(b.fecha, a.fecha, StringComparison.Ordinal));

        // Summary stats
        int n     = sessions.Count;
        int total = 0;
        int best  = 0;
        foreach (var s in sessions)
        {
            total += s.puntaje;
            if (s.puntaje > best) best = s.puntaje;
        }
        int average = n > 0 ? Mathf.RoundToInt((float)total / n) : 0;
        int streak  = ComputeStreakFor(sessions);

        if (streakValue   != null) streakValue.text   = streak.ToString();
        if (totalValue    != null) totalValue.text    = total.ToString();
        if (averageValue  != null) averageValue.text  = average.ToString();
        if (bestValue     != null) bestValue.text     = best.ToString();
        if (sessionsValue != null) sessionsValue.text = n.ToString();

        ApplyRating(n, average, best, streak);

        // Empty state
        bool empty = n == 0;
        if (emptyState != null) emptyState.SetActive(empty);
        if (listContent != null) listContent.gameObject.SetActive(!empty);
        if (empty) return;

        // List rows
        if (sessionRowPrefab == null || listContent == null) return;
        foreach (var s in sessions)
        {
            GameObject row = Instantiate(sessionRowPrefab, listContent);
            row.SetActive(true);
            PopulateRow(row, s);
            _spawnedRows.Add(row);
        }
    }

    void ClearList()
    {
        for (int i = _spawnedRows.Count - 1; i >= 0; i--)
            if (_spawnedRows[i] != null) Destroy(_spawnedRows[i]);
        _spawnedRows.Clear();
    }

    static void PopulateRow(GameObject row, PlayerSession s)
    {
        // Convention: row has child TMP_Texts named "Date", "Score", "Duration" (or first
        // 3 TMP_Texts in any order). We bind by name if present, fall back to index.
        TMP_Text[] texts = row.GetComponentsInChildren<TMP_Text>(true);
        TMP_Text dateTxt = null, scoreTxt = null, durationTxt = null;
        for (int i = 0; i < texts.Length; i++)
        {
            string n = texts[i].name.ToLowerInvariant();
            if      (n.Contains("date") || n.Contains("fecha"))     dateTxt     = texts[i];
            else if (n.Contains("score") || n.Contains("puntaje"))  scoreTxt    = texts[i];
            else if (n.Contains("duration") || n.Contains("duracion")) durationTxt = texts[i];
        }
        if (dateTxt     == null && texts.Length > 0) dateTxt     = texts[0];
        if (scoreTxt    == null && texts.Length > 1) scoreTxt    = texts[1];
        if (durationTxt == null && texts.Length > 2) durationTxt = texts[2];

        if (dateTxt     != null) dateTxt.text     = FormatDate(s.fecha);
        if (scoreTxt    != null) scoreTxt.text    = $"{s.puntaje} pts";
        if (durationTxt != null) durationTxt.text = FormatDuration(s.duracion);
    }

    static string FormatDate(string iso)
    {
        if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
            return dt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        return iso ?? "";
    }

    static string FormatDuration(int seconds)
    {
        int m = seconds / 60;
        int s = seconds % 60;
        return m > 0 ? $"{m}m {s:D2}s" : $"{s}s";
    }

    static string TitleFor(string type) => type switch
    {
        MinigameTypes.AR        => "Historial — Cepillado AR",
        MinigameTypes.Cepillado => "Historial — Cepillado interactivo",
        MinigameTypes.Seda      => "Historial — Hilo dental",
        _ => "Historial",
    };

    // ── Rating computation ───────────────────────────────────────────────────

    void ApplyRating(int sessionCount, int average, int best, int streak)
    {
        // Composite rating combining recency (streak), consistency (avg) and peaks (best).
        // Tuned for the AR/Brush/Floss scoring ranges seen in practice; can be re-tuned.
        int score = 0;
        if (streak >= 5)     score += 3;
        else if (streak >= 2) score += 2;
        else if (streak >= 1) score += 1;

        if (average >= 60) score += 3;
        else if (average >= 30) score += 2;
        else if (average >= 10) score += 1;

        if (best >= 100) score += 2;
        else if (best >= 50) score += 1;

        if (sessionCount >= 5) score += 1;

        Sprite icon;
        string label;
        if (sessionCount == 0)        { icon = ratingNeedsWork; label = "Aún sin sesiones"; }
        else if (score >= 7)          { icon = ratingExcellent; label = "¡Excelente!"; }
        else if (score >= 5)          { icon = ratingGood;      label = "¡Bien!"; }
        else if (score >= 3)          { icon = ratingAverage;   label = "Regular"; }
        else                          { icon = ratingNeedsWork; label = "Por mejorar"; }

        if (ratingIcon  != null && icon != null) ratingIcon.sprite = icon;
        if (ratingLabel != null) ratingLabel.text = label;
    }

    static int ComputeStreakFor(List<PlayerSession> sessions)
    {
        if (sessions == null || sessions.Count == 0) return 0;
        var datesWithSession = new HashSet<string>();
        foreach (var s in sessions)
        {
            if (DateTime.TryParse(s.fecha, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                datesWithSession.Add(dt.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
        int streak = 0;
        for (int i = 0; i < 365; i++)
        {
            string key = DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (datesWithSession.Contains(key)) streak++;
            else break;
        }
        return streak;
    }
}
