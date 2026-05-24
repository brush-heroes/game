using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BacteriaSpawner : MonoBehaviour
{
    class ZoneData
    {
        public MouthZone zone;
        // A zone is composed of one or more reference Transforms; bacteria are spawned across all of them.
        public Transform[] transforms;
        public int currentCount;
        public int aliveCount;
        public int maxCount;
        public float spawnTimer;
        public bool isFullySpawned;
        public float targetFillTime;
    }

    public GameObject bacteriaPrefab;

    [SerializeField] SessionManager sessionManager;
    [SerializeField] private int bacteriaPerZone = 10;

    [Header("Spawn Area")]
    [Tooltip("World-space radius around each reference point where bacteria may appear. " +
             "Should be SMALLER than the distance between adjacent reference points of the same zone, " +
             "otherwise bacteria from different points overlap and look bunched.")]
    [SerializeField] float spawnRadius = 0.002f;

    [Tooltip("World-space offset along each reference point's forward axis. Bacteria are placed " +
             "this distance in front of the mouth surface. Keep it small (a few mm) so bacteria " +
             "sit on the face instead of floating in front of it.")]
    [SerializeField] float surfaceDistance = 0.003f;

    [Header("Active zone pacing")]
    [Tooltip("While a zone is the current brushing step, it also fills on this clock so it feels urgent even if the global timeline was only halfway.")]
    [SerializeField] float activeZoneRampDuration = 12f;
    [Tooltip("How many bacteria the current step's zone may spawn per frame when catching up.")]
    [SerializeField] int activeZoneMaxSpawnsPerFrame = 4;

    MouthZoneManager mouthZoneManager;
    readonly List<GameObject> spawnedBacteria = new List<GameObject>();
    private Dictionary<MouthZone, ZoneData> zones = new Dictionary<MouthZone, ZoneData>();

    struct SavedBacteria
    {
        public MouthZone zone;
        public int transformIndex;          // which reference point of the zone this bacteria was anchored to
        public Vector3 zoneLocalPosition;   // local position relative to that transform
        public float health;
        public int sortingOrder;
    }

    private readonly List<SavedBacteria> savedBacteriaState = new List<SavedBacteria>();
    private bool wasPausedLastFrame;

    private bool isInitialized;
    private float sessionTimer;
    private float secondsIntoCurrentStep;
    private bool sessionClearInProgress;
    int _nextSortingOrder;

    void Start()
    {
        StartCoroutine(InitializeRoutine());
    }

    void OnEnable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnSessionStarted += OnSessionStarted;
            sessionManager.OnStepChanged += OnSessionStepChanged;
        }
    }

    void OnDisable()
    {
        if (sessionManager != null)
        {
            sessionManager.OnSessionStarted -= OnSessionStarted;
            sessionManager.OnStepChanged -= OnSessionStepChanged;
        }
    }

    void OnSessionStepChanged(SessionStep step, int stepIndex)
    {
        secondsIntoCurrentStep = 0f;
        RefreshBacteriaTargetHighlights();
    }

    void OnSessionStarted()
    {
        sessionClearInProgress = true;
        ClearSpawnedBacteria();
        ResetAllZoneCounters();
        secondsIntoCurrentStep = 0f;
        sessionClearInProgress = false;
    }

    void ResetAllZoneCounters()
    {
        sessionTimer = 0f;
        _nextSortingOrder = 0;

        foreach (ZoneData data in zones.Values)
        {
            data.currentCount = 0;
            data.aliveCount = 0;
            data.spawnTimer = 0f;
            data.isFullySpawned = false;
        }
    }

    IEnumerator InitializeRoutine()
    {
        while (mouthZoneManager == null)
        {
            mouthZoneManager = FindObjectOfType<MouthZoneManager>();
            Debug.Log("[BacteriaSpawner] Waiting for MouthZoneManager...");
            yield return null;
        }

        Debug.Log("[BacteriaSpawner] MouthZoneManager FOUND");

        InitializeZones();

        isInitialized = true;
    }

    void InitializeZones()
    {
        zones.Clear();

        int index = 0;
        int totalZones = System.Enum.GetValues(typeof(MouthZone)).Length;

        foreach (MouthZone zone in System.Enum.GetValues(typeof(MouthZone)))
        {
            ZoneData data = new ZoneData();
            data.zone = zone;
            data.transforms = mouthZoneManager.GetTransformsForZone(zone);
            data.currentCount = 0;
            data.aliveCount = 0;
            data.maxCount = bacteriaPerZone;
            data.spawnTimer = 0f;
            data.isFullySpawned = false;
            // Spread the background fill across roughly the session duration so each zone
            // reaches full count by the time the player would visit it.
            data.targetFillTime = 18f * (index + 1);

            zones.Add(zone, data);

            // Log the world positions of every reference point so the user can verify the
            // mouth zones are actually distributed (and not collapsed onto the FacePrefab origin).
            var positions = new System.Text.StringBuilder();
            if (data.transforms != null)
            {
                for (int i = 0; i < data.transforms.Length; i++)
                {
                    Transform t = data.transforms[i];
                    if (t == null) { positions.Append($"[{i}]=null "); continue; }
                    Vector3 p = t.position;
                    positions.Append($"[{i}]={t.name}@({p.x:F3},{p.y:F3},{p.z:F3}) ");
                }
            }
            Debug.Log($"[BacteriaSpawner] Initialized zone: {zone} with {data.transforms?.Length ?? 0} points → {positions}");

            index++;
        }

        Debug.Log("[BacteriaSpawner] Total zones initialized: " + zones.Count);
    }

    void Update()
    {
        if (!isInitialized)
            return;

        if (sessionManager == null || !sessionManager.IsSessionRunning)
            return;

        bool isPausedNow = sessionManager.IsPaused;

        // Detect transition into pause → snapshot bacteria so we can restore if AR destroys the FacePrefab.
        if (isPausedNow && !wasPausedLastFrame)
            SaveBacteriaState();

        wasPausedLastFrame = isPausedNow;

        if (isPausedNow)
            return;

        // After resume: restore saved state. Retried each frame until MouthZoneManager is available
        // (the FacePrefab might not be re-instantiated in the same frame as resume).
        if (savedBacteriaState.Count > 0)
            RefreshZonesAndRestoreIfNeeded();

        if (bacteriaPrefab == null || zones.Count == 0)
            return;

        sessionTimer += Time.deltaTime;
        secondsIntoCurrentStep += Time.deltaTime;

        MouthZone activeZone = sessionManager.CurrentZone;

        foreach (var kvp in zones)
        {
            MouthZone zone = kvp.Key;
            ZoneData data = kvp.Value;

            data.isFullySpawned = data.currentCount >= data.maxCount;

            if (data.currentCount >= data.maxCount)
                continue;

            if (data.transforms == null || data.transforms.Length == 0)
                continue;

            int expectedCount = GetExpectedSpawnCountForZone(data, zone == activeZone);
            expectedCount = Mathf.Min(expectedCount, data.maxCount);

            bool isActiveZone = zone == activeZone;
            int budget = isActiveZone ? Mathf.Max(1, activeZoneMaxSpawnsPerFrame) : 1;
            int spawnedBurst = 0;
            while (data.currentCount < expectedCount && spawnedBurst < budget)
            {
                SpawnBacteriaInZone(data, zone, activeZone);
                spawnedBurst++;
            }
        }
    }

    static int BackgroundExpectedCount(ZoneData data, float sessionTimer)
    {
        float p = Mathf.Clamp01(sessionTimer / data.targetFillTime);
        if (p >= 1f)
            return data.maxCount;
        return Mathf.FloorToInt(p * data.maxCount);
    }

    int FocusExpectedCountForActiveStep(ZoneData data)
    {
        float dur = Mathf.Max(0.01f, activeZoneRampDuration);
        float p = Mathf.Clamp01(secondsIntoCurrentStep / dur);
        if (p >= 1f)
            return data.maxCount;
        return Mathf.FloorToInt(p * data.maxCount);
    }

    int GetExpectedSpawnCountForZone(ZoneData data, bool isCurrentStepZone)
    {
        int background = BackgroundExpectedCount(data, sessionTimer);
        if (!isCurrentStepZone)
            return background;
        return Mathf.Max(background, FocusExpectedCountForActiveStep(data));
    }

    void RefreshBacteriaTargetHighlights()
    {
        if (sessionManager == null)
            return;

        MouthZone active = sessionManager.CurrentZone;
        for (int i = 0; i < spawnedBacteria.Count; i++)
        {
            GameObject go = spawnedBacteria[i];
            if (go == null)
                continue;
            Bacteria b = go.GetComponentInChildren<Bacteria>(true);
            if (b == null)
                continue;
            b.ApplyTargetHighlight(b.Zone == active);
        }
    }

    void SpawnBacteriaInZone(ZoneData data, MouthZone zone, MouthZone currentHighlightZone)
    {
        if (bacteriaPrefab == null || data.transforms == null || data.transforms.Length == 0)
            return;

        // Pick a random reference point of the zone. With multiple points (sides, surfaces, tongue)
        // this naturally distributes bacteria across the area the zone covers.
        int idx = UnityEngine.Random.Range(0, data.transforms.Length);
        Transform anchor = data.transforms[idx];
        if (anchor == null) return;

        GameObject bacteria = Instantiate(bacteriaPrefab);

        Bacteria b = bacteria.GetComponentInChildren<Bacteria>(true);
        if (b == null)
        {
            Debug.LogError("Bacteria prefab missing Bacteria script (on root or children)!");
            Destroy(bacteria);
            return;
        }

        b.Initialize(this, zone);

        // Surface and tongue zones cover wider areas — keep the per-point radius circular.
        Vector2 random2D = UnityEngine.Random.insideUnitCircle * spawnRadius;

        Vector3 worldPosition =
            anchor.position +
            anchor.right * random2D.x +
            anchor.up * random2D.y +
            anchor.forward * surfaceDistance;

        bacteria.transform.position = worldPosition;

        // New bacteria appear behind previously spawned ones.
        var sr = bacteria.GetComponentInChildren<SpriteRenderer>(true);
        if (sr != null) sr.sortingOrder = _nextSortingOrder--;

        bacteria.transform.SetParent(anchor, true);

        b.ApplyTargetHighlight(zone == currentHighlightZone);

        data.currentCount++;
        data.aliveCount++;
        spawnedBacteria.Add(bacteria);
        ARGameAudioManager.Instance?.PlayBacteriaBorn();
        ScoreManager.instance?.RegisterSpawn();
    }

    internal bool IsSessionClearInProgress => sessionClearInProgress;

    internal void NotifyBacteriaDestroyed(MouthZone zone)
    {
        if (sessionClearInProgress)
            return;

        if (!zones.TryGetValue(zone, out ZoneData data))
            return;

        data.aliveCount = Mathf.Max(0, data.aliveCount - 1);
    }

    public int GetSpawnedCount(MouthZone zone)
    {
        if (!zones.TryGetValue(zone, out ZoneData data))
            return 0;

        return data.currentCount;
    }

    public int GetRemainingCount(MouthZone zone)
    {
        if (!zones.TryGetValue(zone, out ZoneData data))
            return 0;

        return data.aliveCount;
    }

    public int GetMaxCount(MouthZone zone)
    {
        if (!zones.TryGetValue(zone, out ZoneData data))
            return 0;

        return data.maxCount;
    }

    public bool IsZoneFullySpawned(MouthZone zone)
    {
        if (!zones.TryGetValue(zone, out ZoneData data))
            return false;

        return data.currentCount >= data.maxCount;
    }

    public bool IsZoneComplete(MouthZone zone)
    {
        if (!zones.TryGetValue(zone, out ZoneData data))
            return false;

        int remaining = data.aliveCount;
        return data.currentCount >= data.maxCount && remaining == 0;
    }

    // ── Pause / face-loss state preservation ──────────────────────────────────

    void SaveBacteriaState()
    {
        savedBacteriaState.Clear();
        for (int i = 0; i < spawnedBacteria.Count; i++)
        {
            GameObject go = spawnedBacteria[i];
            if (go == null) continue;
            Bacteria b = go.GetComponentInChildren<Bacteria>(true);
            if (b == null || b.IsDying) continue;

            if (!zones.TryGetValue(b.Zone, out ZoneData zd) || zd.transforms == null) continue;

            // Find which of the zone's reference points this bacteria is parented to.
            int idx = System.Array.IndexOf(zd.transforms, go.transform.parent);
            Transform anchor = (idx >= 0 && idx < zd.transforms.Length) ? zd.transforms[idx] : null;
            if (anchor == null)
            {
                // Fallback: use the first reference point (bacteria might have been re-parented).
                idx = 0;
                anchor = zd.transforms[0];
                if (anchor == null) continue;
            }

            Vector3 localPos = anchor.InverseTransformPoint(go.transform.position);
            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>(true);
            int sortOrder = sr != null ? sr.sortingOrder : 0;

            savedBacteriaState.Add(new SavedBacteria
            {
                zone = b.Zone,
                transformIndex = idx,
                zoneLocalPosition = localPos,
                health = b.Health,
                sortingOrder = sortOrder
            });
        }
        Debug.Log($"[BacteriaSpawner] Saved {savedBacteriaState.Count} bacteria states for face-loss recovery.");
    }

    void RefreshZonesAndRestoreIfNeeded()
    {
        // The FacePrefab (which holds MouthZoneManager + zone Transforms) gets destroyed by
        // ARFaceManager when face tracking is lost. On re-detection a fresh instance appears.
        MouthZoneManager freshManager = FindObjectOfType<MouthZoneManager>();
        if (freshManager == null) return;

        bool prefabReplaced = mouthZoneManager != freshManager;
        if (!prefabReplaced)
        {
            // Same MouthZoneManager: zones and bacteria survived, nothing to do.
            savedBacteriaState.Clear();
            return;
        }

        Debug.Log("[BacteriaSpawner] FacePrefab was rebuilt — refreshing zone Transforms and restoring bacteria.");
        mouthZoneManager = freshManager;

        // Update zone Transform references to the new instances.
        foreach (MouthZone zone in System.Enum.GetValues(typeof(MouthZone)))
        {
            if (!zones.TryGetValue(zone, out ZoneData zd)) continue;
            zd.transforms = freshManager.GetTransformsForZone(zone);
        }

        // Discard dead references from the spawned-bacteria list (they're already destroyed).
        spawnedBacteria.RemoveAll(go => go == null);

        // Restore each saved bacteria at its previous local position relative to the (new) anchor.
        int restored = 0;
        for (int i = 0; i < savedBacteriaState.Count; i++)
        {
            SavedBacteria saved = savedBacteriaState[i];
            if (!zones.TryGetValue(saved.zone, out ZoneData zd)) continue;
            if (zd.transforms == null || zd.transforms.Length == 0) continue;
            if (bacteriaPrefab == null) continue;

            int idx = Mathf.Clamp(saved.transformIndex, 0, zd.transforms.Length - 1);
            Transform anchor = zd.transforms[idx];
            if (anchor == null) continue;

            GameObject go = Instantiate(bacteriaPrefab);
            Bacteria b = go.GetComponentInChildren<Bacteria>(true);
            if (b == null) { Destroy(go); continue; }

            b.InitializeWithHealth(this, saved.zone, saved.health);

            go.transform.position = anchor.TransformPoint(saved.zoneLocalPosition);

            SpriteRenderer sr = go.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) sr.sortingOrder = saved.sortingOrder;

            go.transform.SetParent(anchor, true);

            if (sessionManager != null)
                b.ApplyTargetHighlight(saved.zone == sessionManager.CurrentZone);

            spawnedBacteria.Add(go);
            restored++;
        }

        // Recompute aliveCount from the actual surviving bacteria so IsZoneComplete stays consistent.
        foreach (var data in zones.Values) data.aliveCount = 0;
        for (int i = 0; i < spawnedBacteria.Count; i++)
        {
            GameObject go = spawnedBacteria[i];
            if (go == null) continue;
            Bacteria b = go.GetComponentInChildren<Bacteria>(true);
            if (b == null || b.IsDying) continue;
            if (zones.TryGetValue(b.Zone, out ZoneData zd))
                zd.aliveCount++;
        }

        Debug.Log($"[BacteriaSpawner] Restored {restored} bacteria.");
        savedBacteriaState.Clear();
    }

    void ClearSpawnedBacteria()
    {
        for (int i = 0; i < spawnedBacteria.Count; i++)
        {
            if (spawnedBacteria[i] != null)
                Destroy(spawnedBacteria[i]);
        }

        spawnedBacteria.Clear();
    }
}
