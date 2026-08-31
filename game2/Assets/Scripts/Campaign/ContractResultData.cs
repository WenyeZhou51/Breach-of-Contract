using System.Collections.Generic;

public class QuirkAwardData
{
    public RosterMemberData Member;
    public QuirkDefinition Quirk;

    public QuirkAwardData(RosterMemberData member, QuirkDefinition quirk)
    {
        Member = member;
        Quirk = quirk;
    }
}

/// <summary>
/// What the last contract paid out. Written by ContractResolutionManager in the
/// Run scene, read by the contract complete screen and by the town.
/// </summary>
public class ContractResultData
{
    public ContractDefinition Contract;
    public bool Victory;
    public int GoldEarned;

    public readonly List<QuirkAwardData> QuirksGained = new List<QuirkAwardData>();
    public readonly List<string> Casualties = new List<string>();
    public readonly List<ExperienceGainData> ExperienceGained = new List<ExperienceGainData>();
}

public class ExperienceGainData
{
    public string Name;
    public int XpGained;
    public int KillXp;
    public int MissionXp;
    public int LevelBefore;
    public int LevelAfter;
    public int Experience;
    public int XpTowardNext;
    public int XpRequiredNext;
}
