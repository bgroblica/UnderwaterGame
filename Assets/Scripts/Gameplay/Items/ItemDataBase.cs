using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "ItemDatabase", menuName = "Items/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [SerializeField] private ItemData[] items;

    public IReadOnlyList<ItemData> Items => items;

    public ItemData GetItem(int id)
    {
        if (id <= 0)
            return null;

        foreach (ItemData item in items)
        {
            if (item != null && item.ItemId == id)
                return item;
        }

        return null;
    }

    private void OnValidate()
    {
        if (items == null)
            return;

        HashSet<int> registeredIds = new();

        foreach (ItemData item in items)
        {
            if (item == null)
                continue;

            if (item.ItemId <= 0)
                Debug.LogError($"Invalid item ID: {item.ItemName}", this);
            else if (!registeredIds.Add(item.ItemId))
                Debug.LogError($"Duplicate item ID: {item.ItemId}", this);
        }
    }
}