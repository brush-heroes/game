using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingScoreManager.cs
*
* Purpose: Singleton de puntaje global (persiste entre cargas), feedback +/- opcional, umbrales de éxito y reglas por fase.
*
* Funciones públicas en este archivo:
*   - HasMetSuccessScore(), AddPoints, RemovePoints, ResetScore.
*   - AddPointsForMouthDirt, AddPointsForTongueStage1, AddPointsForTongueStage2BadBacteria.
*   - ApplyPenaltyForTongueStage2GoodItem, ApplyPenaltyForTongueStage2IdleTimeout.
*   - Propiedad CurrentScore; evento ScoreChanged.
*
* Referenciado desde:
*   - DirtHealth.cs, TongueGameManager.cs, BrushEndScreen.cs, LateralZonesVisualManager.cs, ScoreTextBinder.cs.
*   - CameraTestInput.cs: umbral niño limpio (HasMetSuccessScore).
*   - StageTimer.cs (consulta indirecta vía isRunning para puntos de boca).
*   - Tests/Editor/BrushingScoreManagerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushingScoreManager : MonoBehaviour
{
    public static BrushingScoreManager Instance { get; private set; }

    public event Action<int> ScoreChanged;

    [Header("Score Values")]
    [SerializeField] private int initialMouthDirtPoints = 10;
    [SerializeField] private int outsideMouthDirtPoints = 10;
    [SerializeField] private int tongueStage1DirtPoints = 20;
    [SerializeField] private int tongueStage2BadBacteriaPoints = 15;
    [SerializeField] private int tongueStage2GoodPenaltyPoints = 10;
    [SerializeField] private int tongueStage2IdlePenaltyPoints = 50;
    [SerializeField] private int tongueStage2IdlePenaltyAllHygieneLostPoints = 100;

    [Header("Umbral de éxito (niño limpio / mensaje final)")]
    [SerializeField] private int successScoreThreshold = 1400;

    [Header("Optional Feedback")]
    [SerializeField] private TMP_Text feedbackTextTMP;
    [SerializeField] private Text feedbackTextLegacy;
    [SerializeField] private float feedbackDuration = 0.7f;
    [SerializeField] private Color gainColor = new Color(0.1f, 0.9f, 0.2f, 1f);
    [SerializeField] private Color lossColor = new Color(0.95f, 0.25f, 0.25f, 1f);
    [SerializeField] private Vector2 feedbackPositionJitter = new Vector2(60f, 35f);

    private StageTimer cachedStageTimer;
    private Coroutine feedbackRoutine;
    private int currentScore;
    private Vector2 feedbackTMPBaseAnchoredPos;
    private Vector2 feedbackLegacyBaseAnchoredPos;
    private bool feedbackPositionsCached;

    public int CurrentScore => currentScore;

    /*
    *FN********************************************************************************************************************
    *
    * public bool HasMetSuccessScore()
    *
    * Purpose: Indica si el puntaje actual supera el umbral configurado para considerar la sesión exitosa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public bool HasMetSuccessScore()
    {
        return currentScore > successScoreThreshold;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Configura el singleton persistente entre escenas y guarda la posición base del texto de feedback.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CacheFeedbackBasePositions();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddPoints(int amount, bool showFeedback = true)
    *
    * Purpose: Suma puntos al marcador global y opcionalmente muestra feedback visual de ganancia.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddPoints(int amount, bool showFeedback = true)
    {
        if (amount <= 0)
            return;

        currentScore += amount;
        ScoreChanged?.Invoke(currentScore);

        if (showFeedback)
            ShowFeedback($"+{amount}", gainColor);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void RemovePoints(int amount, bool showFeedback = true)
    *
    * Purpose: Resta puntos sin bajar de cero y opcionalmente muestra feedback visual de pérdida.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void RemovePoints(int amount, bool showFeedback = true)
    {
        if (amount <= 0)
            return;

        currentScore = Mathf.Max(0, currentScore - amount);
        ScoreChanged?.Invoke(currentScore);

        if (showFeedback)
            ShowFeedback($"-{amount}", lossColor);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ResetScore(int newScore = 0)
    *
    * Purpose: Reinicia el puntaje a un valor dado y notifica a los suscriptores del cambio.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ResetScore(int newScore = 0)
    {
        currentScore = Mathf.Max(0, newScore);
        ScoreChanged?.Invoke(currentScore);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddPointsForMouthDirt()
    *
    * Purpose: Otorga puntos por limpiar suciedad dental según la fase activa del temporizador de boca.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddPointsForMouthDirt()
    {
        if (IsOutsideTimerRunning())
            AddPoints(outsideMouthDirtPoints);
        else
            AddPoints(initialMouthDirtPoints);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddPointsForTongueStage1()
    *
    * Purpose: Suma los puntos configurados al completar la primera etapa de limpieza de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddPointsForTongueStage1()
    {
        AddPoints(tongueStage1DirtPoints);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddPointsForTongueStage2BadBacteria()
    *
    * Purpose: Suma puntos al eliminar bacterias dañinas en la segunda etapa del minijuego de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddPointsForTongueStage2BadBacteria()
    {
        AddPoints(tongueStage2BadBacteriaPoints);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ApplyPenaltyForTongueStage2GoodItem()
    *
    * Purpose: Aplica penalización por tocar un ítem de higiene en la segunda etapa de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ApplyPenaltyForTongueStage2GoodItem()
    {
        RemovePoints(tongueStage2GoodPenaltyPoints);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ApplyPenaltyForTongueStage2IdleTimeout(bool allHygieneLost)
    *
    * Purpose: Resta puntos por inactividad en etapa 2; la magnitud depende de si se perdió toda la higiene.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ApplyPenaltyForTongueStage2IdleTimeout(bool allHygieneLost)
    {
        int amount = allHygieneLost
            ? tongueStage2IdlePenaltyAllHygieneLostPoints
            : tongueStage2IdlePenaltyPoints;

        RemovePoints(amount);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool IsOutsideTimerRunning()
    *
    * Purpose: Determina si el temporizador de la fase Outside está activo para elegir el valor de puntos de boca.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool IsOutsideTimerRunning()
    {
        if (cachedStageTimer == null)
            cachedStageTimer = FindObjectOfType<StageTimer>();

        return cachedStageTimer != null && cachedStageTimer.isRunning;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ShowFeedback(string message, Color color)
    *
    * Purpose: Inicia o reinicia la corrutina que muestra texto flotante de ganancia o pérdida de puntos.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ShowFeedback(string message, Color color)
    {
        if (feedbackTextTMP == null && feedbackTextLegacy == null)
            return;

        if (!feedbackPositionsCached)
            CacheFeedbackBasePositions();

        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(CoShowFeedback(message, color));
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator CoShowFeedback(string message, Color color)
    *
    * Purpose: Muestra el mensaje de feedback con desplazamiento aleatorio y lo oculta tras la duración configurada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator CoShowFeedback(string message, Color color)
    {
        ApplyRandomFeedbackOffset();

        if (feedbackTextTMP != null)
        {
            feedbackTextTMP.gameObject.SetActive(true);
            feedbackTextTMP.text = message;
            feedbackTextTMP.color = color;
        }

        if (feedbackTextLegacy != null)
        {
            feedbackTextLegacy.gameObject.SetActive(true);
            feedbackTextLegacy.text = message;
            feedbackTextLegacy.color = color;
        }

        yield return new WaitForSeconds(feedbackDuration);

        if (feedbackTextTMP != null)
            feedbackTextTMP.gameObject.SetActive(false);

        if (feedbackTextLegacy != null)
            feedbackTextLegacy.gameObject.SetActive(false);

        feedbackRoutine = null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void CacheFeedbackBasePositions()
    *
    * Purpose: Guarda la posición anclada original del texto de feedback para restaurarla tras el jitter.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void CacheFeedbackBasePositions()
    {
        if (feedbackTextTMP != null)
            feedbackTMPBaseAnchoredPos = feedbackTextTMP.rectTransform.anchoredPosition;

        if (feedbackTextLegacy != null)
            feedbackLegacyBaseAnchoredPos = feedbackTextLegacy.rectTransform.anchoredPosition;

        feedbackPositionsCached = true;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyRandomFeedbackOffset()
    *
    * Purpose: Desplaza ligeramente el texto de feedback para evitar superposición visual entre mensajes.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyRandomFeedbackOffset()
    {
        float randomX = UnityEngine.Random.Range(-feedbackPositionJitter.x, feedbackPositionJitter.x);
        float randomY = UnityEngine.Random.Range(-feedbackPositionJitter.y, feedbackPositionJitter.y);
        Vector2 offset = new Vector2(randomX, randomY);

        if (feedbackTextTMP != null)
            feedbackTextTMP.rectTransform.anchoredPosition = feedbackTMPBaseAnchoredPos + offset;

        if (feedbackTextLegacy != null)
            feedbackTextLegacy.rectTransform.anchoredPosition = feedbackLegacyBaseAnchoredPos + offset;
    }
}
