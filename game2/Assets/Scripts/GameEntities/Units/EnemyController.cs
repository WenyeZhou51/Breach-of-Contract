public class EnemyController : IUnitController
{
    private readonly CommandProcessor commandProcessor;
    private readonly EnemyBehaviorFactory behaviorFactory;
    private readonly EnemyDecisionContext decisionContext;
    private readonly MovementManager movementManager;

    private Unit actingUnit;
    private bool waitingForMove;

    public EnemyController(
        CommandProcessor commandProcessor,
        EnemyBehaviorFactory behaviorFactory,
        EnemyDecisionContext decisionContext,
        MovementManager movementManager)
    {
        this.commandProcessor = commandProcessor;
        this.behaviorFactory = behaviorFactory;
        this.decisionContext = decisionContext;
        this.movementManager = movementManager;
    }

    public void HandleTurnStarted(Unit unit)
    {
        actingUnit = unit;
        waitingForMove = false;
        movementManager.Schedule(0.95f, Act);
    }

    public void HandleTurnEnded(Unit unit)
    {
        if (actingUnit == unit)
        {
            actingUnit = null;
            waitingForMove = false;
            movementManager.CancelScheduled();
        }
    }

    public void HandleMovementFinished(Unit unit)
    {
        if (!waitingForMove || actingUnit == null || actingUnit != unit)
        {
            return;
        }

        waitingForMove = false;
        movementManager.Schedule(0.7f, Act);
    }

    private void Act()
    {
        if (actingUnit == null || actingUnit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        IEnemyBehavior behavior = behaviorFactory.Create(actingUnit.BehaviorDefinition);
        EnemyAction action = behavior.Decide(actingUnit, decisionContext);
        Execute(action);
    }

    private void Execute(EnemyAction action)
    {
        switch (action.Kind)
        {
            case EnemyActionKind.Move:
                waitingForMove = true;
                if (!commandProcessor.TryExecute(new UseAbilityCommand(actingUnit, action.Ability, action.Target)))
                {
                    waitingForMove = false;
                    commandProcessor.TryExecute(new EndTurnCommand(actingUnit));
                }
                break;

            case EnemyActionKind.Attack:
                if (!commandProcessor.TryExecute(new UseAbilityCommand(actingUnit, action.Ability, action.Target)))
                {
                    commandProcessor.TryExecute(new EndTurnCommand(actingUnit));
                }
                break;

            default:
                commandProcessor.TryExecute(new EndTurnCommand(actingUnit));
                break;
        }
    }
}
