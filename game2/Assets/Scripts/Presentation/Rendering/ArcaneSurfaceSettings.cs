using UnityEngine;

/// <summary>
/// Inspector tunables for Breach/ArcaneSurface. Applied to every stylised
/// material (floors, obstacles, unit models) so a change here shows up in play
/// without editing the shader or hunting runtime material instances.
/// Presentation only; it never reads or writes simulation state.
/// </summary>
[System.Serializable]
public sealed class ArcaneSurfaceSettings
{
    [Header("Albedo")]
    [Range(0f, 0.3f)]
    [Tooltip("Raises dark photographic textures before shading so cel bands have interior range.")]
    public float albedoLift = 0.03f;

    [Range(0.5f, 3f)]
    [Tooltip("Opens the dark end of imported character textures. 1 is linear.")]
    public float albedoGamma = 1.45f;

    [Range(0f, 16f)]
    [Tooltip("Posterise steps. 0 disables.")]
    public float colorSteps = 8f;

    [Header("Bands")]
    public Color shadowTint = new Color(0.44f, 0.48f, 0.78f, 1f);
    public Color lightTint = new Color(1.04f, 1.01f, 0.95f, 1f);

    [Range(0f, 1f)] public float shadowStrength = 0.5f;
    [Range(0f, 1f)] public float midStrength = 0.22f;

    public Color ambientColor = new Color(0.42f, 0.5f, 0.72f, 1f);

    [Range(0f, 1f)]
    [Tooltip("Additive fill so the shadow band keeps a readable floor.")]
    public float ambientStrength = 0.18f;

    [Range(0.001f, 0.4f)] public float bandSoftness = 0.045f;
    [Range(0f, 1f)] public float bandSplit = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("How much world-space noise breaks the terminator into a brush stroke.")]
    public float terminatorBreakup = 0.22f;

    [Tooltip("World-space scale of the terminator noise.")]
    public float terminatorScale = 1.4f;

    [Header("Rim")]
    public Color rimColor = new Color(0.46f, 0.86f, 0.96f, 1f);

    [Range(0.5f, 12f)] public float rimPower = 3f;

    [Range(0f, 2f)] public float rimStrength = 0.75f;

    [Range(0f, 1f)]
    [Tooltip("How much the main light colour tints the result. Keep low so the painted bands stay in charge.")]
    public float lightColorInfluence = 0.25f;
}
