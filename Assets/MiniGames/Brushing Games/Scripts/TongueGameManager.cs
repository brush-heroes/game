using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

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

    private void TrySelectItem(Vector2 worldPosition)
    {
        Collider2D hit = Physics2D.OverlapPoint(worldPosition);

        if (hit == null)
            return;

        BrushingTongueItem item = hit.GetComponent<BrushingTongueItem>();

        if (item != null)
            item.Select();
    }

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

    public void ClickedHygieneItem(BrushingTongueItem item)
    {
        if (!gameActive || item == null)
            return;

        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.ApplyPenaltyForTongueStage2GoodItem();
    }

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

    private void CancelIdleWarning()
    {
        StopWarningVisuals(pendingWarningDirt);
        StopWarningVisuals(pendingWarningHygiene);
        ClearIdleWarningState(stopRunningCoroutine: true);
        ResetIdleTimer();
    }

    private void EndIdleWarningSequence()
    {
        ClearIdleWarningState(stopRunningCoroutine: false);
    }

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

    private static void StopWarningVisuals(BrushingTongueItem item)
    {
        if (!IsItemAlive(item))
            return;

        item.StopIdleWarningBlink();
        item.SetBusy(false);
    }

    private static bool IsItemAlive(BrushingTongueItem item)
    {
        return item != null && item.gameObject != null;
    }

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

    private BrushingTongueItem PickRandomDirt()
    {
        return PickRandomItem(true, requireCanInteract: true);
    }

    private BrushingTongueItem PickRandomHygiene()
    {
        return PickRandomItem(false, requireCanInteract: false);
    }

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

    private void RemoveItemFromPlay(GameObject item)
    {
        if (item == null)
            return;

        spawnedItems.Remove(item);
        Destroy(item);
    }

    private void ResetIdleTimer()
    {
        idleTimer = 0f;
    }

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
