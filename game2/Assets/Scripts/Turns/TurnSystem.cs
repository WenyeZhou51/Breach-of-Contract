using System;

public class TurnSystem
{
    private readonly TurnRegistry turnRegistry = new TurnRegistry();
    private readonly StunSystem stunSystem;

    private Unit activeUnit;
    private Unit extraTurnUnit;
    private int round = 1;

    public event Action<Unit> ExtraTurnGranted;

    public event Action<Unit> OnTurnStarted;
    public event Action<Unit> OnTurnEnded;
    public event Action<int> OnRoundStarted;
    public event Action<int> OnRoundEnded;
    public event Action<bool> OnPhaseChanged;

    public int Round => round;
    public bool IsPlayerPhase { get; private set; }
    public Unit CurrentUnit => activeUnit;

    public TurnSystem(StunSystem stunSystem)
    {
        this.stunSystem = stunSystem;
    }

    public void StartRound()
    {
        if (turnRegistry.Count == 0)
        {
            return;
        }

        OnRoundStarted?.Invoke(round);
        turnRegistry.SortByInitiative();

        for (int i = 0; i < turnRegistry.Count; i++)
        {
            Unit unit = turnRegistry.GetEntry(i).Unit;
            unit.StartTurn();
            stunSystem.ApplyTurnStart(unit);
        }

        StartPlayerPhase();
    }

    public void SetActiveUnit(Unit unit)
    {
        if (!IsPlayerPhase || unit == null)
        {
            return;
        }

        if (unit.Team != Team.Player && !unit.IsControlled)
        {
            return;
        }

        if (unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        activeUnit = unit;
    }

    public void QueueExtraTurn(Unit unit)
    {
        extraTurnUnit = unit;
    }

    public void EndTurn()
    {
        FinishUnit(activeUnit);
    }

    public void FinishUnit(Unit unit)
    {
        if (unit == null || turnRegistry.IndexOf(unit) < 0)
        {
            return;
        }

        if (!unit.IsTurnComplete)
        {
            unit.MarkTurnEnded();
        }

        bool wasActive = activeUnit == unit;
        OnTurnEnded?.Invoke(unit);

        if (wasActive)
        {
            activeUnit = null;
            AdvancePhase();
        }
    }

    public void AddUnit(Unit unit)
    {
        turnRegistry.Add(unit, unit.Team);
        if (!IsPlayerPhase && unit != null && unit.Team == Team.Enemy)
        {
            RollEnemyTurnOrder(unit);
        }
    }

    public void RemoveUnit(Unit unit)
    {
        bool wasActive = activeUnit == unit;
        turnRegistry.Remove(unit);

        if (wasActive)
        {
            activeUnit = null;
            AdvancePhase();
        }
    }

    public void ClearUnits()
    {
        turnRegistry.Clear();
        activeUnit = null;
        IsPlayerPhase = false;
        round = 1;
        stunSystem.ClearAll();
    }

    private void StartPlayerPhase()
    {
        IsPlayerPhase = true;
        OnPhaseChanged?.Invoke(true);
        Unit first = FindNextUnfinished(Team.Player);
        if (first == null)
        {
            StartEnemyPhase();
            return;
        }

        BeginUnitTurn(first);
    }

    private void StartEnemyPhase()
    {
        IsPlayerPhase = false;
        RollEnemyTurnOrders();
        OnPhaseChanged?.Invoke(false);
        Unit first = FindNextUnfinished(Team.Enemy);
        if (first == null)
        {
            EndRound();
            return;
        }

        BeginUnitTurn(first);
    }

    private void AdvancePhase()
    {
        if (TryBeginExtraTurn())
        {
            return;
        }

        if (IsPlayerPhase)
        {
            Unit next = FindNextUnfinished(Team.Player);
            if (next != null)
            {
                BeginUnitTurn(next);
                return;
            }

            StartEnemyPhase();
            return;
        }

        Unit nextEnemy = FindNextUnfinished(Team.Enemy);
        if (nextEnemy != null)
        {
            BeginUnitTurn(nextEnemy);
            return;
        }

        EndRound();
    }

    private void BeginUnitTurn(Unit unit)
    {
        activeUnit = unit;
        if (unit != null && unit.IsStunned)
        {
            stunSystem.ApplyTurnStart(unit);
            FinishUnit(unit);
            return;
        }

        OnTurnStarted?.Invoke(unit);
    }

    private bool TryBeginExtraTurn()
    {
        Unit unit = extraTurnUnit;
        extraTurnUnit = null;
        if (unit == null || unit.healthComponent.CurrentHealth <= 0)
        {
            return false;
        }

        unit.StartTurn();
        ExtraTurnGranted?.Invoke(unit);
        BeginUnitTurn(unit);
        return true;
    }

    private void EndRound()
    {
        OnRoundEnded?.Invoke(round);
        round++;

        for (int i = 0; i < turnRegistry.Count; i++)
        {
            turnRegistry.GetEntry(i).Unit.OnRoundEnd();
        }

        StartRound();
    }

    private Unit FindNextUnfinished(Team team)
    {
        Unit best = null;

        for (int i = 0; i < turnRegistry.Count; i++)
        {
            Unit unit = turnRegistry.GetEntry(i).Unit;
            if (unit == null ||
                unit.Team != team ||
                unit.IsTurnComplete ||
                unit.healthComponent.CurrentHealth <= 0)
            {
                continue;
            }

            if (best == null || IsEarlierInTeamOrder(unit, best, team))
            {
                best = unit;
            }
        }

        return best;
    }

    private void RollEnemyTurnOrders()
    {
        for (int i = 0; i < turnRegistry.Count; i++)
        {
            RollEnemyTurnOrder(turnRegistry.GetEntry(i).Unit);
        }
    }

    private static void RollEnemyTurnOrder(Unit unit)
    {
        if (unit == null || unit.Team != Team.Enemy || unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        unit.SetTurnOrder(unit.Initiative + UnityEngine.Random.Range(1, 9));
    }

    private static bool IsEarlierInTeamOrder(Unit candidate, Unit current, Team team)
    {
        if (team == Team.Enemy)
        {
            if (candidate.TurnOrder != current.TurnOrder)
            {
                return candidate.TurnOrder < current.TurnOrder;
            }

            return candidate.Initiative < current.Initiative;
        }

        return candidate.Initiative > current.Initiative;
    }
}
