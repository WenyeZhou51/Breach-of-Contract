using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class PlayerRoster
{
    private readonly List<Unit> roster = new List<Unit>();

    public IReadOnlyList<Unit> Roster => roster;

    public void AddUnit(Unit unit)
    {
        roster.Add(unit);
    }
}
