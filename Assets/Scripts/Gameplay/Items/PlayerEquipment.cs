using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using static ItemData;

public class PlayerEquipment : NetworkBehaviour
{
    [Header("References")]
    [Header("Player Visuals")]
    [SerializeField] private SpriteRenderer playerSpriteRenderer;
    [SerializeField] private Sprite defaultSprite;
    public bool HasSubmittedStartingItem => hasSubmittedStartingItem;

    [Header("Available Items")]
    [SerializeField] private ItemData[] availableItems;

    [Header("Item Abilities")]
    [SerializeField] private ItemAbility[] itemAbilities;

    [Header("Allowed Starting Equipment")]
    [SerializeField] private ItemData[] startingItems;

    private int startingItemId;
    private bool hasSubmittedStartingItem;
    private bool startingItemApplied;


    [Header("Input")]
    [SerializeField] private InputActionReference useItemActionReference;

    [Header("Dropping")]
    [SerializeField] private float dropDistance = 1.5f;

    private NetworkVariable<int> equippedItemId = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> isDraggingHeavy = new NetworkVariable<bool>( false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float nextUseTime;

    public bool HasItem => equippedItemId.Value != 0;

    public bool IsDraggingHeavy => isDraggingHeavy.Value;

    public ItemData CurrentItem => GetItemData(equippedItemId.Value);

    public bool CanUseItem => IsSpawned && HasItem && !IsDraggingHeavy && CurrentItem != null && CurrentItem.IsUsable && GameManager.Instance != null && GameManager.Instance.IsPlaying;

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            startingItemId = 0;
            hasSubmittedStartingItem = false;
            startingItemApplied = false;
        }

        equippedItemId.OnValueChanged += OnEquipmentChanged;
        isDraggingHeavy.OnValueChanged += OnDraggingChanged;

        UpdateEquippedVisual();

        if (IsOwner && useItemActionReference != null)
        {
            useItemActionReference.action.Enable();
        }

        RefreshEquipmentUI();

