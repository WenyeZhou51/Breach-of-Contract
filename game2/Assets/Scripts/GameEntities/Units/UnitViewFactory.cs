using UnityEngine;

public class UnitViewFactory
{
    private readonly GridCoordinateSystem gridCoordinateSystem;

    public UnitViewFactory(GridCoordinateSystem gridCoordinateSystem)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
    }

    public UnitView CreateUnitView(UnitDefinition definition)
    {
        UnitView view = Object.Instantiate(definition.ViewPrefab);
        view.Initialise(gridCoordinateSystem);

        return view;
    }
}
