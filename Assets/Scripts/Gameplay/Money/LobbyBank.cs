using UnityEngine;
using Unity.Services.Multiplayer;
using System;
using System.Threading.Tasks;

public static class LobbyBank
{
    public const string MoneyKey = "lobbyMoneyAmount";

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