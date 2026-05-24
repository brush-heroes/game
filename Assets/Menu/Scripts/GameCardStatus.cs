using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Per-card status indicator that summarises the player's recent progress for one
/// minigame: best score, current streak, and a short status message. Goes alongside
/// the Jugar / Historial buttons inside each minigame card.
/// </summary>
public class GameCardStatus : MonoBehaviour
{
    [Tooltip("Which minigame this card represents (use MinigameTypes constants).")]
    [SerializeField] string minigameType = MinigameTypes.AR;

    [Header("Display")]
    [SerializeField] TMP_Text bestScoreText;   // optional
    [SerializeField] TMP_Text streakText;      // optional
    [SerializeField] TMP_Text statusMessage;   // optional

    void OnEnable()
    {
        Refresh();
        var pdm = PlayerDataManager.Instance;
        if (pdm != null) pdm.OnDataChanged += Refresh;
    }

    void OnDisable()
    {
        var pdm = PlayerDataManager.Instance;
        if (pdm != null) pdm.OnDataChanged -= Refresh;
    }

    void Refresh()
    {
        var data = PlayerDataManager.Instance?.Data;
        if (data == null || data.sesiones == null) { ClearLabels(); return; }

        int best = 0, sessionsCount = 0;
        var dates = new HashSet<string>();
        foreach (var s in data.sesiones)
        {
            if (s.tipo != minigameType) continue;
            sessionsCount++;
            if (s.puntaje > best) best = s.puntaje;
            if (DateTime.TryParse(s.fecha, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
                dates.Add(dt.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }

        int streak = 0;
        for (int i = 0; i < 365; i++)
        {
            string key = DateTime.Today.AddDays(-i).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (dates.Contains(key)) streak++;
            else break;
        }

        if (bestScoreText != null) bestScoreText.text = best.ToString();
        if (streakText    != null) streakText.text    = streak.ToString();

        if (statusMessage != null)
        {
            if (sessionsCount == 0)       statusMessage.text = "¡Es tu primera vez!";
            else if (streak >= 5)         statusMessage.text = "¡En racha!";
            else if (streak >= 1)         statusMessage.text = "¡Vas bien, sigue!";
            else                          statusMessage.text = "Hace tiempo no juegas";
        }
    }

    void ClearLabels()
    {
        if (bestScoreText != null) bestScoreText.text = "0";
        if (streakText    != null) streakText.text    = "0";
        if (statusMessage != null) statusMessage.text = "";
    }
}
