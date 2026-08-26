using UnityEngine;

public class UnitVisualiser : MonoBehaviour
{
    private UnitRegistry unitRegistry;
    private UnitViewRegistry unitViewRegistry;
    private VisionRegistry visionRegistry;

    public void Initialise(UnitRegistry unitRegistry, UnitViewRegistry unitViewRegistry, VisionRegistry visionRegistry)
    {
        this.unitRegistry = unitRegistry;
        this.unitViewRegistry = unitViewRegistry;
        this.visionRegistry = visionRegistry;
    }

    public void Refresh(Team team)
    {
        foreach (Unit unit in unitRegistry.GetAllUnits())
        {
            bool visible = visionRegistry.IsVisible(team, unit.GridPos);

            UnitView view = unitViewRegistry.GetUnitView(unit);

            view.SetVisible(visible);
        }
    }
}
