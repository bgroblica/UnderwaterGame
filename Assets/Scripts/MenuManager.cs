
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TMPro;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Header("Network Settings")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject lobbyPanel;

    private NetworkManager networkManager;

    private LobbyBrowser lobbyBrowser;

    private bool isJoinLobby = false;

    private void Awake()
    {
        lobbyBrowser = GetComponent<LobbyBrowser>();

        if (lobbyBrowser == null)
        {
            Debug.LogError("LobbyBrowser component not found!");
        }
    }
    private void Start()
    {
        networkManager = NetworkManager.Singleton;

    if (networkManager == null)
        {
            Debug.LogError("NetworkManager Singleton not found!");
        }
        else
        {
            Debug.Log("NetworkManager successfully found!");
        }
    }

    public void HostGame()
    {
        bool success = networkManager.StartHost();

        if (success)
        {
            Debug.Log("Host started successfully!");

            networkManager.SceneManager.LoadScene("LobbyTesting", LoadSceneMode.Single);
        }
        else
        {
            Debug.LogError("Failed to start Host.");
        }
    }

    public void JoinPanel()
    {
        if (isJoinLobby == true)
        {
            lobbyPanel.SetActive(false);
            mainPanel.SetActive(true);
        }
   
        if (isJoinLobby == false)
        {
            lobbyPanel.SetActive(true);
            mainPanel.SetActive(false);
            lobbyBrowser.RefreshSessions();
        }
   
        isJoinLobby = !isJoinLobby;
    }

    public void Disconnect()
    {
        if (networkManager != null && networkManager.IsListening)
        {
            networkManager.Shutdown();
        }
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
