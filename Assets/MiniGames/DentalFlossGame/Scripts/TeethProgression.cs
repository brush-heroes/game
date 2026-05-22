using System.Collections.Generic;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: TeethProgression.cs
*
* Purpose: Actualiza sprites de dientes (sucio / medio / limpio) según umbrales de puntaje de GameManager
*          y voltea la escala horizontal al cambiar de lado del hilo.
*
* Funciones en este archivo:
*   - Start, Update, UpdateSprites, FlipDientes.
*
* Referenciado desde:
*   - FlossController.cs: FlipDientes desde CambiarDeLado.
*   - GameManager.cs: totalScore leído en Update.
*   - Tests/Editor/TeethProgressionTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class TeethProgression : MonoBehaviour
{
    public Sprite dirtyTeeth;
    public Sprite mediumTeeth;
    public Sprite cleanTeeth;

    public int mediumLimit = 500;
    public int cleanLimit = 1000;

    public List<SpriteRenderer> teethRenderers;

    private Sprite currentActiveSprite;
    private bool estaMirandoDerecha = true;

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Inicializa el sprite activo como dientes sucios y aplica UpdateSprites a todos los renderers.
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
        currentActiveSprite = dirtyTeeth;
        UpdateSprites(currentActiveSprite);
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Lee GameManager.Instance.totalScore y cambia sprite si cruza mediumLimit o cleanLimit.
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
        if (GameManager.Instance == null) return;

        int score = GameManager.Instance.totalScore;
        Sprite newSprite;

        if (score >= cleanLimit)
            newSprite = cleanTeeth;
        else if (score >= mediumLimit)
            newSprite = mediumTeeth;
        else
            newSprite = dirtyTeeth;

        if (newSprite != currentActiveSprite)
        {
            currentActiveSprite = newSprite;
            UpdateSprites(currentActiveSprite);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void UpdateSprites(Sprite newSprite)
    *
    * Purpose: Asigna newSprite a cada SpriteRenderer de la lista teethRenderers (ignora referencias nulas).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void UpdateSprites(Sprite newSprite)
    {
        foreach (SpriteRenderer renderer in teethRenderers)
        {
            if (renderer != null)
            {
                renderer.sprite = newSprite;
            }
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void FlipDientes(bool mirandoDerecha)
    *
    * Purpose: Voltea scale.x de cada diente para orientarlos hacia el lado activo del minijuego.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void FlipDientes(bool mirandoDerecha)
    {
        estaMirandoDerecha = mirandoDerecha;

        foreach (SpriteRenderer renderer in teethRenderers)
        {
            if (renderer != null)
            {
                Vector3 scale = renderer.transform.localScale;
                scale.x = mirandoDerecha ? Mathf.Abs(scale.x) : -Mathf.Abs(scale.x);
                renderer.transform.localScale = scale;
            }
        }
    }
}