using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: MusicManager.cs
*
* Purpose: Singleton persistente (DontDestroyOnLoad) de música de fondo del flujo Dental Floss: inicia AudioSource
*          al arrancar y expone ajuste de volumen; evita duplicados al cambiar de escena.
*
* Funciones en este archivo:
*   - Awake, Start, SetVolume.
*
* Referenciado desde:
*   - Escena Start.unity (objeto MusicManager con AudioSource).
*   - GameManager.cs: GoToMenu destruye el GameObject del MusicManager antes de cargar MenuScene.
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;
    private AudioSource audioSource;

    /*
    *FN********************************************************************************************************************
    *
    * void Awake()
    *
    * Purpose: Configura el singleton Instance, aplica DontDestroyOnLoad al primer objeto y destruye duplicados;
    *          obtiene el AudioSource del mismo GameObject.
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
        // Singleton para que solo haya uno
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        audioSource = GetComponent<AudioSource>();
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Inicia la reproducción del AudioSource si existe y aún no está sonando.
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
        if (audioSource != null && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetVolume(float volume)
    *
    * Purpose: Asigna el volumen del AudioSource si está disponible (p. ej. desde UI de ajustes).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }
}