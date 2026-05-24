using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushController.cs
*
* Purpose: Controla escala, espejo y rotación del cepillo según zoom, sub-zona de dirección o poses de minijuegos laterales.
*
* Funciones públicas en este archivo:
*   - SetZoomMode, MirrorDirection, SetStartPose, ApplyDirectionPose.
*   - SetOutsideRightMinigamePose, SetOutsideLeftMinigamePose, RefreshLateralPoseAfterZoom.
*   - RestoreSavedPose, SetFollowEnabled.
*
* Referenciado desde:
*   - BrushDirectionZoneDetector.cs: ApplyDirectionPose al entrar en sub-zona.
*   - CameraTestInput.cs: zoom, poses laterales, inicio de partida.
*   - Editor/BrushDirectionZonesSetup.cs: FindObjectOfType.
*   - Tests/Editor/BrushControllerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BrushController : MonoBehaviour
{
    private enum OrientationMode
    {
        Default,
        DirectionPose,
        OutsideRightLateral,
        OutsideLeftLateral
    }

    public Vector3 normalScale = new Vector3(0.9f, 0.9f, 0.9f);
    public Vector3 zoomScale = new Vector3(0.01f, 0.01f, 0.01f);

    [Header("Chewing / Outside — sub-zonas Right y Left")]
    [Tooltip("Direction_Right (con espejo). Pon aquí la rotación horizontal si la quieres en la zona derecha.")]
    public Vector3 verticalBristlesRightEuler = new Vector3(0f, 0f, 90f);
    [Tooltip("Direction_Left (sin espejo respecto a Right).")]
    public Vector3 verticalBristlesLeftEuler = new Vector3(0f, 0f, 0f);

    [Header("Horizontal — zona Front (Chewing y Outside)")]
    public Vector3 frontHorizontalRotationEuler = new Vector3(0f, 0f, 90f);

    [Header("Inside — frente vertical")]
    public Vector3 insideFrontVerticalEuler = new Vector3(0f, 0f, 0f);

    [Header("Rotación — laterales zoom (círculos)")]
    public Vector3 outsideRightMinigameRotationEuler = new Vector3(0f, 0f, 90f);
    public Vector3 outsideLeftMinigameRotationEuler = new Vector3(0f, 0f, -90f);

    private OrientationMode orientationMode = OrientationMode.Default;
    private ZoneType directionZoneType;
    private BrushDirectionSubZone directionSubZone;
    private int directionSign = 1;
    private bool isZoomMode;
    private Quaternion savedRotation;
    private Vector3 savedLocalScale;
    private int savedDirectionSign = 1;
    private OrientationMode savedOrientationMode;
    private bool hasSavedPose;
    private bool followEnabled = true;

    /*
    *FN********************************************************************************************************************
    *
    * public void SetZoomMode(bool isZoom)
    *
    * Purpose: Alterna entre escala normal y de zoom manteniendo el espejo horizontal del cepillo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetZoomMode(bool isZoom)
    {
        isZoomMode = isZoom;
        ApplyScaleWithDirection(isZoom ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void MirrorDirection()
    *
    * Purpose: Invierte el signo horizontal del cepillo para reflejar la dirección de cepillado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void MirrorDirection()
    {
        directionSign *= -1;
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetStartPose()
    *
    * Purpose: Restablece rotación y espejo iniciales al comenzar el minijuego de cepillado.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetStartPose()
    {
        orientationMode = OrientationMode.Default;
        directionSign = 1;
        transform.rotation = Quaternion.Euler(verticalBristlesLeftEuler);
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ApplyDirectionPose(ZoneType zoneType, BrushDirectionSubZone subZone)
    *
    * Purpose: Aplica rotación y espejo según la zona y sub-zona de dirección detectada bajo el cepillo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ApplyDirectionPose(ZoneType zoneType, BrushDirectionSubZone subZone)
    {
        bool reversed;
        Vector3 euler = ResolveDirectionEuler(zoneType, subZone, out reversed);
        int targetSign = reversed ? -1 : 1;
        Quaternion targetRotation = Quaternion.Euler(euler);

        if (IsSameDirectionPose(zoneType, subZone, targetRotation, targetSign))
        {
            ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
            return;
        }

        orientationMode = OrientationMode.DirectionPose;
        directionZoneType = zoneType;
        directionSubZone = subZone;
        directionSign = targetSign;
        transform.rotation = targetRotation;
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetOutsideRightMinigamePose()
    *
    * Purpose: Guarda la pose actual y fija orientación lateral derecha para el minijuego de círculos Outside.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetOutsideRightMinigamePose()
    {
        SavePoseIfNeeded();
        ApplyOutsideRightLateralPose();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetOutsideLeftMinigamePose()
    *
    * Purpose: Guarda la pose actual y fija orientación lateral izquierda para el minijuego de círculos Outside.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetOutsideLeftMinigamePose()
    {
        SavePoseIfNeeded();
        ApplyOutsideLeftLateralPose();
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void RefreshLateralPoseAfterZoom()
    *
    * Purpose: Re-aplica solo la escala tras cambiar zoom; la rotación lateral ya está fijada.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void RefreshLateralPoseAfterZoom()
    {
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void RestoreSavedPose()
    *
    * Purpose: Restaura rotación, escala y modo de orientación guardados antes del minijuego lateral.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void RestoreSavedPose()
    {
        if (!hasSavedPose)
            return;

        transform.rotation = savedRotation;
        transform.localScale = savedLocalScale;
        directionSign = savedDirectionSign;
        orientationMode = savedOrientationMode;
        hasSavedPose = false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void SetFollowEnabled(bool enabled)
    *
    * Purpose: Activa o desactiva el seguimiento del cepillo al puntero en pantalla.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void SetFollowEnabled(bool enabled)
    {
        followEnabled = enabled;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool IsSameDirectionPose(ZoneType zoneType, BrushDirectionSubZone subZone, Quaternion targetRotation, int targetSign)
    *
    * Purpose: Evita reaplicar rotación si la zona, sub-zona, ángulo y espejo ya coinciden con la pose actual.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool IsSameDirectionPose(
        ZoneType zoneType,
        BrushDirectionSubZone subZone,
        Quaternion targetRotation,
        int targetSign)
    {
        if (orientationMode != OrientationMode.DirectionPose)
            return false;

        if (directionZoneType != zoneType || directionSubZone != subZone)
            return false;

        if (Quaternion.Angle(transform.rotation, targetRotation) > 0.05f)
            return false;

        return Mathf.Sign(transform.localScale.x) == Mathf.Sign(targetSign);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private Vector3 ResolveDirectionEuler(ZoneType zoneType, BrushDirectionSubZone subZone, out bool reversed)
    *
    * Purpose: Calcula los ángulos Euler y si el cepillo debe espejarse según tipo de zona y sub-zona.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private Vector3 ResolveDirectionEuler(
        ZoneType zoneType,
        BrushDirectionSubZone subZone,
        out bool reversed)
    {
        if (zoneType == ZoneType.Inside)
        {
            switch (subZone)
            {
                case BrushDirectionSubZone.Right:
                    reversed = false;
                    return verticalBristlesLeftEuler;
                case BrushDirectionSubZone.Left:
                    reversed = true;
                    return verticalBristlesLeftEuler;
                case BrushDirectionSubZone.Front:
                    reversed = false;
                    return insideFrontVerticalEuler;
                default:
                    reversed = false;
                    return verticalBristlesLeftEuler;
            }
        }

        switch (subZone)
        {
            case BrushDirectionSubZone.Right:
                reversed = true;
                return verticalBristlesRightEuler;
            case BrushDirectionSubZone.Left:
                reversed = false;
                return verticalBristlesLeftEuler;
            case BrushDirectionSubZone.Front:
                reversed = false;
                return frontHorizontalRotationEuler;
            default:
                reversed = true;
                return verticalBristlesRightEuler;
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void SavePoseIfNeeded()
    *
    * Purpose: Almacena la pose actual una sola vez antes de entrar a poses de minijuego lateral.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void SavePoseIfNeeded()
    {
        if (hasSavedPose)
            return;

        savedRotation = transform.rotation;
        savedLocalScale = transform.localScale;
        savedDirectionSign = directionSign;
        savedOrientationMode = orientationMode;
        hasSavedPose = true;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyOutsideRightLateralPose()
    *
    * Purpose: Fija rotación espejada y escala para el minijuego lateral del lado derecho Outside.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyOutsideRightLateralPose()
    {
        orientationMode = OrientationMode.OutsideRightLateral;
        transform.rotation = Quaternion.Euler(MirrorEulerHorizontal(outsideRightMinigameRotationEuler));
        directionSign = -1;
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyOutsideLeftLateralPose()
    *
    * Purpose: Fija rotación espejada y escala para el minijuego lateral del lado izquierdo Outside.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyOutsideLeftLateralPose()
    {
        orientationMode = OrientationMode.OutsideLeftLateral;
        transform.rotation = Quaternion.Euler(MirrorEulerHorizontal(outsideLeftMinigameRotationEuler));
        directionSign = 1;
        ApplyScaleWithDirection(isZoomMode ? zoomScale : normalScale);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private static Vector3 MirrorEulerHorizontal(Vector3 euler)
    *
    * Purpose: Invierte el eje Z de Euler para reflejar la orientación en el lado opuesto de la boca.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private static Vector3 MirrorEulerHorizontal(Vector3 euler)
    {
        return new Vector3(euler.x, euler.y, -euler.z);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void ApplyScaleWithDirection(Vector3 baseScale)
    *
    * Purpose: Aplica escala absoluta en X multiplicada por el signo de dirección actual del cepillo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void ApplyScaleWithDirection(Vector3 baseScale)
    {
        transform.localScale = new Vector3(
            Mathf.Abs(baseScale.x) * directionSign,
            baseScale.y,
            baseScale.z);
    }

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Mueve el cepillo siguiendo el puntero proyectado sobre el plano Z=0 de la cámara principal.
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
        if (!followEnabled)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        if (!TryGetPointerScreenPosition(out Vector2 pointerScreenPosition))
            return;

        Ray ray = cam.ScreenPointToRay(pointerScreenPosition);

        float distance = -cam.transform.position.z;

        Vector3 worldPos = ray.origin + ray.direction * distance;

        transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private bool TryGetPointerScreenPosition(out Vector2 position)
    *
    * Purpose: Obtiene la posición en pantalla del primer toque o del ratón si está disponible.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private bool TryGetPointerScreenPosition(out Vector2 position)
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            position = touch.position;
            return true;
        }

        if (Input.mousePresent)
        {
            position = Input.mousePosition;
            return true;
        }

        position = default;
        return false;
    }
}
