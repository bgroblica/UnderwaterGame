using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Multiplayer;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;

public class SessionManager : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string lobbySceneName;
    [SerializeField] private string[] gameSceneNames;
    public static SessionManager Instance { get; private set; }

    public static ISession CurrentSession { get; private set; }

    private bool isCreatingSession = false;
    private bool isStoppingMatchNetwork = false;
    private bool isReturningToLobby = false;

    private float nextReturnAttempt = 0f;

    public const string SelectedMapKey = "selectedMapId";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private bool IsGameScene(string sceneName)
    {
        if (gameSceneNames == null)
            return false;

        foreach (string gameSceneName in gameSceneNames)
        {
            if (!string.IsNullOrWhiteSpace(gameSceneName) && sceneName == gameSceneName)
                return true;
        }

        return false;
    }

    private void Update()
    {
        if (!IsGameScene(SceneManager.GetActiveScene().name))
        {
            isReturningToLobby = false;
            return;
        }

        if (CurrentSession == null || isReturningToLobby || isStoppingMatchNetwork)
            return;

        if (CurrentSession.Network.State != NetworkState.Stopped)
            return;

        NetworkManager networkManager = NetworkManager.Singleton;

        if (networkManager != null && (networkManager.IsListening || networkManager.ShutdownInProgress))
            return;

        if (Time.realtimeSinceStartup < nextReturnAttempt)
            return;

        isReturningToLobby = true;

        ReturnToLobby();
    }



    public async Task<bool> CreateSessionAsync(string lobbyName)
    {
        if (isCreatingSession || CurrentSession != null)
            return false;

        if (!PlayerProfile.HasName)
        {
            Debug.LogWarning("Choose a player name first!");
            return false;
        }

        if (!PlayerProfile.IsValidLobbyName(lobbyName))
        {
            Debug.LogWarning("Invalid lobby name!");
            return false;
        }

        if (UnityServicesInitializer.Instance == null || !UnityServicesInitializer.Instance.IsInitialized)
        {
            Debug.LogError("Unity Services are not initialized!");
            return false;
        }

        isCreatingSession = true;

        try
        {
            await LoadingScreenManager.Instance.ShowLoadingScreenAsync();

            SessionOptions options = new SessionOptions
            {
                Name = lobbyName.Trim(),
                MaxPlayers = 4,
                IsPrivate = false,

                PlayerProperties = BuildLocalPlayerProperties(true),

                SessionProperties = new Dictionary<string, SessionProperty>
                {
                    {
                        LobbyBank.MoneyKey, new SessionProperty(value: "0", visibility: VisibilityPropertyOptions.Member)
                    },
                    {
                        SelectedMapKey, new SessionProperty(value: "0", visibility: VisibilityPropertyOptions.Member)
                    },
                    {
                        LobbyBank.UnlockedItemsKey, new SessionProperty(value: "", visibility: VisibilityPropertyOptions.Member)
                    }
                },
            };

            SetCurrentSession(await MultiplayerService.Instance.CreateSessionAsync(options));


            Debug.Log("Session created successfully!");
            Debug.Log("Session ID: " + CurrentSession.Id);
            Debug.Log("Session name: " + CurrentSession.Name);
            Debug.Log("Player name: " + PlayerProfile.PlayerName);

            SceneTransitionManager.Instance.LoadSceneWhileLoading(lobbySceneName);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to create session: " + e);

            if (LoadingScreenManager.Instance != null)
                LoadingScreenManager.Instance.StartFade(null);

            return false;
        }
        finally
        {
            isCreatingSession = false;
        }
    }
    public static Dictionary<string, PlayerProperty>BuildLocalPlayerProperties(bool isHost)
    {
        if (!PlayerProfile.HasName)
        {
            throw new InvalidOperationException(
                "Player must choose a valid name first."
            );
        }

        return new Dictionary<string, PlayerProperty>
        {
        {
            "playerName",
            new PlayerProperty(visibility: VisibilityPropertyOptions.Member, value: PlayerProfile.PlayerName)
        },
        {
           "startingItemId",
           new PlayerProperty(visibility: VisibilityPropertyOptions.Member, value: "0")
        },
        {
            "isReady",
            new PlayerProperty( visibility: VisibilityPropertyOptions.Member, value: "false")
        },
        {
            "isHost",
            new PlayerProperty(visibility: VisibilityPropertyOptions.Member, value: isHost.ToString())
        }
        };
    }
    public static void SetCurrentSession(ISession session)
    {
        CurrentSession = session;
    }

    private async void ReturnToLobby()
    {
        var session = CurrentSession;

        if (session == null)
        {
            isReturningToLobby = false;
            return;
        }

        try
        {
            session.CurrentPlayer.SetProperty("isReady", new PlayerProperty(visibility: VisibilityPropertyOptions.Member, value: "false"));

            await session.SaveCurrentPlayerDataAsync();

            await session.RefreshAsync();

            Debug.Log("Local ready state reset.");
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to reset player data: " + e);

            nextReturnAttempt = Time.realtimeSinceStartup + 3f;
            isReturningToLobby = false;

            return;
        }

        if (CurrentSession != session)
            return;

        Debug.Log("Returning to existing lobby.");

        Time.timeScale = 1f;

        SceneTransitionManager.Instance.LoadScene(lobbySceneName);
    }
    public static async Task LeaveCurrentSessionAsync()
    {
        if (CurrentSession == null)
        {
            Debug.LogWarning("No active session to leave.");
            return;
        }

        ISession session = CurrentSession;

        try
        {
            if (session.IsHost)
            {
                Debug.Log("Host is deleting the session...");

                await session.AsHost().DeleteAsync();

                Debug.Log("Session successfully deleted!");
            }
            else
            {
                Debug.Log("Player is leaving the session...");

                await session.LeaveAsync();

                Debug.Log("Successfully left the session!");
            }

            SetCurrentSession(null);
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to leave session: " + e);
            throw;
        }
    }

    public async void StopMatchNetwork()
    {
        if (isStoppingMatchNetwork)
            return;

        if (CurrentSession == null || !CurrentSession.IsHost)
            return;

        isStoppingMatchNetwork = true;

        try
        {
            var hostSession = CurrentSession.AsHost();

            try
            {
                await LobbyBank.SavePendingRewardAsync();

                Debug.Log($"Current lobby gold: {LobbyBank.Balance}");
            }
            catch (Exception e)
            {
                Debug.LogError("Failed to save lobby gold: " + e);
            }


            Debug.Log("Stopping match network...");

            await hostSession.Network.StopNetworkAsync();

            Debug.Log("Match network stopped.");


            hostSession.IsLocked = false;

            await hostSession.SavePropertiesAsync();

            Debug.Log("Session unlocked.");
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to stop match network: " + e);
        }
        finally
        {
            isStoppingMatchNetwork = false;
        }
    }
    public static void ClearCurrentSession()
    {
        SetCurrentSession(null);
    }
}
