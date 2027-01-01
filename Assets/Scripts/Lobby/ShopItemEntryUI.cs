using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopItemEntryUI : MonoBehaviour
{
    [SerializeField] private Image itemIcon;
    [SerializeField] private TMP_Text itemName;
    [SerializeField] private TMP_Text itemDescription;
    [SerializeField] private TMP_Text itemPrice;
    [SerializeField] private Button buyButton;
    [SerializeField] private TMP_Text buttonText;

    private ItemData item;
    private ShopUIManager shop;

    public void Setup(ItemData data, ShopUIManager manager)
    {
        item = data;
        shop = manager;

        itemIcon.sprite = item.Icon;
        itemName.text = item.ItemName;
        itemDescription.text = item.Description;
        itemPrice.text = item.Price.ToString();

        buyButton.onClick.RemoveListener(OnBuyClicked);
        buyButton.onClick.AddListener(OnBuyClicked);

        Refresh();
    }

    public void Refresh()
    {
        bool unlocked = LobbyBank.IsItemUnlocked(item);
        bool canAfford = LobbyBank.Balance >= item.Price;

        buyButton.interactable = !unlocked && canAfford && shop.CanPurchase;

        if (unlocked)
            buttonText.text = "Unlocked";
        else if (!canAfford)
            buttonText.text = "Not Enough";
        else
            buttonText.text = "Buy";
    }

    private void OnBuyClicked()
    {
        shop.BuyItem(item);
    }
}