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
        GameObject root = new GameObject(definition != null ? definition.ClassName + "View" : "UnitView");
        UnitView view = root.AddComponent<UnitView>();
        view.Initialise(gridCoordinateSystem);

        Team team = definition != null ? definition.Team : Team.Player;
        GameObject modelSource = UnitPresentationAssets.LoadModel(team);
        GameObject model;
        if (modelSource != null)
        {
            model = Object.Instantiate(modelSource);
            model.name = "MixamoModel";
        }
        else
        {
            model = CreatePlaceholder(team);
        }

        view.AttachModel(model, UnitPresentationAssets.LoadClips(team));
        return view;
    }

    private static GameObject CreatePlaceholder(Team team)
    {
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "PlaceholderBody";
        Object.Destroy(body.GetComponent<Collider>());
        Color color = team == Team.Player
            ? new Color(0.35f, 0.62f, 0.85f, 1f)
            : new Color(0.72f, 0.22f, 0.2f, 1f);
        body.GetComponent<MeshRenderer>().material = PresentationMaterials.CreateLit(color);
        return body;
    }
}
