using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushZone.cs
*
* Purpose: Define zonas de cepillado por fase (Chewing, Outside, Inside) y lado (Left, Right) mediante colliders
*          y enums compartidos por todo el minijuego principal.
*
* Tipos y contenido en este archivo:
*   - BrushZone (MonoBehaviour): zoneType, zoneSide en cada collider.
*   - ZoneType (enum): Chewing, Outside, Inside.
*   - ZoneSide (enum): Left, Right.
*
* Referenciado desde:
*   - BrushZoneDetector.cs: lee zona actual y compara con BrushGameManager.
*   - BrushDirectionZone.cs, BrushGameManager.cs, BrushController.cs: usan ZoneType.
*   - Editor/BrushDirectionZonesSetup.cs: crea hijos con zoneType.
*   - Tests/Editor/BrushZoneTests.cs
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
* public class BrushZone : MonoBehaviour
*
* Purpose: Marca un collider de fase (masticación, outside o inside) y el lado de la boca (izquierda o derecha)
*          para validar si el cepillo está en la zona correcta del minijuego principal.
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/
public class BrushZone : MonoBehaviour
{
    // Tipo de fase activa en este collider (Chewing, Outside, Inside).
    public ZoneType zoneType;
    // Lado de la boca asociado a este collider.
    public ZoneSide zoneSide;
}

/*
*FN********************************************************************************************************************
*
* public enum ZoneType
*
* Purpose: Define las tres fases del cepillado en el minijuego: masticación, cara externa e interna de los dientes.
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/
public enum ZoneType
{
    Chewing,
    Outside,
    Inside
}

/*
*FN********************************************************************************************************************
*
* public enum ZoneSide
*
* Purpose: Indica si la zona corresponde al lado derecho o izquierdo de la boca en la secuencia del juego.
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/
public enum ZoneSide
{
    Left,
    Right
}
