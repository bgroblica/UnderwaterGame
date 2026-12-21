using UnityEngine;

[CreateAssetMenu(fileName = "NewItem", menuName = "Items/Item Data")]

public class ItemData : ScriptableObject
{
    [Header("Identification")]
    [SerializeField] private int itemId;
    [SerializeField] private string itemName;

    [TextArea]
    [SerializeField] private string description;

    [Header("Visuals")]
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject worldPrefab;
    [SerializeField] private Sprite equippedSprite;

    [Header("Usage")]
    [SerializeField] private bool isUsable = true;
    [SerializeField] private float useCooldown = 1f;

    public int ItemId => itemId;
    public string ItemName => itemName;
    public string Description => description;

    public Sprite Icon => icon;
    public GameObject WorldPrefab => worldPrefab;
    public Sprite EquippedSprite => equippedSprite;

    public bool IsUsable => isUsable;
    public float UseCooldown => useCooldown;
}