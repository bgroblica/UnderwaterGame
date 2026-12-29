using UnityEngine;
using Unity.Services.Multiplayer;
using TMPro;
using System.Collections.Generic;

public class ShopUIManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private LobbyUIManager lobbyUIManager;

    [Header("Shop UI")]
    [SerializeField] private Transform contentParent;
    [SerializeField] private ShopItemEntryUI itemEntryPrefab;
    [SerializeField] private TMP_Text moneyText;

    [Header("Shop Tabs")]
    [SerializeField] private GameObject itemsPanel;
    [SerializeField] private GameObject upgradesPanel;

    private ISession currentSession;
    private readonly List<ShopItemEntryUI> entries = new();

    public bool CanPurchase => lobbyUIManager.CanPurchaseEquipment;

    private void OnEnable()
    {
        currentSession = SessionManager.CurrentSession;

        if (currentSession == null)
            return;

        currentSession.Changed += RefreshShop;

        ShowItems();
        GenerateShop();
        RefreshShop();
    }

    private void OnDisable()
    {
        if (currentSession != null)
            currentSession.Changed -= RefreshShop;
    }

    public void ShowItems()
    {
        itemsPanel.SetActive(true);
        upgradesPanel.SetActive(false);
    }

    public void ShowUpgrades()
    {
        itemsPanel.SetActive(false);
        upgradesPanel.SetActive(true);
    }

    private void GenerateShop()
    {
        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        entries.Clear();

        foreach (ItemData item in itemDatabase.Items)
        {
            if (item == null || item.ItemId <= 0 || item.IsFree)
                continue;

            ShopItemEntryUI entry = Instantiate(itemEntryPrefab, contentParent);
            entry.Setup(item, this);
            entries.Add(entry);
        }
    }

    public void RefreshShop()
    {
        moneyText.text = $"Gold: {LobbyBank.Balance}";

        foreach (ShopItemEntryUI entry in entries)
            entry.Refresh();
    }

    public async void BuyItem(ItemData item)
    {
        if (!CanPurchase)
            return;

        var purchaseTask = lobbyUIManager.PurchaseEquipmentAsync(item);

        RefreshShop();

        await purchaseTask;

        if (this != null && isActiveAndEnabled)
            RefreshShop();
    }
}