using System;
using System.Collections.Generic;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: TongueSwipeCleaningManager.cs
*
* Purpose: Minijuego de lengua etapa 1: el jugador hace pasadas verticales con el cepillo para spawnear y limpiar suciedad
*          hasta completar el número de trazos requerido.
*
* Funciones públicas en este archivo:
*   - StartCleaningMechanic(), ClearSpawnedDirt().
*   - Evento CleaningCompleted.
*
* Referenciado desde:
*   - CameraTestInput.cs: inicia mecánica y escucha CleaningCompleted (campo tongueSwipeCleaningManager).
*   - BrushingScoreManager.cs: AddPointsForTongueStage1 al completar (desde CameraTestInput o manager).
*   - Tests/Editor/TongueSwipeCleaningManagerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class TongueSwipeCleaningManager : MonoBehaviour
{
    public event Action CleaningCompleted;

    [Header("Tongue Bounds")]
    [SerializeField] private Collider2D tongueBoundsCollider;
    [SerializeField] private SpriteRenderer tongueBoundsSpriteRenderer;

    [Header("References")]
    [SerializeField] private Transform brushTransform;
    [SerializeField] private Transform dirtContainer;

    [Header("Dirt Prefabs")]
    [SerializeField] private GameObject[] dirtPrefabs;
    [SerializeField] private float dirtScaleMultiplier = 0.8f;

    [Header("Stroke Config")]
    [SerializeField] private float minVerticalDistance = 1.2f;
    [SerializeField] private float maxHorizontalTolerance = 0.5f;
    [SerializeField] private float resetDropDistance = 0.7f;
    [SerializeField] private int minRequiredStrokes = 5;
    [SerializeField] private int maxRequiredStrokes = 10;
    [SerializeField] private float spawnPadding = 0.08f;

    private readonly List<GameObject> spawnedDirt = new List<GameObject>();

    private bool mechanicActive;
    private bool waitingForReset;
    private bool currentStrokeCounted;

    private int requiredStrokes;
    private int completedStrokes;

    private Vector3 previousBrushPosition;
    private Vector3 strokeStartPosition;
    private float lastValidStrokeTopY;

    /*
    *FN********************************************************************************************************************
    *
    * public void StartCleaningMechanic()
    *
    * Purpose: Inicializa la mecánica de pasadas verticales en lengua, spawnea suciedad y fija el número de pasadas requeridas.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartCleaningMechanic()
    {
        if (brushTransform == null)
        {
            Debug.LogWarning("TongueSwipeCleaningManager: Brush Transform no asignado.");
            return;
        }

        if (!HasValidBounds())
        {
            Debug.LogWarning("TongueSwipeCleaningManager: Asigna Collider2D o SpriteRenderer para TongueBounds.");
            return;
        }

        ClearSpawnedDirt();

        completedStrokes = 0;
        requiredStrokes = UnityEngine.Random.Range(minRequiredStrokes, maxRequiredStrokes + 1);
        waitingForReset = false;
        currentStrokeCounted = false;
        mechanicActive = true;

        previousBrushPosition = brushTransform.position;
        strokeStartPosition = brushTransform.position;

        SpawnDirt(requiredStrokes);

        Debug.Log($"[TongueSwipe] Pasadas necesarias: {requiredStrokes}");
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Rastrea el cepillo cada frame, valida pasadas verticales dentro de la lengua y gestiona el reinicio tras cada pasada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Update()
    {
        if (!mechanicActive || brushTransform == null)
            return;

        Vector3 currentPosition = brushTransform.position;
        bool isInsideTongue = IsPointInsideTongue(currentPosition);

        if (!isInsideTongue)
        {
            if (!waitingForReset)
                strokeStartPosition = currentPosition;

            previousBrushPosition = currentPosition;
            return;
        }

        if (waitingForReset)
        {
            // El jugador debe bajar el cepillo antes de contar otra pasada válida
            if (currentPosition.y <= lastValidStrokeTopY - resetDropDistance)
            {
                waitingForReset = false;
                currentStrokeCounted = false;
                strokeStartPosition = currentPosition;
                Debug.Log("[TongueSwipe] Cepillo bajo de nuevo: listo para contar otra pasada.");
            }

            previousBrushPosition = currentPosition;
            return;
        }

        if ((currentPosition - previousBrushPosition).sqrMagnitude > 0.000001f && !currentStrokeCounted)
        {
            EvaluateStroke(currentPosition);
        }

        previousBrushPosition = currentPosition;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void EvaluateStroke(Vector3 currentPosition)
    *
    * Purpose: Valida un trazo ascendente principalmente vertical; cuenta pasada, quita suciedad y completa si alcanza el total.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void EvaluateStroke(Vector3 currentPosition)
    {
        float deltaY = currentPosition.y - strokeStartPosition.y;
        float deltaX = currentPosition.x - strokeStartPosition.x;

        bool enoughVerticalDistance = deltaY >= minVerticalDistance;
        bool withinHorizontalTolerance = Mathf.Abs(deltaX) <= maxHorizontalTolerance;
        bool mainlyVertical = Mathf.Abs(deltaY) > Mathf.Abs(deltaX);
        bool movingUp = currentPosition.y > previousBrushPosition.y;

        if (!enoughVerticalDistance || !withinHorizontalTolerance || !mainlyVertical || !movingUp)
            return;

        currentStrokeCounted = true;
        waitingForReset = true;
        lastValidStrokeTopY = currentPosition.y;
        completedStrokes++;

        Debug.Log($"[TongueSwipe] Pasada valida detectada: {completedStrokes}/{requiredStrokes}");

        RemoveOneDirtInOrder();

        if (completedStrokes >= requiredStrokes)
        {
            CompleteMechanic();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void SpawnDirt(int amount)
    *
    * Purpose: Instancia prefabs de suciedad en posiciones aleatorias dentro de los límites de la lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void SpawnDirt(int amount)
    {
        if (dirtPrefabs == null || dirtPrefabs.Length == 0)
        {
            Debug.LogWarning("TongueSwipeCleaningManager: No hay prefabs de suciedad asignados.");
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            GameObject prefab = dirtPrefabs[UnityEngine.Random.Range(0, dirtPrefabs.Length)];
            Vector2 spawnPosition = GetRandomPointInsideTongue();
            GameObject dirt = Instantiate(prefab, spawnPosition, Quaternion.identity, dirtContainer);
            dirt.transform.localScale *= dirtScaleMultiplier;
            spawnedDirt.Add(dirt);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private Vector2 GetRandomPointInsideTongue()
    *
    * Purpose: Busca un punto aleatorio dentro del collider/sprite de lengua con reintentos y padding de borde.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private Vector2 GetRandomPointInsideTongue()
    {
        Bounds bounds = GetTongueBounds();
        Vector2 candidate = Vector2.zero;

        for (int attempt = 0; attempt < 100; attempt++)
        {
            float x = UnityEngine.Random.Range(bounds.min.x + spawnPadding, bounds.max.x - spawnPadding);
            float y = UnityEngine.Random.Range(bounds.min.y + spawnPadding, bounds.max.y - spawnPadding);
            candidate = new Vector2(x, y);

            if (IsPointInsideTongue(candidate))
                return candidate;
        }

        return bounds.center;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void RemoveOneDirtInOrder()
    *
    * Purpose: Desactiva la suciedad más alta (arriba→abajo) y suma puntos de etapa 1 de lengua al gestor de score.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void RemoveOneDirtInOrder()
    {
        GameObject topMostDirt = null;
        float topMostY = float.MinValue;

        for (int i = 0; i < spawnedDirt.Count; i++)
        {
            if (spawnedDirt[i] == null || !spawnedDirt[i].activeSelf)
                continue;

            float candidateY = spawnedDirt[i].transform.position.y;
            if (candidateY > topMostY)
            {
                topMostY = candidateY;
                topMostDirt = spawnedDirt[i];
            }
        }

        if (topMostDirt == null)
            return;

        topMostDirt.SetActive(false);
        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.AddPointsForTongueStage1();

        Debug.Log($"[TongueSwipe] Suciedad eliminada arriba->abajo en Y={topMostY:F2}");
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void CompleteMechanic()
    *
    * Purpose: Desactiva la mecánica y notifica a orquestadores que la limpieza por pasadas terminó.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void CompleteMechanic()
    {
        mechanicActive = false;
        Debug.Log("[TongueSwipe] Mecanica completada. Lengua limpia.");
        CleaningCompleted?.Invoke();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ClearSpawnedDirt()
    *
    * Purpose: Destruye toda la suciedad generada y vacía la lista interna de instancias.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ClearSpawnedDirt()
    {
        for (int i = 0; i < spawnedDirt.Count; i++)
        {
            if (spawnedDirt[i] != null)
                Destroy(spawnedDirt[i]);
        }

        spawnedDirt.Clear();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool HasValidBounds()
    *
    * Purpose: Comprueba que exista collider o sprite renderer para delimitar el área de la lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool HasValidBounds()
    {
        return tongueBoundsCollider != null || tongueBoundsSpriteRenderer != null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool IsPointInsideTongue(Vector2 point)
    *
    * Purpose: Determina si un punto del mundo está dentro del collider o bounds del sprite de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool IsPointInsideTongue(Vector2 point)
    {
        if (tongueBoundsCollider != null)
            return tongueBoundsCollider.OverlapPoint(point);

        if (tongueBoundsSpriteRenderer != null)
            return tongueBoundsSpriteRenderer.bounds.Contains(point);

        return false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private Bounds GetTongueBounds()
    *
    * Purpose: Obtiene los límites AABB de la lengua desde collider o sprite renderer disponible.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private Bounds GetTongueBounds()
    {
        if (tongueBoundsCollider != null)
            return tongueBoundsCollider.bounds;

        return tongueBoundsSpriteRenderer.bounds;
    }
}
