using UnityEngine;
using Unity.Netcode;

public abstract class ItemAbility : NetworkBehaviour
{
    public abstract bool SupportsItem(ItemData item);

    public abstract void Use();

    public virtual void Configure(ItemData item) { }

    public virtual void OnEquip() { }

    public virtual void OnUnequip() { }
}