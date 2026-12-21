using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(NetworkRigidbody2D))]
public class WorldItem : NetworkBehaviour, IInteractable
{
    [Header("Item")]
    [SerializeField] private ItemData itemData;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 3f;

    [SerializeField, Min(0f)]
    private float serverDistanceTolerance = 0.5f;

    [Header("Materials")]
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material interactMaterial;

    private MeshRenderer mr;

    public ItemData Data => itemData;

    public bool CanInteract
    {
        get
        {
            if (!IsSpawned || !IsClient)
                return false;

            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
                return false;

            PlayerEquipment equipment = GetLocalEquipment();

            if (equipment == null || equipment.HasItem || equipment.IsDraggingHeavy)
                return false;

            float distance = Vector2.Distance(transform.position, equipment.transform.position);

            return distance <= interactionDistance;
        }
    }

    public bool CanHighlight => CanInteract;

    public override void OnNetworkSpawn()
    {
        mr = GetComponentInChildren<MeshRenderer>();

        OnExit();
    }

    private PlayerEquipment GetLocalEquipment()
    {
        if (NetworkManager.Singleton == null)
            return null;

        NetworkObject player = NetworkManager.Singleton.LocalClient?.PlayerObject;

        if (player == null)
            return null;

        return player.GetComponent<PlayerEquipment>();
    }

    public void Interact()
    {
        Debug.Log($"WorldItem.Interact called. CanInteract: {CanInteract}");

        if (!CanInteract)
            return;

        RequestPickupRpc();
    }

    [Rpc(SendTo.Server,
        InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestPickupRpc(RpcParams rpcParams = default)
    {
        Debug.Log("Server received item pickup request");
        if (!IsSpawned || itemData == null)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        ulong senderId = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.ConnectedClients.TryGetValue(senderId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;

        float distance = Vector2.Distance(transform.position, client.PlayerObject.transform.position);

        float allowedDistance = interactionDistance + serverDistanceTolerance;

        if (distance > allowedDistance)
        {
            Debug.LogWarning($"Pickup rejected: Player {senderId} " + $"is too far away. " + $"Distance: {distance:F2}, " + $"Allowed: {allowedDistance:F2}");

            return;
        }

        PlayerEquipment equipment = client.PlayerObject.GetComponent<PlayerEquipment>();

        if (equipment == null)
            return;

        if (!equipment.TryEquipItem(itemData))
        {
            Debug.LogWarning("Server rejected equipment pickup");
            return;
        }

        Debug.Log($"Successfully picked up {itemData.ItemName}");

        NetworkObject.Despawn(true);
    }

    public void OnEnter()
    {
        if (CanHighlight &&
            mr != null &&
            interactMaterial != null)
        {
            mr.material = interactMaterial;
        }
    }

    public void OnExit()
    {
        if (mr != null && defaultMaterial != null)
            mr.material = defaultMaterial;
    }
}