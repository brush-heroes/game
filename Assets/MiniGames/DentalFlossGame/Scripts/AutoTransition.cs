using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: AutoTransition.cs
*
* Purpose: Carga automática de otra escena tras waitTime sin fundido (alternativa simple a SceneTransitioner).
*
* Funciones en este archivo:
*   - Start, ChangeScene.
*
* Referenciado desde:
*   - Escenas de transición del minijuego.
*   - Tests/Editor/AutoTransitionTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class AutoTransition : MonoBehaviour
{
    public float waitTime = 3.5f;
    public string secondSceneName = "Zoom";

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Programa ChangeScene con Invoke tras waitTime segundos.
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
        Invoke("ChangeScene", waitTime);
    }

    /*
    *FN********************************************************************************************************************
    *
    * void ChangeScene()
    *
    * Purpose: Carga secondSceneName mediante SceneManager (destino del Invoke).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void ChangeScene()
    {
        SceneManager.LoadScene(secondSceneName);
    }
}
