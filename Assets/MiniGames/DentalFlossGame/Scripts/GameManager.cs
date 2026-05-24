using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: GameManager.cs
*
* Purpose: Singleton del minijuego de hilo dental: temporizador, puntaje, UI (timer/score/panel final),
*          fin de partida y navegación (reinicio / menú).
*
* Funciones en este archivo:
*   - Awake, Start, Update, UpdateInterface, AddScore, EndGame, Restart, GoToMenu.
*
* Referenciado desde:
*   - Escenas Game.unity, DentalFlossGame.unity (componente en escena).
*   - FlossController.cs: AddScore, isGameActive.
*   - TeethProgression.cs: totalScore.
*   - TipManager.cs: invocado desde EndGame.
*   - RestartButton.cs: activado al final desde EndGame.
*   - FlossPauseManager.cs: pausa manual durante la partida.
*   - Tests/Editor/GameManagerTests.cs
*   - Menu/GameCardUI.cs: LoadFloss carga el flujo del minijuego.
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Game Settings")]
    public float remainingTime = 20f;
    public int totalScore = 0;
    public bool isGameActive = true;

    /// <summary>True mientras la partida está en curso (permite pausar).</summary>
    public bool CanPause => isGameActive;

    /// <summary>Fires once when the game session ends (timer reaches zero).</summary>
    public event System.Action GameEnded;

    [Header("UI References")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI scoreText;
    public GameObject finalPanel;
    public TextMeshProUGUI finalScoreText;

    /*
    *FN********************************************************************************************************************
    *
    * void Awake()
    *
    * Purpose: Establece el singleton Instance; destruye duplicados del GameManager en la escena.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Restaura timeScale, oculta el panel final y registra inicio del minijuego en consola.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Start()
    {
        Time.timeScale = 1;
        if (finalPanel != null) finalPanel.SetActive(false);
        Debug.Log("Juego de Dental Floss iniciado correctamente");
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Descuenta remainingTime mientras isGameActive; actualiza UI o llama EndGame al llegar a cero.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        if (isGameActive)
        {
            if (remainingTime > 0)
            {
                remainingTime -= Time.deltaTime;
                UpdateInterface();
            }
            else
            {
                EndGame();
            }
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void UpdateInterface()
    *
    * Purpose: Sincroniza timerText y scoreText con remainingTime (redondeado arriba) y totalScore.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void UpdateInterface()
    {
        if (timerText != null) timerText.text = "Tiempo: " + Mathf.Ceil(remainingTime).ToString();
        if (scoreText != null) scoreText.text = "Puntos: " + totalScore;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddScore(int amount)
    *
    * Purpose: Suma puntos a totalScore solo mientras la partida está activa (isGameActive).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddScore(int amount)
    {
        if (isGameActive)
        {
            totalScore += amount;
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void EndGame()
    *
    * Purpose: Finaliza la partida: desactiva juego, muestra panel final, tip aleatorio, puntaje final,
    *          oculta FlossController y activa RestartButton.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void EndGame()
    {
        isGameActive = false;
        FlossPauseManager.EnsureUnpaused();
        remainingTime = 0;
        GameEnded?.Invoke();

        if (finalPanel != null)
        {
            finalPanel.SetActive(true);

            // Mostrar tip aleatorio
            TipManager tipManager = finalPanel.GetComponentInChildren<TipManager>();
            if (tipManager != null)
            {
                tipManager.MostrarTipAleatorio();
            }
        }

        if (finalScoreText != null) finalScoreText.text = "Puntaje Final: " + totalScore;

        FlossController floss = FindObjectOfType<FlossController>();
        if (floss != null)
        {
            floss.gameObject.SetActive(false);
        }

        // Activar el boton 3D
        RestartButton restartButton = FindObjectOfType<RestartButton>();
        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(true);
        }

        // Time.timeScale = 0;  // NO pausar
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void Restart()
    *
    * Purpose: Recarga la escena activa con timeScale normalizado (reinicio desde UI).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Restart()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToMenu()
    *
    * Purpose: Carga MenuScene y restaura timeScale (salida al menú principal). Destruye el MusicManager para evitar música duplicada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToMenu()
    {
        FlossPauseManager.EnsureUnpaused();
        MusicManager.StopAndClear();
        SceneManager.LoadScene("MenuScene");
    }
}