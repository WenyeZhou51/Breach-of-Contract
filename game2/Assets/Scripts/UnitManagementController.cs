using System.Collections.Generic;
using UnityEngine;

public class UnitManagementController
{
    private readonly UnitManagementMenu unitManagementMenu;
    private readonly PlayerRoster playerRoster;
    private readonly UnitProgressionSystem unitProgressionSystem;

    public Unit CurrentInspectedUnit { get; private set; }

    public UnitManagementController(UnitManagementMenu unitManagementMenu, PlayerRoster playerRoster, UnitProgressionSystem unitProgressionSystem)
    {
        this.unitManagementMenu = unitManagementMenu;
        this.playerRoster = playerRoster;
        this.unitProgressionSystem = unitProgressionSystem;
    }

    public IReadOnlyList<Unit> GetCandidates()
    {
        return playerRoster.Roster;
    }

    public ProgressionDisplayData GetProgressionDisplayData(Unit unit)
    {
        return unitProgressionSystem.GetDisplayData(unit);
    }

    public void InspectUnit(Unit unit)
    {
        CurrentInspectedUnit = unit;
    }

    public void AllocatePoint()
    {
        unitProgressionSystem.TryAllocatePoint(CurrentInspectedUnit);
    }

    public void OnMenuChanged(MenuType mode)
    {
        if (mode == MenuType.ManagingUnitsMenu)
        {
            Open();
        }
        else
        {
            Close();
        }
    }

    private void Open()
    {
        if (CurrentInspectedUnit == null)
        {
            CurrentInspectedUnit = playerRoster.Roster[0];
        }

        unitManagementMenu.Show();
    }

    private void Close()
    {
        unitManagementMenu.Hide();
    }
}
