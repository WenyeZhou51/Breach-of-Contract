using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class RosterSelectionController
{
    private readonly RosterSelectionMenu rosterSelectionMenu;
    private readonly IReadOnlyList<UnitSpawnData> candidates = new List<UnitSpawnData>();
    private readonly List<UnitSpawnData> selected = new List<UnitSpawnData>();

    private readonly int selectionLimit;

    public event Action<IReadOnlyList<UnitSpawnData>> OnRosterConfirmed;

    public UnitSpawnData CurrentInspectedCandidate { get; private set; }

    public RosterSelectionController(RosterSelectionMenu rosterSelectionMenu, IReadOnlyList<UnitSpawnData> candidates, int selectionLimit)
    {
        this.rosterSelectionMenu = rosterSelectionMenu;
        this.candidates = candidates;
        this.selectionLimit = selectionLimit;
    }

    public bool ToggleSelection(UnitSpawnData entry)
    {
        if (selected.Contains(entry))
        {
            selected.Remove(entry);
            return true;
        }
        
        if (selected.Count >= selectionLimit)
        {
            return false;
        }

        selected.Add(entry);
        return true;
    }

    public void RosterConfirmed()
    {
        OnRosterConfirmed?.Invoke(selected);
    }

    public IReadOnlyList<UnitSpawnData> GetCandidates()
    {
        return candidates;
    }

    public bool IsSelected(UnitSpawnData entry)
    {
        return selected.Contains(entry);
    }

    public int GetSelectedCount()
    {
        return selected.Count;
    }

    public int GetSelectionLimit()
    {
        return selectionLimit;
    }

    public void InspectCandidate(UnitSpawnData unit)
    {
        CurrentInspectedCandidate = unit;
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.SelectingRoster)
        {
            Open();
        }
        else
        {
            Close();
        }
    }

    public void Open()
    {
        rosterSelectionMenu.Show();
    }

    public void Close()
    {
        rosterSelectionMenu.Hide();
    }
}
