using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class PerkSystem
{
    private readonly PerkLibrary perkLibrary;

    public PerkSystem(PerkLibrary perkLibrary)
    {
        this.perkLibrary = perkLibrary;
    }

    public List<PerkDefinition> GenerateChoices(UnitProgressionData data, int level)
    {
        return new List<PerkDefinition>
        {
            //perkLibrary.perks[0],
            //perkLibrary.perks[1],
            //perkLibrary.perks[2]
        };

        // seeded base on unit level, unit id?, run seed
    }
}
