using UnityEngine;

public static class PlayerProfile
{
    private const string PlayerNameKey = "PlayerName";

    public const int MaxPlayerNameLength = 20;
    public const int MaxLobbyNameLength = 30;

    public static string PlayerName => PlayerPrefs.GetString(PlayerNameKey, "").Trim();

    public static bool HasName => IsValidPlayerName(PlayerName);

    public static string DefaultLobbyName => $"{PlayerName}'s Lobby";

    public static bool IsValidPlayerName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        return name.Trim().Length <= MaxPlayerNameLength;
    }

    public static bool IsValidLobbyName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        return name.Trim().Length <= MaxLobbyNameLength;
    }

    public static bool TrySaveName(string name)
    {
        if (!IsValidPlayerName(name))
            return false;

        PlayerPrefs.SetString(PlayerNameKey, name.Trim());

        PlayerPrefs.Save();

        return true;
    }
}