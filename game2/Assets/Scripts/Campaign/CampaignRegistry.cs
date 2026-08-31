using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stores the active campaign. Add / remove / query only — the price of a heal,
/// the terms of a loan and the odds of a quirk all live in the town systems.
/// </summary>
public class CampaignRegistry
{
    private CampaignData campaign;

    public event Action GoldChanged;
    public event Action RosterChanged;

    public bool HasCampaign => campaign != null;
    public CampaignData Campaign => campaign;

    public int Gold => campaign != null ? campaign.Gold : 0;
    public int Day => campaign != null ? campaign.Day : 0;

    public IReadOnlyList<RosterMemberData> Roster => campaign != null
        ? (IReadOnlyList<RosterMemberData>)campaign.Roster
        : Array.Empty<RosterMemberData>();

    public IReadOnlyList<LedgerEntryData> Ledger => campaign != null
        ? (IReadOnlyList<LedgerEntryData>)campaign.Ledger
        : Array.Empty<LedgerEntryData>();

    public IReadOnlyList<ItemDefinition> DailyShopStock => campaign != null
        ? (IReadOnlyList<ItemDefinition>)campaign.DailyShopStock
        : Array.Empty<ItemDefinition>();

    public int ShopOfferDay => campaign != null ? campaign.ShopOfferDay : 0;

    public ContractDefinition SelectedContract
    {
        get => campaign?.SelectedContract;
        set
        {
            if (campaign != null)
            {
                campaign.SelectedContract = value;
            }
        }
    }

    public ContractResultData LastResult
    {
        get => campaign?.LastResult;
        set
        {
            if (campaign != null)
            {
                campaign.LastResult = value;
            }
        }
    }

    public void SetCampaign(CampaignData data)
    {
        campaign = data;
        GoldChanged?.Invoke();
        RosterChanged?.Invoke();
    }

    public void Clear()
    {
        campaign = null;
    }

    public void AddGold(int amount)
    {
        if (campaign == null || amount == 0)
        {
            return;
        }

        campaign.Gold = Mathf.Max(0, campaign.Gold + amount);
        GoldChanged?.Invoke();
    }

    public void AddMember(RosterMemberData member)
    {
        if (campaign == null || member == null)
        {
            return;
        }

        campaign.Roster.Add(member);
        RosterChanged?.Invoke();
    }

    public void RemoveMember(RosterMemberData member)
    {
        if (campaign == null || member == null)
        {
            return;
        }

        if (campaign.Roster.Remove(member))
        {
            RosterChanged?.Invoke();
        }
    }

    public RosterMemberData FindMember(string id)
    {
        if (campaign == null || string.IsNullOrEmpty(id))
        {
            return null;
        }

        for (int i = 0; i < campaign.Roster.Count; i++)
        {
            if (campaign.Roster[i].Id == id)
            {
                return campaign.Roster[i];
            }
        }

        return null;
    }

    public void AddLedgerEntry(LedgerEntryData entry)
    {
        if (campaign == null || entry == null)
        {
            return;
        }

        campaign.Ledger.Add(entry);
    }

    public void RemoveLedgerEntry(LedgerEntryData entry)
    {
        campaign?.Ledger.Remove(entry);
    }

    public void AdvanceDay()
    {
        if (campaign != null)
        {
            campaign.Day++;
        }
    }

    public void SetDailyShopStock(int day, IReadOnlyList<ItemDefinition> items)
    {
        if (campaign == null)
        {
            return;
        }

        campaign.ShopOfferDay = day;
        campaign.DailyShopStock.Clear();
        if (items == null)
        {
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null)
            {
                campaign.DailyShopStock.Add(items[i]);
            }
        }
    }

    public void RecordContractCompleted()
    {
        if (campaign != null)
        {
            campaign.ContractsCompleted++;
        }
    }

    public void NotifyRosterChanged()
    {
        RosterChanged?.Invoke();
    }
}
