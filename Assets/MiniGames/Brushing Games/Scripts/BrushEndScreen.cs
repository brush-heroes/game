using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushEndScreen.cs
*
* Purpose: Muestra el panel final al ganar el minijuego de lengua; título según puntaje (éxito o reintento) y botón al menú.
*
* Funciones en este archivo:
*   - Start / OnDestroy: suscripción a TongueGameManager.TongueGameWon.
*   - ShowEndScreen, ApplyEndTitleMessage (privados).
*   - GoToMenu(): detiene música (BrushingMusicManager) y carga MenuScene.
*
* Referenciado desde:
*   - Escena BrushingGame: componente en Canvas/EndScreenPanel (Inspector, botón Menu → GoToMenu).
*   - TongueGameManager.cs: dispara TongueGameWon al completar lengua etapa 2.
*   - BrushingScoreManager.cs: HasMetSuccessScore para el mensaje.
*   - BrushingMusicManager.cs: StopAndClear al salir.
*   - Tests/Editor/BrushEndScreenTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushEndScreen : MonoBehaviour
{
    [SerializeField] private GameObject endScreenPanel;
    [SerializeField] private TMP_Text endTitleTMP;
    [SerializeField] private Text endTitleLegacy;

    [Header("Mensajes según puntaje (umbral en BrushingScoreManager)")]
    [SerializeField] private string successTitleMessage = "¡Buen trabajo!";
    [SerializeField] private string retryTitleMessage = "¡Vuelve a intentarlo!";

    private TongueGameManager tongueGameManager;

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Oculta el panel final, resuelve referencias de título y se suscribe al evento de victoria del minijuego de lengua.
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
        if (endScreenPanel != null)
            endScreenPanel.SetActive(false);

        ResolveTitleReferenceIfNeeded();

        tongueGameManager = FindObjectOfType<TongueGameManager>(true);
        if (tongueGameManager != null)
            tongueGameManager.TongueGameWon += ShowEndScreen;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDestroy()
    *
    * Purpose: Cancela la suscripción al evento de victoria para evitar referencias huérfanas al destruir el objeto.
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
        if (tongueGameManager != null)
            tongueGameManager.TongueGameWon -= ShowEndScreen;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ShowEndScreen()
    *
    * Purpose: Muestra el panel de fin de partida con el mensaje según el puntaje acumulado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ShowEndScreen()
    {
        ApplyEndTitleMessage();

        if (endScreenPanel != null)
            endScreenPanel.SetActive(true);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyEndTitleMessage()
    *
    * Purpose: Elige y asigna el título de éxito o reintento según si se superó el umbral en BrushingScoreManager.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyEndTitleMessage()
    {
        bool success = BrushingScoreManager.Instance != null
            && BrushingScoreManager.Instance.HasMetSuccessScore();

        string message = success ? successTitleMessage : retryTitleMessage;

        if (endTitleTMP != null)
            endTitleTMP.text = message;
        else if (endTitleLegacy != null)
            endTitleLegacy.text = message;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ResolveTitleReferenceIfNeeded()
    *
    * Purpose: Busca el componente de texto del título dentro del panel si no fue asignado en el inspector.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ResolveTitleReferenceIfNeeded()
    {
        if (endTitleTMP != null || endTitleLegacy != null || endScreenPanel == null)
            return;

        Transform title = endScreenPanel.transform.Find("Title");
        if (title == null)
            return;

        endTitleTMP = title.GetComponent<TMP_Text>();
        if (endTitleTMP == null)
            endTitleLegacy = title.GetComponent<Text>();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToMenu()
    *
    * Purpose: Carga la escena del menú principal al pulsar el botón de salida.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToMenu()
    {
        BrushingPauseManager.EnsureUnpaused();
        BrushingMusicManager.StopAndClear();
        SceneManager.LoadScene("MenuScene");
    }
}
