using System;
using System.Collections;
using UnityEngine;
using TMPro;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: StageTimer.cs
*
* Purpose: Temporizador y secuencia de minijuegos laterales (Outside/Inside derecha e izquierda), spawners de suciedad,
*          UI de timer y feedback visual lateral; dispara eventos al terminar cada lado.
*
* Funciones públicas en este archivo:
*   - StartRightSequence(), StartLeftSequence(), StartTimer, StopTimer.
*   - Eventos: RightSequenceCompleted, LeftSequenceCompleted.
*   - Campos: isRunning, isOutsidePhase, spawners BushingDirtSpawner, LateralZonesVisualManager.
*
* Referenciado desde:
*   - CameraTestInput.cs: StartRightSequence, StartLeftSequence, StopTimer, eventos de secuencia.
*   - BrushGameManager.cs: DeactivateAllZoneGroups al iniciar laterales.
*   - BrushingScoreManager.cs: IsOutsideTimerRunning consulta isRunning.
*   - Tests/Editor/StageTimerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class StageTimer : MonoBehaviour
{
    public event Action RightSequenceCompleted;
    public event Action LeftSequenceCompleted;

    public float timeLeft = 10f;
    public bool isRunning = false;

    public TextMeshProUGUI timerText;
    public GameObject timerUI;

    public enum BushingSide
    {
        Right,
        Left
    }

    [Header("Current Flow")]
    public BushingSide currentSide;
    public bool isOutsidePhase = true;
    public float transitionDelay = 2f;
    public float stageDuration = 15f;

    [Header("Right Stages")]
    public GameObject outsideStageRight;
    public GameObject insideStageRight;
    public BushingDirtSpawner outsideSpawnerRight;
    public BushingDirtSpawner insideSpawnerRight;

    [Header("Left Stages")]
    public GameObject outsideStageLeft;
    public GameObject insideStageLeft;
    public BushingDirtSpawner outsideSpawnerLeft;
    public BushingDirtSpawner insideSpawnerLeft;

    [Header("Teeth visuals (sucio / limpio por fase)")]
    public LateralZonesVisualManager lateralZonesVisual;

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Descuenta tiempo restante del minijuego lateral activo y dispara fin de etapa al llegar a cero.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        if (!isRunning) return;

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0)
        {
            timeLeft = 0;
            isRunning = false;
            UpdateUI();
            OnTimeEnd();
            return;
        }

        UpdateUI();
    }

    /*
    *FN********************************************************************************************************************
    *
    * void UpdateUI()
    *
    * Purpose: Actualiza el texto del temporizador con el tiempo restante redondeado hacia arriba.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void UpdateUI()
    {
        if (timerText != null)
        {
            timerText.text = Mathf.Ceil(timeLeft).ToString();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void OnTimeEnd()
    *
    * Purpose: Detiene el cronómetro y encadena la transición entre fases outside/inside del lateral activo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void OnTimeEnd()
    {
        StopTimer();
        StartCoroutine(HandleStageTransition());
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator HandleStageTransition()
    *
    * Purpose: Espera el retardo configurado y avanza el flujo derecho o izquierdo según el lateral en curso.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator HandleStageTransition()
    {
        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.DeactivateAllZoneGroups();

        yield return new WaitForSeconds(transitionDelay);

        if (currentSide == BushingSide.Right)
        {
            HandleRightFlow();
        }
        else
        {
            HandleLeftFlow();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void HandleRightFlow()
    *
    * Purpose: Alterna outside→inside en el lateral derecho o notifica fin de secuencia derecha completa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void HandleRightFlow()
    {
        if (isOutsidePhase)
        {
            lateralZonesVisual?.EndPhase(LateralVisualPhase.OutsideRight);

            StopAndClearSpawner(outsideSpawnerRight);
            SetStageActive(outsideStageRight, false);
            SetStageActive(insideStageRight, true);
            StartSpawner(insideSpawnerRight);

            isOutsidePhase = false;
            lateralZonesVisual?.BeginPhase(LateralVisualPhase.InsideRight);
            StartTimer(stageDuration);
        }
        else
        {
            lateralZonesVisual?.EndPhase(LateralVisualPhase.InsideRight);

            StopAndClearSpawner(insideSpawnerRight);
            SetStageActive(insideStageRight, false);

            Debug.Log("Secuencia derecha terminada");
            RightSequenceCompleted?.Invoke();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void HandleLeftFlow()
    *
    * Purpose: Alterna outside→inside en el lateral izquierdo o notifica fin de secuencia izquierda completa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void HandleLeftFlow()
    {
        if (isOutsidePhase)
        {
            lateralZonesVisual?.EndPhase(LateralVisualPhase.OutsideLeft);

            StopAndClearSpawner(outsideSpawnerLeft);
            SetStageActive(outsideStageLeft, false);
            SetStageActive(insideStageLeft, true);
            StartSpawner(insideSpawnerLeft);

            isOutsidePhase = false;
            lateralZonesVisual?.BeginPhase(LateralVisualPhase.InsideLeft);
            StartTimer(stageDuration);
        }
        else
        {
            lateralZonesVisual?.EndPhase(LateralVisualPhase.InsideLeft);

            StopAndClearSpawner(insideSpawnerLeft);
            SetStageActive(insideStageLeft, false);

            Debug.Log("Secuencia izquierda terminada");
            LeftSequenceCompleted?.Invoke();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void SetStageActive(GameObject stage, bool value)
    *
    * Purpose: Activa o desactiva un GameObject de etapa lateral si la referencia no es nula.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void SetStageActive(GameObject stage, bool value)
    {
        if (stage != null)
        {
            stage.SetActive(value);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void StartSpawner(BushingDirtSpawner spawner)
    *
    * Purpose: Inicia la generación de suciedad del spawner de la sub-etapa lateral actual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void StartSpawner(BushingDirtSpawner spawner)
    {
        if (spawner != null)
        {
            spawner.StartSpawning();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void StopAndClearSpawner(BushingDirtSpawner spawner)
    *
    * Purpose: Detiene el spawner y elimina toda la suciedad generada al cerrar una sub-etapa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void StopAndClearSpawner(BushingDirtSpawner spawner)
    {
        if (spawner != null)
        {
            spawner.StopSpawning();
            spawner.ClearAll();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartTimer(float duration)
    *
    * Purpose: Reinicia la cuenta regresiva, muestra la UI del timer y actualiza el texto inicial.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartTimer(float duration)
    {
        timeLeft = duration;
        isRunning = true;

        if (timerUI != null)
            timerUI.SetActive(true);

        UpdateUI();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StopTimer()
    *
    * Purpose: Detiene el conteo y oculta la interfaz del temporizador lateral.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StopTimer()
    {
        isRunning = false;

        if (timerUI != null)
            timerUI.SetActive(false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartRightSequence()
    *
    * Purpose: Arranca la secuencia lateral derecha (outside primero) con spawner, visuals y temporizador.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartRightSequence()
    {
        currentSide = BushingSide.Right;
        isOutsidePhase = true;

        SetStageActive(outsideStageRight, true);
        SetStageActive(insideStageRight, false);
        SetStageActive(outsideStageLeft, false);
        SetStageActive(insideStageLeft, false);

        lateralZonesVisual?.BeginPhase(LateralVisualPhase.OutsideRight);
        StartSpawner(outsideSpawnerRight);
        StartTimer(stageDuration);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartLeftSequence()
    *
    * Purpose: Arranca la secuencia lateral izquierda (outside primero) con spawner, visuals y temporizador.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartLeftSequence()
    {
        currentSide = BushingSide.Left;
        isOutsidePhase = true;

        SetStageActive(outsideStageRight, false);
        SetStageActive(insideStageRight, false);
        SetStageActive(outsideStageLeft, true);
        SetStageActive(insideStageLeft, false);

        lateralZonesVisual?.BeginPhase(LateralVisualPhase.OutsideLeft);
        StartSpawner(outsideSpawnerLeft);
        StartTimer(stageDuration);
    }
}
