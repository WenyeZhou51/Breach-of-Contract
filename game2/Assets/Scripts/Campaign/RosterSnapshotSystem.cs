using System.Collections.Generic;

/// <summary>
/// Writes the state a squad came home in back onto the campaign roster: health
/// and what gear survived. Per-combat uses are not persisted.
/// </summary>
public class RosterSnapshotSystem
{
    private readonly CampaignRegistry campaignRegistry;

    public RosterSnapshotSystem(CampaignRegistry campaignRegistry)
    {
        this.campaignRegistry = campaignRegistry;
    }

    public List<string> Capture(IReadOnlyList<Unit> liveUnits)
    {
        List<string> casualties = new List<string>();
        List<RosterMemberData> lost = new List<RosterMemberData>();

        IReadOnlyList<string> deployedIds = campaignRegistry.HasCampaign
            ? campaignRegistry.Campaign.DeployedRosterIds
            : System.Array.Empty<string>();
        bool filterDeployed = deployedIds.Count > 0;

        foreach (RosterMemberData member in campaignRegistry.Roster)
        {
            if (filterDeployed && !IsDeployed(deployedIds, member.Id))
            {
                continue;
            }

            Unit unit = FindLivingUnit(liveUnits, member.Id);

            if (unit == null)
            {
                casualties.Add(member.Name);
                lost.Add(member);
                continue;
            }

            CaptureMember(member, unit);
        }

        foreach (RosterMemberData member in lost)
        {
            campaignRegistry.RemoveMember(member);
        }

        campaignRegistry.NotifyRosterChanged();
        return casualties;
    }

    private static void CaptureMember(RosterMemberData member, Unit unit)
    {
        member.CurrentHealth = unit.healthComponent.CurrentHealth;

        member.Equipment.Clear();
        foreach (Equipment equipment in unit.Loadout.Equipments)
        {
            if (equipment.Definition != null)
            {
                member.Equipment.Add(equipment.Definition);
            }
        }

        member.Augmentations.Clear();
        foreach (Augmentation augmentation in unit.Loadout.Augmentations)
        {
            if (augmentation.Definition != null)
            {
                member.Augmentations.Add(augmentation.Definition);
            }
        }

        member.ClampHealth();
    }

    private static bool IsDeployed(IReadOnlyList<string> deployedIds, string rosterId)
    {
        for (int i = 0; i < deployedIds.Count; i++)
        {
            if (deployedIds[i] == rosterId)
            {
                return true;
            }
        }

        return false;
    }

    private static Unit FindLivingUnit(IReadOnlyList<Unit> liveUnits, string rosterId)
    {
        if (liveUnits == null || string.IsNullOrEmpty(rosterId))
        {
            return null;
        }

        for (int i = 0; i < liveUnits.Count; i++)
        {
            Unit unit = liveUnits[i];
            if (unit != null && unit.RosterId == rosterId && unit.healthComponent.CurrentHealth > 0)
            {
                return unit;
            }
        }

        return null;
    }
}
