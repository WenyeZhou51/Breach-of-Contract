using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// XCOM-style camera occlusion fade: any wall sitting between the camera and a
/// living player unit is smoothly faded to semi-transparency so the squad and
/// battlefield stay readable, then restored once it no longer blocks the view.
/// Presentation-only; never touches simulation state.
/// </summary>
public class ObstacleOcclusionVisualiser : MonoBehaviour
{
    private const float FadedAlpha = 0.32f;
    private const float FadePerSecond = 4.5f;
    private const float BeamRadius = 1.7f;
    private const float UnitAnchorHeight = 1.0f;

    private ObstacleVisualiser obstacleVisualiser;
    private UnitRegistry unitRegistry;
    private UnitViewRegistry unitViewRegistry;
    private Camera cam;

    private sealed class FadeState
    {
        public float Alpha = 1f;
        public bool Transparent;
        public MeshRenderer[] Renderers;
        public Color[] BaseColors;
    }

    private readonly Dictionary<GameObject, FadeState> states = new Dictionary<GameObject, FadeState>();
    private readonly HashSet<GameObject> occludingNow = new HashSet<GameObject>();
    private readonly List<GameObject> staleKeys = new List<GameObject>();

    public void Initialise(
        ObstacleVisualiser obstacleVisualiser,
        UnitRegistry unitRegistry,
        UnitViewRegistry unitViewRegistry)
    {
        this.obstacleVisualiser = obstacleVisualiser;
        this.unitRegistry = unitRegistry;
        this.unitViewRegistry = unitViewRegistry;
    }

    private void Update()
    {
        if (obstacleVisualiser == null || unitRegistry == null || unitViewRegistry == null)
        {
            return;
        }

        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null)
            {
                return;
            }
        }

        CollectOccluding();
        AnimateFades();
        PruneDestroyed();
    }

    private void CollectOccluding()
    {
        occludingNow.Clear();
        IReadOnlyList<GameObject> occluders = obstacleVisualiser.Occluders;
        if (occluders.Count == 0)
        {
            return;
        }

        // Orthographic camera: the view direction is uniform, so a wall hides a
        // unit when it lies inside a beam from the unit toward the camera.
        Vector3 towardCamera = -cam.transform.forward;
        IReadOnlyList<Unit> players = unitRegistry.GetUnitsInTeam(Team.Player);
        for (int u = 0; u < players.Count; u++)
        {
            UnitView view = unitViewRegistry.GetUnitView(players[u]);
            if (view == null)
            {
                continue;
            }

            Vector3 anchor = view.transform.position + Vector3.up * UnitAnchorHeight;
            for (int i = 0; i < occluders.Count; i++)
            {
                GameObject occluder = occluders[i];
                if (occluder == null || occludingNow.Contains(occluder))
                {
                    continue;
                }

                Vector3 offset = occluder.transform.position - anchor;
                float along = Vector3.Dot(offset, towardCamera);
                if (along <= 0.2f)
                {
                    continue;
                }

                Vector3 perpendicular = offset - towardCamera * along;
                if (perpendicular.sqrMagnitude < BeamRadius * BeamRadius)
                {
                    occludingNow.Add(occluder);
                }
            }
        }
    }

    private void AnimateFades()
    {
        IReadOnlyList<GameObject> occluders = obstacleVisualiser.Occluders;
        for (int i = 0; i < occluders.Count; i++)
        {
            GameObject occluder = occluders[i];
            if (occluder == null)
            {
                continue;
            }

            float target = occludingNow.Contains(occluder) ? FadedAlpha : 1f;
            FadeState state = GetState(occluder);
            if (Mathf.Approximately(state.Alpha, target))
            {
                continue;
            }

            state.Alpha = Mathf.MoveTowards(state.Alpha, target, FadePerSecond * Time.deltaTime);
            ApplyAlpha(state);
        }
    }

    private FadeState GetState(GameObject occluder)
    {
        if (states.TryGetValue(occluder, out FadeState existing))
        {
            return existing;
        }

        MeshRenderer[] renderers = occluder.GetComponentsInChildren<MeshRenderer>();
        Color[] baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            baseColors[i] = renderers[i].material.HasProperty(PresentationMaterials.ColorPropertyId)
                ? renderers[i].material.GetColor(PresentationMaterials.ColorPropertyId)
                : renderers[i].material.color;
        }

        FadeState state = new FadeState { Renderers = renderers, BaseColors = baseColors };
        states[occluder] = state;
        return state;
    }

    private void ApplyAlpha(FadeState state)
    {
        bool wantsTransparent = state.Alpha < 0.999f;
        for (int i = 0; i < state.Renderers.Length; i++)
        {
            MeshRenderer renderer = state.Renderers[i];
            if (renderer == null)
            {
                continue;
            }

            Material material = renderer.material;
            if (wantsTransparent && !state.Transparent)
            {
                PresentationMaterials.MakeTransparent(material);
            }
            else if (!wantsTransparent && state.Transparent)
            {
                PresentationMaterials.MakeOpaque(material);
            }

            Color color = state.BaseColors[i];
            color.a *= state.Alpha;
            material.color = color;
            if (material.HasProperty(PresentationMaterials.ColorPropertyId))
            {
                material.SetColor(PresentationMaterials.ColorPropertyId, color);
            }
        }

        state.Transparent = wantsTransparent;
    }

    private void PruneDestroyed()
    {
        staleKeys.Clear();
        foreach (KeyValuePair<GameObject, FadeState> entry in states)
        {
            if (entry.Key == null)
            {
                staleKeys.Add(entry.Key);
            }
        }

        for (int i = 0; i < staleKeys.Count; i++)
        {
            states.Remove(staleKeys[i]);
        }
    }
}
