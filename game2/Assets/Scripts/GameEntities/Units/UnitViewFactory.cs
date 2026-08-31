using UnityEngine;

public class UnitViewFactory
{
    private readonly GridCoordinateSystem gridCoordinateSystem;
    private readonly UnitAnimationSettings playerAnimation;
    private readonly UnitAnimationSettings enemyAnimation;
    private readonly PresentationAudioLibrary audio;

    public UnitViewFactory(
        GridCoordinateSystem gridCoordinateSystem,
        UnitAnimationSettings playerAnimation,
        UnitAnimationSettings enemyAnimation,
        PresentationAudioLibrary audio)
    {
        this.gridCoordinateSystem = gridCoordinateSystem;
        this.playerAnimation = playerAnimation;
        this.enemyAnimation = enemyAnimation;
        this.audio = audio;
    }

    public UnitView CreateUnitView(UnitDefinition definition)
    {
        GameObject root = new GameObject(definition != null ? definition.ClassName + "View" : "UnitView");
        UnitView view = root.AddComponent<UnitView>();
        view.Initialise(gridCoordinateSystem);

        Team team = definition != null ? definition.Team : Team.Player;
        UnitAnimationSettings animation = team == Team.Enemy ? enemyAnimation : playerAnimation;
        GameObject modelSource = UnitPresentationAssets.LoadModel(team);
        GameObject model;
        if (HasRenderableMesh(modelSource))
        {
            model = Object.Instantiate(modelSource);
            model.name = "MixamoModel";
        }
        else
        {
            model = CreatePlaceholder(team);
        }

        // Mixamo FBXs ship with their own imported materials, so move them onto the
        // stylised surface before the view takes ownership of the model.
        PresentationMaterials.StyliseRenderers(model);

        UnitAnimationDriver.Clips clips = animation != null
            ? animation.ResolveClips(UnitPresentationAssets.LoadClips(team))
            : UnitPresentationAssets.LoadClips(team);
        view.AttachModel(model, clips, animation);
        view.SetRunClip(audio != null ? audio.Run : null);
        return view;
    }

    private static bool HasRenderableMesh(GameObject source)
    {
        if (source == null)
        {
            return false;
        }

        return source.GetComponentInChildren<SkinnedMeshRenderer>(true) != null
            || source.GetComponentInChildren<MeshRenderer>(true) != null;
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
