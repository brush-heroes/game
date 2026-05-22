using System.Collections.Generic;
using UnityEngine;
using TMPro;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: TipManager.cs
*
* Purpose: Muestra un consejo de higiene oral aleatorio en un TextMeshProUGUI (al iniciar o al finalizar partida).
*
* Funciones en este archivo:
*   - Start, MostrarTipAleatorio.
*
* Referenciado desde:
*   - GameManager.cs: EndGame llama MostrarTipAleatorio en el panel final.
*   - Panel final en escena (componente en hijos de finalPanel).
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class TipManager : MonoBehaviour
{
    [TextArea]
    public string[] tips;
    public TextMeshProUGUI tipText;

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Al cargar el componente, muestra un tip aleatorio en tipText si hay datos configurados.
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
        MostrarTipAleatorio();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void MostrarTipAleatorio()
    *
    * Purpose: Elige un índice aleatorio del arreglo tips y lo asigna a tipText.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void MostrarTipAleatorio()
    {
        if (tips != null && tips.Length > 0 && tipText != null)
        {
            int indiceAleatorio = Random.Range(0, tips.Length);
            tipText.text = tips[indiceAleatorio];
        }
    }
}