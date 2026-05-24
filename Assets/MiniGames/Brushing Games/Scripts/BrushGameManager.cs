using System;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushGameManager.cs
*
* Purpose: Orquesta el flujo principal del cepillado (6 fases: chewing/outside/inside × derecha/izquierda), activa grupos
*          de suciedad y zonas de dirección, y dispara eventos de progreso.
*
* Funciones públicas en este archivo:
*   - StartFromChewingRight(), AddClean(), AreDirectionZonesActive().
*   - DeactivateAllZoneGroups(), ActivateZonesForCurrentPhase().
*   - Eventos: OutsideRightCompleted, OutsideLeftCompleted, RightSideCompleted, LeftSideCompleted, BrushingCompleted.
*
* Referenciado desde:
*   - CameraTestInput.cs: inicio, zonas, eventos de lados completados.
*   - BrushZoneDetector.cs, BrushDirectionZoneDetector.cs, BrushDirt.cs: Instance y fase actual.
*   - StageTimer.cs: desactiva zonas durante minijuegos laterales.
*   - Editor/BrushDirectionZonesSetup.cs
*   - Tests/Editor/BrushGameManagerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushGameManager : MonoBehaviour
{
    public static BrushGameManager Instance;
    public event Action OutsideRightCompleted;
    public event Action OutsideLeftCompleted;
    public event Action RightSideCompleted;
    public event Action LeftSideCompleted;
    public event Action BrushingCompleted;

    public ZoneType currentType;
    public ZoneSide currentSide;

    public GameObject chewingRightGroup;
    public GameObject outsideRightGroup;
    public GameObject insideRightGroup;
    public GameObject chewingLeftGroup;
    public GameObject outsideLeftGroup;
    public GameObject insideLeftGroup;

    [Header("Grupos de zonas (BrushZone / colliders) — misma secuencia que dirt")]
    [Tooltip("Misma fase que chewingRightGroup: solo uno activo a la vez.")]
    public GameObject chewingRightZonesGroup;
    public GameObject outsideRightZonesGroup;
    public GameObject insideRightZonesGroup;
    public GameObject chewingLeftZonesGroup;
    public GameObject outsideLeftZonesGroup;
    public GameObject insideLeftZonesGroup;

    public int cleaned = 0;
    public int target = 3;

    private bool directionZonesActive;

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Registra la instancia singleton del gestor de fases de cepillado.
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
        Instance = this;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Inicia automáticamente la secuencia desde Chewing Right si autoStart está habilitado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Start()
    {
        if (autoStart)
            StartFromChewingRight();
    }

    [Tooltip("Si está desactivado, el minijuego no inicia hasta que alguien llame StartFromChewingRight().")]
    public bool autoStart = true;

    /*
    *FN********************************************************************************************************************
    *
    * public void StartFromChewingRight()
    *
    * Purpose: Reinicia progreso y activa solo el grupo de suciedad y zonas de la fase Chewing lado derecho.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartFromChewingRight()
    {
        currentType = ZoneType.Chewing;
        currentSide = ZoneSide.Right;
        cleaned = 0;

        SetDirtGroupActive(chewingRightGroup, true);
        SetDirtGroupActive(outsideRightGroup, false);
        SetDirtGroupActive(insideRightGroup, false);
        SetDirtGroupActive(chewingLeftGroup, false);
        SetDirtGroupActive(outsideLeftGroup, false);
        SetDirtGroupActive(insideLeftGroup, false);
        ActivateZonesForCurrentPhase();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public bool AreDirectionZonesActive()
    *
    * Purpose: Indica si las zonas de dirección del cepillo están habilitadas en la fase actual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public bool AreDirectionZonesActive()
    {
        return directionZonesActive;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void DeactivateAllZoneGroups()
    *
    * Purpose: Desactiva todos los grupos de zonas de dirección y limpia el estado de los detectores.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void DeactivateAllZoneGroups()
    {
        directionZonesActive = false;
        SetGroupActive(chewingRightZonesGroup, false);
        SetGroupActive(outsideRightZonesGroup, false);
        SetGroupActive(insideRightZonesGroup, false);
        SetGroupActive(chewingLeftZonesGroup, false);
        SetGroupActive(outsideLeftZonesGroup, false);
        SetGroupActive(insideLeftZonesGroup, false);
        BrushDirectionZoneDetector.ClearAllDetectors();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ActivateZonesForCurrentPhase()
    *
    * Purpose: Activa únicamente el grupo de zonas de dirección correspondiente al tipo y lado actuales.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ActivateZonesForCurrentPhase()
    {
        DeactivateAllZoneGroups();
        GameObject zoneGroup = GetZoneGroupFor(currentType, currentSide);
        if (zoneGroup != null)
        {
            SetGroupActive(zoneGroup, true);
            directionZonesActive = true;
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddClean()
    *
    * Purpose: Incrementa el contador de limpieza y avanza de fase al alcanzar el objetivo configurado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddClean()
    {
        cleaned++;

        Debug.Log("Progreso: " + cleaned + "/" + target);

        if (cleaned >= target)
        {
            NextStep();
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void NextStep()
    *
    * Purpose: Avanza la secuencia Chewing → Outside → Inside por lado y dispara eventos de finalización.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void NextStep()
    {
        cleaned = 0;

        Debug.Log("Paso completado");

        // RIGHT SIDE

        if (currentType == ZoneType.Chewing && currentSide == ZoneSide.Right)
        {
            SetDirtGroupActive(chewingRightGroup, false);
            SetDirtGroupActive(outsideRightGroup, true);

            currentType = ZoneType.Outside;
            ActivateZonesForCurrentPhase();
        }

        else if (currentType == ZoneType.Outside && currentSide == ZoneSide.Right)
        {
            SetDirtGroupActive(outsideRightGroup, false);
            SetDirtGroupActive(insideRightGroup, true);

            currentType = ZoneType.Inside;
            ActivateZonesForCurrentPhase();
            OutsideRightCompleted?.Invoke();
        }

        else if (currentType == ZoneType.Inside && currentSide == ZoneSide.Right)
        {
            SetDirtGroupActive(insideRightGroup, false);

            Debug.Log("Terminaste lado derecho");

            SetDirtGroupActive(chewingLeftGroup, true);

            currentType = ZoneType.Chewing;
            currentSide = ZoneSide.Left;
            DeactivateAllZoneGroups();
            RightSideCompleted?.Invoke();

            Debug.Log("Nueva fase: Chewing Left");
        }

        // LEFT SIDE

        else if (currentType == ZoneType.Chewing && currentSide == ZoneSide.Left)
        {
            SetDirtGroupActive(chewingLeftGroup, false);
            SetDirtGroupActive(outsideLeftGroup, true);

            currentType = ZoneType.Outside;
            ActivateZonesForCurrentPhase();

            Debug.Log("Nueva fase: Outside Left");
        }

        else if (currentType == ZoneType.Outside && currentSide == ZoneSide.Left)
        {
            SetDirtGroupActive(outsideLeftGroup, false);
            SetDirtGroupActive(insideLeftGroup, true);

            currentType = ZoneType.Inside;
            ActivateZonesForCurrentPhase();
            OutsideLeftCompleted?.Invoke();

            Debug.Log("Nueva fase: Inside Left");
        }

        else if (currentType == ZoneType.Inside && currentSide == ZoneSide.Left)
        {
            SetDirtGroupActive(insideLeftGroup, false);
            DeactivateAllZoneGroups();
            LeftSideCompleted?.Invoke();
            BrushingCompleted?.Invoke();

            Debug.Log("TERMINASTE TODO EL CEPILLADO");
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private GameObject GetZoneGroupFor(ZoneType type, ZoneSide side)
    *
    * Purpose: Devuelve el GameObject raíz de zonas de dirección para el tipo y lado solicitados.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private GameObject GetZoneGroupFor(ZoneType type, ZoneSide side)
    {
        if (side == ZoneSide.Right)
        {
            switch (type)
            {
                case ZoneType.Chewing: return chewingRightZonesGroup;
                case ZoneType.Outside: return outsideRightZonesGroup;
                case ZoneType.Inside: return insideRightZonesGroup;
            }
        }
        else
        {
            switch (type)
            {
                case ZoneType.Chewing: return chewingLeftZonesGroup;
                case ZoneType.Outside: return outsideLeftZonesGroup;
                case ZoneType.Inside: return insideLeftZonesGroup;
            }
        }

        return null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void SetDirtGroupActive(GameObject dirtGroup, bool isActive)
    *
    * Purpose: Activa o desactiva un grupo de suciedad delegando en la lógica común de grupos.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void SetDirtGroupActive(GameObject dirtGroup, bool isActive)
    {
        SetGroupActive(dirtGroup, isActive);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void SetGroupActive(GameObject group, bool isActive)
    *
    * Purpose: Activa un grupo y sus padres en la jerarquía, o lo desactiva si corresponde.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void SetGroupActive(GameObject group, bool isActive)
    {
        if (group == null)
            return;

        if (isActive)
            EnsureParentHierarchyActive(group.transform);

        group.SetActive(isActive);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void EnsureParentHierarchyActive(Transform child)
    *
    * Purpose: Enciende ancestros inactivos para que un hijo pueda mostrarse al activarse.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void EnsureParentHierarchyActive(Transform child)
    {
        Transform parent = child.parent;
        while (parent != null)
        {
            if (!parent.gameObject.activeSelf)
                parent.gameObject.SetActive(true);

            parent = parent.parent;
        }
    }
}
