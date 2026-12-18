using UnityEngine;

public class PlacementController : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [Tooltip("Everything the cursor ray can hit (scene surfaces + placed objects). Must NOT include the Ghost layer.")]
    [SerializeField] private LayerMask placeableLayerMask;
    [Tooltip("Everything that blocks placement (usually the same as above). Must NOT include the Ghost layer.")]
    [SerializeField] private LayerMask blockMask;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;
    [SerializeField] private bool hasObjectSelected;

    private PlaceableObjectSO placeableObjectData;
    private PlaceableGhost ghost;
    private RaycastHit hit;
    private bool canPlace;

    private Quaternion lastVisualRotation = Quaternion.identity; // carried between objects

    private GameplayMenuScreen gameplayMenuScreen;
    private InputSystem inputSystem;

    private void Start()
    {
        if (InputSystem.Instance == null || UISystem.Instance == null)
            return;

        gameplayMenuScreen = UISystem.Instance.GetScreen<GameplayMenuScreen>();
        if (gameplayMenuScreen == null)
        {
            Logger.Warning(showDebugLogs, "PlacementController", "Failed to find the gameplay menu!", this);
            return;
        }

        mainCamera = Camera.main;
        inputSystem = InputSystem.Instance;

        SubscribeToEvents();
    }

    private void SubscribeToEvents()
    {
        if (gameplayMenuScreen == null || inputSystem == null)
            return;

        gameplayMenuScreen.OnObjectSelected += HandleObjectSelected;
        inputSystem.OnRotatePerformed += HandleObjectRotated;
        inputSystem.OnClickPerformed += HandlePlacePerformed;
        inputSystem.OnReturnPressed += ClearSelection;
    }

    private void UnsubscribeToEvents()
    {
        gameplayMenuScreen.OnObjectSelected -= HandleObjectSelected;
        inputSystem.OnRotatePerformed -= HandleObjectRotated;
        inputSystem.OnClickPerformed -= HandlePlacePerformed;
        inputSystem.OnReturnPressed -= ClearSelection;
    }

    private void OnDestroy()
    {
        if (gameplayMenuScreen == null || inputSystem == null)
            return;

        UnsubscribeToEvents();
    }

    private void Update()
    {
        if (inputSystem == null || mainCamera == null || !hasObjectSelected || ghost == null)
            return;

        UpdateObjectPreview();
    }

    private void HandleObjectSelected(PlaceableObjectSO data)
    {
        ClearSelection();

        placeableObjectData = data;
        hasObjectSelected = true;

        ghost = Instantiate(data.GhostObjectPrefab).GetComponent<PlaceableGhost>();
        ghost.VisualLocalRotation = lastVisualRotation;
        ghost.gameObject.SetActive(false); // shown once the cursor hits a surface
    }

    private void ClearSelection()
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
        placeableObjectData = null;
        hasObjectSelected = false;
        canPlace = false;
    }

    private void HandleObjectRotated()
    {
        if (ghost == null || !placeableObjectData.CanRotate) return;

        ghost.Rotate90(1);
        lastVisualRotation = ghost.VisualLocalRotation;
    }

    private void HandlePlacePerformed()
    {
        if (ghost == null || !canPlace) return;

        // Root rotation (aligned to surface) combined with the 90° child rotation
        Quaternion rot = ghost.transform.rotation * ghost.VisualLocalRotation;
        Instantiate(placeableObjectData.ObjectPrefab, ghost.transform.position, rot);
        ClearSelection();

        // Ghost stays active so the player can keep placing the same object.
        // Call ClearSelection() here instead if you want one placement per selection.
    }


    private void UpdateObjectPreview()
    {
        Ray ray = mainCamera.ScreenPointToRay(inputSystem.LookInput);

        if (!Physics.Raycast(ray, out hit, 200f, placeableLayerMask, QueryTriggerInteraction.Ignore))
        {
            ghost.gameObject.SetActive(false);
            canPlace = false;
            return;
        }

        ghost.gameObject.SetActive(true);

        // Stable alignment: up = surface normal, forward = world forward flattened onto the surface
        Vector3 fwd = Vector3.ProjectOnPlane(Vector3.forward, hit.normal);
        if (fwd.sqrMagnitude < 0.001f)
            fwd = Vector3.ProjectOnPlane(Vector3.right, hit.normal);

        Quaternion align = Quaternion.LookRotation(fwd.normalized, hit.normal);
        ghost.transform.SetPositionAndRotation(hit.point, align);

        // Validation: the ghost always follows the cursor, only the color changes
        bool layerOk = IsInPlaceableLayers(hit.collider.gameObject.layer);
        bool slopeOk = placeableObjectData.AcceptsSlope(Vector3.Angle(hit.normal, Vector3.up));
        bool spaceOk = layerOk && slopeOk && ghost.CheckSpace(blockMask);

        canPlace = layerOk && slopeOk && spaceOk;
        ghost.SetValid(canPlace);
    }

    private bool IsInPlaceableLayers(int layer) => (placeableObjectData.ObjectPlaceableLayers.value & (1 << layer)) != 0;
}