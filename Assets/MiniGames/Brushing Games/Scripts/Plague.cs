using UnityEngine;

public class Plaque : MonoBehaviour
{
    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerEnter2D(Collider2D other)
    *
    * Purpose: Elimina la placa dental cuando entra en contacto con un collider etiquetado como Brush.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Brush"))
        {
            Destroy(gameObject);
        }
    }
}
