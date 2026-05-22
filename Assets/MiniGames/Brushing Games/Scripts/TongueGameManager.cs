using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: TongueGameManager.cs
*
* Purpose: Minijuego de lengua etapa 2: spawn de suciedad e higiene, toques, puntos/penalizaciones, timer de inactividad
*          con aviso parpadeante y victoria al limpiar todo.
*
* Funciones públicas en este archivo:
*   - StartTongueGame(), RemoveDirt(), ClickedHygieneItem().
*   - Eventos: TongueGameCompleted, TongueGameWon.
*
* Referenciado desde:
*   - CameraTestInput.cs: StartTongueGame, TongueGameCompleted.
*   - BrushingTongueItem.cs: Select → RemoveDirt / ClickedHygieneItem.
*   - BrushEndScreen.cs: TongueGameWon → panel final.
*   - BrushingScoreManager.cs: puntos y penalizaciones.
*   - Tests/Editor/TongueGameManagerTests.cs, BrushingTongueItemTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class TongueGameManager : MonoBehaviour
{
    public event System.Action TongueGameCompleted;

    [Header("Zona de movimiento")]
    public Collider2D tongueBounds;

    [Header("Prefabs")]
    public GameObject[] dirtPrefabs;
    public GameObject[] hygienePrefabs;

    [Header("Cantidad de objetos")]
    public int dirtAmount = 8;
    public int hygieneAmount = 5;

    [Header("Contenedor")]
    public Transform itemsContainer;

    [Header("UI")]
    public TextMeshProUGUI messageText;

    [Header("Spawn")]
    public float spawnPadding = 0.3f;

    [Header("Timer global de inactividad")]
    [Tooltip("Segundos sin eliminar suciedad antes del aviso (parpadeo).")]
    public float idleTimeoutSeconds = 8f;
    [Tooltip("Duración del parpadeo de aviso; si no se limpia, ahí se penaliza y desaparece.")]
    public float blinkDuration = 1.5f;
    [Tooltip("Intervalo entre parpadeos.")]
    public float blinkInterval = 0.12f;

    private int remainingDirt;
    private bool gameActive;
    private float idleTimer;
    private bool isIdleWarningActive;

    private BrushingTongueItem pendingWarningDirt;
    private BrushingTongueItem pendingWarningHygiene;
    private Coroutine idleWarningCoroutine;

    public event System.Action TongueGameWon;

    private readonly List<GameObject> spawnedItems = new List<GameObject>();

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Durante el minijuego activo, acumula inactividad, lanza aviso por timeout y procesa toques del jugador.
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
        if (!gameActive)
            return;

        if (!isIdleWarningActive && idleWarningCoroutine == null)
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleTimeoutSeconds)
                idleWarningCoroutine = StartCoroutine(CoIdleWarningThenPenalty());
        }

        HandleInput();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartTongueGame()
    *
    * Purpose: Reinicia estado, spawnea suciedad e ítems de higiene y activa el minijuego de toque en la lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartTongueGame()
    {
        ClearItems();
        ClearIdleWarningState(stopRunningCoroutine: true);
        StopAllCoroutines();

        gameActive = true;
        remainingDirt = dirtAmount;
        ResetIdleTimer();

        if (messageText != null)
            messageText.text = "";

        SpawnItems(dirtPrefabs, dirtAmount, true);
        SpawnItems(hygienePrefabs, hygieneAmount, false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void SpawnItems(GameObject[] prefabs, int amount, bool isDirt)
    *
    * Purpose: Instancia prefabs aleatorios dentro de la lengua e inicializa cada BrushingTongueItem con tipo y manager.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void SpawnItems(GameObject[] prefabs, int amount, bool isDirt)
    {
        if (prefabs == null || prefabs.Length == 0)
            return;

        for (int i = 0; i < amount; i++)
        {
            GameObject prefab = prefabs[Random.Range(0, prefabs.Length)];
            Vector2 spawnPosition = GetRandomPositionInsideTongue();

            GameObject item = Instantiate(prefab, spawnPosition, Quaternion.identity, itemsContainer);

            BrushingTongueItem tongueItem = item.GetComponent<BrushingTongueItem>();
            if (tongueItem == null)
            {
                Debug.LogWarning(
                    $"TongueGameManager: El prefab '{prefab.name}' no tiene BrushingTongueItem.");
                Destroy(item);
                continue;
            }

            tongueItem.isDirt = isDirt;
            tongueItem.Init(tongueBounds, this);

            spawnedItems.Add(item);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private Vector2 GetRandomPositionInsideTongue()
    *
    * Purpose: Genera una posición aleatoria dentro del collider de lengua con padding y reintentos de solapamiento.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private Vector2 GetRandomPositionInsideTongue()
    {
        Bounds bounds = tongueBounds.bounds;

        Vector2 randomPoint;
        int attempts = 0;

        do
        {
            float x = Random.Range(bounds.min.x + spawnPadding, bounds.max.x - spawnPadding);
            float y = Random.Range(bounds.min.y + spawnPadding, bounds.max.y - spawnPadding);

            randomPoint = new Vector2(x, y);
            attempts++;
        }
        while (!tongueBounds.OverlapPoint(randomPoint) && attempts < 100);

        return randomPoint;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleInput()
    *
    * Purpose: Convierte toque o clic del ratón a coordenadas de mundo y delega la selección de ítem bajo el puntero.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleInput()
    {
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Vector2 worldPosition = Camera.main.ScreenToWorldPoint(Input.GetTouch(0).position);
            TrySelectItem(worldPosition);
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            TrySelectItem(worldPosition);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void TrySelectItem(Vector2 worldPosition)
    *
    * Purpose: Detecta collider bajo el puntero e invoca Select en el BrushingTongueItem si existe.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void TrySelectItem(Vector2 worldPosition)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPosition);

        if (hit == null)
            return;

        BrushingTongueItem item = hit.GetComponent<BrushingTongueItem>();

        if (item != null)
            item.Select();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void RemoveDirt(BrushingTongueItem item)
    *
    * Purpose: Elimina suciedad tocada, suma puntos de bacteria mala y verifica victoria; cancela aviso si era el ítem advertido.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void RemoveDirt(BrushingTongueItem item)
    {
        if (!gameActive || item == null)
            return;

        if (isIdleWarningActive && item == pendingWarningDirt)
            CancelIdleWarning();

        remainingDirt--;

        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.AddPointsForTongueStage2BadBacteria();

        RemoveItemFromPlay(item.gameObject);
        ResetIdleTimer();

        if (remainingDirt <= 0)
            WinTongueGame();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ClickedHygieneItem(BrushingTongueItem item)
    *
    * Purpose: Aplica penalización al tocar un ítem de higiene buena durante la fase 2 de lengua.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ClickedHygieneItem(BrushingTongueItem item)
    {
        if (!gameActive || item == null)
            return;

        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.ApplyPenaltyForTongueStage2GoodItem();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private IEnumerator CoIdleWarningThenPenalty()
    *
    * Purpose: Parpadea suciedad e higiene elegidas; si no se limpia a tiempo, penaliza y elimina ítems del tablero.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private IEnumerator CoIdleWarningThenPenalty()
    {
        isIdleWarningActive = true;

        try
        {
            pendingWarningDirt = PickRandomDirt();
            if (pendingWarningDirt == null)
                yield break;

            int hygieneCountBefore = CountHygieneOnBoard();
            pendingWarningHygiene = hygieneCountBefore > 0
                ? PickRandomHygiene()
                : null;

            pendingWarningDirt.StartIdleWarningBlink(blinkInterval);

            if (pendingWarningHygiene != null)
            {
                pendingWarningHygiene.SetBusy(true);
                pendingWarningHygiene.StartIdleWarningBlink(blinkInterval);
            }

            float elapsed = 0f;

            while (elapsed < blinkDuration)
            {
                if (!IsItemAlive(pendingWarningDirt))
                    yield break;

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (!IsItemAlive(pendingWarningDirt))
                yield break;

            bool allHygieneLost = pendingWarningHygiene == null || hygieneCountBefore <= 1;

            if (BrushingScoreManager.Instance != null)
                BrushingScoreManager.Instance.ApplyPenaltyForTongueStage2IdleTimeout(allHygieneLost);

            BrushingTongueItem dirtToRemove = pendingWarningDirt;
            BrushingTongueItem hygieneToRemove = pendingWarningHygiene;

            StopWarningVisuals(dirtToRemove);
            StopWarningVisuals(hygieneToRemove);

            remainingDirt--;
            RemoveItemFromPlay(dirtToRemove != null ? dirtToRemove.gameObject : null);
            RemoveItemFromPlay(hygieneToRemove != null ? hygieneToRemove.gameObject : null);

            ResetIdleTimer();

            if (remainingDirt <= 0)
                WinTongueGame();
        }
        finally
        {
            EndIdleWarningSequence();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void CancelIdleWarning()
    *
    * Purpose: Cancela el aviso de inactividad si el jugador eliminó la suciedad advertida a tiempo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void CancelIdleWarning()
    {
        StopWarningVisuals(pendingWarningDirt);
        StopWarningVisuals(pendingWarningHygiene);
        ClearIdleWarningState(stopRunningCoroutine: true);
        ResetIdleTimer();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void EndIdleWarningSequence()
    *
    * Purpose: Limpia referencias del aviso sin detener corrutinas ya finalizadas (bloque finally).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void EndIdleWarningSequence()
    {
        ClearIdleWarningState(stopRunningCoroutine: false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ClearIdleWarningState(bool stopRunningCoroutine)
    *
    * Purpose: Resetea estado de aviso por inactividad y libera ítems de higiene marcados como ocupados.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ClearIdleWarningState(bool stopRunningCoroutine)
    {
        if (stopRunningCoroutine && idleWarningCoroutine != null)
            StopCoroutine(idleWarningCoroutine);

        idleWarningCoroutine = null;
        pendingWarningDirt = null;
        pendingWarningHygiene = null;
        isIdleWarningActive = false;
        ReleaseAllHygieneBusyState();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private static void StopWarningVisuals(BrushingTongueItem item)
    *
    * Purpose: Detiene parpadeo y desbloquea un ítem tras penalización o cancelación de aviso.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static void StopWarningVisuals(BrushingTongueItem item)
    {
        if (!IsItemAlive(item))
            return;

        item.StopIdleWarningBlink();
        item.SetBusy(false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private static bool IsItemAlive(BrushingTongueItem item)
    *
    * Purpose: Comprueba que la referencia al ítem y su GameObject sigan válidos en escena.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static bool IsItemAlive(BrushingTongueItem item)
    {
        return item != null && item.gameObject != null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ReleaseAllHygieneBusyState()
    *
    * Purpose: Quita el flag busy de todos los ítems de higiene tras cerrar un ciclo de aviso.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ReleaseAllHygieneBusyState()
    {
        for (int i = 0; i < spawnedItems.Count; i++)
        {
            GameObject go = spawnedItems[i];
            if (go == null)
                continue;

            BrushingTongueItem item = go.GetComponent<BrushingTongueItem>();
            if (item != null && !item.isDirt)
                item.SetBusy(false);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private BrushingTongueItem PickRandomDirt()
    *
    * Purpose: Elige aleatoriamente una suciedad interactuable del tablero para el aviso de inactividad.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private BrushingTongueItem PickRandomDirt()
    {
        return PickRandomItem(true, requireCanInteract: true);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private BrushingTongueItem PickRandomHygiene()
    *
    * Purpose: Elige aleatoriamente un ítem de higiene del tablero para acompañar el aviso visual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private BrushingTongueItem PickRandomHygiene()
    {
        return PickRandomItem(false, requireCanInteract: false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private BrushingTongueItem PickRandomItem(bool wantDirt, bool requireCanInteract)
    *
    * Purpose: Construye lista de candidatos por tipo y devuelve uno al azar según filtros de interacción.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private BrushingTongueItem PickRandomItem(bool wantDirt, bool requireCanInteract)
    {
        List<BrushingTongueItem> candidates = new List<BrushingTongueItem>();

        for (int i = 0; i < spawnedItems.Count; i++)
        {
            GameObject go = spawnedItems[i];
            if (go == null)
                continue;

            BrushingTongueItem item = go.GetComponent<BrushingTongueItem>();
            if (item == null || item.isDirt != wantDirt)
                continue;

            if (requireCanInteract && !item.CanInteract)
                continue;

            candidates.Add(item);
        }

        if (candidates.Count == 0)
            return null;

        return candidates[Random.Range(0, candidates.Count)];
    }

    /*
    *FN********************************************************************************************************************
    *
    * private int CountHygieneOnBoard()
    *
    * Purpose: Cuenta cuántos ítems de higiene siguen activos en el tablero (para decidir penalización total).
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private int CountHygieneOnBoard()
    {
        int count = 0;

        for (int i = 0; i < spawnedItems.Count; i++)
        {
            GameObject go = spawnedItems[i];
            if (go == null)
                continue;

            BrushingTongueItem item = go.GetComponent<BrushingTongueItem>();
            if (item != null && !item.isDirt)
                count++;
        }

        return count;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void RemoveItemFromPlay(GameObject item)
    *
    * Purpose: Quita el GameObject de la lista de spawn y lo destruye en escena.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void RemoveItemFromPlay(GameObject item)
    {
        if (item == null)
            return;

        spawnedItems.Remove(item);
        Destroy(item);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ResetIdleTimer()
    *
    * Purpose: Reinicia el contador de inactividad tras una acción válida del jugador.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ResetIdleTimer()
    {
        idleTimer = 0f;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void WinTongueGame()
    *
    * Purpose: Finaliza el minijuego de lengua, oculta mensajes y dispara eventos de victoria y flujo completo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void WinTongueGame()
    {
        gameActive = false;
        ClearIdleWarningState(stopRunningCoroutine: true);
        StopAllCoroutines();

        if (messageText != null)
        {
            messageText.text = string.Empty;
            messageText.gameObject.SetActive(false);
        }

        Debug.Log("Victoria en limpieza de lengua");
        TongueGameWon?.Invoke();
        TongueGameCompleted?.Invoke();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ClearItems()
    *
    * Purpose: Destruye todos los ítems spawneados y limpia estado de aviso al reiniciar o cerrar el juego.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ClearItems()
    {
        ClearIdleWarningState(stopRunningCoroutine: true);

        foreach (GameObject item in spawnedItems)
        {
            if (item != null)
                Destroy(item);
        }

        spawnedItems.Clear();
    }
}
