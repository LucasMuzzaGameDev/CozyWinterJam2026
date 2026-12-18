using UnityEngine;

/// <summary>
/// Data for objects placed between two anchor points (string lights, garlands, banners).
/// Inherits the common fields: object prefab, ghost prefab, placeable layers and slope range
/// (those apply to the ANCHOR surfaces here; set the slope range to 0-180 to allow any).
/// 'Can Rotate' and 'Needs Support' are ignored by this type.
/// </summary>
[CreateAssetMenu(menuName = "Game/Placeables (Hanging)", fileName = "HangingObject_")]
public class HangingPlaceableSO : PlaceableObjectSO
{
    public float MaxLength => maxLength;
    public float MinLength => minLength;
    public float SagFactor => sagFactor;
    public int CurveSegments => curveSegments;
    public float AnchorOffset => anchorOffset;
    public GameObject AnchorMarkerPrefab => anchorMarkerPrefab;

    [Header("Cord")]
    [Tooltip("Longest cord allowed, measured along the sagging curve (metres)")]
    [SerializeField, Min(0.1f)] private float maxLength = 6f;
    [SerializeField, Min(0f)] private float minLength = 0.5f;
    [Tooltip("How far the cord sags, as a fraction of the distance between the anchors. 0 = taut.")]
    [SerializeField, Range(0f, 0.5f)] private float sagFactor = 0.08f;
    [SerializeField, Range(4, 64)] private int curveSegments = 20;

    [Header("Anchors")]
    [Tooltip("Pushes the cord ends away from the surface so they don't clip into it (metres)")]
    [SerializeField, Min(0f)] private float anchorOffset = 0.03f;
    [Tooltip("Optional marker shown at the cursor and on the first anchor")]
    [SerializeField] private GameObject anchorMarkerPrefab;

    public override PlacementMode CreatePlacementMode(PlacementContext context)
        => new HangingPlacementMode(this, context);
}