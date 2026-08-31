using System.Collections.Generic;

public class UnitControllerRouter
{
    private readonly Dictionary<Team, IUnitController> controllers = new Dictionary<Team, IUnitController>();

    public void Register(Team team, IUnitController controller)
    {
        controllers[team] = controller;
    }

    public void HandleTurnStarted(Unit unit)
    {
        if (unit == null)
        {
            return;
        }

        Team team = unit.IsControlled ? Team.Player : unit.Team;
        if (controllers.TryGetValue(team, out IUnitController controller))
        {
            controller.HandleTurnStarted(unit);
        }
    }

    public void HandleTurnEnded(Unit unit)
    {
        if (unit == null)
        {
            return;
        }

        Team team = unit.IsControlled ? Team.Player : unit.Team;
        if (controllers.TryGetValue(team, out IUnitController controller))
        {
            controller.HandleTurnEnded(unit);
        }
    }
}
