using UnityEngine;

/// <summary>
/// Campaign XP curve. Level 2 costs 10, then each next level is the previous
/// threshold times XpGrowth. Each level past 1 adds 1 HP and 1 move.
/// </summary>
public class ExperienceSystem
{
    private readonly CampaignSettingsDefinition settings;

    public ExperienceSystem(CampaignSettingsDefinition settings)
    {
        this.settings = settings;
    }

    public int XpPerKill => settings != null ? Mathf.Max(0, settings.XpPerKill) : 1;
    public int XpPerMission => settings != null ? Mathf.Max(0, settings.XpPerMission) : 2;

    public int GetLevel(int experience)
    {
        int level = 1;
        int remaining = Mathf.Max(0, experience);

        while (level < 99)
        {
            int required = GetXpRequiredToReach(level + 1);
            if (remaining < required)
            {
                return level;
            }

            remaining -= required;
            level++;
        }

        return level;
    }

    public int GetXpRequiredToReach(int targetLevel)
    {
        if (targetLevel <= 1)
        {
            return 0;
        }

        int required = settings != null ? Mathf.Max(1, settings.XpToReachLevel2) : 10;
        if (targetLevel == 2)
        {
            return required;
        }

        float growth = settings != null ? Mathf.Max(1f, settings.XpGrowth) : 1.4f;
        for (int level = 3; level <= targetLevel; level++)
        {
            required = Mathf.Max(1, Mathf.RoundToInt(required * growth));
        }

        return required;
    }

    public int GetXpTowardNextLevel(int experience)
    {
        int remaining = Mathf.Max(0, experience);
        int level = 1;

        while (level < 99)
        {
            int required = GetXpRequiredToReach(level + 1);
            if (remaining < required)
            {
                return remaining;
            }

            remaining -= required;
            level++;
        }

        return 0;
    }

    public ExperienceGainData Award(RosterMemberData member, int killCount)
    {
        int killXp = Mathf.Max(0, killCount) * XpPerKill;
        int missionXp = XpPerMission;
        int total = killXp + missionXp;

        int levelBefore = member.Level > 0 ? member.Level : GetLevel(member.Experience);
        int oldMax = member.MaxHealth;

        member.Experience = Mathf.Max(0, member.Experience + total);
        member.Level = GetLevel(member.Experience);

        int healthGain = member.MaxHealth - oldMax;
        if (healthGain > 0)
        {
            member.CurrentHealth += healthGain;
        }

        member.ClampHealth();

        if (member.Progression != null)
        {
            member.Progression.AddPoints(total);
        }

        return new ExperienceGainData
        {
            Name = member.Name,
            XpGained = total,
            KillXp = killXp,
            MissionXp = missionXp,
            LevelBefore = levelBefore,
            LevelAfter = member.Level,
            Experience = member.Experience,
            XpTowardNext = GetXpTowardNextLevel(member.Experience),
            XpRequiredNext = GetXpRequiredToReach(member.Level + 1)
        };
    }
}
