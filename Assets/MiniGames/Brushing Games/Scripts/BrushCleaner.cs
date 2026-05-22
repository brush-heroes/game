using UnityEngine;

public class BrushCleaner : MonoBehaviour
{
    public DirtHealth currentDirt;

    public float damageCooldown = 0.3f;
    private float lastDamageTime;

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerEnter2D(Collider2D collision)
    *
    * Purpose: Asigna la suciedad actual cuando el cepillo entra en contacto con un collider etiquetado como Dirt.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Dirt"))
        {
            currentDirt = collision.GetComponent<DirtHealth>();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerExit2D(Collider2D collision)
    *
    * Purpose: Libera la referencia a la suciedad cuando el cepillo deja de solaparse con ese collider.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Dirt"))
        {
            // Solo limpiar si salimos del mismo objeto que teníamos activo
            if (collision.GetComponent<DirtHealth>() == currentDirt)
            {
                currentDirt = null;
            }
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Aplica daño periódico a la suciedad bajo el cepillo mientras se respeta el cooldown configurado.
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
        if (currentDirt != null)
        {
            if (Time.time - lastDamageTime >= damageCooldown)
            {
                currentDirt.TakeDamage(1);
                lastDamageTime = Time.time;
            }
        }
    }
}
