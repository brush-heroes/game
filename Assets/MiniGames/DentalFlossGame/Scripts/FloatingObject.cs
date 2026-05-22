using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: FloatingObject.cs
*
* Purpose: Animación vertical sinusoidal decorativa (efecto de flotación en objetos de escena).
*
* Funciones en este archivo:
*   - Start, Update.
*
* Referenciado desde:
*   - Tests/Editor/FloatingObjectTests.cs
*   - Objetos en escena que incluyan este componente.
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class FloatingObject : MonoBehaviour
{
    public float speed = 2f;
    public float amplitude = 0.2f;
    private float localTime = 0f;
    private float yStart;

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Guarda la posición Y inicial y reinicia localTime para la onda sinusoidal.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Start()
    {
        yStart = transform.position.y;
        localTime = 0f;
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Desplaza el objeto en Y según sin(localTime * speed) * amplitude manteniendo X y Z.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        localTime += Time.deltaTime;
        float newY = yStart + Mathf.Sin(localTime * speed) * amplitude;
        transform.position = new Vector3(transform.position.x, newY, transform.position.z);
    }
}
