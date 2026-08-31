using UnityEngine;

public class EnemyIntentionPresenter
{
    private readonly EnemyIntentionSystem intentionSystem;
    private readonly EnemyIntentionVisualiser visualiser;
    private readonly EnemyInspectView inspectView;
    private readonly GridCoordinateSystem gridCoordinateSystem;
    private readonly GridRegistry gridRegistry;
    private readonly UnitRegistry unitRegistry;

    private Unit hovered;
    private Unit inspected;

    public EnemyIntentionPresenter(
        EnemyIntentionSystem intentionSystem,
        EnemyIntentionVisualiser visualiser,
        EnemyInspectView inspectView,
        GridCoordinateSystem gridCoordinateSystem,
        GridRegistry gridRegistry,
        UnitRegistry unitRegistry)
    {
        this.intentionSystem = intentionSystem;
        this.visualiser = visualiser;
        this.inspectView = inspectView;
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.gridRegistry = gridRegistry;
        this.unitRegistry = unitRegistry;
    }

    public void HandleWorldHover(Vector3 worldPos)
    {
        Unit unit = ResolveUnit(worldPos);
        if (unit == hovered)
        {
            return;
        }

        hovered = unit;
        if (unit != null && unit.Team == Team.Enemy && unit.healthComponent.CurrentHealth > 0)
        {
            ShowIntention(unit);
            return;
        }

        if (inspected != null && inspected.healthComponent.CurrentHealth > 0)
        {
            ShowIntention(inspected);
            return;
        }

        visualiser.Clear();
    }

    public bool TryInspectAt(Vector3 worldPos)
    {
        Unit unit = ResolveUnit(worldPos);
        if (unit == null || unit.Team != Team.Enemy)
        {
            return false;
        }

        Inspect(unit);
        return true;
    }

    public void Inspect(Unit unit)
    {
        if (unit == null || unit.Team != Team.Enemy || unit.healthComponent.CurrentHealth <= 0)
        {
            ClearInspect();
            return;
        }

        inspected = unit;
        hovered = unit;
        inspectView.Show(unit, GetSquadIndex(unit));
        ShowIntention(unit);
    }

    public void ClearInspect()
    {
        inspected = null;
        inspectView.Hide();
        if (hovered == null || hovered.Team != Team.Enemy)
        {
            visualiser.Clear();
        }
    }

    public void Clear()
    {
        hovered = null;
        inspected = null;
        inspectView.Hide();
        visualiser.Clear();
    }

    public void HandleStunChanged(Unit unit, bool stunned)
    {
        if (unit == null || unit.Team != Team.Enemy)
        {
            return;
        }

        if (inspected == unit)
        {
            Inspect(unit);
            return;
        }

        if (hovered == unit)
        {
            ShowIntention(unit);
        }
    }

    public void HandleHunkerChanged(Unit unit, bool _)
    {
        RefreshDisplayed();
    }

    public void HandleUnitMoved(Vector3Int from, Vector3Int to, Unit unit)
    {
        if (unit == null || unit.Team != Team.Player)
        {
            return;
        }

        RefreshDisplayed();
    }

    public void RefreshDisplayed()
    {
        if (hovered != null && hovered.Team == Team.Enemy && hovered.healthComponent.CurrentHealth > 0)
        {
            ShowIntention(hovered);
            return;
        }

        if (inspected != null && inspected.Team == Team.Enemy && inspected.healthComponent.CurrentHealth > 0)
        {
            ShowIntention(inspected);
        }
    }

    private void ShowIntention(Unit unit)
    {
        visualiser.Show(intentionSystem.Preview(unit));
    }

    private int GetSquadIndex(Unit unit)
    {
        int index = 0;
        string className = unit.Definition != null ? unit.Definition.ClassName : unit.Name;

        foreach (Unit candidate in unitRegistry.GetUnitsInTeam(unit.Team))
        {
            if (candidate == null)
            {
                continue;
            }

            string candidateName = candidate.Definition != null ? candidate.Definition.ClassName : candidate.Name;
            if (candidateName != className)
            {
                continue;
            }

            index++;
            if (candidate == unit)
            {
                return index;
            }
        }

        return Mathf.Max(1, index);
    }

    private Unit ResolveUnit(Vector3 worldPos)
    {
        Vector3Int gridPos = gridCoordinateSystem.WorldToGrid(worldPos);
        if (gridRegistry.GetOccupant(gridPos) is Unit occupant)
        {
            return occupant;
        }

        return null;
    }
}
