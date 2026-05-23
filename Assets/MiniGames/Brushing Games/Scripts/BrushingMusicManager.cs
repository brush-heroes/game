using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingMusicManager.cs
*
* Purpose: Reproduce la música de fondo del minijuego Brushing en bucle mientras dura la escena BrushingGame.
*
* Funciones en este archivo:
*   - Awake / Start: configura AudioSource en loop e inicia la reproducción.
*   - StopAndClear() (estático): detiene la música antes de salir al menú.
*   - SetVolume(float): ajuste opcional de volumen.
*
* Referenciado desde:
*   - Escena BrushingGame: GameObject con AudioSource + este componente (Inspector).
*   - BrushEndScreen.cs: GoToMenu() llama StopAndClear().
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

[RequireComponent(typeof(AudioSource))]
public class BrushingMusicManager : MonoBehaviour
{
    public static BrushingMusicManager Instance { get; private set; }

    [SerializeField] private AudioClip backgroundMusic;

    private AudioSource audioSource;

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Registra el singleton de escena, obtiene AudioSource y deja loop activado sin playOnAwake.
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

        audioSource = GetComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;

        if (backgroundMusic != null)
            audioSource.clip = backgroundMusic;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Inicia la música al cargar la escena BrushingGame si hay clip asignado.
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
        PlayIfNeeded();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDestroy()
    *
    * Purpose: Limpia la referencia estática al destruirse el objeto de música de la escena.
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
        if (Instance == this)
            Instance = null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public static void StopAndClear()
    *
    * Purpose: Detiene la música de fondo antes de cargar MenuScene (botón Volver al menú).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public static void StopAndClear()
    {
        if (Instance == null)
            return;

        Instance.StopInternal();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetVolume(float volume)
    *
    * Purpose: Ajusta el volumen del AudioSource de la música de fondo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetVolume(float volume)
    {
        if (audioSource != null)
            audioSource.volume = Mathf.Clamp01(volume);
    }

    private void PlayIfNeeded()
    {
        if (audioSource == null || audioSource.clip == null)
        {
            Debug.LogWarning(
                "BrushingMusicManager: Asigna el AudioClip en el componente o en el AudioSource.");
            return;
        }

        if (!audioSource.isPlaying)
            audioSource.Play();
    }

    private void StopInternal()
    {
        if (audioSource != null)
            audioSource.Stop();
    }
}
