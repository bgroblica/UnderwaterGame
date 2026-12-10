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

    [Header("Available Items")]
    [SerializeField] private ItemData[] availableItems;

    [Header("Item Abilities")]
    [SerializeField] private ItemAbility[] itemAbilities;

    [Header("Input")]
    [SerializeField] private InputActionReference useItemActionReference;

    [Header("Dropping")]
    [SerializeField] private float dropDistance = 1.5f;

    private NetworkVariable<int> equippedItemId = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private NetworkVariable<bool> isDraggingHeavy = new NetworkVariable<bool>( false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private float nextUseTime;

    public bool HasItem => equippedItemId.Value != 0;

    public bool IsDraggingHeavy => isDraggingHeavy.Value;

    public ItemData CurrentItem =>
        GetItemData(equippedItemId.Value);

    public bool CanUseItem => IsSpawned && HasItem && !IsDraggingHeavy && CurrentItem != null && CurrentItem.IsUsable && GameManager.Instance != null && GameManager.Instance.IsPlaying;

    public override void OnNetworkSpawn()
    {
        equippedItemId.OnValueChanged += OnEquipmentChanged;
        isDraggingHeavy.OnValueChanged += OnDraggingChanged;

        UpdateEquippedVisual();

        if (IsOwner && useItemActionReference != null)
        {
            useItemActionReference.action.Enable();
        }

        RefreshEquipmentUI();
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