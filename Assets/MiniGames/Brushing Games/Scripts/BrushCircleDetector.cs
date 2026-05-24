using System.Collections.Generic;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushCircleDetector.cs
*
* Purpose: Detecta un gesto circular con el cepillo y, al cerrar el trazo, daña la suciedad que BrushCleaner tenga activa.
*
* Funciones en este archivo:
*   - Update: registra puntos del movimiento y evalúa si forman un círculo válido.
*   - (lógica interna): al detectar círculo, TakeDamage en brushCleaner.currentDirt.
*
* Referenciado desde:
*   - Escena: componente en el cepillo junto a BrushCleaner (Inspector).
*   - Tests/Editor/BrushCircleDetectorTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushCircleDetector : MonoBehaviour
{
    public float closeDistance = 1.0f;
    public int minPoints = 6;
    public float minMovement = 0.05f;

    public BrushCleaner brushCleaner;

    private List<Vector2> points = new List<Vector2>();

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Registra la trayectoria del puntero y detecta gestos circulares para dañar la suciedad bajo el cepillo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        if (TryGetPointerWorldPosition(out Vector2 pointerWorldPosition))
        {
            // Solo añadir si hubo desplazamiento mínimo respecto al último punto
            if (points.Count == 0 || Vector2.Distance(points[points.Count - 1], pointerWorldPosition) > minMovement)
            {
                points.Add(pointerWorldPosition);
            }

            // Mantener ventana acotada de puntos recientes
            if (points.Count > 20)
                points.RemoveAt(0);

            if (IsCircle())
            {
                Debug.Log("CIRCULO DETECTADO");

                // Aplicar daño si hay suciedad asociada al cepillo
                if (brushCleaner != null && brushCleaner.currentDirt != null)
                {
                    brushCleaner.currentDirt.TakeDamage(1);
                }

                points.Clear();
            }
        }
        else
        {
            // Sin input activo: reiniciar el trazo
            points.Clear();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool TryGetPointerWorldPosition(out Vector2 worldPosition)
    *
    * Purpose: Convierte la posición del primer touch o del botón del ratón a coordenadas de mundo 2D.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool TryGetPointerWorldPosition(out Vector2 worldPosition)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            worldPosition = default;
            return false;
        }

        if (Input.touchCount > 0)
        {
            worldPosition = cam.ScreenToWorldPoint(Input.GetTouch(0).position);
            return true;
        }

        if (Input.GetMouseButton(0))
        {
            worldPosition = cam.ScreenToWorldPoint(Input.mousePosition);
            return true;
        }

        worldPosition = default;
        return false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * bool IsCircle()
    *
    * Purpose: Evalúa si la secuencia de puntos forma un trazo circular cerrado con cambios de dirección suficientes.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    bool IsCircle()
    {
        if (points.Count < minPoints) return false;

        float distanceStartEnd = Vector2.Distance(points[0], points[points.Count - 1]);
        float totalDistance = GetTotalDistance();

        int directionChanges = 0;

        // Contar giros significativos entre segmentos consecutivos
        for (int i = 2; i < points.Count; i++)
        {
            Vector2 dir1 = (points[i - 1] - points[i - 2]).normalized;
            Vector2 dir2 = (points[i] - points[i - 1]).normalized;

            float dot = Vector2.Dot(dir1, dir2);

            if (dot < 0.9f)
            {
                directionChanges++;
            }
        }

        // Cierre del trazo y curvatura o longitud mínima del gesto
        return distanceStartEnd < closeDistance
            && (directionChanges > 3 || totalDistance > 0.8f);
    }

    /*
    *FN********************************************************************************************************************
    *
    * float GetTotalDistance()
    *
    * Purpose: Suma las distancias entre puntos consecutivos del trazo para medir la longitud del gesto.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    float GetTotalDistance()
    {
        float total = 0f;

        for (int i = 1; i < points.Count; i++)
        {
            total += Vector2.Distance(points[i - 1], points[i]);
        }

        return total;
    }
}
