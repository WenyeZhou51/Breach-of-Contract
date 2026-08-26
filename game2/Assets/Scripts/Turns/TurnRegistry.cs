using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TurnRegistry
{
    public struct TurnEntry
    {
        public Unit Unit;
        public Team Team;
    }

    private List<TurnEntry> entries = new List<TurnEntry>();

    public int Count => entries.Count;

    public TurnEntry GetEntry(int index)
    {
        return entries[index];
    }

    public void Add(Unit unit, Team team)
    {
        entries.Add(new TurnEntry
        {
            Unit = unit,
            Team = team
        });
    }

    public int IndexOf(Unit unit)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].Unit == unit)
            {
                return i;
            }
        }

        return -1;
    }

    public void Remove(Unit unit)
    {
        int index = IndexOf(unit);
        if (index >= 0)
        {
            entries.RemoveAt(index);
        }
    }

    public void Clear()
    {
        entries.Clear();
    }

    public void SortByInitiative()
    {
        entries = entries.OrderByDescending(e => e.Unit.Initiative).ToList();
    }
}
