/// <summary>
/// Hires a new Operator onto the campaign roster.
/// </summary>
public class JobMarketSystem
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly CampaignSettingsDefinition settings;
    private readonly CampaignContentLibrary content;
    private readonly RosterMemberFactory rosterMemberFactory;

    public JobMarketSystem(
        CampaignRegistry campaignRegistry,
        CampaignSettingsDefinition settings,
        CampaignContentLibrary content,
        RosterMemberFactory rosterMemberFactory)
    {
        this.campaignRegistry = campaignRegistry;
        this.settings = settings;
        this.content = content;
        this.rosterMemberFactory = rosterMemberFactory;
    }

    public int HireCost => settings != null ? settings.HireCost : 70;

    public string HireClassName => content != null && content.StartingUnitDefinition != null
        ? content.StartingUnitDefinition.ClassName
        : "Operator";

    public bool CanHire(out string reason)
    {
        reason = string.Empty;

        if (!campaignRegistry.HasCampaign || rosterMemberFactory == null ||
            content == null || content.StartingUnitDefinition == null)
        {
            reason = "Unavailable";
            return false;
        }

        if (campaignRegistry.Gold < HireCost)
        {
            reason = "Not enough gold";
            return false;
        }

        return true;
    }

    public bool TryHire()
    {
        if (!CanHire(out _))
        {
            return false;
        }

        RosterMemberData member = rosterMemberFactory.CreateMember(content.StartingUnitDefinition);
        campaignRegistry.AddGold(-HireCost);
        campaignRegistry.AddMember(member);
        return true;
    }
}
