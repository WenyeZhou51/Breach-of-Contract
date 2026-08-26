using UnityEngine;

public class SelectionVisualiser : MonoBehaviour
{
    private UnitViewRegistry unitViewRegistry;
    private UnitView currentView;

    public void Initialise(UnitViewRegistry unitViewRegistry)
    {
        this.unitViewRegistry = unitViewRegistry;
    }

    public void ShowSelected(Unit unit)
    {
        if (currentView != null)
        {
            currentView.SetSelection(false);
            currentView = null;
        }

        if (unit == null || unitViewRegistry == null)
        {
            return;
        }

        currentView = unitViewRegistry.GetUnitView(unit);
        if (currentView != null)
        {
            currentView.SetSelection(true);
        }
    }
}
