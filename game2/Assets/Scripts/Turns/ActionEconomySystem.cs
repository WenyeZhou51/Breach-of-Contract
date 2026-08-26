public class ActionEconomySystem
{
    private readonly TurnSystem turnSystem;

    public ActionEconomySystem(TurnSystem turnSystem)
    {
        this.turnSystem = turnSystem;
    }

    public void NotifyAbilityUsed(Unit user, Ability ability)
    {
        if (user == null || ability == null)
        {
            return;
        }

        if (ability.Category == AbilityCategory.Attack && turnSystem.CurrentUnit == user)
        {
            turnSystem.FinishUnit(user);
        }
    }
}
