using NUnit.Framework;
using System.Collections.Generic;
using System;
using UnityEngine;

[Serializable]
public class PendingLevelUp
{
    public int Level { get; }
    public List<PerkDefinition> Choices { get; }

    public PendingLevelUp(int level, List<PerkDefinition> choices)
    {
        Level = level;
        Choices = choices;
    }
}
