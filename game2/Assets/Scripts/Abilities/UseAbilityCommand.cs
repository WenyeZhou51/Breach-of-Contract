using UnityEngine;

public class UseAbilityCommand: ICommand
{
    public Unit Unit { get; }
    public Ability Ability { get; }
    public AbilityTarget Target { get; }

    public UseAbilityCommand(
        Unit unit,
        Ability ability,
        AbilityTarget target)
    {
        Unit = unit;
        Ability = ability;
        Target = target;
    }
}
