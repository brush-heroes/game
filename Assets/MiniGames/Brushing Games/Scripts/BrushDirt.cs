using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushDirt.cs
*
* Purpose: Aplica daño vertical a la suciedad cuando el cepillo está en la zona correcta (BrushZoneDetector) y con
*          cooldown, notificando limpieza al BrushGameManager al destruirse la mancha.
*
* Funciones en este archivo:
*   - Start: obtiene DirtHealth local.
*   - OnTriggerStay2D: valida zona con BrushZoneDetector e invoca TakeDamage; AddClean al morir la suciedad.
*
* Referenciado desde:
*   - Escena: prefabs de suciedad con este componente + DirtHealth + tag/collider.
*   - Tests/Editor/BrushDirtTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushDirt : MonoBehaviour
{
    private DirtHealth dirtHealth;

    private float damageCooldown = 0.3f;
    private float lastDamageTime;

    private Vector3 lastBrushPosition;

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Obtiene la referencia a DirtHealth en el mismo GameObject al iniciar la escena.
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
        dirtHealth = GetComponent<DirtHealth>();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerStay2D(Collider2D other)
    *
    * Purpose: Aplica daño a la suciedad cuando el cepillo está en la zona correcta y se mueve verticalmente con cooldown.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerStay2D(Collider2D other)
    {
        BrushZoneDetector brush = other.GetComponent<BrushZoneDetector>();

        // Requiere cepillo en la zona indicada por el gestor de juego
        if (brush == null || !brush.IsCorrectZone())
            return;

        // Respetar intervalo entre golpes de daño
        if (Time.time - lastDamageTime < damageCooldown)
            return;

        // Calcular desplazamiento del cepillo desde el frame anterior
        Vector3 currentPos = other.transform.position;
        Vector3 movement = currentPos - lastBrushPosition;

        lastBrushPosition = currentPos;

        // Ignorar si el cepillo está casi quieto
        if (movement.magnitude < 0.01f)
            return;

        // Solo cuenta movimiento predominantemente vertical (cepillado arriba/abajo)
        if (Mathf.Abs(movement.y) <= Mathf.Abs(movement.x))
            return;

        if (dirtHealth != null)
        {
            dirtHealth.TakeDamage(1);

            // Notificar limpieza al gestor cuando la suciedad muere
            if (dirtHealth.IsDead())
            {
                BrushGameManager.Instance.AddClean();
            }

            lastDamageTime = Time.time;
        }
    }
}
