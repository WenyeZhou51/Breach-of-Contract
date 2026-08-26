using System.Collections.Generic;
using UnityEngine;

public class UnitRegistry
{
    private readonly Dictionary<Team, List<Unit>> unitDict = new Dictionary<Team, List<Unit>>();

    public UnitRegistry()
    {
        foreach (Team team in System.Enum.GetValues(typeof(Team)))
        {
            unitDict[team] = new List<Unit>();
        }
    }

    public void AddUnit(Team team, Unit unit)
    {
        unitDict[team].Add(unit);
    }

    public void RemoveUnit(Team team, Unit unit)
    {
        unitDict[team].Remove(unit);
    }

    public IReadOnlyList<Unit> GetUnitsInTeam(Team team)
    {
        return unitDict[team];
    }

    public IReadOnlyList<Unit> GetAllUnits()
    {
        List<Unit> allUnits = new List<Unit>();
        foreach (var units in unitDict.Values)
        {
            allUnits.AddRange(units);
        }
        return allUnits;
    }
}
