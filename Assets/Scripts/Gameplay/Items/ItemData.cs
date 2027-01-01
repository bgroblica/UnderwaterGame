using UnityEngine;

public abstract class ItemData : ScriptableObject
{
    [Header("Identification")]
    [SerializeField] private int itemId;
    [SerializeField] private string itemName;

    [TextArea]
    [SerializeField] private string description;

    [Header("Visuals")]
    [SerializeField] private Sprite icon;
    [SerializeField] private GameObject worldPrefab;
    [SerializeField, Min(0)] private int animationId;

    [Header("Usage")]
    [SerializeField] private bool isUsable = true;
    [SerializeField] private float useCooldown = 1f;

    [Header("Mobile Controls")]
    [SerializeField] private Sprite useButtonSprite;
    [SerializeField] private Sprite useButtonPressedSprite;

    [Header("Shop")]
    [SerializeField, Min(0)] private int price = 0;

    public int ItemId => itemId;
    public string ItemName => itemName;
    public string Description => description;
    public int Price => price;
    public bool IsFree => price == 0;

    public Sprite Icon => icon;
    public GameObject WorldPrefab => worldPrefab;
    public int AnimationId => animationId;

    public Sprite UseButtonSprite => useButtonSprite;
    public Sprite UseButtonPressedSprite => useButtonPressedSprite;

    public bool IsUsable => isUsable;
    public float UseCooldown => useCooldown;
}