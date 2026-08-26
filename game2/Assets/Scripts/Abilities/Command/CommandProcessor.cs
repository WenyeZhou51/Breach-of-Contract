public class CommandProcessor
{
    private readonly TurnSystem turnSystem;
    private readonly ActionEconomySystem actionEconomySystem;

    public bool IsBusy { get; private set; }

    public CommandProcessor(TurnSystem turnSystem, ActionEconomySystem actionEconomySystem)
    {
        this.turnSystem = turnSystem;
        this.actionEconomySystem = actionEconomySystem;
    }

    public event System.Action OnCommandFinished;

    public bool TryExecute(ICommand command)
    {
        if (IsBusy)
        {
            return false;
        }

        switch (command)
        {
            case UseAbilityCommand abilityCommand:
                return ExecuteAbilityCommand(abilityCommand);

            case EndTurnCommand endTurnCommand:
                return ExecuteEndTurnCommand(endTurnCommand);
        }

        return false;
    }

    public bool ExecuteAbilityCommand(UseAbilityCommand command)
    {
        if (!command.Ability.CanExecute(command.Unit, command.Target))
        {
            return false;
        }

        IsBusy = true;

        command.Ability.Execute(command.Unit, command.Target);

        OnCommandFinished?.Invoke();

        IsBusy = false;

        actionEconomySystem.NotifyAbilityUsed(command.Unit, command.Ability);

        return true;
    }

    private bool ExecuteEndTurnCommand(EndTurnCommand command)
    {
        turnSystem.FinishUnit(command.Unit);
        return true;
    }
}
