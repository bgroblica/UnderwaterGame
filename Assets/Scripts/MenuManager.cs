using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject lobbyPanel;
    [SerializeField] private GameObject chooseNamePanel;
    [SerializeField] private GameObject createLobbyPanel;

    [Header("Main Menu")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private TMP_Text playerNameDisplay;
    [SerializeField] private GameObject nameRequiredText;

    [Header("Choose Name")]
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button saveNameButton;

    [Header("Create Lobby")]
    [SerializeField] private TMP_InputField lobbyNameInput;
    [SerializeField] private Button createLobbyButton;
    [SerializeField] private TMP_Text createLobbyStatusText;

    private LobbyBrowser lobbyBrowser;

    private bool isCreatingLobby = false;

    private void Awake()
    {
        lobbyBrowser = GetComponent<LobbyBrowser>();

        if (lobbyBrowser == null)
        {
            Debug.LogError("LobbyBrowser component not found!");
        }

        playerNameInput.characterLimit = PlayerProfile.MaxPlayerNameLength;

        lobbyNameInput.characterLimit = PlayerProfile.MaxLobbyNameLength;
    }

    private void Start()
    {
        OpenMainPanel();
    }

    private void OnEnable()
    {
        playerNameInput.onValueChanged.AddListener(OnInputChanged);
        lobbyNameInput.onValueChanged.AddListener(OnInputChanged);
    }

    private void OnDisable()
    {
        playerNameInput.onValueChanged.RemoveListener(OnInputChanged);
        lobbyNameInput.onValueChanged.RemoveListener(OnInputChanged);
    }

    // PANEL NAVIGATION //////////////////////////

    private void ShowPanel(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        lobbyPanel.SetActive(panel == lobbyPanel);
        chooseNamePanel.SetActive(panel == chooseNamePanel);
        createLobbyPanel.SetActive(panel == createLobbyPanel);
    }

    public void OpenMainPanel()
    {
        if (isCreatingLobby)
            return;

        if (lobbyBrowser != null && lobbyBrowser.IsJoining)
            return;

        ShowPanel(mainPanel);

        RefreshMainMenu();
    }

    private void RefreshMainMenu()
    {
        bool hasName = PlayerProfile.HasName;

        playerNameDisplay.text = hasName
            ? $"Player: {PlayerProfile.PlayerName}"
            : "No name selected";

        hostButton.interactable = hasName;
        joinButton.interactable = hasName;

        nameRequiredText.SetActive(!hasName);
    }

    // PLAYER NAME ///////////////////////////////

    public void OpenChooseNamePanel()
    {
        if (isCreatingLobby)
            return;

        playerNameInput.text = PlayerProfile.PlayerName;

        ShowPanel(chooseNamePanel);

        RefreshInputButtons();
    }

    public void SavePlayerName()
    {
        if (!PlayerProfile.TrySaveName(playerNameInput.text))
            return;

        Debug.Log("Player name saved: " + PlayerProfile.PlayerName);

        OpenMainPanel();
    }

    // CREATE LOBBY //////////////////////////////

    public void OpenCreateLobbyPanel()
    {
        if (!PlayerProfile.HasName || isCreatingLobby)
            return;

        lobbyNameInput.text = PlayerProfile.DefaultLobbyName;

        createLobbyStatusText.text = "";

        ShowPanel(createLobbyPanel);

        RefreshInputButtons();
    }

    public async void CreateLobby()
    {
        if (isCreatingLobby || !PlayerProfile.HasName)
            return;

        string lobbyName = lobbyNameInput.text.Trim();

        if (!PlayerProfile.IsValidLobbyName(lobbyName))
            return;

        if (SessionManager.Instance == null)
        {
            createLobbyStatusText.text = "Session manager not found.";
            return;
        }

        isCreatingLobby = true;

        lobbyNameInput.interactable = false;

        createLobbyStatusText.text = "Creating lobby...";

        RefreshInputButtons();

        bool success = await SessionManager.Instance.CreateSessionAsync(lobbyName);

        if (this == null)
            return;

        isCreatingLobby = false;

        lobbyNameInput.interactable = true;

        if (!success)
        {
            createLobbyStatusText.text = "Failed to create lobby.";

            RefreshInputButtons();
        }
    }

    // JOIN LOBBY ////////////////////////////////

    public void OpenJoinPanel()
    {
        if (!PlayerProfile.HasName || isCreatingLobby)
            return;

        if (lobbyBrowser == null)
            return;

        ShowPanel(lobbyPanel);

        lobbyBrowser.RefreshSessions();
    }

    // INPUT VALIDATION //////////////////////////

    private void OnInputChanged(string value)
    {
        RefreshInputButtons();
    }

    public void RefreshInputButtons()
    {
        saveNameButton.interactable = PlayerProfile.IsValidPlayerName(playerNameInput.text);

        createLobbyButton.interactable = !isCreatingLobby && PlayerProfile.HasName && PlayerProfile.IsValidLobbyName(lobbyNameInput.text);
    }

    // QUIT GAME /////////////////////////////////

    public void QuitGame()
    {
        Application.Quit();
    }
}