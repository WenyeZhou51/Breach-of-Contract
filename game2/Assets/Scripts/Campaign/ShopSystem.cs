using System;
using System.Collections.Generic;

/// <summary>
/// Cybercity shop. The authored ShopDefinition is the catalog; each campaign
/// day shows a seeded subset. Purchases go straight onto a chosen character.
/// </summary>
public class ShopSystem
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly RosterLoadoutSystem rosterLoadoutSystem;
    private readonly ShopDefinition shopDefinition;
    private readonly CampaignSettingsDefinition settings;

    public event Action StockChanged;

    public ShopSystem(
        CampaignRegistry campaignRegistry,
        RosterLoadoutSystem rosterLoadoutSystem,
        ShopDefinition shopDefinition,
        CampaignSettingsDefinition settings)
    {
        this.campaignRegistry = campaignRegistry;
        this.rosterLoadoutSystem = rosterLoadoutSystem;
        this.shopDefinition = shopDefinition;
        this.settings = settings;
    }

    public IReadOnlyList<ItemDefinition> Catalog => shopDefinition != null
        ? (IReadOnlyList<ItemDefinition>)shopDefinition.Stock
        : Array.Empty<ItemDefinition>();

    public IReadOnlyList<ItemDefinition> Stock
    {
        get
        {
            EnsureDailyStock();
            return campaignRegistry.DailyShopStock;
        }
    }

    public int DailyOfferCount => settings != null ? Math.Max(1, settings.DailyShopOffers) : 4;

    public int GetPrice(ItemDefinition item)
    {
        return item != null ? item.Price : 0;
    }

    public bool CanPurchase(ItemDefinition item, RosterMemberData member, out string reason)
    {
        reason = string.Empty;

        if (item == null || member == null)
        {
            reason = "No recipient";
            return false;
        }

        if (!member.IsAlive)
        {
            reason = "Unavailable";
            return false;
        }

        if (!IsInTodaysStock(item))
        {
            reason = "Not in today's stock";
            return false;
        }

        if (campaignRegistry.Gold < GetPrice(item))
        {
            reason = "Not enough gold";
            return false;
        }

        if (item is WeaponDefinition weapon)
        {
            if (member.Weapon == weapon)
            {
                reason = "Already equipped";
                return false;
            }

            if (member.Weapon == null && !member.HasFreeCapacity)
            {
                reason = "No capacity";
                return false;
            }

            return true;
        }

        if (item is EquipmentDefinition equipment)
        {
            if (member.HasEquipment(equipment))
            {
                reason = "Already carried";
                return false;
            }

            if (!member.HasFreeCapacity)
            {
                reason = "No capacity";
                return false;
            }

            return true;
        }

        if (item is AugmentationDefinition augmentation)
        {
            if (member.HasAugmentation(augmentation))
            {
                reason = "Already installed";
                return false;
            }

            if (!member.HasFreeCapacity)
            {
                reason = "No capacity";
                return false;
            }

            return true;
        }

        reason = "Not for sale";
        return false;
    }

    public bool TryPurchase(ItemDefinition item, RosterMemberData member)
    {
        if (!CanPurchase(item, member, out _))
        {
            return false;
        }

        bool delivered = item switch
        {
            WeaponDefinition weapon => rosterLoadoutSystem.GiveWeapon(member, weapon),
            EquipmentDefinition equipment => rosterLoadoutSystem.GiveEquipment(member, equipment),
            AugmentationDefinition augmentation => rosterLoadoutSystem.GiveAugmentation(member, augmentation),
            _ => false
        };

        if (!delivered)
        {
            return false;
        }

        campaignRegistry.AddGold(-GetPrice(item));
        StockChanged?.Invoke();
        return true;
    }

    public void EnsureDailyStock()
    {
        if (!campaignRegistry.HasCampaign)
        {
            return;
        }

        if (campaignRegistry.ShopOfferDay == campaignRegistry.Day)
        {
            return;
        }

        int seed = campaignRegistry.Day * 9973 + campaignRegistry.Campaign.ContractsCompleted * 131;
        Random rng = new Random(seed);

        List<ItemDefinition> offers = new List<ItemDefinition>();
        AddRolled(offers, CollectWeapons(), Math.Max(1, settings != null ? settings.DailyWeaponOffers : 1), rng);
        AddRolled(offers, CollectEquipmentAndAugments(), DailyOfferCount, rng);

        campaignRegistry.SetDailyShopStock(campaignRegistry.Day, offers);
        StockChanged?.Invoke();
    }

    private List<ItemDefinition> CollectWeapons()
    {
        List<ItemDefinition> pool = new List<ItemDefinition>();
        IReadOnlyList<WeaponDefinition> weapons = shopDefinition != null && shopDefinition.Weapons != null
            ? (IReadOnlyList<WeaponDefinition>)shopDefinition.Weapons
            : Array.Empty<WeaponDefinition>();
        for (int i = 0; i < weapons.Count; i++)
        {
            if (weapons[i] != null)
            {
                pool.Add(weapons[i]);
            }
        }

        return pool;
    }

    private List<ItemDefinition> CollectEquipmentAndAugments()
    {
        List<ItemDefinition> pool = new List<ItemDefinition>();
        IReadOnlyList<ItemDefinition> catalog = Catalog;
        for (int i = 0; i < catalog.Count; i++)
        {
            if (catalog[i] != null && catalog[i] is not WeaponDefinition)
            {
                pool.Add(catalog[i]);
            }
        }

        return pool;
    }

    private static void AddRolled(List<ItemDefinition> destination, List<ItemDefinition> pool, int take, Random rng)
    {
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            ItemDefinition swap = pool[i];
            pool[i] = pool[j];
            pool[j] = swap;
        }

        int count = Math.Min(Math.Max(0, take), pool.Count);
        for (int i = 0; i < count; i++)
        {
            destination.Add(pool[i]);
        }
    }

    private bool IsInTodaysStock(ItemDefinition item)
    {
        IReadOnlyList<ItemDefinition> stock = Stock;
        for (int i = 0; i < stock.Count; i++)
        {
            if (stock[i] == item)
            {
                return true;
            }
        }

        return false;
    }
}
