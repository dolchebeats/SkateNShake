using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopTemplate : MonoBehaviour
{
    public TMP_Text titleText, cost;
    public Button buyBtn;
    public Image image;
    public ShopItemSO shopItem;


    public void Refresh() {
        cost.text = $"{shopItem.cost} COINS";
        titleText.text = $"{shopItem.label}";
        image.sprite = shopItem.image ;
        buyBtn.interactable = SaveManager.saveData.coins >= shopItem.cost;

        // Compare by index, not by label, so two items with the same name can't be confused.
        int index = Array.IndexOf(ShopManager.Instance.shopItemsSO, shopItem);
        SaveData save = SaveManager.saveData;

        if (save.ownedItems.Contains(index)) {
            cost.text = "OWNED";
            buyBtn.interactable = true;
        }

        // The equipped graphic was missing here, so it showed "OWNED" and could be "bought" again.
        if (index == save.deck || index == save.trucks || index == save.wheels || index == save.graphic) {
            cost.text = "USING";
            buyBtn.interactable = false;
        }

    }
    public void BuyItem() {
        ShopManager.Instance.PurchaseItem(shopItem);
    }
}
