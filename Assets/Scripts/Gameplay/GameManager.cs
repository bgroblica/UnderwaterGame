using UnityEngine;
using Unity.Netcode;
using System.Collections;

public enum MatchState
{
    Waiting,
    Playing,
    Victory,
    Defeat
}

public class GameManager : NetworkBehaviour
{
    [Header("Match Result UI")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject defeatPanel;

    [Header("Match End Settings")]
    [SerializeField, Min(0f)]
    private float returnToLobbyDelay = 3f;

    public static GameManager Instance { get; private set; }

    private NetworkVariable<MatchState> matchState = new NetworkVariable<MatchState>(MatchState.Waiting, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public MatchState State => matchState.Value;

    public bool IsPlaying => matchState.Value == MatchState.Playing;

    private void Awake()
    {
        victoryPanel.SetActive(false);
        defeatPanel.SetActive(false);
    }
    public override void OnNetworkSpawn()
    {
        Instance = this;

        matchState.OnValueChanged += OnMatchStateChanged;

        UpdateMatchUI(matchState.Value);
    }

    public override void OnNetworkDespawn()
    {
        matchState.OnValueChanged -= OnMatchStateChanged;

        if (Instance == this)
            Instance = null;
    }

    public void StartMatch()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (matchState.Value != MatchState.Waiting)
            return;

        matchState.Value = MatchState.Playing;
    }

    public void WinMatch()
    {
        EndMatch(MatchState.Victory);
    }

    public void LoseMatch()
    {
        EndMatch(MatchState.Defeat);
    }
    private void EndMatch(MatchState result)
    {
        if (!IsSpawned || !IsServer || !IsPlaying)
            return;

        matchState.Value = result;

        Timer.Instance?.StopTimer();

        if (MoneyCount.Instance != null)
        {
            MoneyCount.Instance.FinalizeRewards(result == MatchState.Victory);
        }
        else
        {
            Debug.LogError("MoneyCount instance not found!");
        }

        foreach (var client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            PlayerMovement movement = client.PlayerObject.GetComponent<PlayerMovement>();

            if (movement != null)
                movement.DisableMovement();
        }

        StartCoroutine(ReturnToLobbyRoutine());
    }

    private IEnumerator ReturnToLobbyRoutine()
    {
        yield return new WaitForSecondsRealtime(returnToLobbyDelay);

        if (!IsServer)
            yield break;

        if (SessionManager.Instance == null)
        {
            Debug.LogError("SessionManager not found!");
            yield break;
        }

        SessionManager.Instance.StopMatchNetwork();
    }

    private void OnMatchStateChanged(MatchState previous, MatchState current)
    {
        Debug.Log($"Match state: {previous} -> {current}");

        UpdateMatchUI(current);

        UpdatePlayerAnimations(current);

        if (MobileControls.Instance != null)
        {
            MobileControls.Instance.UpdateUseItemButton();
        }
    }

    private void UpdateMatchUI(MatchState state)
    {
        victoryPanel.SetActive(state == MatchState.Victory);
        defeatPanel.SetActive(state == MatchState.Defeat);

        if (MoneyCount.Instance != null)
        {
            MoneyCount.Instance.SetMoneyPanelVisible(
                state == MatchState.Playing
            );
        }
    }

    private void UpdatePlayerAnimations(MatchState state)
    {
        bool drowning = state == MatchState.Defeat;

        foreach (NetworkObject playerObject in NetworkManager.SpawnManager.SpawnedObjectsList)
        {
            if (!playerObject.IsPlayerObject)
                continue;

            PlayerMovement movement = playerObject.GetComponent<PlayerMovement>();

            if (movement != null)
            {
                movement.SetDrowning(drowning);
            }
        }
    }
}