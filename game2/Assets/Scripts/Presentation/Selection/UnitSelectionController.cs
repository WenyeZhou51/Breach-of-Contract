public class UnitSelectionController
{
    private readonly PlayerController playerController;
    private readonly TurnSystem turnSystem;

    public UnitView CurrentSelected { get; private set; }

    private bool enabled;

    public UnitSelectionController(PlayerController playerController, TurnSystem turnSystem)
    {
        this.playerController = playerController;
        this.turnSystem = turnSystem;
    }

    public void Select(UnitView unitView)
    {
        if (!enabled || unitView == null || !turnSystem.IsPlayerPhase)
        {
            return;
        }

        Unit unit = unitView.GetUnit();
        if (unit == null || unit.Team != Team.Player || unit.healthComponent.CurrentHealth <= 0)
        {
            return;
        }

        CurrentSelected = unitView;
        turnSystem.SetActiveUnit(unit);
        playerController.ActivateUnit(unit);
    }

    public void Deselect()
    {
        CurrentSelected = null;
    }

    public void Enable()
    {
        enabled = true;
    }

    public void Disable()
    {
        enabled = false;
        CurrentSelected = null;
    }
}
