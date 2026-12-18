using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public class MainMenuScreen : UIScreen
{
    [Header("Hyperlinks")]
    [SerializeField] private string coletivoLink = "https://linktr.ee/bologuara";

    private VisualElement buttonsContainer;
    private VisualElement hyperlinkNavigationContainer;

    private Button newGameButton;
    private Button joinLobbyButton;
    private Button optionsButton;
    private Button quitButton;
    private Button coletivoLinkTreeButton;

    private VisualElement hyperlinkContainer;

    protected override void Awake()
    {
        base.Awake();

        visualizationRoot = rootVisualElement.Q<VisualElement>("root");

        buttonsContainer = rootVisualElement.Q<VisualElement>("buttonsContainer");

        if (buttonsContainer == null)
        {
            Debug.LogError(
                $"[{name}] Could not find buttonsContainer.",
                this
            );

            return;
        }

        newGameButton = buttonsContainer.Q<Button>("newGameButton");
        optionsButton = buttonsContainer.Q<Button>("optionsButton");
        quitButton = buttonsContainer.Q<Button>("quitButton");

        // if (newGameButton != null) newGameButton.clicked += OpenLobbyScreen;
        if (optionsButton != null) optionsButton.clicked += OpenOptionsScreen;
        if (quitButton != null) quitButton.clicked += Quit;

        Hide();
    }

    protected override void Start()
    {
        base.Start();
    }

    protected override void OnShow()
    {
        base.OnShow();

        // The menu lives in the persistent scene, so make sure the buttons are usable
        // every time it is shown again.
        SetMenuInteractable(true);
    }

    protected override void OnHide()
    {
        base.OnHide();
    }

    private void SetMenuInteractable(bool interactable)
    {
        newGameButton?.SetEnabled(interactable);
        joinLobbyButton?.SetEnabled(interactable);
        optionsButton?.SetEnabled(interactable);
        quitButton?.SetEnabled(interactable);
    }

    private void OpenLobbyUI()
    {
        // UISystem.Instance?.Open<LobbyOverlayMenuScreen>();
    }

    private void HandleLobbyCreationFailed()
    {
        Logger.Warning(
            isEnabled: true,
            category: nameof(MainMenuScreen),
            message: "Não foi possível criar a lobby. Voltando ao menu principal.",
            context: this
        );

        SetMenuInteractable(true);

        // TODO: show an error message/toast to the player here.
    }


    private void OpenOptionsScreen()
    {
        if (UISystem.Instance == null)
        {
            return;
        }

        // UISystem.Instance.Open<OptionsMenuScreen>();
    }

    private void Quit()
    {
        Debug.Log("Quitting!");
        Application.Quit();
    }
}