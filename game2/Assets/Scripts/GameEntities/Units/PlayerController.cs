using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : IUnitController
{
    private readonly TargetingSystem targetingSystem;
    private readonly CommandProcessor commandProcessor;
    private readonly HashSet<Unit> movingUnits = new HashSet<Unit>();

    private Unit currentUnit;

    public Unit CurrentUnit => currentUnit;
    public bool IsBusy => currentUnit != null && movingUnits.Contains(currentUnit);
    public bool IsAttackTargeting => targetingSystem.CurrentAbility != null;

    public event Action<Unit> ActiveUnitChanged;

    public PlayerController(
        TargetingSystem targetingSystem,
        CommandProcessor commandProcessor)
    {
        this.targetingSystem = targetingSystem;
        this.commandProcessor = commandProcessor;
    }

    public void OnMouseMoved(Vector3 worldPos)
    {
        if (IsBusy)
        {
            return;
        }

        targetingSystem.OnHover(worldPos);
    }

    public void HandleTurnStarted(Unit unit)
    {
        ActivateUnit(unit);
    }

    public void HandleTurnEnded(Unit unit)
    {
        if (unit != null)
        {
            movingUnits.Remove(unit);
        }

        if (currentUnit != unit)
        {
            return;
        }

        targetingSystem.SetInteractable(false);
        currentUnit = null;
        ActiveUnitChanged?.Invoke(null);
    }

    public void ActivateUnit(Unit unit)
    {
        if (unit == null)
        {
            return;
        }

        currentUnit = unit;
        targetingSystem.SetUnit(unit);
        targetingSystem.SetInteractable(!IsBusy);
        ActiveUnitChanged?.Invoke(unit);
    }

    public void OnAbilitySelected(Ability ability)
    {
        if (currentUnit == null || IsBusy)
        {
            return;
        }

        targetingSystem.SetInteractable(true);

        if (ability is not ITileReachQuery)
        {
            targetingSystem.Cancel();
            AbilityTarget self = new AbilityTarget
            {
                GridPos = currentUnit.GridPos,
                Occupant = currentUnit
            };

            commandProcessor.TryExecute(new UseAbilityCommand(currentUnit, ability, self));
            return;
        }

        if (ability.Category == AbilityCategory.Movement)
        {
            targetingSystem.Cancel();
            ActiveUnitChanged?.Invoke(currentUnit);
            return;
        }

        targetingSystem.BeginTargeting(ability);
        ActiveUnitChanged?.Invoke(currentUnit);
    }

    public void OnClicked()
    {
        if (IsBusy)
        {
            return;
        }

        targetingSystem.Confirm();
    }

    public void ConfirmAt(Vector3Int gridPos)
    {
        if (IsBusy)
        {
            return;
        }

        targetingSystem.ConfirmAt(gridPos);
    }

    public void OnMovePressed()
    {
        if (currentUnit == null ||
            IsBusy ||
            currentUnit.HasMoved ||
            currentUnit.IsTurnComplete ||
            currentUnit.RemainingActionPoints < 1)
        {
            return;
        }

        Ability move = FindAbility(AbilityCategory.Movement);
        if (move != null)
        {
            OnAbilitySelected(move);
        }
    }

    public void OnAttackPressed()
    {
        if (currentUnit == null ||
            IsBusy ||
            currentUnit.HasAttacked ||
            currentUnit.IsTurnComplete ||
            currentUnit.RemainingActionPoints < currentUnit.WeaponActionPointCost)
        {
            return;
        }

        Ability attack = FindWeaponAttack();
        if (attack != null)
        {
            OnAbilitySelected(attack);
        }
    }

    public void OnAbilityHotkey(int index)
    {
        if (index == 0)
        {
            OnMovePressed();
            return;
        }

        if (index == 1)
        {
            OnAttackPressed();
        }
    }

    private Ability FindWeaponAttack()
    {
        if (currentUnit == null)
        {
            return null;
        }

        foreach (Ability ability in currentUnit.Abilities)
        {
            if (ability is AttackAbility)
            {
                return ability;
            }
        }

        return null;
    }

    private Ability FindAbility(AbilityCategory category)
    {
        if (currentUnit == null)
        {
            return null;
        }

        foreach (Ability ability in currentUnit.Abilities)
        {
            if (ability.Category == category)
            {
                return ability;
            }
        }

        return null;
    }

    public void OnCancel()
    {
        if (currentUnit == null)
        {
            return;
        }

        if (targetingSystem.CurrentAbility != null)
        {
            targetingSystem.Cancel();
            ActiveUnitChanged?.Invoke(currentUnit);
            return;
        }

        targetingSystem.Cancel();
        targetingSystem.SetInteractable(false);
        ActiveUnitChanged?.Invoke(null);
    }

    public void OnEndTurnPressed()
    {
        if (currentUnit == null || IsBusy || currentUnit.IsTurnComplete)
        {
            return;
        }

        commandProcessor.TryExecute(new EndTurnCommand(currentUnit));
    }

    public void HandleMovementStarted(Unit unit)
    {
        if (unit == null || (unit.Team != Team.Player && !unit.IsControlled))
        {
            return;
        }

        movingUnits.Add(unit);
        if (currentUnit == unit)
        {
            targetingSystem.SetInteractable(false);
        }
    }

    public void HandleMovementFinished(Unit unit)
    {
        if (unit != null)
        {
            movingUnits.Remove(unit);
        }

        if (currentUnit == unit)
        {
            targetingSystem.SetInteractable(true);
            ActiveUnitChanged?.Invoke(currentUnit);
        }
    }
}
