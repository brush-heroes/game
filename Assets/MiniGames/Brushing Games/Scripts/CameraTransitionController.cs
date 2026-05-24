using System;
using System.Collections;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: CameraTransitionController.cs
*
* Purpose: Mueve la cámara ortográfica entre vistas (normal, zoom outside/inside, lengua, inicio) con transición suave.
*
* Funciones públicas en este archivo:
*   - GoToNormalView, GoToInitialStartView, CoGoToInitialStartView.
*   - GoToOutsideZoomView, GoToLeftOutsideZoomView, GoToTongueZoomView.
*   - MoveDuration (propiedad).
*
* Referenciado desde:
*   - CameraTestInput.cs: todas las transiciones de flujo (cameraController.*).
*   - Escena BrushingGame: referencia en CameraTestInput (Inspector).
*   - Tests/Editor/CameraTransitionControllerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class CameraTransitionController : MonoBehaviour
{
    public Camera mainCamera;

    [Header("Targets")]
    public Transform normalView;
    public Transform outsideZoomView;
    public Transform OutsideLeftZoomView;
    public Transform TongueZoomView;


    [Header("Zoom Sizes")]
    public float normalSize = 5f;
    public float initialStartSize = 10f;
    public float outsideZoomSize = 3f;
    public float outsideZoomSizeLeft = 3f;
    public float tongueZoomSize = 3f;

    [Header("Speed")]
    public float moveDuration = 1f;

    /*
    *FN********************************************************************************************************************
    *
    * public float MoveDuration
    *
    * Purpose: Expone la duración configurada de las transiciones de cámara para otros sistemas (p. ej. finale).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public float MoveDuration => moveDuration;

    private Coroutine currentTransition;

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Asigna la cámara principal si no fue referenciada en el inspector.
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
        if (mainCamera == null)
            mainCamera = Camera.main;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Coloca la cámara en la vista normal con el tamaño ortográfico inicial al cargar la escena.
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
        if (mainCamera == null)
            return;

        if (normalView != null)
        {
            Vector3 startPos = new Vector3(
                normalView.position.x,
                normalView.position.y,
                mainCamera.transform.position.z
            );
            mainCamera.transform.position = startPos;
        }

        mainCamera.orthographicSize = initialStartSize;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToNormalView()
    *
    * Purpose: Anima la cámara hacia la vista general de cepillado con tamaño ortográfico normal.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToNormalView()
    {
        StartTransition(normalView, normalSize);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToInitialStartView()
    *
    * Purpose: Anima la cámara a la vista amplia inicial (misma que al cargar la escena).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    /// <summary>Vista amplia inicial (misma que al cargar la escena).</summary>
    public void GoToInitialStartView()
    {
        StartTransition(normalView, initialStartSize);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public IEnumerator CoGoToInitialStartView(Action<float> onProgress = null)
    *
    * Purpose: Transición corrutina a la vista inicial; reporta progreso 0–1 cada frame para efectos sincronizados.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    /// <summary>Zoom out a la vista inicial; onProgress recibe t de 0 a 1 cada frame.</summary>
    public IEnumerator CoGoToInitialStartView(Action<float> onProgress = null)
    {
        if (currentTransition != null)
            StopCoroutine(currentTransition);

        yield return CoTransitionTo(normalView, initialStartSize, onProgress);
        currentTransition = null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToOutsideZoomView()
    *
    * Purpose: Enfoca el lateral derecho exterior para el minijuego de bacterias con zoom configurado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToOutsideZoomView()
    {
        StartTransition(outsideZoomView, outsideZoomSize);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToLeftOutsideZoomView()
    *
    * Purpose: Enfoca el lateral izquierdo exterior con el tamaño de zoom izquierdo configurado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToLeftOutsideZoomView()
    {
        StartTransition(OutsideLeftZoomView, outsideZoomSizeLeft);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void GoToTongueZoomView()
    *
    * Purpose: Enfoca la zona de la lengua para los minijuegos de pasadas y eliminación de ítems.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void GoToTongueZoomView()
    {
        StartTransition(TongueZoomView, tongueZoomSize);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void StartTransition(Transform target, float targetSize)
    *
    * Purpose: Cancela transición previa e inicia corrutina de movimiento y zoom hacia el objetivo indicado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void StartTransition(Transform target, float targetSize)
    {
        if (currentTransition != null)
            StopCoroutine(currentTransition);

        currentTransition = StartCoroutine(CoTransitionTo(target, targetSize));
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator CoTransitionTo(Transform target, float targetSize, Action<float> onProgress = null)
    *
    * Purpose: Interpola posición y tamaño ortográfico con SmoothStep; opcionalmente notifica progreso por frame.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator CoTransitionTo(Transform target, float targetSize, Action<float> onProgress = null)
    {
        if (mainCamera == null || target == null)
            yield break;

        Vector3 startPos = mainCamera.transform.position;
        float startSize = mainCamera.orthographicSize;

        Vector3 endPos = new Vector3(
            target.position.x,
            target.position.y,
            mainCamera.transform.position.z
        );

        float time = 0f;

        while (time < moveDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / moveDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            mainCamera.transform.position = Vector3.Lerp(startPos, endPos, eased);
            mainCamera.orthographicSize = Mathf.Lerp(startSize, targetSize, eased);
            onProgress?.Invoke(eased);

            yield return null;
        }

        // Asegurar estado final exacto al terminar la interpolación
        mainCamera.transform.position = endPos;
        mainCamera.orthographicSize = targetSize;
        onProgress?.Invoke(1f);
    }
}
