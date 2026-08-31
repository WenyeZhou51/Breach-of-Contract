using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Survivors pick up quirks. Rolled once per character when a contract is won.
/// </summary>
public class QuirkRollSystem
{
    private readonly QuirkLibrary quirkLibrary;
    private readonly CampaignSettingsDefinition settings;

    public QuirkRollSystem(QuirkLibrary quirkLibrary, CampaignSettingsDefinition settings)
    {
        this.quirkLibrary = quirkLibrary;
        this.settings = settings;
    }

    public float QuirkChance => settings != null ? settings.QuirkChance : 0.2f;

    public QuirkDefinition TryRollQuirk(RosterMemberData member)
    {
        if (member == null || !member.IsAlive || quirkLibrary == null)
        {
            return null;
        }

        if (Random.value > QuirkChance)
        {
            return null;
        }

        List<QuirkDefinition> candidates = new List<QuirkDefinition>();

        foreach (QuirkDefinition quirk in quirkLibrary.Quirks)
        {
            if (quirk != null && !member.Quirks.Contains(quirk))
            {
                candidates.Add(quirk);
            }
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        QuirkDefinition rolled = candidates[Random.Range(0, candidates.Count)];
        member.Quirks.Add(rolled);
        member.ClampHealth();
        return rolled;
    }
}
