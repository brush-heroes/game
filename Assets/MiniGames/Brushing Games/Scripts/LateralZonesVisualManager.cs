using System;
using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: LateralZonesVisualManager.cs
*
* Purpose: Cambia sprites de dientes laterales de sucio a limpio si el jugador gana puntos suficientes en cada fase lateral.
*
* Tipos y funciones en este archivo:
*   - LateralVisualPhase (enum): OutsideRight, InsideRight, OutsideLeft, InsideLeft.
*   - LateralZoneVisualEntry: SetDirty(), SetClean().
*   - LateralZonesVisualManager: BeginPhase, EndPhase; HandleScoreChanged (privado).
*
* Referenciado desde:
*   - StageTimer.cs: BeginPhase/EndPhase en transiciones outside/inside.
*   - BrushingScoreManager.cs: evento ScoreChanged.
*   - Tests/Editor/LateralZonesVisualManagerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public enum LateralVisualPhase
{
    OutsideRight,
    InsideRight,
    OutsideLeft,
    InsideLeft
}

[Serializable]
public class LateralZoneVisualEntry
{
    public SpriteRenderer teethRenderer;
    public Sprite dirtySprite;
    public Sprite cleanSprite;

    /*
    *FN********************************************************************************************************************
    *
    * public void SetDirty()
    *
    * Purpose: Aplica el sprite de dientes sucios al renderer de la entrada visual lateral.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetDirty()
    {
        if (teethRenderer != null && dirtySprite != null)
            teethRenderer.sprite = dirtySprite;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetClean()
    *
    * Purpose: Aplica el sprite de dientes limpios al renderer cuando la fase cumple el umbral de puntos.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetClean()
    {
        if (teethRenderer != null && cleanSprite != null)
            teethRenderer.sprite = cleanSprite;
    }
}

/// <summary>
/// Muestra sprite sucio al iniciar cada minijuego lateral y cambia a limpio
/// si se ganan al menos <see cref="pointsRequired"/> puntos durante esa fase.
/// </summary>
public class LateralZonesVisualManager : MonoBehaviour
{
    [SerializeField] private int pointsRequired = 80;

    [Header("Derecha")]
    [SerializeField] private LateralZoneVisualEntry outsideRight;
    [SerializeField] private LateralZoneVisualEntry insideRight;

    [Header("Izquierda")]
    [SerializeField] private LateralZoneVisualEntry outsideLeft;
    [SerializeField] private LateralZoneVisualEntry insideLeft;

    private LateralVisualPhase? activePhase;
    private int scoreAtPhaseStart;
    private bool isCleanForActivePhase;

    /*
    *FN********************************************************************************************************************
    *
    * private void OnEnable()
    *
    * Purpose: Escucha cambios de puntaje para evaluar si la fase lateral activa alcanza el umbral de limpieza visual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnEnable()
    {
        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.ScoreChanged += HandleScoreChanged;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDisable()
    *
    * Purpose: Cancela la suscripción al gestor de puntaje al desactivar el componente.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnDisable()
    {
        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.ScoreChanged -= HandleScoreChanged;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void BeginPhase(LateralVisualPhase phase)
    *
    * Purpose: Inicia una fase lateral: guarda puntaje base, resetea estado limpio y muestra dientes sucios.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void BeginPhase(LateralVisualPhase phase)
    {
        activePhase = phase;
        isCleanForActivePhase = false;
        scoreAtPhaseStart = BrushingScoreManager.Instance != null
            ? BrushingScoreManager.Instance.CurrentScore
            : 0;

        GetEntry(phase)?.SetDirty();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void EndPhase(LateralVisualPhase phase)
    *
    * Purpose: Finaliza el seguimiento de la fase indicada si coincide con la fase activa actual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void EndPhase(LateralVisualPhase phase)
    {
        if (activePhase != phase)
            return;

        activePhase = null;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleScoreChanged(int totalScore)
    *
    * Purpose: Cambia a sprite limpio si los puntos ganados en la fase activa superan el umbral configurado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleScoreChanged(int totalScore)
    {
        if (activePhase == null || isCleanForActivePhase)
            return;

        int earnedThisPhase = totalScore - scoreAtPhaseStart;
        if (earnedThisPhase < pointsRequired)
            return;

        isCleanForActivePhase = true;
        GetEntry(activePhase.Value)?.SetClean();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private LateralZoneVisualEntry GetEntry(LateralVisualPhase phase)
    *
    * Purpose: Devuelve la entrada visual (renderer y sprites) correspondiente a la fase lateral solicitada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private LateralZoneVisualEntry GetEntry(LateralVisualPhase phase)
    {
        switch (phase)
        {
            case LateralVisualPhase.OutsideRight: return outsideRight;
            case LateralVisualPhase.InsideRight: return insideRight;
            case LateralVisualPhase.OutsideLeft: return outsideLeft;
            case LateralVisualPhase.InsideLeft: return insideLeft;
            default: return null;
        }
    }
}
