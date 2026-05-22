using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushZoneDetector.cs
*
* Purpose: Registra en qué BrushZone está el cepillo (triggers) y valida si coincide con la fase activa del juego.
*
* Funciones en este archivo:
*   - OnTriggerEnter2D / OnTriggerExit2D: actualiza currentZone.
*   - IsCorrectZone(): compara con BrushGameManager.Instance (currentType, currentSide).
*
* Referenciado desde:
*   - BrushDirt.cs: consulta IsCorrectZone() antes de dañar suciedad.
*   - Escena: componente en el cepillo (Inspector).
*   - Tests/Editor/BrushZoneDetectorTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushZoneDetector : MonoBehaviour
{
    public BrushZone currentZone;

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerEnter2D(Collider2D other)
    *
    * Purpose: Registra la zona de cepillado cuando el collider del cepillo entra en un trigger con BrushZone.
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
        BrushZone zone = other.GetComponent<BrushZone>();

        // Solo actualizar si el collider pertenece a una zona válida
        if (zone != null)
        {
            currentZone = zone;
            Debug.Log("Entró en zona: " + zone.zoneType + " - " + zone.zoneSide);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerExit2D(Collider2D other)
    *
    * Purpose: Limpia la zona activa cuando el cepillo sale del trigger de la zona que estaba registrada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerExit2D(Collider2D other)
    {
        BrushZone zone = other.GetComponent<BrushZone>();

        // Evitar borrar la zona si salimos de otro collider distinto
        if (zone != null && currentZone == zone)
        {
            currentZone = null;
            Debug.Log("Salió de la zona");
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public bool IsCorrectZone()
    *
    * Purpose: Comprueba si la zona actual coincide con el tipo y lado que exige el BrushGameManager en esta fase.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public bool IsCorrectZone()
    {
        if (currentZone == null)
        {
            Debug.Log("No está en ninguna zona");
            return false;
        }

        if (BrushGameManager.Instance == null)
        {
            Debug.LogError("No hay BrushGameManager");
            return false;
        }

        // Comparar zona detectada con la instrucción activa del juego
        bool correct =
            currentZone.zoneType == BrushGameManager.Instance.currentType &&
            currentZone.zoneSide == BrushGameManager.Instance.currentSide;

        Debug.Log("Zona actual: " + currentZone.zoneType + " - " + currentZone.zoneSide +
                  " | Esperado: " + BrushGameManager.Instance.currentType + " - " + BrushGameManager.Instance.currentSide +
                  " | Resultado: " + correct);

        return correct;
    }
}
