
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputSystem : MonoBehaviour
{
    public static InputSystem Instance { get; private set; }

    public Vector2 consoleNagivateInput;

    [SerializeField] public Vector2 MoveInput;

    public bool IsUsingGamepad => Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame;

    public InputDeviceType CurrentDeviceType { get; private set; }

    public Vector2 LookInput { get; private set; }

    [Header("Input Config")]
    [SerializeField] private float movementDeadzone = 0.15f;
    [SerializeField, Range(0f, 1f)] private float steeringDeadzone = 0.2f;
    [SerializeField] private PlayerInput playerInput;

    [Header("Debugging")]
    [SerializeField] private bool showDebugLogs = true;

    public event Action<InputDeviceType> OnInputDeviceChanged;

    // Aiming Actions
    public event Action<Vector2> OnLookPerformed;
    public event Action OnClickPerformed;
    public event Action OnRotatePerformed;

    public event Action OnPausePressed;

    // UI Actions
    public event Action OnConfirmPressed;
    public event Action OnReturnPressed;
    public event Action<Vector2> OnCategoryNavigate;

    // Console Actions
    public event Action<bool> OnConsoleToggle;
    public event Action OnConsoleConfirm;
    public event Action OnConsoleClosed;

    // Custom Gamepad UI Toolkit
    public event Action<Vector2> OnUINavigation;

    private bool isConsoleOpen;

    public void SwitchToUI()
    {
        if (playerInput != null)
        {
            playerInput.SwitchCurrentActionMap("UI");
        }
    }

    public void SwitchToGameplay()
    {
        if (playerInput != null)
        {
            playerInput.SwitchCurrentActionMap("Gameplay");
        }
    }

    public void SwitchToConsole()
    {
        if (playerInput == null)
        {
            return;
        }

        playerInput.SwitchCurrentActionMap("Console");
    }

    public void HandleUINavigation(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            OnUINavigation?.Invoke(Vector2.zero);
            return;
        }

        if (!context.performed)
        {
            return;
        }

        Vector2 direction = context.ReadValue<Vector2>();

        if (direction.sqrMagnitude <
            movementDeadzone * movementDeadzone)
        {
            return;
        }

        OnUINavigation?.Invoke(direction);
    }


    public void HandleLook(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            LookInput = Vector2.zero;
            return;
        }

        if (!context.performed)
            return;

        UpdateCurrentDeviceFromInput(context);

        LookInput = context.ReadValue<Vector2>();
        OnLookPerformed?.Invoke(LookInput);
    }

    public void HandleClick(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnClickPerformed?.Invoke();
        }
    }

    public void HandleRotation(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            Logger.Debug(showDebugLogs, "InputSystem", "Rotating!");
            OnRotatePerformed?.Invoke();
        }
    }

    public void HandleReturn(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnReturnPressed?.Invoke();
        }
    }

    public void HandleConfirm(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnConfirmPressed?.Invoke();
        }
    }

    public void HandlePause(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnPausePressed?.Invoke();
        }
    }

    private void UpdateCurrentDeviceFromInput(InputAction.CallbackContext context)
    {
        if (context.control == null)
        {
            return;
        }

        if (context.control.device is Gamepad)
        {
            SetCurrentDevice(GetGamepadType());
        }

        else if (context.control.device is Mouse || context.control.device is Keyboard)
        {
            SetCurrentDevice(InputDeviceType.KeyboardMouse);
        }
    }

    private void SetCurrentDevice(InputDeviceType deviceType)
    {
        if (CurrentDeviceType == deviceType)
        {
            return;
        }

        CurrentDeviceType = deviceType;

        Logger.Debug(
            showDebugLogs,
            nameof(InputSystem),
            $"Changing to {CurrentDeviceType}",
            Color.yellow,
            this
        );

        OnInputDeviceChanged?.Invoke(CurrentDeviceType);
    }

    public void OnConsoleNavigateInput(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            consoleNagivateInput = context.ReadValue<Vector2>();
        }
        else if (context.canceled)
        {
            consoleNagivateInput = Vector2.zero;
        }
    }

    public void OnConsoleToggleInput(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            isConsoleOpen = !isConsoleOpen;
            OnConsoleToggle?.Invoke(isConsoleOpen);
        }
    }

    public void OnConsoleConfirmInput(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnConsoleConfirm?.Invoke();
        }
    }

    public void OnConsoleCloseInput(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            OnConsoleClosed?.Invoke();
        }
    }

    private void DetectCurrentDevice()
    {
        if (IsGamepadInput())
        {
            SetCurrentDevice(GetGamepadType());
        }

        if (IsKeyboardMouseInput())
        {
            SetCurrentDevice(InputDeviceType.KeyboardMouse);
        }
    }

    private bool IsGamepadInput()
    {
        if (Gamepad.current == null)
        {
            return false;
        }

        return Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.01f ||
               Gamepad.current.rightStick.ReadValue().sqrMagnitude > 0.01f ||
               Gamepad.current.buttonSouth.wasPressedThisFrame ||
               Gamepad.current.buttonNorth.wasPressedThisFrame ||
               Gamepad.current.buttonEast.wasPressedThisFrame ||
               Gamepad.current.buttonWest.wasPressedThisFrame;
    }

    private bool IsKeyboardMouseInput()
    {
        if (Keyboard.current == null || Mouse.current == null)
        {
            return false;
        }

        return Keyboard.current.anyKey.wasPressedThisFrame ||
               Mouse.current.delta.ReadValue().sqrMagnitude > 0.01f ||
               Mouse.current.leftButton.wasPressedThisFrame;
    }

    private InputDeviceType GetGamepadType()
    {
        if (Gamepad.current == null)
            return default;

        string deviceName = Gamepad.current.displayName.ToLower();
        string layout = Gamepad.current.layout.ToLower();

        if (IsPlaystationGamepad(deviceName, layout))
            return InputDeviceType.PlayStation;

        if (IsNintendoGamepad(deviceName))
            return InputDeviceType.NintendoSwitch;

        return InputDeviceType.Xbox;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (playerInput == null)
        {
            playerInput = GetComponent<PlayerInput>();
        }
    }

    private void Update()
    {
        DetectCurrentDevice();
    }

    private bool IsPlaystationGamepad(string deviceName, string layout)
    {
        if (deviceName.Contains("dualsense") || deviceName.Contains("dualshock") || deviceName.Contains("playstation"))
            return true;

        else if (layout.Contains("dualsense") || layout.Contains("dualshock"))
            return true;

        return false;
    }

    private bool IsNintendoGamepad(string deviceName)
    {
        if (deviceName.Contains("switch") || deviceName.Contains("nintendo") || deviceName.Contains("joycon"))
            return true;

        return false;
    }
}

