using System.Collections.Generic;

/// <summary>
/// Who walks onto the next job. Up to MaxDeployedUnits living members;
/// the first eligible names are selected until the player changes it.
/// </summary>
public class ContractPrepSystem
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly CampaignSettingsDefinition settings;

    public ContractPrepSystem(CampaignRegistry campaignRegistry, CampaignSettingsDefinition settings)
    {
        this.campaignRegistry = campaignRegistry;
        this.settings = settings;
    }

    public int MaxDeployed => settings != null ? settings.MaxDeployedUnits : 4;

    public IReadOnlyList<string> DeployedIds => campaignRegistry.HasCampaign
        ? campaignRegistry.Campaign.DeployedRosterIds
        : System.Array.Empty<string>();

    public int DeployedCount
    {
        get
        {
            int count = 0;
            IReadOnlyList<string> ids = DeployedIds;
            for (int i = 0; i < ids.Count; i++)
            {
                RosterMemberData member = campaignRegistry.FindMember(ids[i]);
                if (member != null && member.IsAlive)
                {
                    count++;
                }
            }

            return count;
        }
    }

    public bool IsDeployed(RosterMemberData member)
    {
        return member != null && ContainsId(member.Id);
    }

    public void EnsureDefaultSelection()
    {
        if (!campaignRegistry.HasCampaign)
        {
            return;
        }

        PruneMissing();
        if (DeployedCount > 0)
        {
            return;
        }

        List<string> ids = campaignRegistry.Campaign.DeployedRosterIds;
        ids.Clear();

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (!member.IsAlive)
            {
                continue;
            }

            ids.Add(member.Id);
            if (ids.Count >= MaxDeployed)
            {
                break;
            }
        }
    }

    public bool CanToggle(RosterMemberData member)
    {
        if (member == null || !member.IsAlive)
        {
            return false;
        }

        if (IsDeployed(member))
        {
            return DeployedCount > 1;
        }

        return DeployedCount < MaxDeployed;
    }

    public bool Toggle(RosterMemberData member)
    {
        if (!CanToggle(member))
        {
            return false;
        }

        List<string> ids = campaignRegistry.Campaign.DeployedRosterIds;
        if (IsDeployed(member))
        {
            ids.Remove(member.Id);
            return true;
        }

        ids.Add(member.Id);
        return true;
    }

    public bool CanConfirm()
    {
        return DeployedCount > 0;
    }

    public List<RosterMemberData> GetDeployedMembers()
    {
        List<RosterMemberData> deployed = new List<RosterMemberData>();
        IReadOnlyList<string> ids = DeployedIds;
        for (int i = 0; i < ids.Count; i++)
        {
            RosterMemberData member = campaignRegistry.FindMember(ids[i]);
            if (member != null && member.IsAlive)
            {
                deployed.Add(member);
            }
        }

        return deployed;
    }

    private void PruneMissing()
    {
        if (!campaignRegistry.HasCampaign)
        {
            return;
        }

        List<string> ids = campaignRegistry.Campaign.DeployedRosterIds;
        for (int i = ids.Count - 1; i >= 0; i--)
        {
            RosterMemberData member = campaignRegistry.FindMember(ids[i]);
            if (member == null || !member.IsAlive)
            {
                ids.RemoveAt(i);
            }
        }
    }

    private bool ContainsId(string id)
    {
        IReadOnlyList<string> ids = DeployedIds;
        for (int i = 0; i < ids.Count; i++)
        {
            if (ids[i] == id)
            {
                return true;
            }
        }

        return false;
    }
}
