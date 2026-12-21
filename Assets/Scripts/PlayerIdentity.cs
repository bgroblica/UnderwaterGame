using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using TMPro;

public class PlayerIdentity : NetworkBehaviour
{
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

        UpdateName();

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


    // NAME TAG POSITION /////////////////////////

    private void LateUpdate()
    {
        if (!IsSpawned || nameTag == null)
            return;

        nameTag.position = transform.position + nameOffset;

        nameTag.rotation = Quaternion.identity;
    }
}