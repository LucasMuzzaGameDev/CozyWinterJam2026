using UnityEngine;

[CreateAssetMenu(menuName = "Game/Placeables", fileName = "PlaceableObject_")]
public class PlaceableObjectSO : ScriptableObject
{
    public GameObject ObjectPrefab => objectPrefab;
    public GameObject GhostObjectPrefab => ghostObjectPrefab;
    public LayerMask ObjectPlaceableLayers => objectPlaceableLayers;
    public bool CanRotate => canRotate;

    [SerializeField] private GameObject objectPrefab;
    [SerializeField] private GameObject ghostObjectPrefab;
    [Tooltip("Layers of surfaces this object may be placed on")]
    [SerializeField] private LayerMask objectPlaceableLayers;

    [Header("Surface slope (degrees from world up)")]
    [Tooltip("Floor: 0-35, Roof: 0-60, Wall: 80-100")]
    [SerializeField, Range(0f, 180f)] private float minSlopeAngle = 0f;
    [SerializeField, Range(0f, 180f)] private float maxSlopeAngle = 35f;

    [Tooltip("Turn off for things like wreaths that must hang upright")]
    [SerializeField] private bool canRotate = true;

    public bool AcceptsSlope(float angle) => angle >= minSlopeAngle && angle <= maxSlopeAngle;
}