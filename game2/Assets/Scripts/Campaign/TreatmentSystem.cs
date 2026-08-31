using System;

/// <summary>
/// Cybercity treatment center: patch people up, and scrub the quirks they
/// picked up on the last job.
/// </summary>
public class TreatmentSystem
{
    private readonly CampaignRegistry campaignRegistry;
    private readonly CampaignSettingsDefinition settings;

    public event Action TreatmentApplied;

    public TreatmentSystem(CampaignRegistry campaignRegistry, CampaignSettingsDefinition settings)
    {
        this.campaignRegistry = campaignRegistry;
        this.settings = settings;
    }

    public int HealCost => settings != null ? settings.HealCost : 10;
    public int QuirkRemovalCost => settings != null ? settings.QuirkRemovalCost : 10;

    public bool CanHeal(RosterMemberData member)
    {
        return member != null &&
            member.IsAlive &&
            member.IsWounded &&
            campaignRegistry.Gold >= HealCost;
    }

    public bool TryHeal(RosterMemberData member)
    {
        if (!CanHeal(member))
        {
            return false;
        }

        campaignRegistry.AddGold(-HealCost);
        member.CurrentHealth = member.MaxHealth;
        Notify();
        return true;
    }

    public bool CanRemoveQuirk(RosterMemberData member, QuirkDefinition quirk)
    {
        return member != null &&
            quirk != null &&
            member.Quirks.Contains(quirk) &&
            campaignRegistry.Gold >= QuirkRemovalCost;
    }

    public bool TryRemoveQuirk(RosterMemberData member, QuirkDefinition quirk)
    {
        if (!CanRemoveQuirk(member, quirk))
        {
            return false;
        }

        campaignRegistry.AddGold(-QuirkRemovalCost);
        member.Quirks.Remove(quirk);

        // Dropping a quirk can lower max health, so the current value may now be over it.
        member.ClampHealth();
        Notify();
        return true;
    }

    private void Notify()
    {
        TreatmentApplied?.Invoke();
        campaignRegistry.NotifyRosterChanged();
    }
}
