using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class UnitProgressionData
{
    // add unit class
    public int ProgressionPoints { get; private set; }
    public List<PerkDefinition> OwnedPerks { get; private set; } = new List<PerkDefinition>();
    public List<PendingLevelUp> PendingLevelUps { get; private set; } = new List<PendingLevelUp>();

    public void AddPoints(int amount)
    {
        ProgressionPoints += amount;
    }

    public void AddPerk(PerkDefinition perkDefinition)
    {
        OwnedPerks.Add(perkDefinition);
    }

    public void AddPendingLevelUp(PendingLevelUp pendingLevelUp)
    {
        PendingLevelUps.Add(pendingLevelUp);
    }
}
