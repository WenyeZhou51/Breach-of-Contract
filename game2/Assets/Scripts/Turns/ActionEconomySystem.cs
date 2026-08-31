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

        user.SpendActionPoints(AbilityValidator.GetActionPointCost(user, ability));

        if (ability.Category == AbilityCategory.Attack && ShouldEndTurn(user, ability))
        {
            turnSystem.FinishUnit(user);
        }
    }

    private static bool ShouldEndTurn(Unit user, Ability ability)
    {
        if (ability is AttackAbility)
        {
            return user.EquippedWeapon == null || user.EquippedWeapon.EndsTurn;
        }

        return true;
    }
}
