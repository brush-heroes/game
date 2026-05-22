using System.Collections.Generic;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushDirectionZoneDetector.cs
*
* Purpose: Detecta solapamiento del cepillo con BrushDirectionZone, elige la mejor zona (muestras + prioridad) y rota
*          el cepillo con retardo de estabilidad; puede desactivarse vía BrushGameManager.
*
* Funciones en este archivo:
*   - Awake, Update, OnTriggerEnter2D/Stay/Exit2D, RefreshFromPhysicsOverlap.
*   - ReevaluateBestZone, ApplyZone, SelectBestZone, ScoreZone, CountBrushSamplesInside.
*   - ClearCurrentZone(), ClearAllDetectors() (estático).
*
* Referenciado desde:
*   - BrushGameManager.cs: DeactivateAllZoneGroups → ClearAllDetectors; activa grupos de zonas.
*   - Editor/BrushDirectionZonesSetup.cs: añade componente al cepillo si falta.
*   - Tests/Editor/BrushDirectionZoneDetectorTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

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

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Resuelve referencias al cepillo y collider, y configura el filtro de contactos con triggers.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Awake()
    {
        if (brush == null)
            brush = GetComponent<BrushController>();

        brushCollider = GetComponent<Collider2D>();
        contactFilter.useTriggers = true;
        contactFilter.useLayerMask = false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Update()
    *
    * Purpose: Refresca solapamientos por física y aplica cambios de zona con retardo de estabilidad.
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
        if (!AreDirectionZonesEnabled())
            return;

        if (Time.time >= nextRefreshTime)
        {
            nextRefreshTime = Time.time + overlapRefreshInterval;
            RefreshFromPhysicsOverlap();
        }

        UpdatePendingZoneSwitch();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerEnter2D(Collider2D other)
    *
    * Purpose: Registra una zona de dirección cuando el cepillo entra en su collider trigger.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerEnter2D(Collider2D other)
    {
        TryRegisterZone(other);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerStay2D(Collider2D other)
    *
    * Purpose: Mantiene registradas las zonas mientras el cepillo permanece solapado con ellas.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnTriggerStay2D(Collider2D other)
    {
        TryRegisterZone(other);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnTriggerExit2D(Collider2D other)
    *
    * Purpose: Quita una zona del conjunto de solapamiento y reevalúa la mejor zona restante.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private void TryRegisterZone(Collider2D other)
    *
    * Purpose: Añade una zona relevante al conjunto y solicita reevaluación si es nueva o no hay zona actual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private void RefreshFromPhysicsOverlap()
    *
    * Purpose: Reconstruye el conjunto de zonas solapadas consultando OverlapCollider como respaldo periódico.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private void ReevaluateBestZone(bool immediate)
    *
    * Purpose: Selecciona la mejor zona solapada y programa o aplica el cambio de pose del cepillo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private void UpdatePendingZoneSwitch()
    *
    * Purpose: Aplica la zona pendiente tras cumplir el retardo de estabilidad configurado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void UpdatePendingZoneSwitch()
    {
        if (pendingDirectionZone == currentDirectionZone)
            return;

        pendingZoneTimer += Time.deltaTime;
        if (pendingZoneTimer < zoneSwitchDelay)
            return;

        ApplyZone(pendingDirectionZone);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyZone(BrushDirectionZone zone)
    *
    * Purpose: Fija la zona activa y delega en BrushController la rotación correspondiente.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyZone(BrushDirectionZone zone)
    {
        currentDirectionZone = zone;
        pendingDirectionZone = zone;
        pendingZoneTimer = zoneSwitchDelay;

        if (zone == null)
            return;

        brush.ApplyDirectionPose(zone.zoneType, zone.subZone);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private BrushDirectionZone SelectBestZone()
    *
    * Purpose: Elige la zona con mayor puntuación de solapamiento entre las registradas.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private float ScoreZone(BrushDirectionZone zone)
    *
    * Purpose: Calcula puntuación combinando muestras del cepillo dentro de la zona y prioridad de solapamiento.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private float ScoreZone(BrushDirectionZone zone)
    {
        Collider2D zoneCollider = zone.GetComponent<Collider2D>();
        if (zoneCollider == null || brushCollider == null)
            return zone.overlapPriority;

        int samplesInside = CountBrushSamplesInside(zoneCollider);
        return samplesInside * 100f + zone.overlapPriority;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private int CountBrushSamplesInside(Collider2D zoneCollider)
    *
    * Purpose: Cuenta puntos de muestreo del collider del cepillo que caen dentro del collider de la zona.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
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

    /*
    *FN********************************************************************************************************************
    *
    * private static bool AreDirectionZonesEnabled()
    *
    * Purpose: Comprueba si el gestor de juego permite evaluar zonas de dirección en este momento.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static bool AreDirectionZonesEnabled()
    {
        return BrushGameManager.Instance == null || BrushGameManager.Instance.AreDirectionZonesActive();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private static BrushDirectionZone GetDirectionZoneFromCollider(Collider2D other)
    *
    * Purpose: Obtiene el componente BrushDirectionZone del collider o de un padre en la jerarquía.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static BrushDirectionZone GetDirectionZoneFromCollider(Collider2D other)
    {
        if (other == null)
            return null;

        BrushDirectionZone zone = other.GetComponent<BrushDirectionZone>();
        if (zone != null)
            return zone;

        return other.GetComponentInParent<BrushDirectionZone>();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private static bool IsZoneRelevantForCurrentPhase(BrushDirectionZone zone)
    *
    * Purpose: Filtra zonas que no pertenecen al tipo de fase activo en BrushGameManager.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static bool IsZoneRelevantForCurrentPhase(BrushDirectionZone zone)
    {
        if (BrushGameManager.Instance == null)
            return true;

        return zone.zoneType == BrushGameManager.Instance.currentType;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ClearCurrentZone()
    *
    * Purpose: Limpia el estado interno de solapamiento y zona activa de este detector.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ClearCurrentZone()
    {
        overlappingZones.Clear();
        currentDirectionZone = null;
        pendingDirectionZone = null;
        pendingZoneTimer = 0f;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public static void ClearAllDetectors()
    *
    * Purpose: Reinicia todos los detectores de zona de dirección presentes en la escena.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public static void ClearAllDetectors()
    {
        BrushDirectionZoneDetector[] detectors = FindObjectsOfType<BrushDirectionZoneDetector>();
        for (int i = 0; i < detectors.Length; i++)
            detectors[i].ClearCurrentZone();
    }
}
