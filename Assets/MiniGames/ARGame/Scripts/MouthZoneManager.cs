using UnityEngine;

/// <summary>
/// Holds the 20 reference points inside the FacePrefab and maps each of the 11 mouth zones
/// to its set of reference Transforms.
///
/// Reference points:
///   - 8 arch corners (upper/lower × left/right × frontal/back) used for exterior and
///     interior zones — exterior and interior share the same 2 points per side.
///   - 4 surface points per arch (upper / lower) for the chewing surfaces.
///   - 4 tongue points for the tongue zone.
/// </summary>
public class MouthZoneManager : MonoBehaviour
{
    [Header("Arch corners — upper")]
    [SerializeField] Transform upperLeft;
    [SerializeField] Transform upperRight;
    [SerializeField] Transform upperFrontLeft;
    [SerializeField] Transform upperFrontRight;

    [Header("Arch corners — lower")]
    [SerializeField] Transform lowerLeft;
    [SerializeField] Transform lowerRight;
    [SerializeField] Transform lowerFrontLeft;
    [SerializeField] Transform lowerFrontRight;

    [Header("Upper surface (4 points)")]
    [SerializeField] Transform upperLeftSurface;
    [SerializeField] Transform upperRightSurface;
    [SerializeField] Transform upperFrontLeftSurface;
    [SerializeField] Transform upperFrontRightSurface;

    [Header("Lower surface (4 points)")]
    [SerializeField] Transform lowerLeftSurface;
    [SerializeField] Transform lowerRightSurface;
    [SerializeField] Transform lowerFrontLeftSurface;
    [SerializeField] Transform lowerFrontRightSurface;

    [Header("Tongue (4 points)")]
    [SerializeField] Transform tongue1;
    [SerializeField] Transform tongue2;
    [SerializeField] Transform tongue3;
    [SerializeField] Transform tongue4;

    static readonly Transform[] _empty = new Transform[0];

    /// <summary>
    /// Returns the reference Transforms that compose this zone. A zone is spawned/cleaned
    /// across all its reference points (so multi-point zones spread bacteria over the area).
    /// </summary>
    public Transform[] GetTransformsForZone(MouthZone zone)
    {
        // NOTE on left/right: the FacePrefab anchor points were named based on the FacePrefab's
        // own local axes, but ARFaceManager mirrors the face so that LEFT on the user's face
        // ends up on the RIGHT-named anchors and vice-versa. We deliberately cross-wire the
        // zones below so the player's actual left-side teeth use the "Right"-suffixed anchors
        // (and the other way around). The surface/tongue anchors are symmetric, so they don't
        // need cross-wiring.
        switch (zone)
        {
            // Exterior and interior share the same 2 arch corners on their side.
            case MouthZone.LowerExteriorLeft:
            case MouthZone.LowerInteriorLeft:
                return new[] { lowerRight, lowerFrontRight };

            case MouthZone.LowerExteriorRight:
            case MouthZone.LowerInteriorRight:
                return new[] { lowerLeft, lowerFrontLeft };

            case MouthZone.UpperExteriorLeft:
            case MouthZone.UpperInteriorLeft:
                return new[] { upperRight, upperFrontRight };

            case MouthZone.UpperExteriorRight:
            case MouthZone.UpperInteriorRight:
                return new[] { upperLeft, upperFrontLeft };

            case MouthZone.LowerSurface:
                return new[] { lowerLeftSurface, lowerRightSurface, lowerFrontLeftSurface, lowerFrontRightSurface };

            case MouthZone.UpperSurface:
                return new[] { upperLeftSurface, upperRightSurface, upperFrontLeftSurface, upperFrontRightSurface };

            case MouthZone.Tongue:
                return new[] { tongue1, tongue2, tongue3, tongue4 };

            default:
                return _empty;
        }
    }

    /// <summary>
    /// Returns a single representative Transform for the zone (the first reference point).
    /// Kept for systems that only need a single anchor (UI placement, guided brush, etc.).
    /// </summary>
    public Transform GetTransformForZone(MouthZone zone)
    {
        Transform[] all = GetTransformsForZone(zone);
        return (all != null && all.Length > 0) ? all[0] : null;
    }

    /// <summary>Alias of <see cref="GetTransformForZone(MouthZone)"/> for backward compatibility.</summary>
    public Transform GetZoneTransform(MouthZone zone) => GetTransformForZone(zone);
}
