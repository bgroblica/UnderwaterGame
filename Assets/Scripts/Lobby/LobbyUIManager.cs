using UnityEngine;
using Unity.Services.Multiplayer;
using System.Collections.Generic;
using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class LobbyUIManager : MonoBehaviour
{
    [Header("Scene List")]
    [SerializeField] private string menuScene;
    [SerializeField] private string mapScene;

    [Header("Player List")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private LobbyPlayerEntryUI playerEntryPrefab;
    [SerializeField] private TMP_Text playerCountText;

    [Header("Player Panels")]
    [SerializeField] private GameObject hostPanel;
    [SerializeField] private GameObject playerPanel;

    [Header("Lobby Information")]
    [SerializeField] private TMP_Text lobbyNameText;

    [Header("Lobby Money")]
    [SerializeField] private TMP_Text lobbyMoneyAmountText;

    [Header("Lobby Buttons")]
    [SerializeField] private Button hostReadyButton;
    [SerializeField] private Button playerReadyButton;
    [SerializeField] private Button hostLeaveButton;

    [SerializeField] private Button playerLeaveButton;
    [SerializeField] private Button startGameButton;

    [Header("Starting Equipment")]
    [SerializeField] private ItemData[] startingItems;

    [SerializeField] private Image selectedItemIcon;
    [SerializeField] private TMP_Text selectedItemName;
    [SerializeField] private TMP_Text selectedItemDescription;
    [SerializeField] private TMP_Text selectedItemCounter;

    [SerializeField] private Button previousItemButton;
    [SerializeField] private Button nextItemButton;

    private readonly List<ItemData> selectableItems = new();

    private int selectedItemIndex = 0;

    private int SelectedItemId => selectableItems.Count > 0 && selectableItems[selectedItemIndex] != null ? selectableItems[selectedItemIndex].ItemId : 0;


    [Header("Ready Button Appearance")]
    [SerializeField] private Color readyButtonColor = new Color(0.75f, 0.25f, 0.25f);
    [SerializeField] private Color notReadyButtonColor = new Color(0.2f, 0.65f, 0.3f);
    
    [SerializeField] private float readyButtonFontSize = 40f;
    [SerializeField] private float readyNotButtonFontSize = 50f;

    private ISession currentSession;

    private bool isReady = false;
    private bool isUpdatingReady = false;
    private bool isStartingGame = false;

    private ItemData GetStartingItemData(int itemId)
    {
        if (itemId == 0)
            return null;

        foreach (ItemData item in startingItems)
        {
            if (item != null && item.ItemId == itemId)
                return item;
        }

        return null;
    }
    private void Start()
    {
        currentSession = SessionManager.CurrentSession;

        if (currentSession == null)
        {
            Debug.LogError("No active session found!");
            return;
        }

        bool isHost = currentSession.IsHost;

        hostPanel.SetActive(isHost);
        playerPanel.SetActive(!isHost);

        if (currentSession.CurrentPlayer.Properties.TryGetValue(
            "isReady", out var readyProperty))
        {
            bool.TryParse(readyProperty.Value, out isReady);
        }

        SetupStartingItems();

        UpdateReadyButtonText();

        currentSession.Changed += RefreshPlayerList;
        currentSession.Deleted += OnSessionDeleted;

        RefreshPlayerList();

        Debug.Log(isHost ? "Lobby initialized as HOST." : "Lobby initialized as PLAYER.");
    }

    private void OnDestroy()
    {
        if (currentSession != null)
        {
            currentSession.Changed -= RefreshPlayerList;
            currentSession.Deleted -= OnSessionDeleted;
        }
    }

    private bool AreAllPlayersReady()
    {
        if (currentSession == null)
            return false;

        var players = currentSession.Players;

        if (players.Count == 0)
            return false;

        foreach (var player in players)
        {
            if (!player.Properties.TryGetValue("isReady", out var readyProperty))
                return false;

            if (!bool.TryParse(readyProperty.Value, out bool playerReady))
                return false;

            if (!playerReady)
                return false;
        }

        return true;
    }

    private void SetupStartingItems()
    {
        selectableItems.Clear();

        selectableItems.Add(null);

        HashSet<int> registeredIds = new HashSet<int>();

        foreach (ItemData item in startingItems)
        {
            if (item == null || item.ItemId == 0)
                continue;

            if (!registeredIds.Add(item.ItemId))
                continue;

            selectableItems.Add(item);
        }

        int savedItemId = 0;

        if (currentSession.CurrentPlayer.Properties.TryGetValue(
            "startingItemId", out var itemProperty))
        {
            int.TryParse(itemProperty.Value, out savedItemId);
        }

        selectedItemIndex = 0;

        for (int i = 1; i < selectableItems.Count; i++)
        {
            if (selectableItems[i].ItemId == savedItemId)
            {
                selectedItemIndex = i;
                break;
            }
        }

        UpdateStartingItemUI();
    }


    public async void OnReadyClicked()
    {
        Debug.Log("READY BUTTON CLICKED!");

        if (currentSession == null || isUpdatingReady || isStartingGame)
        {
            return;
        }

        isUpdatingReady = true;

        bool newReadyState = !isReady;

        UpdateReadyButtonText();
        UpdateStartGameButton();

        Debug.Log("Saving new ready state: " + newReadyState);
    
        try
        {
            var properties = new Dictionary<string, PlayerProperty>
            {
                {
                    "isReady",
                    new PlayerProperty(visibility: Unity.Services.Multiplayer.VisibilityPropertyOptions.Member, value: newReadyState.ToString().ToLower())
                }
            };

            if (newReadyState)
            {
                properties["startingItemId"] = new PlayerProperty(visibility: VisibilityPropertyOptions.Member, value: SelectedItemId.ToString());
            }

            currentSession.CurrentPlayer.SetProperties(properties);

            await currentSession.SaveCurrentPlayerDataAsync();

            isReady = newReadyState;
    
            Debug.Log("Ready status successfully saved: " + isReady);
    
            RefreshPlayerList();
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to update ready status: " + e);
        }
        finally
        {
            isUpdatingReady = false;
    
            UpdateReadyButtonText();

            UpdateStartGameButton();

            Debug.Log("Ready button interactable: " + (currentSession.IsHost ? hostReadyButton.interactable : playerReadyButton.interactable));
        }
    }
    public async void OnLeaveClicked()
    {
        Debug.Log("Leaving lobby...");

        try
        {
            await SessionManager.LeaveCurrentSessionAsync();

            SceneManager.LoadScene(menuScene);
        }
        catch (Exception e)
        {
            Debug.LogError("Could not leave lobby: " + e.Message);
        }
    }

    private void RefreshPlayerList()
    {
        if (currentSession == null)
            return;

        UpdateLobbyMoneyUI();

        if (lobbyNameText != null)
        {
            lobbyNameText.text = currentSession.Name;
        }

        if (!isUpdatingReady)
        {
            if (currentSession.CurrentPlayer.Properties.TryGetValue(
                "isReady", out var readyProperty))
            {
                bool.TryParse(readyProperty.Value, out isReady);
            }

            UpdateReadyButtonText();
        }

        foreach (Transform child in contentParent)
        {
            Destroy(child.gameObject);
        }

        var players = currentSession.Players;

        playerCountText.text = players.Count + "/" + currentSession.MaxPlayers;

        foreach (var player in players)
        {
            string playerName = "Unknown Player";
            bool isHost = false;
            bool playerReady = false;

            if (player.Properties.TryGetValue("playerName", out var nameProperty))
            {
                playerName = nameProperty.Value ?? playerName;
            }

            if (player.Properties.TryGetValue("isHost", out var hostProperty))
            {
                bool.TryParse(hostProperty.Value, out isHost);
            }

            if (player.Properties.TryGetValue("isReady", out var readyProperty))
            {
                bool.TryParse(readyProperty.Value, out playerReady);
            }

            int playerStartingItemId = 0;

            if (player.Properties.TryGetValue(
                "startingItemId", out var itemProperty))
            {
                int.TryParse(itemProperty.Value, out playerStartingItemId);
            }

            ItemData startingItem = GetStartingItemData(playerStartingItemId);

            LobbyPlayerEntryUI entry = Instantiate(playerEntryPrefab, contentParent);

            entry.Setup(playerName, isHost, playerReady, startingItem);
        }

        Debug.Log("Lobby updated. Players: " + players.Count);
        UpdateStartGameButton();
    }
    private void OnSessionDeleted()
    {
        if (currentSession != null && currentSession.IsHost)
            return;
    
        Debug.LogWarning("Host closed the lobby!");
    
        SessionManager.ClearCurrentSession();
    
        SceneManager.LoadScene(menuScene);
    }


    public async void OnStartGameClicked()
    {
        if (currentSession == null || !currentSession.IsHost)
            return;

        if (isStartingGame || isUpdatingReady)
            return;

        if (!AreAllPlayersReady())
        {
            Debug.LogWarning("Not everyone is ready!");
            return;
        }

        isStartingGame = true;

        UpdateReadyButtonText();
        UpdateStartGameButton();

        Debug.Log("Everyone is ready! Starting Relay network...");

        try
        {
            await LobbyBank.SavePendingRewardAsync();

            var hostSession = currentSession.AsHost();

            hostSession.IsLocked = true;

            await hostSession.SavePropertiesAsync();

            Debug.Log("Session locked.");

            await hostSession.Network
                .StartRelayNetworkAsync(new RelayNetworkOptions());

            Debug.Log("Relay network started!");

            NetworkManager networkManager = NetworkManager.Singleton;
    
            if (networkManager == null ||!networkManager.IsListening || !networkManager.IsHost)
            {
                throw new Exception("Relay started, but NGO host is not running.");
            }
    
            Debug.Log("NGO host is running. Loading GameTesting...");
    
            var status = networkManager.SceneManager.LoadScene(mapScene, LoadSceneMode.Single);
    
            if (status != Unity.Netcode.SceneEventProgressStatus.Started)
            {
                throw new Exception(
                    "Failed to start network scene loading: " + status
                );
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Failed to start game: " + e);

            try
            {
                var hostSession = currentSession.AsHost();

                if (hostSession.Network.State != NetworkState.Stopped)
                {
                    await hostSession.Network.StopNetworkAsync();
                }

                hostSession.IsLocked = false;

                await hostSession.SavePropertiesAsync();

                Debug.Log("Session unlocked after failed match start.");
            }
            catch (Exception cleanupException)
            {
                Debug.LogError("Failed to clean up session: " + cleanupException);
            }
            finally
            {
                isStartingGame = false;

                UpdateReadyButtonText();
                UpdateStartGameButton();
            }
        }
    }


    public void SelectNextItem()
    {
        if (isReady || isUpdatingReady || isStartingGame)
            return;

        if (selectableItems.Count == 0)
            return;

        selectedItemIndex =
            (selectedItemIndex + 1) % selectableItems.Count;

        UpdateStartingItemUI();
    }
    public void SelectPreviousItem()
    {
        if (isReady || isUpdatingReady || isStartingGame)
            return;

        if (selectableItems.Count == 0)
            return;

        selectedItemIndex =
            (selectedItemIndex - 1 + selectableItems.Count)
            % selectableItems.Count;

        UpdateStartingItemUI();
    }



    private void UpdateStartingItemUI()
    {
        if (selectableItems.Count == 0)
            return;

        ItemData item = selectableItems[selectedItemIndex];

        if (item == null)
        {
            selectedItemName.text = "None";

            selectedItemDescription.text = "Start without any equipment.";

            selectedItemIcon.sprite = null;
            selectedItemIcon.enabled = false;
        }
        else
        {
            selectedItemName.text = item.ItemName;
            selectedItemDescription.text = item.Description;

            selectedItemIcon.sprite = item.Icon;
            selectedItemIcon.enabled = item.Icon != null;
        }

        selectedItemCounter.text =
            $"{selectedItemIndex + 1}/{selectableItems.Count}";

        UpdateStartingItemButtons();
    }
    private void UpdateReadyButtonText()
    {
        string buttonText = isReady ? "Not Ready" : "Ready";

        Color buttonColor = isReady ? readyButtonColor : notReadyButtonColor;

        UpdateButtonAppearance(hostReadyButton, buttonText, buttonColor);

        UpdateButtonAppearance(playerReadyButton, buttonText, buttonColor);

        UpdateStartingItemButtons();
    }
    private void UpdateButtonAppearance(Button button, string text, Color color)
    {
        if (button == null)
            return;

        TMP_Text buttonText = button.GetComponentInChildren<TMP_Text>();

        if (buttonText != null)
        {
            buttonText.text = text;

            buttonText.fontSize = text == "Ready" ? readyButtonFontSize : readyNotButtonFontSize;
        }

        Image buttonImage = button.GetComponent<Image>();

        if (buttonImage != null)
        {
            buttonImage.color = color;
        }

        button.interactable = !isUpdatingReady && !isStartingGame;
    }
    private void UpdateStartingItemButtons()
    {
        bool canChangeItem = !isReady && !isUpdatingReady && !isStartingGame && selectableItems.Count > 1;

        previousItemButton.interactable = canChangeItem;
        nextItemButton.interactable = canChangeItem;
    }
    private void UpdateStartGameButton()
    {
        if (startGameButton == null || currentSession == null)
            return;

        bool canStart = currentSession.IsHost && AreAllPlayersReady() && !isStartingGame && !isUpdatingReady;

        startGameButton.interactable = canStart;

        UpdateStartingItemButtons();
    }
    private void UpdateLobbyMoneyUI()
    {
        if (lobbyMoneyAmountText == null)
            return;

        lobbyMoneyAmountText.text = $"Gold: {LobbyBank.Balance}";
    }
}
