using UnityEngine;

/// <summary>
/// Base data for everything the player can place. By default it places on a single surface;
/// derived types (e.g. HangingPlaceableSO) override CreatePlacementMode to place differently.
/// </summary>
[CreateAssetMenu(menuName = "Game/Placeables", fileName = "PlaceableObject_")]
public class PlaceableObjectSO : ScriptableObject
{
    public GameObject ObjectPrefab => objectPrefab;
    public GameObject GhostObjectPrefab => ghostObjectPrefab;
    public LayerMask ObjectPlaceableLayers => objectPlaceableLayers;
    public bool CanRotate => canRotate;
    public bool NeedsSupport => needsSupport;

    [SerializeField] private GameObject objectPrefab;
    [SerializeField] private GameObject ghostObjectPrefab;
    [Tooltip("Layers of surfaces this object may be placed on")]
    [SerializeField] private LayerMask objectPlaceableLayers;

    [Header("Surface slope (degrees from world up)")]
    [Tooltip("Floor: 0-35, Roof: 0-60, Wall: 70-110")]
    [SerializeField, Range(0f, 180f)] private float minSlopeAngle = 0f;
    [SerializeField, Range(0f, 180f)] private float maxSlopeAngle = 35f;

    [Header("Rules")]
    [Tooltip("Turn off for things like wreaths that must hang upright")]
    [SerializeField] private bool canRotate = true;
    [Tooltip("ON (default, for floors AND walls): the whole base must touch surfaces on the placeable layers, so nothing can hang off an edge.")]
    [SerializeField] private bool needsSupport = true;

    public bool AcceptsSlope(float angle) => angle >= minSlopeAngle && angle <= maxSlopeAngle;

    /// Each placeable type decides how it is placed. The default is a single click on a surface.
    public virtual PlacementMode CreatePlacementMode(PlacementContext context)
        => new SurfacePlacementMode(this, context);
}