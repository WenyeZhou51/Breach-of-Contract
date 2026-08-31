using System.Collections.Generic;

public class UnitSelectionController
{
    private readonly PlayerController playerController;
    private readonly TurnSystem turnSystem;
    private readonly UnitRegistry unitRegistry;
    private readonly UnitViewRegistry unitViewRegistry;

    public UnitView CurrentSelected { get; private set; }

    private bool enabled;

    public UnitSelectionController(
        PlayerController playerController,
        TurnSystem turnSystem,
        UnitRegistry unitRegistry,
        UnitViewRegistry unitViewRegistry)
    {
        this.playerController = playerController;
        this.turnSystem = turnSystem;
        this.unitRegistry = unitRegistry;
        this.unitViewRegistry = unitViewRegistry;
    }

    public void Select(UnitView unitView)
    {
        if (!enabled || unitView == null || !turnSystem.IsPlayerPhase)
        {
            return;
        }

        Unit unit = unitView.GetUnit();
        if (unit == null ||
            (unit.Team != Team.Player && !unit.IsControlled) ||
            unit.healthComponent.CurrentHealth <= 0 ||
            unit.IsTurnComplete)
        {
            return;
        }

        CurrentSelected = unitView;
        turnSystem.SetActiveUnit(unit);
        playerController.ActivateUnit(unit);
    }

    public void SelectNext()
    {
        if (!enabled || !turnSystem.IsPlayerPhase || unitRegistry == null)
        {
            return;
        }

        IReadOnlyList<Unit> squad = unitRegistry.GetUnitsInTeam(Team.Player);
        if (squad == null || squad.Count == 0)
        {
            return;
        }

        int start = IndexOf(squad, CurrentSelected != null ? CurrentSelected.GetUnit() : playerController.CurrentUnit);
        for (int step = 1; step <= squad.Count; step++)
        {
            Unit candidate = squad[(start + step + squad.Count) % squad.Count];
            if (candidate == null ||
                candidate.healthComponent.CurrentHealth <= 0 ||
                candidate.IsTurnComplete)
            {
                continue;
            }

            UnitView view = unitViewRegistry != null ? unitViewRegistry.GetUnitView(candidate) : null;
            if (view != null)
            {
                Select(view);
                return;
            }
        }
    }

    public void Deselect()
    {
        CurrentSelected = null;
    }

    public void Enable()
    {
        enabled = true;
    }

    public void Disable()
    {
        enabled = false;
        CurrentSelected = null;
    }

    private static int IndexOf(IReadOnlyList<Unit> squad, Unit unit)
    {
        if (unit == null)
        {
            return -1;
        }

        for (int i = 0; i < squad.Count; i++)
        {
            if (squad[i] == unit)
            {
                return i;
            }
        }

        return -1;
    }
}
