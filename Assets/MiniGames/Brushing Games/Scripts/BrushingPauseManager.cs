using UnityEngine;
using UnityEngine.SceneManagement;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingPauseManager.cs
*
* Purpose: Pausa manual del minijuego Brushing: congela Time.timeScale, muestra overlay de pausa
*          y permite reanudar o volver al menú.
*
* Funciones públicas en este archivo:
*   - OnPauseButtonPressed(), OnResumeButtonPressed(), OnPauseMenuButtonPressed().
*   - IsPaused, CanPauseNow (propiedades).
*
* Referenciado desde:
*   - Escena BrushingGame: botones Pause / Continuar / Menú (Inspector o BrushingPauseSetup).
*   - CameraTestInput.cs: CanPause para saber si la partida ya empezó y no terminó.
*   - BrushEndScreen.cs: restaura timeScale al salir al menú.
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushingPauseManager : MonoBehaviour
{
    [SerializeField] private CanvasGroup pauseScreen;
    [SerializeField] private GameObject pauseButtonRoot;
    [SerializeField] private CameraTestInput gameFlow;
    [SerializeField] private string menuSceneName = "MenuScene";

    public bool IsPaused { get; private set; }

    public bool CanPauseNow => gameFlow == null || gameFlow.CanPause;

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Oculta la pantalla de pausa y asegura timeScale normal al cargar la escena.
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
        RestoreTimeScale();
        SetScreen(pauseScreen, false);
        RefreshPauseButtonVisibility();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Muestra u oculta el botón de pausa según si la partida está activa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Update()
    {
        RefreshPauseButtonVisibility();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDestroy()
    *
    * Purpose: Evita dejar Time.timeScale en 0 al salir de la escena BrushingGame.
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
        RestoreTimeScale();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void OnPauseButtonPressed()
    *
    * Purpose: Pausa el juego (Time.timeScale = 0) y muestra la pantalla de pausa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void OnPauseButtonPressed()
    {
        if (!CanPauseNow || IsPaused)
            return;

        IsPaused = true;
        Time.timeScale = 0f;
        SetScreen(pauseScreen, true);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void OnResumeButtonPressed()
    *
    * Purpose: Reanuda la partida y oculta la pantalla de pausa.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void OnResumeButtonPressed()
    {
        if (!IsPaused)
            return;

        IsPaused = false;
        RestoreTimeScale();
        SetScreen(pauseScreen, false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void OnPauseMenuButtonPressed()
    *
    * Purpose: Sale al menú principal desde la pausa: restaura tiempo, detiene música y carga MenuScene.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void OnPauseMenuButtonPressed()
    {
        IsPaused = false;
        RestoreTimeScale();
        BrushingMusicManager.StopAndClear();
        SceneManager.LoadScene(menuSceneName);
    }

    public static void RestoreTimeScale()
    {
        Time.timeScale = 1f;
    }

    /// <summary>Restaura timeScale y oculta la pantalla de pausa si estaba activa (p. ej. al terminar la partida).</summary>
    public static void EnsureUnpaused()
    {
        var mgr = FindObjectOfType<BrushingPauseManager>();
        if (mgr != null && mgr.IsPaused)
            mgr.OnResumeButtonPressed();
        else
            RestoreTimeScale();
    }

    private void RefreshPauseButtonVisibility()
    {
        if (pauseButtonRoot == null)
            return;

        bool show = CanPauseNow && !IsPaused;
        if (pauseButtonRoot.activeSelf != show)
            pauseButtonRoot.SetActive(show);
    }

    private static void SetScreen(CanvasGroup cg, bool visible)
    {
        if (cg == null)
            return;

        cg.alpha = visible ? 1f : 0f;
        cg.interactable = visible;
        cg.blocksRaycasts = visible;
    }
}
