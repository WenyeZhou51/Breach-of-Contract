public class MoveAbility : Ability, IPreviewable
{
    private readonly AbilityValidator abilityValidator;
    private readonly MovementSystem movementSystem;
    private readonly MovementManager movementManager;

    public MoveAbility(
        MoveAbilityDefinition definition,
        AbilityValidator abilityValidator,
        MovementSystem movementSystem,
        MovementManager movementManager) : base(definition)
    {
        this.abilityValidator = abilityValidator;
        this.movementSystem = movementSystem;
        this.movementManager = movementManager;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        MoveResult result = movementSystem.EvaluateMove(user, target.GridPos);

        return
            result.Success &&
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            abilityValidator.IsMovementAllowed(user, result.Cost);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        movementManager.RequestMove(user, target.GridPos);
        user.MarkMoved();
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        MoveResult result = movementSystem.EvaluateMove(user, target.GridPos);

        return new PathPreviewData
        {
            Path = result.Path
        };
    }
}
