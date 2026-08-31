using System.Collections.Generic;

/// <summary>
/// Everything the campaign carries between contracts. Owned by CampaignRegistry,
/// which is constructed once by PersistentBootstrapper and survives scene loads.
/// </summary>
public class CampaignData
{
    public int Gold;
    public int Day = 1;
    public int ContractsCompleted;

    public readonly List<RosterMemberData> Roster = new List<RosterMemberData>();
    public readonly List<LedgerEntryData> Ledger = new List<LedgerEntryData>();
    public readonly List<string> DeployedRosterIds = new List<string>();
    public readonly List<ItemDefinition> DailyShopStock = new List<ItemDefinition>();
    public int ShopOfferDay;

    public ContractDefinition SelectedContract;
    public ContractResultData LastResult;
}
