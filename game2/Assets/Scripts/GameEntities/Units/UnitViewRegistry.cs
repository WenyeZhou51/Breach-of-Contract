using System.Collections.Generic;
using UnityEngine;

public class UnitViewRegistry
{
    private readonly Dictionary<Unit, UnitView> unitViews = new Dictionary<Unit, UnitView>();

    public void AddUnitView(Unit unit, UnitView unitView)
    {
        unitViews[unit] = unitView;
    }

    public UnitView GetUnitView(Unit unit)
    {
        return unitViews.TryGetValue(unit, out UnitView view) ? view : null;
    }

    public void RemoveUnitView(Unit unit)
    {
        if (unitViews.TryGetValue(unit, out UnitView view))
        {
            Object.Destroy(view.gameObject);
            unitViews.Remove(unit);
        }
    }

    public UnitView Unregister(Unit unit)
    {
        if (unitViews.TryGetValue(unit, out UnitView view))
        {
            unitViews.Remove(unit);
            return view;
        }

        return null;
    }
}
