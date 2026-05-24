using UnityEngine;
using UnityEngine.SceneManagement;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: RestartButton.cs
*
* Purpose: Reinicia la escena activa del minijuego de hilo dental (botón 3D/UI al final de la partida).
*
* Funciones en este archivo:
*   - Reiniciar.
*
* Referenciado desde:
*   - GameManager.cs: EndGame activa el GameObject del botón.
*   - Game.unity: OnClick u otro evento que llama Reiniciar.
*   - Tests/Editor/RestartButtonTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class RestartButton : MonoBehaviour
{
    /*
    *FN********************************************************************************************************************
    *
    * public void Reiniciar()
    *
    * Purpose: Restaura timeScale y recarga la escena actual (mismo flujo que GameManager.Restart).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Reiniciar()
    {
        Debug.Log("Reiniciando juego...");
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}