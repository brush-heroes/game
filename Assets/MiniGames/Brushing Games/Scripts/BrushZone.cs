using UnityEngine;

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
