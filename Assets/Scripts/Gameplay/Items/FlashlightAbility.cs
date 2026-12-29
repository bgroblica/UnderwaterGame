using UnityEngine;
using Unity.Netcode;

public class FlashlightAbility : ItemAbility
{
    [Header("References")]
    [SerializeField] private VisibilitySource visibilitySource;

    private NetworkVariable<bool> isOn = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public bool IsOn => isOn.Value;

    public override void OnNetworkSpawn()
    {
        isOn.OnValueChanged += OnFlashlightChanged;

        UpdateVisibility(isOn.Value);
    }

    public override void OnNetworkDespawn()
    {
        isOn.OnValueChanged -= OnFlashlightChanged;

        UpdateVisibility(false);
    }
    public override bool SupportsItem(ItemData item)
    {
        return item is FlashlightData;
    }

    public override void Use()
    {
        if (!IsServer || !IsSpawned)
            return;

        isOn.Value = !isOn.Value;
    }

    public override void OnEquip()
    {
        if (!IsServer)
            return;

        isOn.Value = false;
    }

    public override void OnUnequip()
    {
        if (!IsServer)
            return;

        isOn.Value = false;
    }

    private void OnFlashlightChanged(bool previous, bool current)
    {
        UpdateVisibility(current);
    }

    private void UpdateVisibility(bool enabled)
    {
        if (visibilitySource == null)
            return;

        visibilitySource.enabled = enabled;
    }
}