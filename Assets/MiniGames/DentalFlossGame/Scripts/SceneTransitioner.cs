using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.SceneManagement;



/*

*MOD*******************************************************************************************************************

*

* ARCHIVO: SceneTransitioner.cs

*

* Purpose: Transiciones entre escenas del flujo Dental Floss con fundido (CanvasGroup): al iniciar aclara desde

*          blanco; tras waitBeforeFade funde a blanco y carga nextSceneName. En escena Start usa entrada más corta.

*

* Funciones en este archivo:

*   - Start, StartTransition, TransitionRoutine, DoFade.

*

* Referenciado desde:

*   - Prefabs/Canvas_Fade.prefab (componente principal de fade).

*   - Escenas Start.unity, Animation.unity (override de waitBeforeFade).

*   - Invoke programado hacia StartTransition al expirar la espera.

*

* Origin: Autoría propia.

*

* Documented by: Luis Felipe Gutiérrez Rodríguez

* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana

*

***********************************************************************************************************************

*/



public class SceneTransitioner : MonoBehaviour

{

                // En la escena inicial, se aclara muy rápido (0.4 segundos)

    public CanvasGroup fadeGroup;

    public float fadeDuration = 1.0f;



    [Header("Time Config")]

    public string nextSceneName;

    public float waitBeforeFade = 3.0f;



    /*

    *FN********************************************************************************************************************

    *

    * void Start()

    *

    * Purpose: Pone fadeGroup en alpha 1, ejecuta fundido de entrada (0,3 s en Start, si no fadeDuration) y programa

    *          StartTransition con Invoke si nextSceneName está definido.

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

        if (fadeGroup != null)

        {

            // Siempre empezamos en blanco (Alpha 1)

            fadeGroup.alpha = 1;



            if (SceneManager.GetActiveScene().name == "Start")

            {



                StartCoroutine(DoFade(1, 0, 0.3f));

            }

            else

            {


                StartCoroutine(DoFade(1, 0, fadeDuration));

            }

        }




        if (!string.IsNullOrEmpty(nextSceneName))

        {

            Invoke("StartTransition", waitBeforeFade);

        }

    }



    /*

    *FN********************************************************************************************************************

    *

    * public void StartTransition()

    *

    * Purpose: Inicia la coroutine TransitionRoutine (público; también destino del Invoke).

    *

    * Origin: Autoría propia.

    *

    * Documented by: Luis Felipe Gutiérrez Rodríguez

    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana

    *

    ***********************************************************************************************************************

    */

    public void StartTransition()

    {

        StartCoroutine(TransitionRoutine());

    }



    /*

    *FN********************************************************************************************************************

    *

    * IEnumerator TransitionRoutine()

    *

    * Purpose: Funde de transparente a blanco y carga nextSceneName con SceneManager.LoadScene.

    *

    * Origin: Autoría propia.

    *

    * Documented by: Luis Felipe Gutiérrez Rodríguez

    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana

    *

    ***********************************************************************************************************************

    */

    IEnumerator TransitionRoutine()

    {

        // Fundido de transparente a blanco antes de cambiar de escena

        yield return StartCoroutine(DoFade(0, 1, fadeDuration));

        SceneManager.LoadScene(nextSceneName);

    }



    /*

    *FN********************************************************************************************************************

    *

    * IEnumerator DoFade(float start, float end, float duration)

    *

    * Purpose: Interpola fadeGroup.alpha entre start y end durante duration con Lerp lineal en el tiempo.

    *

    * Origin: Autoría propia.

    *

    * Documented by: Luis Felipe Gutiérrez Rodríguez

    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana

    *

    ***********************************************************************************************************************

    */

    IEnumerator DoFade(float start, float end, float duration)

    {

        float counter = 0;

        while (counter < duration)

        {

            counter += Time.deltaTime;

            fadeGroup.alpha = Mathf.Lerp(start, end, counter / duration);

            yield return null;

        }

        fadeGroup.alpha = end;

    }

}

