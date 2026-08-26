using UnityEngine;

public class TargetingSystem
{
    private readonly PreviewVisualiser previewVisualiser;
    private readonly CommandProcessor commandProcessor;
    private readonly GridCoordinateSystem gridCoordinateSystem;
    private readonly GridRegistry gridData;

    private Ability currentAbility;
    private Unit currentUnit;

    private bool isInteractable;
    private Vector3Int? currentHoveredTile;

    public Ability CurrentAbility => currentAbility;
    public Vector3Int? CurrentHoveredTile => currentHoveredTile;

    public TargetingSystem(
        PreviewVisualiser previewVisualiser,
        CommandProcessor commandProcessor,
        GridCoordinateSystem gridCoordinateSystem,
        GridRegistry gridData)
    {
        this.previewVisualiser = previewVisualiser;
        this.commandProcessor = commandProcessor;
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.gridData = gridData;
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;

        if (!isInteractable)
        {
            currentAbility = null;
            previewVisualiser.Clear();
            return;
        }

        UpdatePreview();
    }

    public void SetUnit(Unit unit)
    {
        currentUnit = unit;
        currentAbility = null;
        previewVisualiser.Clear();
    }

    public void BeginTargeting(Ability ability)
    {
        currentAbility = ability;
        UpdatePreview();
    }

    public void OnHover(Vector3 worldPos)
    {
        Vector3Int gridPos = gridCoordinateSystem.WorldToGrid(worldPos);

        if (currentHoveredTile.HasValue && currentHoveredTile.Value == gridPos)
        {
            return;
        }

        currentHoveredTile = gridPos;
        UpdatePreview();
    }

    public bool Confirm()
    {
        if (!currentHoveredTile.HasValue)
        {
            return false;
        }

        return ConfirmAt(currentHoveredTile.Value);
    }

    public bool ConfirmAt(Vector3Int gridPos)
    {
        if (!isInteractable || currentUnit == null)
        {
            return false;
        }

        currentHoveredTile = gridPos;

        Ability ability = currentAbility ?? FindMoveAbility(currentUnit);
        if (ability == null)
        {
            return false;
        }

        AbilityTarget resolvedTarget = ResolveTarget(gridPos);

        if (!ability.CanExecute(currentUnit, resolvedTarget))
        {
            return false;
        }

        return commandProcessor.TryExecute(new UseAbilityCommand(currentUnit, ability, resolvedTarget));
    }

    public void Cancel()
    {
        currentAbility = null;
        previewVisualiser.Clear();
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        if (!isInteractable || currentUnit == null || !currentHoveredTile.HasValue)
        {
            previewVisualiser.Clear();
            return;
        }

        Ability ability = currentAbility ?? FindMoveAbility(currentUnit);
        if (ability == null)
        {
            previewVisualiser.Clear();
            return;
        }

        AbilityTarget resolvedTarget = ResolveTarget(currentHoveredTile.Value);
        if (!ability.CanExecute(currentUnit, resolvedTarget))
        {
            previewVisualiser.Clear();
            return;
        }

        if (ability is IPreviewable previewable)
        {
            previewVisualiser.Show(previewable.GetPreview(currentUnit, resolvedTarget));
            return;
        }

        previewVisualiser.Clear();
    }

    private static MoveAbility FindMoveAbility(Unit unit)
    {
        foreach (Ability ability in unit.Abilities)
        {
            if (ability is MoveAbility moveAbility)
            {
                return moveAbility;
            }
        }

        return null;
    }

    private AbilityTarget ResolveTarget(Vector3Int pos)
    {
        GameEntity occupant = gridData.GetOccupant(pos);
        return new AbilityTarget
        {
            GridPos = pos,
            Occupant = occupant as ITargetable
        };
    }
}
