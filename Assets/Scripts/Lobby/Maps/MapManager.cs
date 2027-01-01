using UnityEngine;
using Unity.Netcode;

public class MapManager : NetworkBehaviour
{
    [Header("Available Maps")]
    [SerializeField] private MapData[] availableMaps;

    private NetworkVariable<int> selectedMapId = new NetworkVariable<int>(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public MapData[] AvailableMaps => availableMaps;
    public int SelectedMapId => selectedMapId.Value;

    public MapData SelectedMap
    {
        get
        {
            foreach (MapData map in availableMaps)
            {
                if (map != null && map.MapId == selectedMapId.Value)
                    return map;
            }

            return null;
        }
    }

    public override void OnNetworkSpawn()
    {
        selectedMapId.OnValueChanged += OnSelectedMapChanged;
    }

    public override void OnNetworkDespawn()
    {
        selectedMapId.OnValueChanged -= OnSelectedMapChanged;
    }

    public void SelectMap(int mapId)
    {
        if (!IsSpawned || !IsServer)
            return;

        foreach (MapData map in availableMaps)
        {
            if (map != null && map.MapId == mapId)
            {
                selectedMapId.Value = mapId;
                return;
            }
        }
    }

    private void OnSelectedMapChanged(int previous, int current)
    {
        Debug.Log($"Selected map changed: {previous} -> {current}");

        // Refresh your map selection UI here.
    }
}