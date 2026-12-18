using UnityEngine;
using UnityEngine.UIElements;

public class PauseMenuScreen : UIScreen
{
    [SerializeField]
    // private OptionsMenuScreen optionsMenuScreen;

    private VisualElement buttonsContainer;

    private Button resumeGameButton;
    private Button optionsButton;
    private Button saveGameButton;
    private Button mainMenuButton;

    protected override void Awake()
    {
        base.Awake();

        if (rootVisualElement == null) return;

        visualizationRoot = rootVisualElement.Q<VisualElement>("root");
        buttonsContainer = rootVisualElement.Q<VisualElement>("buttonsContainer");


        if (buttonsContainer != null)
        {
            resumeGameButton = buttonsContainer.Q<Button>("resumeGameButton");
            optionsButton = buttonsContainer.Q<Button>("optionsButton");
            saveGameButton = buttonsContainer.Q<Button>("saveGameButton");
            mainMenuButton = buttonsContainer.Q<Button>("mainMenuButton");
        }

        if (resumeGameButton != null) resumeGameButton.clicked += ResumeGame;
        if (optionsButton != null) optionsButton.clicked += OpenOptions;
        if (saveGameButton != null) saveGameButton.clicked += SaveGame;
        if (mainMenuButton != null) mainMenuButton.clicked += LoadMainMenu;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (resumeGameButton != null) resumeGameButton.clicked -= ResumeGame;
        if (optionsButton != null) optionsButton.clicked -= OpenOptions;
        if (saveGameButton != null) saveGameButton.clicked -= SaveGame;
        if (mainMenuButton != null) mainMenuButton.clicked -= LoadMainMenu;
    }

    protected override void OnShow()
    {
        base.OnShow();

        CentralizeCursor();
        resumeGameButton?.Focus();
    }

    private void ResumeGame()
    {
        Return();
    }

    public override void Return()
    {
        base.Return();

        if (GameManagerSystem.Instance != null)
        {
            GameManagerSystem.Instance.UnpauseGame();
        }
    }

    private void OpenOptions()
    {
        // if (UISystem.Instance != null && optionsMenuScreen != null)
        // {
        //     UISystem.Instance.Open(optionsMenuScreen);
        // }
    }

    private void SaveGame()
    {
        // if (SaveSystem.Instance != null)
        // {
        //     SaveSystem.Instance.SaveGame(SaveSystem.Instance.CurrentSlot);
        // }
    }

    private void LoadMainMenu()
    {
        // if (SaveSystem.Instance != null)
        // {
        //     SaveSystem.Instance.SaveGame(SaveSystem.Instance.CurrentSlot);
        //     SaveSystem.Instance.ClearCurrentSession();
        // }

        if (GameManagerSystem.Instance != null)
        {
            GameManagerSystem.Instance.UnpauseGame();
        }

        Hide();

        if (TransitionSystem.Instance != null)
        {
            TransitionSystem.Instance.LoadScene("MainMenu");
        }
    }
}