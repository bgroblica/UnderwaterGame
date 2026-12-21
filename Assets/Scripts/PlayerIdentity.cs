using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using TMPro;

public class PlayerIdentity : NetworkBehaviour
{
    [Header("Player Visuals")]
    [SerializeField] private MeshRenderer playerMeshRenderer;
    [SerializeField] private Material[] playerMaterials;

    [Header("Player Name")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private Transform nameTag;
    [SerializeField]
    private Vector3 nameOffset = new Vector3(0f, 0.8f, 0f);

    private NetworkVariable<FixedString128Bytes> playerName = new NetworkVariable<FixedString128Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<int> colorIndex = new NetworkVariable<int>( -1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public string PlayerName => playerName.Value.ToString();

    public int ColorIndex => colorIndex.Value;

    public override void OnNetworkSpawn()
    {
        playerName.OnValueChanged += OnNameChanged;
        colorIndex.OnValueChanged += OnColorChanged;

        UpdateName();
        UpdateVisual();

        if (IsOwner && IsClient && PlayerProfile.HasName)
        {
            SubmitPlayerNameRpc(
                new FixedString128Bytes(PlayerProfile.PlayerName)
            );
        }
    }

    public override void OnNetworkDespawn()
    {
        playerName.OnValueChanged -= OnNameChanged;
        colorIndex.OnValueChanged -= OnColorChanged;
    }

    // PLAYER NAME ///////////////////////////////

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SubmitPlayerNameRpc(FixedString128Bytes name)
    {
        string requestedName = name.ToString().Trim();

        if (!PlayerProfile.IsValidPlayerName(requestedName))
            return;

        playerName.Value = new FixedString128Bytes(requestedName);
    }

    private void OnNameChanged(FixedString128Bytes previous, FixedString128Bytes current)
    {
        UpdateName();
    }

    private void UpdateName()
    {
        if (playerNameText == null)
            return;

        playerNameText.richText = false;
        playerNameText.text = PlayerName;
    }

    // PLAYER VISUALS ////////////////////////////

    public void AssignColor(int index)
    {
        if (!IsServer || !IsSpawned)
            return;

        if (index < 0 ||
            index >= playerMaterials.Length)
        {
            Debug.LogError("Invalid player color index!");
            return;
        }

        colorIndex.Value = index;
    }

    private void OnColorChanged(int previous, int current)
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (playerMeshRenderer == null)
            return;

        int index = colorIndex.Value;

        if (index < 0 || index >= playerMaterials.Length)
            return;

        Material material = playerMaterials[index];

        if (material == null)
            return;

        playerMeshRenderer.sharedMaterial = material;
    }

    // NAME TAG POSITION /////////////////////////

    private void LateUpdate()
    {
        if (!IsSpawned || nameTag == null)
            return;

        nameTag.position = transform.position + nameOffset;

        nameTag.rotation = Quaternion.identity;
    }
}