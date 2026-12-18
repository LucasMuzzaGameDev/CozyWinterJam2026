using UnityEngine;

public class PlacementController : MonoBehaviour
{
    [SerializeField] private Camera mainCamera;
    [Tooltip("Everything the cursor ray can hit (scene surfaces + placed objects). Must NOT include the Ghost layer.")]
    [SerializeField] private LayerMask placeableLayerMask;
    [Tooltip("Everything that blocks placement: walls, floors, roofs AND placed objects. Must NOT include the Ghost layer.")]
    [SerializeField] private LayerMask blockMask;

    [Header("Behaviour")]
    [Tooltip("ON: the same object stays selected after placing. OFF: selection is cleared after each placement.")]
    [SerializeField] private bool keepPlacingSameObject = false;
    [Tooltip("Surfaces steeper than this (degrees from up) are treated as walls: objects hang upright on them.")]
    [SerializeField] private float wallAngle = 60f;

    [Header("Debug")]
    [SerializeField] private PlaceableObjectSO testPlaceable;
    [SerializeField] private bool showDebugLogs = true;
    [Tooltip("Logs everything the footprint touches every time you click, even when placement is blocked")]
    [SerializeField] private bool logOverlapsOnClick = false;
    [SerializeField] private bool hasObjectSelected;

    private PlacementContext context;
    private PlacementMode currentMode;
    private PlaceableObjectSO currentData;

    private GameplayMenuScreen gameplayMenuScreen;
    private InputSystem inputSystem;

    private void Start()
    {
        if (InputSystem.Instance == null)
        {
            Logger.Warning(showDebugLogs, "PlacementController", "InputSystem.Instance is null!", this);
            return;
        }

        mainCamera = Camera.main;
        inputSystem = InputSystem.Instance;

        context = new PlacementContext { Host = this };

        // The UI is optional, so a missing menu doesn't stop the test object from working
        if (UISystem.Instance != null)
            gameplayMenuScreen = UISystem.Instance.GetScreen<GameplayMenuScreen>();

        if (gameplayMenuScreen == null)
            Logger.Warning(showDebugLogs, "PlacementController", "Failed to find the gameplay menu!", this);

        SubscribeToEvents();

        if (testPlaceable != null)
            HandleObjectSelected(testPlaceable);
    }

    private void SubscribeToEvents()
    {
        if (gameplayMenuScreen != null)
            gameplayMenuScreen.OnObjectSelected += HandleObjectSelected;

        if (inputSystem != null)
        {
            inputSystem.OnRotatePerformed += HandleObjectRotated;
            inputSystem.OnClickPerformed += HandlePlacePerformed;
            inputSystem.OnReturnPressed += HandleReturnPressed;
        }
    }

    private void UnsubscribeToEvents()
    {
        if (gameplayMenuScreen != null)
            gameplayMenuScreen.OnObjectSelected -= HandleObjectSelected;

        if (inputSystem != null)
        {
            inputSystem.OnRotatePerformed -= HandleObjectRotated;
            inputSystem.OnClickPerformed -= HandlePlacePerformed;
            inputSystem.OnReturnPressed -= HandleReturnPressed;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeToEvents();
        currentMode?.End();
    }

    private void Update()
    {
        if (inputSystem == null || mainCamera == null || currentMode == null)
            return;

        currentMode.Tick(inputSystem.LookInput);
    }

    /// Copies the inspector values into the context, so changing them while playing still works.
    private void SyncContext()
    {
        context.Camera = mainCamera;
        context.PlaceableLayerMask = placeableLayerMask;
        context.BlockMask = blockMask;
        context.WallAngle = wallAngle;
        context.ShowDebugLogs = showDebugLogs;
        context.LogOverlapsOnClick = logOverlapsOnClick;
    }

    /// <summary>
    /// Selects an object: asks its data which placement mode to use and starts it.
    /// Used by the UI and by the test object.
    /// </summary>
    private void HandleObjectSelected(PlaceableObjectSO data)
    {
        if (data == null || context == null)
            return;

        ClearSelection();
        SyncContext();

        PlacementMode mode = data.CreatePlacementMode(context);
        if (!mode.Begin())
            return;

        currentMode = mode;
        currentData = data;
        hasObjectSelected = true;
        Logger.Debug(showDebugLogs, "PlacementController", $"Object selected {data.name} ({mode.GetType().Name})");
    }

    private void ClearSelection()
    {
        currentMode?.End();
        currentMode = null;
        currentData = null;
        hasObjectSelected = false;
    }

    private void HandleObjectRotated()
    {
        currentMode?.Rotate();
    }

    private void HandlePlacePerformed()
    {
        if (currentMode == null)
            return;

        // false = rejected, or the mode still needs more input (e.g. the second anchor)
        if (!currentMode.Confirm())
            return;

        Logger.Debug(showDebugLogs, "PlacementController", $"Placed {currentData.name}");

        if (keepPlacingSameObject)
        {
            PlaceableObjectSO data = currentData;
            HandleObjectSelected(data);   // fresh ghost, rotation is kept by the context
            return;
        }

        ClearSelection();
    }

    private void HandleReturnPressed()
    {
        // A mode with several steps goes back one step first, the next press drops the selection
        if (currentMode != null && currentMode.StepBack())
            return;

        ClearSelection();
    }
}