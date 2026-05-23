using UnityEngine;
using UnityEngine.EventSystems;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: FlossController.cs
*
* Purpose: Control por arrastre del hilo dental (recto/curvo), l�mites por lado (derecho/izquierdo),
*          puntuaci�n por t�cnica y cambio de lado al completar la curva en la parte superior.
*
* Funciones en este archivo:
*   - Start, Update, IsPointerOverUI, DesactivarClicks, ActualizarLimitesSegunLado, PerformBoundedMovement,
*     EvaluateFlossingQuality, SetCurvedFloss, CambiarDeLado, EvaluacionInicio, EvaluacionSalida.
*
* Referenciado desde:
*   - Escena de juego (componente en objeto de seda).
*   - GameManager.cs: AddScore, isGameActive; EndGame desactiva este objeto.
*   - TeethProgression.cs: FlipDientes desde CambiarDeLado.
*   - Tests/Editor/FlossControllerTests.cs
*
* Origin: Autor�a propia.
*
* Documented by: Luis Felipe Guti�rrez Rodr�guez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class FlossController : MonoBehaviour
{
    [Header("Configuraci�n de Movimiento")]
    public float lerpSpeed = 20f;
    public float minY = -0.33f;
    public float maxY = 1.66f;

    public float rightMinX = 2.10f;
    public float rightMaxX = 4.40f;
    public float leftMinX = -4.40f;
    public float leftMaxX = -2.10f;

    [Range(0.1f, 0.5f)]
    public float margenJaladoX = 0.2f;

    [Header("Referencias")]
    public GameObject curvedFlossObj;
    public SpriteRenderer normalFlossRenderer;

    [Header("Puntuaci�n")]
    public int pointsPerSecondCorrect = 15;
    public int pointsPerSecondCurve = 40;
    public int bonusOnComplete = 25;

    private readonly Vector3 escalaInicialSeda = new Vector3(-0.6567135f, 0.6286655f, 0.4942825f);
    private readonly Vector3 posicionInicialSedaDerecha = new Vector3(3.15f, 1.66f, 0f);
    private readonly Vector3 posicionInicialSedaIzquierda = new Vector3(-3.15f, 1.66f, 0f);
    private readonly Vector3 escalaCurva = new Vector3(0.948254f, 0.9928277f, 0.4942825f);
    private readonly Vector3 posicionCurva = new Vector3(0.071f, -0.198f, 0f);

    private bool isDragging = false;
    private bool enModoCurva = false;
    private bool estaEnLadoDerecho = true;
    private float targetX;
    private Vector3 lastPosition;
    private float currentMinX, currentMaxX;
    private float currentMinXJalado, currentMaxXJalado;
    private float contadorPuntaje = 0f;
    private bool puedeSerClickeado = true;

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Coloca la seda en el lado derecho inicial, configura l�mites, sprite curvo oculto y posici�n base.
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Start()
    {
        transform.position = posicionInicialSedaDerecha;
        transform.localScale = escalaInicialSeda;
        estaEnLadoDerecho = true;

        ActualizarLimitesSegunLado();

        if (curvedFlossObj != null)
        {
            curvedFlossObj.transform.localPosition = posicionCurva;
            curvedFlossObj.transform.localScale = escalaCurva;
            curvedFlossObj.SetActive(false);
        }
        targetX = transform.position.x;
        lastPosition = transform.position;
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Gestiona arrastre con rat�n, movimiento acotado, puntuaci�n, modo curva y cambio de lado al llegar a maxY.
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        if (Input.GetMouseButtonDown(0) && puedeSerClickeado && GameManager.Instance != null && GameManager.Instance.isGameActive)
        {
            if (!IsPointerOverUI())
            {
                isDragging = true;
                EvaluacionInicio();
                contadorPuntaje = 0f;
            }
        }

        if (isDragging && GameManager.Instance != null && GameManager.Instance.isGameActive)
        {
            PerformBoundedMovement();
            EvaluateFlossingQuality();
        }

        if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;

            if (!enModoCurva)
            {
                EvaluacionSalida();
            }
            else
            {
                contadorPuntaje = 0f;
                Debug.Log("Seda curva pausada - contin�a presionando para seguir subiendo");
            }
        }

        if (transform.position.y >= maxY - 0.05f && enModoCurva)
        {
            enModoCurva = false;
            SetCurvedFloss(false);
            CambiarDeLado();

            GameManager.Instance.AddScore(bonusOnComplete);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool IsPointerOverUI()
    *
    * Purpose: Evita iniciar arrastre cuando el puntero est� sobre un elemento de UI (EventSystem).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;

        if (EventSystem.current.IsPointerOverGameObject())
        {
            return true;
        }

        return false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void DesactivarClicks()
    *
    * Purpose: Impide nuevos clics/arrastres sobre la seda (p. ej. al finalizar partida desde otro script).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void DesactivarClicks()
    {
        puedeSerClickeado = false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * void ActualizarLimitesSegunLado()
    *
    * Purpose: Asigna currentMinX/currentMaxX y m�rgenes de jalado seg�n estaEnLadoDerecho (derecho o izquierdo).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void ActualizarLimitesSegunLado()
    {
        if (estaEnLadoDerecho)
        {
            currentMinX = rightMinX;
            currentMaxX = rightMaxX;
            currentMinXJalado = rightMinX - margenJaladoX;
            currentMaxXJalado = rightMaxX + margenJaladoX;
        }
        else
        {
            currentMinX = leftMinX;
            currentMaxX = leftMaxX;
            currentMinXJalado = leftMinX - margenJaladoX;
            currentMaxXJalado = leftMaxX + margenJaladoX;
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void PerformBoundedMovement()
    *
    * Purpose: Mueve la seda hacia la posici�n del rat�n con Lerp, clamp en Y y X (con margen extra en Y m�nimo).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void PerformBoundedMovement()
    {
        Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0;

        float targetY = Mathf.Clamp(mousePos.y, minY, maxY);

        if (transform.position.y <= minY + 0.1f)
            targetX = Mathf.Clamp(mousePos.x, currentMinXJalado, currentMaxXJalado);
        else
            targetX = Mathf.Clamp(mousePos.x, currentMinX, currentMaxX);

        Vector3 targetPos = new Vector3(targetX, targetY, 0f);
        float smoothedY = Mathf.Lerp(transform.position.y, targetPos.y, lerpSpeed * Time.deltaTime);
        float finalX = Mathf.Lerp(transform.position.x, targetX, lerpSpeed * Time.deltaTime);

        transform.position = new Vector3(finalX, smoothedY, 0f);
        lastPosition = transform.position;
    }

    /*
    *FN********************************************************************************************************************
    *
    * void EvaluateFlossingQuality()
    *
    * Purpose: Activa modo curva al jalar en Y m�nimo, otorga puntos por intervalo (recto/curva) v�a GameManager.AddScore.
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void EvaluateFlossingQuality()
    {
        if (enModoCurva)
        {
            SetCurvedFloss(true);

            if (isDragging)
            {
                contadorPuntaje += Time.deltaTime;
                if (contadorPuntaje >= 0.5f)
                {
                    GameManager.Instance.AddScore(pointsPerSecondCurve);
                    contadorPuntaje = 0f;
                    Debug.Log("Modo curva: +" + pointsPerSecondCurve + " puntos");
                }
            }
            return;
        }

        bool estaAbajo = transform.position.y <= minY + 0.05f;

        if (estaAbajo && isDragging)
        {
            bool jalandoHaciaDiente = estaEnLadoDerecho ? transform.position.x > currentMaxX : transform.position.x < currentMinX;

            if (jalandoHaciaDiente)
            {
                enModoCurva = true;
                SetCurvedFloss(true);
                GameManager.Instance.AddScore(pointsPerSecondCurve / 2);
                Debug.Log("Modo curva activado. Sube la seda hasta arriba sin soltar");
                contadorPuntaje = 0f;
                return;
            }
        }

        if (transform.position.y < maxY && isDragging)
        {
            contadorPuntaje += Time.deltaTime;
            if (contadorPuntaje >= 0.5f)
            {
                GameManager.Instance.AddScore(pointsPerSecondCorrect);
                contadorPuntaje = 0f;
            }
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void SetCurvedFloss(bool active)
    *
    * Purpose: Alterna visual entre seda curva (GameObject) y seda recta (SpriteRenderer).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void SetCurvedFloss(bool active)
    {
        if (curvedFlossObj != null) curvedFlossObj.SetActive(active);
        if (normalFlossRenderer != null) normalFlossRenderer.enabled = !active;
    }

    /*
    *FN********************************************************************************************************************
    *
    * void CambiarDeLado()
    *
    * Purpose: Tras completar un lado, invierte lado, reposiciona seda, actualiza l�mites y voltea dientes (TeethProgression).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void CambiarDeLado()
    {
        estaEnLadoDerecho = !estaEnLadoDerecho;
        ActualizarLimitesSegunLado();

        float absoluteX = Mathf.Abs(escalaInicialSeda.x);
        transform.localScale = new Vector3(estaEnLadoDerecho ? -absoluteX : absoluteX, escalaInicialSeda.y, escalaInicialSeda.z);

        Vector3 nuevaPos = estaEnLadoDerecho ? posicionInicialSedaDerecha : posicionInicialSedaIzquierda;
        transform.position = nuevaPos;
        targetX = nuevaPos.x;
        lastPosition = transform.position;

        TeethProgression teeth = FindObjectOfType<TeethProgression>();
        if (teeth != null)
        {
            teeth.FlipDientes(estaEnLadoDerecho);
        }

        Debug.Log(estaEnLadoDerecho ? "Cambiado a lado DERECHO" : "Cambiado a lado IZQUIERDO");
    }

    /*
    *FN********************************************************************************************************************
    *
    * void EvaluacionInicio()
    *
    * Purpose: Registro en consola al comenzar un arrastre de la seda (feedback de depuraci�n).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void EvaluacionInicio()
    {
        Debug.Log("Comenz� movimiento de seda");
    }

    /*
    *FN********************************************************************************************************************
    *
    * void EvaluacionSalida()
    *
    * Purpose: Registro en consola al soltar la seda fuera del modo curva (fin de movimiento normal).
    *
    * Origin: Autor�a propia.
    *
    * Documented by: Luis Felipe Guti�rrez Rodr�guez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void EvaluacionSalida()
    {
        Debug.Log("Movimiento normal terminado");
    }
}