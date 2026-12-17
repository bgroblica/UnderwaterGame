using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class SmallTreasure : NetworkBehaviour, IInteractable
{
    [Header("Treasure Settings")]
    [SerializeField, Min(1)] private int goldValue = 25;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 3f;

    [Header("Materials")]
    [SerializeField] private Material defaultMaterial;
    [SerializeField] private Material interactMaterial;

    private MeshRenderer mr;

    private bool collected = false;

    public int GoldValue => goldValue;

    public bool CanInteract
    {
        get
        {
            return IsSpawned && !collected && GameManager.Instance != null && GameManager.Instance.IsPlaying;
        }
    }

    public bool CanHighlight => CanInteract;

    private void Awake()
    {
        mr = GetComponent<MeshRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        collected = false;

        if (mr != null && defaultMaterial != null)
            mr.sharedMaterial = defaultMaterial;
    }

    public override void OnNetworkDespawn()
    {
        if (mr != null && defaultMaterial != null)
            mr.sharedMaterial = defaultMaterial;
    }



    public void Interact()
    {
        if (!IsClient || !CanInteract)
            return;

        RequestCollectRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestCollectRpc(
        RpcParams rpcParams = default)
    {
        if (!IsServer || !IsSpawned || collected)
            return;

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return;

        ulong senderId = rpcParams.Receive.SenderClientId;

        if (!NetworkManager.Singleton.ConnectedClients
            .TryGetValue(senderId, out NetworkClient client))
            return;

        if (client.PlayerObject == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            client.PlayerObject.transform.position
        );

        if (distance > interactionDistance)
            return;

        if (MoneyCount.Instance == null)
            return;

        if (!MoneyCount.Instance.TryCollectGold(goldValue))
            return;

        collected = true;

        Debug.Log(
            $"Player {senderId} collected {goldValue} gold."
        );

        NetworkObject.Despawn(true);
    }


    public void OnEnter()
    {
        if (CanHighlight &&
            mr != null &&
            interactMaterial != null)
        {
            mr.sharedMaterial = interactMaterial;
        }
    }

    public void OnExit()
    {
        if (mr != null && defaultMaterial != null)
        {
            mr.sharedMaterial = defaultMaterial;
        }
    }
}