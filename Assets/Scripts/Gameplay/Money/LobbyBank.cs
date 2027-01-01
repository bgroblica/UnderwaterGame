using UnityEngine;
using Unity.Services.Multiplayer;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public static class LobbyBank
{
    public const string MoneyKey = "lobbyMoneyAmount";

    public const string UnlockedItemsKey = "unlockedItems";
    private static bool isPurchasing;
    public static bool IsPurchasing => isPurchasing;

    private static string pendingSessionId;
    private static int pendingBalance;

    public static int Balance
    {
        get
        {
            var session = SessionManager.CurrentSession;

            if (session == null)
                return 0;

            if (session.Properties.TryGetValue(MoneyKey, out var property))
            {
                if (int.TryParse(property.Value, out int amount))
                    return Mathf.Max(0, amount);
            }

            return 0;
        }
    }

    public static bool HasPendingReward
    {
        get
        {
            var session = SessionManager.CurrentSession;

            return session != null && pendingSessionId == session.Id;
        }
    }

    public static HashSet<int> GetUnlockedItems()
    {
        HashSet<int> unlockedItems = new();
        var session = SessionManager.CurrentSession;

        if (session == null)
            return unlockedItems;

        if (!session.Properties.TryGetValue(UnlockedItemsKey, out var property))
            return unlockedItems;

        if (string.IsNullOrWhiteSpace(property.Value))
            return unlockedItems;

        foreach (string value in property.Value.Split(','))
        {
            if (int.TryParse(value, out int id) && id > 0)
                unlockedItems.Add(id);
        }

        return unlockedItems;
    }

    public static bool IsItemUnlocked(ItemData item)
    {
        if (item == null || item.ItemId <= 0)
            return false;

        return item.IsFree || GetUnlockedItems().Contains(item.ItemId);
    }

    public static async Task<bool> TryPurchaseItemAsync(ItemData item)
    {
        var session = SessionManager.CurrentSession;

        if (session == null || !session.IsHost || isPurchasing)
            return false;

        if (session.Network.State != NetworkState.Stopped)
            return false;

        if (item == null || item.ItemId <= 0 || item.IsFree)
            return false;

        isPurchasing = true;

        try
        {
            await SavePendingRewardAsync();

            if (SessionManager.CurrentSession != session)
                return false;

            if (IsItemUnlocked(item))
                return false;

            if (Balance < item.Price)
            {
                Debug.LogWarning("Not enough gold!");
                return false;
            }

            int newBalance = Balance - item.Price;

            HashSet<int> unlockedItems = GetUnlockedItems();
            unlockedItems.Add(item.ItemId);

            var hostSession = session.AsHost();

            hostSession.SetProperties(new Dictionary<string, SessionProperty>
        {
            {
                MoneyKey, new SessionProperty(value: newBalance.ToString(), visibility: VisibilityPropertyOptions.Member)
            },
            {
                UnlockedItemsKey, new SessionProperty(value: string.Join(",", unlockedItems), visibility: VisibilityPropertyOptions.Member)
            }
        });

            await hostSession.SavePropertiesAsync();

            Debug.Log($"Unlocked {item.ItemName} for {item.Price} gold.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Purchase failed: {e}");

            try
            {
                await session.RefreshAsync();
            }
            catch (Exception refreshError)
            {
                Debug.LogError($"Session refresh failed: {refreshError}");
            }

            return false;
        }
        finally
        {
            isPurchasing = false;
        }
    }

    public static void QueueReward(int amount)
    {
        var session = SessionManager.CurrentSession;

        if (session == null || !session.IsHost)
            return;

        if (amount <= 0)
            return;

        if (HasPendingReward)
        {
            Debug.LogError("Previous lobby reward is still pending!");
            return;
        }

        pendingSessionId = session.Id;

        pendingBalance = (int)Math.Min((long)Balance + amount, int.MaxValue);

        Debug.Log($"Queued lobby reward: {amount} gold.");
    }

    public static async Task SavePendingRewardAsync()
    {
        var session = SessionManager.CurrentSession;

        if (session == null || !session.IsHost)
            return;

        if (!HasPendingReward)
            return;

        var hostSession = session.AsHost();

        hostSession.SetProperty(MoneyKey, new SessionProperty(value: pendingBalance.ToString(), visibility: VisibilityPropertyOptions.Member));

        await hostSession.SavePropertiesAsync();

        Debug.Log($"Lobby balance saved: {pendingBalance}");

        pendingSessionId = null;
        pendingBalance = 0;
    }
}