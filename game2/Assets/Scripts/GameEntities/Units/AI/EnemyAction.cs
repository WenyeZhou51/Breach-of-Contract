public enum EnemyActionKind
{
    Move,
    Attack,
    EndTurn
}

public struct EnemyAction
{
    public EnemyActionKind Kind;
    public Ability Ability;
    public AbilityTarget Target;

    public static EnemyAction Move(Ability ability, AbilityTarget target)
    {
        return new EnemyAction
        {
            Kind = EnemyActionKind.Move,
            Ability = ability,
            Target = target
        };
    }

    public static EnemyAction Attack(Ability ability, AbilityTarget target)
    {
        return new EnemyAction
        {
            Kind = EnemyActionKind.Attack,
            Ability = ability,
            Target = target
        };
    }

    public static EnemyAction EndTurn()
    {
        return new EnemyAction
        {
            Kind = EnemyActionKind.EndTurn
        };
    }
}
