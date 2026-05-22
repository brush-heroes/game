using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: Plague.cs (clase Plaque)
*
* Purpose: Placa bacteriana en minijuego lateral Outside/Inside; se elimina al tocar el cepillo (tag Brush).
*
* Funciones en este archivo:
*   - OnTriggerEnter2D: Destroy si other tiene tag Brush.
*
* Referenciado desde:
*   - PlagueSpawner.cs (PlaqueSpawner): instancia prefabs con este componente en cada diente.
*   - Tests/Editor/PlagueTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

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
