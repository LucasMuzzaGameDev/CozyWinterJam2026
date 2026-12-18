using System.Collections;
using UnityConsole;
using UnityEngine;
using UnityEngine.SceneManagement;

[ConsoleContainer("transitionSystem")]
public class TransitionSystem : MonoBehaviour
{
    public static TransitionSystem Instance { get; private set; }
    [Header("Configurações de Transição")]
    [SerializeField] private float fadeDuration = 1.5f;
    private FadeSystem fadeSystem;

    // Guarda o nome da cena de gameplay que está aberta no momento
    public string CurrentGameplayScene { get; private set; }
    private bool isTransitioning;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        fadeSystem = FadeSystem.Instance;
    }

    /// <summary>
    /// Define manualmente qual é a cena de gameplay inicial (usado pelo GameInitializer)
    /// </summary>
    public void SetInitialGameplayScene(string sceneName)
    {
        CurrentGameplayScene = sceneName;
    }


    [ConsoleCommand(name: "load_scene", description: "Carrega a cena com o nome passado ex MainMenu")]
    public void LoadScene(string targetSceneName)
    {
        if (isTransitioning || CurrentGameplayScene == targetSceneName) return;

        if (string.IsNullOrEmpty(CurrentGameplayScene))
        {
            Debug.LogError("[TransitionSystem]: Não é possível mudar de cena porque a cena atual não foi definida!");
            return;
        }

        StartCoroutine(TransitionRoutine(CurrentGameplayScene, targetSceneName));
    }

    private IEnumerator TransitionRoutine(string oldScene, string newScene)
    {
        isTransitioning = true;

        // 1. Inicia o Fade In (Tela escurece) e aguarda a finalização do efeito visual
        if (fadeSystem != null)
        {
            fadeSystem.FadeIn(fadeDuration);
            yield return new WaitForSeconds(fadeDuration);
        }

        // 2. Descarrega a cena antiga da memória em background
        Debug.Log($"[TransitionSystem]: Descarregando cena antiga assincronamente: {oldScene}");
        AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(oldScene);
        while (!unloadOp.isDone)
        {
            yield return null;
        }

        // 3. Carrega a nova cena de forma ADITIVA sem afetar a cena persistente de sistemas
        Debug.Log($"[TransitionSystem]: Carregando nova cena de forma aditiva: {newScene}");
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(newScene, LoadSceneMode.Additive);
        while (!loadOp.isDone)
        {
            yield return null;
        }

        // 4. Sincroniza a nova cena carregada como a cena "Mestre/Ativa" do motor
        // Isso dita de onde vêm as configurações de iluminação, fog, skybox e física global.
        Scene newlyLoadedScene = SceneManager.GetSceneByName(newScene);
        if (newlyLoadedScene.IsValid())
        {
            SceneManager.SetActiveScene(newlyLoadedScene);
        }

        // Atualiza o estado interno da cena atual
        CurrentGameplayScene = newScene;

        // 5. Finaliza revelando a nova fase com o Fade Out
        if (fadeSystem != null)
        {
            fadeSystem.FadeOut(fadeDuration);
            yield return new WaitForSeconds(fadeDuration);
        }

        isTransitioning = false;
        Debug.Log($"[TransitionSystem]: Transição para a cena '{newScene}' concluída com sucesso.");
    }
}