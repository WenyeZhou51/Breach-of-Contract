using TMPro;
using UnityEngine;

public class ShopPanelView : TownPanelView
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly ShopSystem shopSystem;

    private RectTransform stockList;
    private RectTransform recipientList;
    private TMP_Text recipientHeading;
    private ItemDefinition selectedItem;

    public ShopPanelView(CampaignRegistry campaignRegistry, ShopSystem shopSystem)
    {
        this.campaignRegistry = campaignRegistry;
        this.shopSystem = shopSystem;
    }

    public override string Title => "Shop";
    public override string NavLabel => "SHOP";

    protected override void BuildContent(RectTransform content)
    {
        RectTransform stockColumn = TownUiFactory.CreateRect(content, "Stock");
        stockColumn.anchorMin = Vector2.zero;
        stockColumn.anchorMax = new Vector2(0.46f, 1f);
        stockColumn.offsetMin = Vector2.zero;
        stockColumn.offsetMax = new Vector2(-10f, 0f);

        stockList = TownUiFactory.CreateRect(stockColumn, "StockList");
        TownUiFactory.Stretch(stockList, 0f, 0f, 0f, 0f);
        TownUiFactory.AsList(stockList, 10f);

        RectTransform recipientColumn = TownUiFactory.CreatePanel(
            content, "Recipients", TownUiFactory.PanelRaised).rectTransform;
        recipientColumn.anchorMin = new Vector2(0.46f, 0f);
        recipientColumn.anchorMax = Vector2.one;
        recipientColumn.offsetMin = new Vector2(10f, 0f);
        recipientColumn.offsetMax = Vector2.zero;

        recipientHeading = TownUiFactory.CreateLabel(
            recipientColumn, "Heading", string.Empty, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
        recipientHeading.characterSpacing = 3f;
        recipientHeading.rectTransform.anchorMin = new Vector2(0f, 1f);
        recipientHeading.rectTransform.anchorMax = new Vector2(1f, 1f);
        recipientHeading.rectTransform.pivot = new Vector2(0.5f, 1f);
        recipientHeading.rectTransform.offsetMin = new Vector2(20f, -50f);
        recipientHeading.rectTransform.offsetMax = new Vector2(-20f, -18f);

        recipientList = TownUiFactory.CreateRect(recipientColumn, "RecipientList");
        recipientList.anchorMin = Vector2.zero;
        recipientList.anchorMax = Vector2.one;
        recipientList.offsetMin = new Vector2(20f, 18f);
        recipientList.offsetMax = new Vector2(-20f, -60f);
        TownUiFactory.AsList(recipientList, 10f);
    }

    public override void Refresh()
    {
        Subtitle.text = $"Today's {shopSystem.DailyOfferCount} offers plus a weapon · restocks after the next contract.";

        if (selectedItem == null || !StockContains(selectedItem))
        {
            selectedItem = shopSystem.Stock.Count > 0 ? shopSystem.Stock[0] : null;
        }

        BuildStock();
        BuildRecipients();
    }

    private bool StockContains(ItemDefinition item)
    {
        for (int i = 0; i < shopSystem.Stock.Count; i++)
        {
            if (shopSystem.Stock[i] == item)
            {
                return true;
            }
        }

        return false;
    }

    private void BuildStock()
    {
        ClearChildren(stockList);

        foreach (ItemDefinition item in shopSystem.Stock)
        {
            ItemDefinition captured = item;
            RectTransform row = TownUiFactory.CreateListRow(stockList, 64f, TownUiFactory.Panel);

            TownButton button = TownUiFactory.CreateButton(
                row,
                string.Empty,
                new Vector2(0f, 64f),
                () =>
                {
                    selectedItem = captured;
                    Refresh();
                });
            TownUiFactory.Stretch(button.Rect, 0f, 0f, 0f, 0f);
            button.Label.gameObject.SetActive(false);
            button.SetSelected(captured == selectedItem);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", captured.ItemName, 21f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
            TownUiFactory.PlaceLeft(name.rectTransform, 18f, 240f, 26f);
            name.rectTransform.anchoredPosition = new Vector2(18f, 11f);
            name.raycastTarget = false;

            TMP_Text kind = TownUiFactory.CreateLabel(
                row, "Kind", DescribeItem(captured), 16f, TownUiFactory.TextMuted, TextAlignmentOptions.Left);
            TownUiFactory.PlaceLeft(kind.rectTransform, 18f, 320f, 22f);
            kind.rectTransform.anchoredPosition = new Vector2(18f, -13f);
            kind.raycastTarget = false;

            TMP_Text price = TownUiFactory.CreateLabel(
                row, "Price", $"{shopSystem.GetPrice(captured)}g", 22f, TownUiFactory.Gold, TextAlignmentOptions.Right, true);
            TownUiFactory.PlaceRight(price.rectTransform, 18f, 110f, 28f);
            price.raycastTarget = false;
        }
    }

    private void BuildRecipients()
    {
        ClearChildren(recipientList);

        recipientHeading.text = selectedItem != null
            ? $"DELIVER {selectedItem.ItemName.ToUpperInvariant()} TO"
            : "NOTHING IN STOCK";

        if (selectedItem == null)
        {
            return;
        }

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            RosterMemberData captured = member;
            RectTransform row = TownUiFactory.CreateListRow(recipientList, 60f, TownUiFactory.Panel);

            TMP_Text name = TownUiFactory.CreateLabel(
                row, "Name", captured.Name, 20f, TownUiFactory.TextPrimary, TextAlignmentOptions.Left, true);
            TownUiFactory.PlaceLeft(name.rectTransform, 16f, 240f, 26f);

            bool canBuy = shopSystem.CanPurchase(selectedItem, captured, out string reason);

            TMP_Text detail = TownUiFactory.CreateLabel(
                row,
                "Detail",
                canBuy ? $"Gear {captured.UsedCapacity}/{captured.Capacity}" : reason,
                16f,
                canBuy ? TownUiFactory.TextMuted : TownUiFactory.Danger,
                TextAlignmentOptions.Right);
            TownUiFactory.PlaceRight(detail.rectTransform, 172f, 200f, 24f);

            TownButton buy = TownUiFactory.CreateButton(
                row,
                "BUY",
                new Vector2(140f, 44f),
                () =>
                {
                    shopSystem.TryPurchase(selectedItem, captured);
                    Refresh();
                },
                18f);
            TownUiFactory.PlaceRight(buy.Rect, 14f, 140f, 44f);
            buy.SetInteractable(canBuy);
        }
    }

    private static string DescribeItem(ItemDefinition item)
    {
        if (item is WeaponDefinition weapon)
        {
            string damage = weapon.baseDamage.Min == weapon.baseDamage.Max
                ? weapon.baseDamage.Min.ToString()
                : $"{weapon.baseDamage.Min}-{weapon.baseDamage.Max}";
            return $"Weapon  ·  {damage} dmg  ·  range {weapon.maxRange}";
        }

        if (item is EquipmentDefinition equipment)
        {
            if (equipment.UsesPerCombat > 0)
            {
                string uses = equipment.UsesPerCombat == 1 ? "1 use" : $"{equipment.UsesPerCombat} uses";
                return $"Equipment  ·  {uses} per combat";
            }

            return "Equipment  ·  unlimited uses";
        }

        if (item is AugmentationDefinition)
        {
            return "Augmentation  ·  permanent";
        }

        return "Item";
    }
}
