using System;

public class TurnSystem
{
    private readonly TurnRegistry turnRegistry = new TurnRegistry();

    private Unit activeUnit;
    private int round = 1;

    public event Action<Unit> OnTurnStarted;
    public event Action<Unit> OnTurnEnded;
    public event Action<int> OnRoundStarted;
    public event Action<int> OnRoundEnded;
    public event Action<bool> OnPhaseChanged;

    public int Round => round;
    public bool IsPlayerPhase { get; private set; }
    public Unit CurrentUnit => activeUnit;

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
            turnRegistry.GetEntry(i).Unit.StartTurn();
        }

        StartPlayerPhase();
    }

    public void SetActiveUnit(Unit unit)
    {
        if (!IsPlayerPhase || unit == null || unit.Team != Team.Player)
        {
            return;
        }

        if (unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        activeUnit = unit;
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

        activeUnit = first;
        OnTurnStarted?.Invoke(first);
    }

    private void StartEnemyPhase()
    {
        IsPlayerPhase = false;
        OnPhaseChanged?.Invoke(false);
        Unit first = FindNextUnfinished(Team.Enemy);
        if (first == null)
        {
            EndRound();
            return;
        }

        activeUnit = first;
        OnTurnStarted?.Invoke(first);
    }

    private void AdvancePhase()
    {
        if (IsPlayerPhase)
        {
            Unit next = FindNextUnfinished(Team.Player);
            if (next != null)
            {
                activeUnit = next;
                OnTurnStarted?.Invoke(next);
                return;
            }

            StartEnemyPhase();
            return;
        }

        Unit nextEnemy = FindNextUnfinished(Team.Enemy);
        if (nextEnemy != null)
        {
            activeUnit = nextEnemy;
            OnTurnStarted?.Invoke(nextEnemy);
            return;
        }

        EndRound();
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

            if (best == null || unit.Initiative > best.Initiative)
            {
                best = unit;
            }
        }

        return best;
    }
}
