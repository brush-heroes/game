using System;
using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: CameraTestInput.cs
*
* Purpose: Orquestador principal del minijuego Brushing: botón inicio, instrucciones, fases de cepillado, zoom laterales,
*          lengua (etapas 1 y 2), finale del niño limpio/sucio y suscripciones a eventos de managers.
*
* Funciones públicas principales:
*   - OnStartButtonPressed(): entrada del jugador.
*   - Handlers: HandleRightSideCompleted, HandleLeftSideCompleted, HandleRight/LeftSequenceCompleted,
*     HandleAllMinigamesCompleted, transiciones de cámara y corrutinas de finale.
*   - ShowInstructionStartGame, BeginFirstChewingInstruction (privados, vía instructionPanel).
*
* Referenciado desde:
*   - Escena BrushingGame: componente raíz del flujo; referencias en Inspector a managers y UI.
*   - UI Button Start → OnStartButtonPressed.
*   - BrushGameManager, StageTimer, TongueGameManager, TongueSwipeCleaningManager, InstructionPanelUI,
*     CameraTransitionController, BrushController (campos públicos).
*   - Tests/Editor/CameraTestInputTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class CameraTestInput : MonoBehaviour
{
    public CameraTransitionController cameraController;

    public StageTimer stageTimer;

    public BrushController brush;
    public TongueSwipeCleaningManager tongueSwipeCleaningManager;
    public TongueGameManager tongueGameManager;
    public Button startButton;
    public GameObject brushOff;
    public GameObject mouth;
    public GameObject ninoSucio;

    [Header("Final del juego")]
    [Tooltip("Objeto raíz TongueStage de la jerarquía. Si queda vacío, se busca por nombre al iniciar.")]
    public GameObject tongueStage;
    [Tooltip("Sprite del niño limpio (score > umbral). Arrastra tu PNG aquí.")]
    public Sprite ninoCleanSprite;
    [Tooltip("Puntos mínimos para mostrar al niño limpio (debe superar este valor).")]
    public int cleanChildScoreThreshold = 1400;

    [Header("Textos de instrucciones")]
    [TextArea(2, 3)]
    public string startInstructionLine1 =
        "Usa el cepillo para limpiar la suciedad que se ve encima de los dientes.";
    [TextArea(2, 3)]
    public string startInstructionLine2 =
        "Limpia en el sentido de las flechas, siguiendo la forma de arco.";

    [Header("Transición final")]
    [Tooltip("Escala inicial del niño al aparecer (1 = tamaño normal).")]
    [Range(0.5f, 1f)]
    public float finaleChildStartScale = 0.88f;

    [Header("Instruction Panel")]
    public InstructionPanelUI instructionPanel;

    private bool tongueSequenceStarted;
    private bool gameStarted;
    private bool gameFinished;
    private SpriteRenderer ninoRenderer;
    private Sprite ninoDirtySprite;
    private Vector3 ninoBaseLocalScale = Vector3.one;

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Resuelve referencias, oculta UI inicial, suscribe eventos de flujo y enlaza el botón de inicio del minijuego.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Start()
    {
        ResolveStartButtonIfNeeded();
        ResolveFinaleReferencesIfNeeded();

        if (instructionPanel != null)
            instructionPanel.Hide();

        if (brush != null)
            brush.SetFollowEnabled(false);

        if (BrushGameManager.Instance != null)
        {
            BrushGameManager.Instance.RightSideCompleted += HandleRightSideCompleted;
            BrushGameManager.Instance.LeftSideCompleted += HandleLeftSideCompleted;
        }

        if (stageTimer != null)
        {
            stageTimer.RightSequenceCompleted += HandleRightSequenceCompleted;
            stageTimer.LeftSequenceCompleted += HandleLeftSequenceCompleted;
        }

        if (tongueSwipeCleaningManager != null)
            tongueSwipeCleaningManager.CleaningCompleted += HandleTongueSwipeCompleted;

        if (tongueGameManager != null)
            tongueGameManager.TongueGameCompleted += HandleAllMinigamesCompleted;

        if (ninoSucio != null)
        {
            ninoBaseLocalScale = ninoSucio.transform.localScale;
            ninoRenderer = ninoSucio.GetComponent<SpriteRenderer>();
            if (ninoRenderer != null)
                ninoDirtySprite = ninoRenderer.sprite;
        }

        if (startButton != null)
            startButton.onClick.AddListener(OnStartButtonPressed);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDestroy()
    *
    * Purpose: Cancela todas las suscripciones y el listener del botón para evitar fugas al destruir el objeto.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnDestroy()
    {
        if (BrushGameManager.Instance != null)
        {
            BrushGameManager.Instance.RightSideCompleted -= HandleRightSideCompleted;
            BrushGameManager.Instance.LeftSideCompleted -= HandleLeftSideCompleted;
        }

        if (stageTimer != null)
        {
            stageTimer.RightSequenceCompleted -= HandleRightSequenceCompleted;
            stageTimer.LeftSequenceCompleted -= HandleLeftSequenceCompleted;
        }

        if (tongueSwipeCleaningManager != null)
            tongueSwipeCleaningManager.CleaningCompleted -= HandleTongueSwipeCompleted;

        if (tongueGameManager != null)
            tongueGameManager.TongueGameCompleted -= HandleAllMinigamesCompleted;

        if (startButton != null)
            startButton.onClick.RemoveListener(OnStartButtonPressed);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void OnStartButtonPressed()
    *
    * Purpose: Marca el juego como iniciado, oculta el botón de inicio y muestra las instrucciones iniciales de cepillado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void OnStartButtonPressed()
    {
        if (gameStarted)
            return;

        gameStarted = true;
        if (startButton != null)
            startButton.gameObject.SetActive(false);

        ShowInstructionStartGame();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ShowInstructionStartGame()
    *
    * Purpose: Presenta el panel con las dos líneas de instrucción inicial o salta directo al cepillado masticatorio.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ShowInstructionStartGame()
    {
        if (instructionPanel == null)
        {
            BeginFirstChewingInstruction();
            return;
        }

        instructionPanel.Show(
            startInstructionLine1 + "\n" + startInstructionLine2,
            BeginFirstChewingInstruction
        );
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void BeginFirstChewingInstruction()
    *
    * Purpose: Activa vista normal, configura el cepillo y arranca la fase de masticación derecha en BrushGameManager.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void BeginFirstChewingInstruction()
    {
        cameraController.GoToNormalView();

        if (brush != null)
        {
            brush.SetFollowEnabled(true);
            brush.SetStartPose();
            brush.SetZoomMode(false);
        }

        if (ninoSucio != null)
            ninoSucio.SetActive(false);

        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.StartFromChewingRight();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ResolveStartButtonIfNeeded()
    *
    * Purpose: Busca el botón StartButton por nombre en escena si no fue asignado en el inspector.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ResolveStartButtonIfNeeded()
    {
        if (startButton != null)
            return;

        GameObject buttonObject = GameObject.Find("StartButton");
        if (buttonObject == null)
            buttonObject = GameObject.Find("startButton");

        if (buttonObject != null)
            startButton = buttonObject.GetComponent<Button>();

        if (startButton == null)
        {
            Debug.LogWarning("CameraTestInput: No se encontro 'StartButton'. Asignalo en el inspector.");
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ResolveFinaleReferencesIfNeeded()
    *
    * Purpose: Autoasigna TongueStage, renderer del niño y advierte si falta el sprite del niño limpio.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ResolveFinaleReferencesIfNeeded()
    {
        if (tongueStage == null)
        {
            GameObject found = GameObject.Find("TongueStage");
            if (found != null)
                tongueStage = found;
        }

        if (ninoSucio != null && ninoRenderer == null)
        {
            ninoRenderer = ninoSucio.GetComponent<SpriteRenderer>();
            if (ninoRenderer != null && ninoDirtySprite == null)
                ninoDirtySprite = ninoRenderer.sprite;
        }

        if (ninoCleanSprite == null)
        {
            Debug.LogWarning(
                "CameraTestInput: Asigna 'Nino Clean Sprite' en BrushGameManager > Final del juego " +
                "(sprite del niño limpio). Si no, siempre se usará el niño sucio.");
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleRightSideCompleted()
    *
    * Purpose: Tras completar el lado derecho de cepillado, muestra instrucción del minijuego de bacterias y lanza zoom derecho.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleRightSideCompleted()
    {
        ShowInstructionOutsideRight(
            () => StartCoroutine(StartRightWithDelay())
        );
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleLeftSideCompleted()
    *
    * Purpose: Tras completar cepillado izquierdo, inicia la secuencia de zoom lateral izquierdo con retardo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleLeftSideCompleted()
    {
        StartCoroutine(StartLeftWithDelay());
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleRightSequenceCompleted()
    *
    * Purpose: Al terminar timer lateral derecho, vuelve a vista normal y reactiva zonas de dirección del cepillado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleRightSequenceCompleted()
    {
        ReturnToNormalView();
        if (brush != null)
            brush.RestoreSavedPose();

        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.ActivateZonesForCurrentPhase();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleLeftSequenceCompleted()
    *
    * Purpose: Al terminar timer lateral izquierdo, desactiva zonas y encadena instrucción + fase de lengua (una sola vez).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleLeftSequenceCompleted()
    {
        if (tongueSequenceStarted)
            return;

        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.DeactivateAllZoneGroups();

        tongueSequenceStarted = true;
        StartCoroutine(ReturnThenShowTongueInstruction());
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ReturnToNormalView()
    *
    * Purpose: Restaura cámara y cepillo a modo normal (sin zoom) tras un minijuego lateral.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ReturnToNormalView()
    {
        cameraController.GoToNormalView();
        brush.SetZoomMode(false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator ReturnThenShowTongueInstruction()
    *
    * Purpose: Espera retorno a vista normal, muestra instrucciones de lengua y arranca mecánica de lengua al confirmar.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator ReturnThenShowTongueInstruction()
    {
        ReturnToNormalView();
        yield return new WaitForSeconds(1.1f);

        bool continuePressed = false;

        if (instructionPanel == null)
        {
            continuePressed = true;
        }
        else
        {
            instructionPanel.Show(
                "Lengua:\n" +
                "1) Haz el movimiento de limpieza de adentro hacia afuera.\n" +
                "2) Luego elimina las suciedades y bacterias.",
                () => continuePressed = true
            );
        }

        while (!continuePressed)
            yield return null;

        yield return StartCoroutine(StartTongueWithDelay());
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ShowInstructionOutsideRight(Action onContinue)
    *
    * Purpose: Desactiva zonas de dirección y muestra instrucción del minijuego de bacterias antes del zoom derecho.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ShowInstructionOutsideRight(Action onContinue)
    {
        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.DeactivateAllZoneGroups();

        if (instructionPanel == null)
        {
            onContinue?.Invoke();
            return;
        }

        instructionPanel.Show(
            "Minijuego bacteria \n" +
            "Haz movimientos circulares horizontales con el cepillo para eliminar las bacterias.",
            onContinue
        );
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator StartRightWithDelay()
    *
    * Purpose: Posiciona cepillo y cámara en zoom lateral derecho, activa zoom del cepillo e inicia timer derecho.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator StartRightWithDelay()
    {
        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.DeactivateAllZoneGroups();

        if (brush != null)
            brush.SetOutsideRightMinigamePose();

        cameraController.GoToOutsideZoomView();

        yield return new WaitForSeconds(1.1f);

        if (brush != null)
            brush.SetZoomMode(true);

        if (stageTimer != null)
        {
            stageTimer.StartRightSequence();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator StartLeftWithDelay()
    *
    * Purpose: Posiciona cepillo y cámara en zoom lateral izquierdo, activa zoom del cepillo e inicia timer izquierdo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator StartLeftWithDelay()
    {
        if (BrushGameManager.Instance != null)
            BrushGameManager.Instance.DeactivateAllZoneGroups();

        if (brush != null)
            brush.SetOutsideLeftMinigamePose();

        cameraController.GoToLeftOutsideZoomView();

        yield return new WaitForSeconds(1.1f);

        if (brush != null)
            brush.SetZoomMode(true);

        if (stageTimer != null)
        {
            stageTimer.StartLeftSequence();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator StartTongueWithDelay()
    *
    * Purpose: Enfoca la lengua y arranca pasadas de limpieza o el minijuego de toque según referencias disponibles.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator StartTongueWithDelay()
    {
        cameraController.GoToTongueZoomView();

        yield return new WaitForSeconds(1.1f);

        if (tongueSwipeCleaningManager != null)
        {
            tongueSwipeCleaningManager.StartCleaningMechanic();
            yield break;
        }

        if (brushOff != null)
            brushOff.SetActive(false);

        if (tongueGameManager != null)
            tongueGameManager.StartTongueGame();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleTongueSwipeCompleted()
    *
    * Purpose: Tras las pasadas en lengua, limpia suciedad spawneada y pasa al minijuego de toque de bacterias/higiene.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleTongueSwipeCompleted()
    {
        if (tongueSwipeCleaningManager != null)
            tongueSwipeCleaningManager.ClearSpawnedDirt();

        if (brushOff != null)
            brushOff.SetActive(false);

        if (tongueGameManager != null)
            tongueGameManager.StartTongueGame();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleAllMinigamesCompleted()
    *
    * Purpose: Evita doble ejecución y lanza la secuencia de cierre del juego completo (finale del niño).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleAllMinigamesCompleted()
    {
        if (gameFinished)
            return;

        gameFinished = true;
        StartCoroutine(FinishGameSequence());
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator FinishGameSequence()
    *
    * Purpose: Oculta elementos de juego, detiene timer, prepara niño final y anima zoom out con revelado del personaje.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator FinishGameSequence()
    {
        if (instructionPanel != null)
            instructionPanel.Hide();

        if (brush != null)
        {
            brush.SetFollowEnabled(false);
            brush.SetZoomMode(false);
        }

        if (brushOff != null)
            brushOff.SetActive(false);

        if (mouth != null)
            mouth.SetActive(false);

        if (tongueStage != null)
            tongueStage.SetActive(false);

        if (stageTimer != null)
            stageTimer.StopTimer();

        PrepareFinalChildHidden();

        if (cameraController != null)
        {
            yield return cameraController.CoGoToInitialStartView(ApplyFinaleChildReveal);
        }
        else
        {
            ApplyFinaleChildReveal(1f);
        }

        ApplyFinaleChildReveal(1f);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void PrepareFinalChildHidden()
    *
    * Purpose: Elige sprite sucio o limpio según puntaje, activa al niño y lo deja invisible (progreso 0) antes del zoom out.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void PrepareFinalChildHidden()
    {
        if (ninoSucio == null)
            return;

        bool showCleanChild = BrushingScoreManager.Instance != null
            ? BrushingScoreManager.Instance.HasMetSuccessScore()
            : false;

        if (ninoRenderer != null)
        {
            if (showCleanChild && ninoCleanSprite != null)
                ninoRenderer.sprite = ninoCleanSprite;
            else if (ninoDirtySprite != null)
                ninoRenderer.sprite = ninoDirtySprite;
        }

        ninoSucio.SetActive(true);
        ApplyFinaleChildReveal(0f);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyFinaleChildReveal(float progress)
    *
    * Purpose: Interpola escala y alpha del niño según progreso 0–1 sincronizado con la transición de cámara final.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyFinaleChildReveal(float progress)
    {
        if (ninoSucio == null)
            return;

        float eased = Mathf.SmoothStep(0f, 1f, progress);
        float scaleFactor = Mathf.Lerp(finaleChildStartScale, 1f, eased);
        ninoSucio.transform.localScale = ninoBaseLocalScale * scaleFactor;

        if (ninoRenderer != null)
        {
            Color color = ninoRenderer.color;
            color.a = eased;
            ninoRenderer.color = color;
        }
    }

}
