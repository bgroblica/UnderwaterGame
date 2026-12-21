using UnityEngine;
using Unity.Netcode;

public abstract class ItemAbility : NetworkBehaviour
{
    [SerializeField] private ItemData itemData;

    public ItemData Data => itemData;

    public abstract void Use();

    public virtual void OnEquip()
    {
    }

    public virtual void OnUnequip()
    {
    }
}