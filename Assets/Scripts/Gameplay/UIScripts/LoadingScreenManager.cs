using System.Threading.Tasks;
using Unity.Netcode;
using System;
using System.Collections;
using UnityEngine;

public class LoadingScreenManager : MonoBehaviour
{
    public static LoadingScreenManager Instance { get; private set; }

    [Header("Loading Screen")]
    [SerializeField] private CanvasGroup loadingScreen;
    [SerializeField] private float fadeInDuration = 0.25f;
    [SerializeField] private float fadeOutDuration = 0.5f;
    [SerializeField] private float minimumDisplayDuration = 1f;
    [SerializeField] private GameObject loadingLabel;

    [Header("Start Message")]
    [SerializeField] private GameObject startLabel;
    [SerializeField] private float startDisplayDuration = 1f;

    private Coroutine fadeCoroutine;
    private Coroutine startMessageCoroutine;

    private float loadingStartTime;
    private bool isLoading;

    private NetworkManager subscribedNetworkManager;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        loadingScreen.alpha = 0f;
        loadingScreen.blocksRaycasts = false;
        loadingScreen.interactable = false;

        loadingLabel.SetActive(false);
        startLabel.SetActive(false);

        loadingStartTime = 0f;
        isLoading = false;
    }

    public void SubscribeToNetworkSceneEvents()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        if (networkManager == null || !networkManager.IsListening)
        {
            Debug.LogError("NetworkManager is not running!");
            return;
        }

        if (subscribedNetworkManager == networkManager)
            return;

        UnsubscribeFromNetworkSceneEvents();

        subscribedNetworkManager = networkManager;
        subscribedNetworkManager.SceneManager.OnSceneEvent += OnSceneEvent;
    }

    private void UnsubscribeFromNetworkSceneEvents()
    {
        if (subscribedNetworkManager == null)
            return;

        subscribedNetworkManager.SceneManager.OnSceneEvent -= OnSceneEvent;
        subscribedNetworkManager = null;
    }
    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType != SceneEventType.Load)
            return;

        if (isLoading)
            return;

        Debug.Log("Network scene loading started. Showing loading screen.");

        ShowLoadingScreen();
    }

    public void ShowLoadingScreen(Action onFullyVisible = null)
    {
        isLoading = true;
        loadingStartTime = Time.unscaledTime;

        loadingLabel.SetActive(true);
        startLabel.SetActive(false);

        if (startMessageCoroutine != null)
        {
            StopCoroutine(startMessageCoroutine);
            startMessageCoroutine = null;
        }

        loadingScreen.blocksRaycasts = true;
        loadingScreen.interactable = true;

        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeIn(onFullyVisible));
    }
    public Task ShowLoadingScreenAsync()
    {
        TaskCompletionSource<bool> completion = new TaskCompletionSource<bool>();

        ShowLoadingScreen(() => completion.TrySetResult(true));

        return completion.Task;
    }

    public void StartFade(Action onFinished)
    {
        if (fadeCoroutine != null)
            StopCoroutine(fadeCoroutine);

        fadeCoroutine = StartCoroutine(FadeOut(onFinished));
    }

    private IEnumerator FadeIn(Action onFinished)
    {
        float elapsed = 0f;
        float startAlpha = loadingScreen.alpha;

        while (elapsed < fadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            loadingScreen.alpha = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(elapsed / fadeInDuration));

            yield return null;
        }

        loadingScreen.alpha = 1f;
        fadeCoroutine = null;

        onFinished?.Invoke();
    }


    private IEnumerator FadeOut(Action onFinished)
    {
        float remainingTime = minimumDisplayDuration - (Time.unscaledTime - loadingStartTime);

        if (isLoading && remainingTime > 0f)
            yield return new WaitForSecondsRealtime(remainingTime);

        float elapsed = 0f;
        float startAlpha = loadingScreen.alpha;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.0333f);

            loadingScreen.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / fadeOutDuration));

            yield return null;
        }

        loadingScreen.alpha = 0f;
        loadingScreen.blocksRaycasts = false;
        loadingScreen.interactable = false;

        loadingLabel.SetActive(false);

        isLoading = false;
        fadeCoroutine = null;

        onFinished?.Invoke();
    }


    public void ShowGoMessage()
    {
        if (startMessageCoroutine != null)
            StopCoroutine(startMessageCoroutine);

        startMessageCoroutine = StartCoroutine(ShowGoCoroutine());
    }

    private IEnumerator ShowGoCoroutine()
    {
        startLabel.SetActive(true);

        yield return new WaitForSecondsRealtime(startDisplayDuration);

        startLabel.SetActive(false);
        startMessageCoroutine = null;
    }

    private void OnDestroy()
    {
        UnsubscribeFromNetworkSceneEvents();

        if (Instance == this)
            Instance = null;
    }
}