        if (IsOwner)
        {
            SubmitStartingItem();
        }
    }

    public override void OnNetworkDespawn()
    {
        equippedItemId.OnValueChanged -= OnEquipmentChanged;
        isDraggingHeavy.OnValueChanged -= OnDraggingChanged;

        if (IsOwner)
        {
            if (useItemActionReference != null)
                useItemActionReference.action.Disable();

            if (MobileControls.Instance != null)
                MobileControls.Instance.HideUseItemButton();
        }

        if (playerSpriteRenderer != null)
            playerSpriteRenderer.sprite = defaultSprite;
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (useItemActionReference == null)
            return;

        if (useItemActionReference.action.WasPressedThisFrame())
        {
            UseItem();
        }
    }

    private ItemData GetItemData(int id)
    {
        if (id == 0)
            return null;

        foreach (ItemData item in availableItems)
        {
            if (item != null && item.ItemId == id)
                return item;
        }

        return null;
    }

    private void SubmitStartingItem()
    {
        int itemId = 0;

        var session = SessionManager.CurrentSession;

        if (session != null && session.CurrentPlayer.Properties.TryGetValue("startingItemId", out var itemProperty))
        {
            int.TryParse(itemProperty.Value, out itemId);
        }

        SubmitStartingItemRpc(itemId);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void SubmitStartingItemRpc(int itemId)
    {
        if (!IsSpawned || hasSubmittedStartingItem)
            return;

        hasSubmittedStartingItem = true;

        if (itemId == 0)
            return;

        foreach (ItemData item in startingItems)
        {
            if (item == null || item.ItemId != itemId)
                continue;

            if (GetItemData(itemId) != item)
                continue;

            startingItemId = itemId;

            Debug.Log($"Starting item registered for player " + $"{OwnerClientId}: {item.ItemName}");

            return;
        }

        Debug.LogWarning(
            $"Invalid starting item requested: {itemId}"
        );
    }

    public void ApplyStartingItem()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (startingItemApplied || !hasSubmittedStartingItem)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;

        startingItemApplied = true;

        if (startingItemId == 0)
            return;

        ItemData item = GetItemData(startingItemId);

        if (item == null)
            return;

        if (TryEquipItem(item))
        {
            Debug.Log($"Player {OwnerClientId} started " + $"with {item.ItemName}");
        }
        else
        {
            Debug.LogWarning($"Failed to equip starting item " + $"for player {OwnerClientId}");
        }
    }

    public bool TryEquipItem(ItemData item)
    {
        if (!IsServer || !IsSpawned)
            return false;

        if (GameManager.Instance == null ||
            !GameManager.Instance.IsPlaying)
            return false;

        if (item == null)
        {
            Debug.LogWarning("Pickup rejected: Item is null.");
            return false;
        }

        if (HasItem)
        {
            Debug.LogWarning("Pickup rejected: Player already has an item.");
            return false;
        }

        if (IsDraggingHeavy)
        {
            Debug.LogWarning("Pickup rejected: Player is dragging a heavy object.");
            return false;
        }

        if (item.ItemId == 0)
        {
            Debug.LogWarning("Pickup rejected: Invalid item ID.");
            return false;
        }

        if (GetItemData(item.ItemId) != item)
        {
            Debug.LogWarning($"Pickup rejected: {item.ItemName} " + $"is not correctly registered in availableItems.");
            return false;
        }

        equippedItemId.Value = item.ItemId;

        return true;
    }

    private void OnEquipmentChanged(int previous, int current)
    {
        if (IsServer)
        {
            ItemAbility previousAbility = GetItemAbility(GetItemData(previous));

            ItemAbility currentAbility = GetItemAbility(GetItemData(current));

            previousAbility?.OnUnequip();
            currentAbility?.OnEquip();
        }

        UpdateEquippedVisual();
        RefreshEquipmentUI();
    }

    private void RefreshEquipmentUI()
    {
        if (!IsOwner)
            return;

        if (MobileControls.Instance != null)
        {
            MobileControls.Instance.UpdateUseItemButton();
        }
    }

    private void UpdateEquippedVisual()
    {
        if (playerSpriteRenderer == null)
            return;

        ItemData item = CurrentItem;

        if (item != null && item.EquippedSprite != null)
        {
            playerSpriteRenderer.sprite = item.EquippedSprite;
        }
        else
        {
            playerSpriteRenderer.sprite = defaultSprite;
        }
    }

    public void DropItem()
    {
        if (!IsSpawned || !IsOwner || !HasItem)
            return;

        RequestDropRpc();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestDropRpc()
    {
        TryDropItem();
    }

    public bool TryDropItem()
    {
        if (!IsServer || !IsSpawned || !HasItem)
            return false;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return false;

        ItemData item = CurrentItem;

        if (item == null || item.WorldPrefab == null)
            return false;

        Vector3 dropPosition = transform.position + transform.right * dropDistance;

        GameObject droppedItem = Instantiate(item.WorldPrefab, dropPosition, Quaternion.identity);

        NetworkObject networkObject =
            droppedItem.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Destroy(droppedItem);

            Debug.LogError("Item prefab has no NetworkObject!");

            return false;
        }

        networkObject.Spawn();

        equippedItemId.Value = 0;

        return true;
    }

    public bool TryBeginHeavyDrag()
    {
        if (!IsServer || !IsSpawned || IsDraggingHeavy)
            return false;

        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return false;

        if (HasItem && !TryDropItem())
            return false;

        isDraggingHeavy.Value = true;

        return true;
    }

    public void EndHeavyDrag()
    {
        if (!IsServer || !IsSpawned)
            return;

        isDraggingHeavy.Value = false;
    }

    private void OnDraggingChanged(bool previous, bool current)
    {
        RefreshEquipmentUI();
    }

    public void UseItem()
    {
        if (!IsOwner || !CanUseItem)
            return;

        RequestUseItemRpc();
    }
    private ItemAbility GetItemAbility(ItemData item)
    {
        if (item == null)
            return null;

        foreach (ItemAbility ability in itemAbilities)
        {
            if (ability != null && ability.Data == item)
                return ability;
        }

        return null;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void RequestUseItemRpc()
    {
        if (!CanUseItem)
            return;

        if (Time.time < nextUseTime)
            return;

        ItemData item = CurrentItem;

        ItemAbility ability = GetItemAbility(item);

        if (ability == null)
            return;

        ability.Use();

        nextUseTime = Time.time + item.UseCooldown;
    }
}