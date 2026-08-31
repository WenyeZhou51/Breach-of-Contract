using UnityEngine;

/// <summary>
/// Assembles a fresh campaign: the starting squad, their starting gear and the
/// opening purse. The only place a CampaignData is built.
/// </summary>
public class CampaignGenerator
{
    private readonly CampaignContentLibrary content;
    private readonly RosterMemberFactory rosterMemberFactory;

    public CampaignGenerator(CampaignContentLibrary content, RosterMemberFactory rosterMemberFactory)
    {
        this.content = content;
        this.rosterMemberFactory = rosterMemberFactory;
    }

    public CampaignData GenerateCampaign()
    {
        CampaignData campaign = new CampaignData
        {
            Gold = content != null ? content.StartingGold : 0
        };

        if (content == null || content.StartingUnitDefinition == null)
        {
            Debug.LogError("CampaignContentLibrary is missing a starting unit definition.");
            return campaign;
        }

        int rosterSize = Mathf.Max(1, content.StartingRosterSize);

        for (int i = 0; i < rosterSize; i++)
        {
            RosterMemberData member = rosterMemberFactory.CreateMember(content.StartingUnitDefinition);
            GrantStartingItem(member, i);
            campaign.Roster.Add(member);
        }

        if (content.Contracts != null && content.Contracts.Contracts.Count > 0)
        {
            campaign.SelectedContract = content.Contracts.Contracts[0];
        }

        return campaign;
    }

    private void GrantStartingItem(RosterMemberData member, int rosterIndex)
    {
        if (content.StartingLoadout == null || rosterIndex >= content.StartingLoadout.Count)
        {
            return;
        }

        ItemDefinition item = content.StartingLoadout[rosterIndex];

        if (item is WeaponDefinition weapon && member.Weapon != weapon && (member.Weapon != null || member.HasFreeCapacity))
        {
            member.Weapon = weapon;
        }
        else if (item is EquipmentDefinition equipment && !member.HasEquipment(equipment) && member.HasFreeCapacity)
        {
            member.Equipment.Add(equipment);
        }
        else if (item is AugmentationDefinition augmentation &&
                 !member.HasAugmentation(augmentation) &&
                 member.HasFreeCapacity)
        {
            member.Augmentations.Add(augmentation);
        }
    }
}
