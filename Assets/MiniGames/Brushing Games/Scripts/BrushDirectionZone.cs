using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushDirectionZone.cs
*
* Purpose: Sub-zonas de orientación del cepillo (Left, Right, Front) dentro de cada fase; define prioridad al solaparse.
*
* Tipos y contenido en este archivo:
*   - BrushDirectionSubZone (enum): Left, Right, Front.
*   - BrushDirectionZone (MonoBehaviour): zoneType, subZone, overlapPriority.
*   - Reset(): asigna prioridad 10 a Front y 5 a laterales.
*
* Referenciado desde:
*   - BrushDirectionZoneDetector.cs: detecta solapamientos y llama BrushController.ApplyDirectionPose.
*   - Editor/BrushDirectionZonesSetup.cs: crea hijos Direction_* con este componente.
*   - Tests/Editor/BrushDirectionZoneTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

/*
*FN********************************************************************************************************************
*
* public enum BrushDirectionSubZone
*
* Purpose: Define las sub-zonas anatómicas (izquierda, derecha y frente) dentro de cada fase del cepillado.
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/
public enum BrushDirectionSubZone
{
    Left,
    Right,
    Front
}

/*
*FN********************************************************************************************************************
*
* public class BrushDirectionZone : MonoBehaviour
*
* Purpose: Collider que indica qué orientación debe tomar el cepillo (izq/der/frente) según el área del diente
*          en la fase activa (Chewing, Outside o Inside).
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/
public class BrushDirectionZone : MonoBehaviour
{
    // Fase del minijuego a la que pertenece este collider
    public ZoneType zoneType;
    // Sub-zona anatómica (Left, Right, Front)
    public BrushDirectionSubZone subZone;

    [Tooltip("Si varias zonas se solapan, gana la de mayor prioridad. Frente suele ser más alto.")]
    public int overlapPriority = 5;

    /*
    *FN********************************************************************************************************************
    *
    * private void Reset()
    *
    * Purpose: Asigna prioridad de solapamiento por defecto al crear o resetear el componente en el editor.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Reset()
    {
        // Frente gana sobre laterales cuando varias zonas se solapan
        overlapPriority = subZone == BrushDirectionSubZone.Front ? 10 : 5;
    }
}
