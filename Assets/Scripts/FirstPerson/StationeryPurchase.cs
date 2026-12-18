using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class StationeryPurchase : MonoBehaviour
{
    private const string ShopId = "Stage01/ConvenienceStore";

    [Serializable]
    private struct Product
    {
        public Image image;
        public ItemData item;
    }

    [SerializeField] private Product[] products = Array.Empty<Product>();

    private Button[] buttons;

    private void Awake()
    {
        buttons = new Button[products.Length];
        for (int i = 0; i < products.Length; i++)
        {
            var product = products[i];
            if (product.image == null || product.item == null)
                continue;

            var button = product.image.gameObject.AddComponent<Button>();
            button.targetGraphic = product.image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            product.image.raycastTarget = true;
            button.onClick.AddListener(() => Purchase(product.item));
            buttons[i] = button;
        }
    }

    private void OnEnable() => Refresh();

    private void Purchase(ItemData item)
    {
        if (Inventory.Instance.TryPurchaseOnce(ShopId, item))
            Refresh();
    }

    private void Refresh()
    {
        bool available = !Inventory.Instance.HasPurchased(ShopId);
        foreach (var button in buttons)
        {
            if (button != null)
                button.interactable = available;
        }
    }
}
