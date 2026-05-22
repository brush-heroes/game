using System.Collections;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingTongueItem.cs
*
* Purpose: Ítem móvil en la lengua (suciedad o higiene): rebota en límites, responde al toque y aviso visual por inactividad.
*
* Funciones públicas en este archivo:
*   - Init(bounds, gameManager), Select(), CanInteract.
*   - SetBusy, StartIdleWarningBlink, StopIdleWarningBlink.
*
* Referenciado desde:
*   - TongueGameManager.cs: spawn, toques, RemoveDirt, ClickedHygieneItem, avisos idle.
*   - Tests/Editor/BrushingTongueItemTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushingTongueItem : MonoBehaviour
{
    [Header("Tipo de item")]
    public bool isDirt = true;

    [Header("Movimiento")]
    public float speed = 2f;

    private Vector2 direction;
    private Collider2D tongueBounds;
    private TongueGameManager manager;
    private SpriteRenderer spriteRenderer;
    private bool isBusy;
    private Coroutine warningBlinkRoutine;

    /*
    *FN********************************************************************************************************************
    *
    * public bool CanInteract
    *
    * Purpose: Indica si el ítem puede recibir toques (activo y no bloqueado por aviso de inactividad).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public bool CanInteract => !isBusy && gameObject.activeInHierarchy;

    /*
    *FN********************************************************************************************************************
    *
    * public void Init(Collider2D bounds, TongueGameManager gameManager)
    *
    * Purpose: Configura límites, referencia al manager, renderer y dirección aleatoria de movimiento dentro de la lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Init(Collider2D bounds, TongueGameManager gameManager)
    {
        tongueBounds = bounds;
        manager = gameManager;
        spriteRenderer = GetComponent<SpriteRenderer>();

        direction = Random.insideUnitCircle.normalized;

        // Evitar vector cero que detendría el desplazamiento
        if (direction == Vector2.zero)
            direction = Vector2.right;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Desplaza el ítem dentro de la lengua y rebota al salir del collider de límites si no está ocupado.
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
        if (isBusy || tongueBounds == null)
            return;

        transform.Translate(direction * speed * Time.deltaTime);
        CheckBounds();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void CheckBounds()
    *
    * Purpose: Invierte la dirección y empuja ligeramente hacia adentro si el ítem sale del área de la lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void CheckBounds()
    {
        if (!tongueBounds.OverlapPoint(transform.position))
        {
            direction *= -1;
            transform.Translate(direction * speed * Time.deltaTime * 2f);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void Select()
    *
    * Purpose: Procesa el toque del jugador: elimina suciedad o penaliza si tocó un ítem de higiene buena.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Select()
    {
        if (!CanInteract || manager == null)
            return;

        if (isDirt)
            manager.RemoveDirt(this);
        else
            manager.ClickedHygieneItem(this);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetBusy(bool busy)
    *
    * Purpose: Bloquea o libera la interacción del ítem (p. ej. durante parpadeo de aviso por inactividad).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetBusy(bool busy)
    {
        isBusy = busy;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartIdleWarningBlink(float interval)
    *
    * Purpose: Inicia el parpadeo visual de advertencia por inactividad del jugador en la fase de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartIdleWarningBlink(float interval)
    {
        StopIdleWarningBlink();
        warningBlinkRoutine = StartCoroutine(CoIdleWarningBlink(interval));
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StopIdleWarningBlink()
    *
    * Purpose: Detiene la corrutina de parpadeo y deja el sprite visible de nuevo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StopIdleWarningBlink()
    {
        if (warningBlinkRoutine != null)
        {
            StopCoroutine(warningBlinkRoutine);
            warningBlinkRoutine = null;
        }

        if (spriteRenderer != null)
            spriteRenderer.enabled = true;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator CoIdleWarningBlink(float interval)
    *
    * Purpose: Alterna la visibilidad del sprite en bucle mientras dura el aviso de inactividad.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator CoIdleWarningBlink(float interval)
    {
        while (true)
        {
            if (spriteRenderer != null)
                spriteRenderer.enabled = !spriteRenderer.enabled;

            yield return new WaitForSeconds(interval);
        }
    }
}
