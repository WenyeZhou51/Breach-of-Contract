using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent smoke and fire on tiles. Reads TileEffectSystem events only.
/// </summary>
public class TileEffectVisualiser : MonoBehaviour
{
    private TileEffectSystem tileEffectSystem;
    private GridCoordinateSystem gridCoordinateSystem;
    private readonly Dictionary<Vector3Int, GameObject> views = new Dictionary<Vector3Int, GameObject>();

    public void Initialise(TileEffectSystem tileEffectSystem, GridCoordinateSystem gridCoordinateSystem)
    {
        this.tileEffectSystem = tileEffectSystem;
        this.gridCoordinateSystem = gridCoordinateSystem;
    }

    public void HandleEffectsChanged()
    {
        Refresh();
    }

    public void Clear()
    {
        foreach (GameObject view in views.Values)
        {
            if (view != null)
            {
                Destroy(view);
            }
        }

        views.Clear();
    }

    private void Refresh()
    {
        if (tileEffectSystem == null || gridCoordinateSystem == null)
        {
            return;
        }

        HashSet<Vector3Int> keep = new HashSet<Vector3Int>();
        foreach (Vector3Int tile in tileEffectSystem.GetActiveTiles())
        {
            keep.Add(tile);
            if (!views.TryGetValue(tile, out GameObject view) || view == null)
            {
                views[tile] = CreateView(tile);
            }
            else
            {
                Restyle(view, tile);
            }
        }

        List<Vector3Int> stale = new List<Vector3Int>();
        foreach (KeyValuePair<Vector3Int, GameObject> entry in views)
        {
            if (!keep.Contains(entry.Key))
            {
                stale.Add(entry.Key);
            }
        }

        for (int i = 0; i < stale.Count; i++)
        {
            if (views.TryGetValue(stale[i], out GameObject view) && view != null)
            {
                Destroy(view);
            }

            views.Remove(stale[i]);
        }
    }

    private GameObject CreateView(Vector3Int tile)
    {
        GameObject root = new GameObject("TileEffect_" + tile.x + "_" + tile.y);
        root.transform.SetParent(transform, false);
        root.transform.position = gridCoordinateSystem.GridToWorld(tile) + Vector3.up * 0.22f;
        ParticleSystem particles = root.AddComponent<ParticleSystem>();
        StyleParticles(particles, tile);
        particles.Play();
        return root;
    }

    private void Restyle(GameObject view, Vector3Int tile)
    {
        ParticleSystem particles = view.GetComponent<ParticleSystem>();
        if (particles != null)
        {
            StyleParticles(particles, tile);
        }
    }

    private void StyleParticles(ParticleSystem particles, Vector3Int tile)
    {
        bool burning = HasBurning(tile);
        Color color = tileEffectSystem.GetOverlayColor(tile);
        if (color.a <= 0f)
        {
            color = burning
                ? new Color(1f, 0.38f, 0.08f, 0.8f)
                : new Color(0.5f, 0.5f, 0.52f, 0.7f);
        }

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = burning ? 0.55f : 1.15f;
        main.startSpeed = burning ? 1.15f : 0.28f;
        main.startSize = burning ? 0.22f : 0.62f;
        main.startColor = color;
        main.maxParticles = burning ? 28 : 18;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = burning ? 0.15f : -0.22f;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = burning ? 22f : 8f;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.42f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        ParticleSystem.ColorOverLifetimeModule colorOver = particles.colorOverLifetime;
        colorOver.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(color, 0f),
                new GradientColorKey(burning ? new Color(0.25f, 0.05f, 0.02f) : new Color(0.3f, 0.3f, 0.32f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(color.a, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        colorOver.color = gradient;
        ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.material = PresentationMaterials.CreateParticle(color);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private bool HasBurning(Vector3Int tile)
    {
        IReadOnlyList<TileEffectData> effects = tileEffectSystem.GetEffects(tile);
        for (int i = 0; i < effects.Count; i++)
        {
            if (effects[i].Definition != null && effects[i].Definition.AppliesBurning)
            {
                return true;
            }
        }

        return false;
    }
}
