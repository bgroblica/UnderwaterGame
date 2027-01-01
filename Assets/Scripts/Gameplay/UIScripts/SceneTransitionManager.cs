using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    private bool isTransitioning = false;

    public bool IsTransitioning => isTransitioning;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void LoadScene(string sceneName)
    {
        BeginTransition(sceneName, false);
    }

    public void LoadSceneWhileLoading(string sceneName)
    {
        BeginTransition(sceneName, true);
    }

    private void BeginTransition(string sceneName, bool screenAlreadyVisible)
    {
        if (isTransitioning)
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Scene name is empty!");
            return;
        }

        if (LoadingScreenManager.Instance == null)
        {
            Debug.LogError("LoadingScreenManager not found!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("Cannot load scene: " + sceneName);

            LoadingScreenManager.Instance.StartFade(null);
            return;
        }

        isTransitioning = true;

        StartCoroutine(LoadSceneRoutine(sceneName, screenAlreadyVisible));
    }

    private IEnumerator LoadSceneRoutine(
        string sceneName, bool screenAlreadyVisible)
    {
        Debug.Log("Transition started: " + sceneName);

        if (!screenAlreadyVisible)
        {
            bool loadingScreenVisible = false;

            LoadingScreenManager.Instance.ShowLoadingScreen(() =>
            {
                loadingScreenVisible = true;
            });

            while (!loadingScreenVisible)
                yield return null;
        }

        AsyncOperation operation =
            SceneManager.LoadSceneAsync(sceneName);

        if (operation == null)
        {
            Debug.LogError("Failed to load scene: " + sceneName);

            LoadingScreenManager.Instance.StartFade(() =>
            {
                isTransitioning = false;
            });

            yield break;
        }

        while (!operation.isDone)
            yield return null;

        yield return null;
        yield return new WaitForSecondsRealtime(0.15f);

        Debug.Log("Scene loaded. Starting fade out: " + sceneName);

        LoadingScreenManager.Instance.StartFade(() =>
        {
            isTransitioning = false;

            Debug.Log("Transition completed: " + sceneName);
        });
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
