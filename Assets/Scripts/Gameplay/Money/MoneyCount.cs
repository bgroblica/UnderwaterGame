using TMPro;
using UnityEngine;
using Unity.Netcode;

public class MoneyCount : NetworkBehaviour
{
    public static MoneyCount Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI amountText;
    [SerializeField] private GameObject moneyPanel;

    [Header("Match Rewards")]
    [SerializeField, Range(0f, 1f)]
    private float victoryRewardMultiplier = 1f;

    [SerializeField, Range(0f, 1f)]
    private float defeatRewardMultiplier = 0f;

    private NetworkVariable<int> moneyAmount = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private bool rewardsFinalized;

    public int CurrentMoney => moneyAmount.Value;

    private void Awake()
    {
        moneyPanel.SetActive(false);
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;

        rewardsFinalized = false;

        if (IsServer)
            moneyAmount.Value = 0;

        moneyAmount.OnValueChanged += OnMoneyChanged;

        SetMoneyPanelVisible(GameManager.Instance != null && GameManager.Instance.IsPlaying);

        UpdateMoneyUI();
    }

    public override void OnNetworkDespawn()
    {
        moneyAmount.OnValueChanged -= OnMoneyChanged;

        moneyPanel.SetActive(false);

        if (Instance == this)
            Instance = null;
    }

    public bool TryCollectGold(int amount)
    {
        if (!IsServer || !IsSpawned)
            return false;

        if (amount <= 0 || rewardsFinalized)
            return false;

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return false;

        if (amount > int.MaxValue - moneyAmount.Value)
            return false;

        moneyAmount.Value += amount;

        Debug.Log($"Collected {amount} gold. " + $"Total: {moneyAmount.Value}");

        return true;
    }

    public void GetMoney(int amount)
    {
        TryCollectGold(amount);
    }

    public void FinalizeRewards(bool victory)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (rewardsFinalized)
            return;

        rewardsFinalized = true;

        float multiplier = victory ? victoryRewardMultiplier : defeatRewardMultiplier;

        int reward = Mathf.FloorToInt(moneyAmount.Value * multiplier);

        LobbyBank.QueueReward(reward);

        Debug.Log($"Final lobby reward: {reward}");
    }

    private void OnMoneyChanged(int previous, int current)
    {
        UpdateMoneyUI();
    }

    private void UpdateMoneyUI()
    {
        amountText.text = $"{moneyAmount.Value}";
    }

    public void SetMoneyPanelVisible(bool visible)
    {
        moneyPanel.SetActive(visible);
    }
}