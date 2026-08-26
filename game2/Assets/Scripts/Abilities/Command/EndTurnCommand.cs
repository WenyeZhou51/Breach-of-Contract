using UnityEngine;

public class EndTurnCommand: ICommand
{
    public Unit Unit { get; }

    public EndTurnCommand(Unit unit)
    {
        Unit = unit;
    }
}
