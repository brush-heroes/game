using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BrushController))]
[RequireComponent(typeof(Collider2D))]
public class BrushDirectionZoneDetector : MonoBehaviour
{
    [SerializeField] private BrushController brush;

    [Header("Estabilidad")]
    [Tooltip("Segundos que debe mantenerse la mejor zona antes de cambiar la rotación.")]
    [SerializeField] private float zoneSwitchDelay = 0.08f;
    [Tooltip("Cada cuántos segundos se re-evalúan solapamientos (respaldo).")]
    [SerializeField] private float overlapRefreshInterval = 0.05f;

    private Collider2D brushCollider;
    private readonly HashSet<BrushDirectionZone> overlappingZones = new HashSet<BrushDirectionZone>();
    private readonly Collider2D[] overlapBuffer = new Collider2D[16];
    private readonly List<BrushDirectionZone> candidateZones = new List<BrushDirectionZone>(8);

    private ContactFilter2D contactFilter;
    private BrushDirectionZone currentDirectionZone;
    private BrushDirectionZone pendingDirectionZone;
    private float pendingZoneTimer;
    private float nextRefreshTime;

    private void Awake()
    {
        if (brush == null)
            brush = GetComponent<BrushController>();

        brushCollider = GetComponent<Collider2D>();
        contactFilter.useTriggers = true;
        contactFilter.useLayerMask = false;
    }

    private void Update()
    {
        if (!AreDirectionZonesEnabled())
            return;

        if (Time.time >= nextRefreshTime)
        {
            nextRefreshTime = Time.time + overlapRefreshInterval;
            RefreshFromPhysicsOverlap();
        }

        UpdatePendingZoneSwitch();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryRegisterZone(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryRegisterZone(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!AreDirectionZonesEnabled())
            return;

        BrushDirectionZone zone = GetDirectionZoneFromCollider(other);
        if (zone == null)
            return;

        if (!overlappingZones.Remove(zone))
            return;

        ReevaluateBestZone(immediate: false);
    }

    private void TryRegisterZone(Collider2D other)
    {
        if (!AreDirectionZonesEnabled())
            return;

        BrushDirectionZone zone = GetDirectionZoneFromCollider(other);
        if (zone == null || !IsZoneRelevantForCurrentPhase(zone))
            return;

        if (!overlappingZones.Add(zone))
            return;

        ReevaluateBestZone(immediate: currentDirectionZone == null);
    }

    private void RefreshFromPhysicsOverlap()
    {
        if (brushCollider == null)
            return;

        candidateZones.Clear();
        int count = brushCollider.OverlapCollider(contactFilter, overlapBuffer);

        for (int i = 0; i < count; i++)
        {
            BrushDirectionZone zone = GetDirectionZoneFromCollider(overlapBuffer[i]);
            if (zone == null || !IsZoneRelevantForCurrentPhase(zone))
                continue;

            if (!candidateZones.Contains(zone))
                candidateZones.Add(zone);
        }

        overlappingZones.Clear();
        for (int i = 0; i < candidateZones.Count; i++)
            overlappingZones.Add(candidateZones[i]);

        ReevaluateBestZone(immediate: false);
    }

    private void ReevaluateBestZone(bool immediate)
    {
        BrushDirectionZone best = SelectBestZone();

        if (best == currentDirectionZone)
        {
            pendingDirectionZone = best;
            pendingZoneTimer = zoneSwitchDelay;
            return;
        }

        if (immediate || zoneSwitchDelay <= 0f)
        {
            ApplyZone(best);
            return;
        }

        if (best == pendingDirectionZone)
            return;

        pendingDirectionZone = best;
        pendingZoneTimer = 0f;
    }

    private void UpdatePendingZoneSwitch()
    {
        if (pendingDirectionZone == currentDirectionZone)
            return;

        pendingZoneTimer += Time.deltaTime;
        if (pendingZoneTimer < zoneSwitchDelay)
            return;

        ApplyZone(pendingDirectionZone);
    }

    private void ApplyZone(BrushDirectionZone zone)
    {
        currentDirectionZone = zone;
        pendingDirectionZone = zone;
        pendingZoneTimer = zoneSwitchDelay;

        if (zone == null)
            return;

        brush.ApplyDirectionPose(zone.zoneType, zone.subZone);
    }

    private BrushDirectionZone SelectBestZone()
    {
        BrushDirectionZone best = null;
        float bestScore = float.MinValue;

        foreach (BrushDirectionZone zone in overlappingZones)
        {
            if (zone == null || !zone.isActiveAndEnabled)
                continue;

            float score = ScoreZone(zone);
            if (score > bestScore)
            {
                bestScore = score;
                best = zone;
            }
        }

        return best;
    }

    private float ScoreZone(BrushDirectionZone zone)
    {
        Collider2D zoneCollider = zone.GetComponent<Collider2D>();
        if (zoneCollider == null || brushCollider == null)
            return zone.overlapPriority;

        int samplesInside = CountBrushSamplesInside(zoneCollider);
        return samplesInside * 100f + zone.overlapPriority;
    }

    private int CountBrushSamplesInside(Collider2D zoneCollider)
    {
        Bounds bounds = brushCollider.bounds;
        Vector2 center = bounds.center;
        float radius = Mathf.Max(bounds.extents.x, bounds.extents.y);

        int inside = 0;

        if (zoneCollider.OverlapPoint(center))
            inside++;

        const int sampleCount = 8;
        for (int i = 0; i < sampleCount; i++)
        {
            float angle = i * Mathf.PI * 2f / sampleCount;
            Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * 0.85f;

            if (zoneCollider.OverlapPoint(point))
                inside++;
        }

        return inside;
    }

    private static bool AreDirectionZonesEnabled()
    {
        return BrushGameManager.Instance == null || BrushGameManager.Instance.AreDirectionZonesActive();
    }

    private static BrushDirectionZone GetDirectionZoneFromCollider(Collider2D other)
    {
        if (other == null)
            return null;

        BrushDirectionZone zone = other.GetComponent<BrushDirectionZone>();
        if (zone != null)
            return zone;

        return other.GetComponentInParent<BrushDirectionZone>();
    }

    private static bool IsZoneRelevantForCurrentPhase(BrushDirectionZone zone)
    {
        if (BrushGameManager.Instance == null)
            return true;

        return zone.zoneType == BrushGameManager.Instance.currentType;
    }

    public void ClearCurrentZone()
    {
        overlappingZones.Clear();
        currentDirectionZone = null;
        pendingDirectionZone = null;
        pendingZoneTimer = 0f;
    }

    public static void ClearAllDetectors()
    {
        BrushDirectionZoneDetector[] detectors = FindObjectsOfType<BrushDirectionZoneDetector>();
        for (int i = 0; i < detectors.Length; i++)
            detectors[i].ClearCurrentZone();
    }
}
