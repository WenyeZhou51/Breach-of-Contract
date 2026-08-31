using UnityEngine;

/// <summary>
/// Barrel / grenade explosion presentation. Flash first, then smoke;
/// popups and death wait until <see cref="feedbackDelaySeconds"/> so they
/// land while the smoke is dissipating. Assigned on Visualiser.
/// </summary>
[System.Serializable]
public sealed class ExplosionPresentationSettings
{
    [Range(0.05f, 1f)]
    [Tooltip("Orange-red flash duration.")]
    public float flashSeconds = 0.22f;

    [Range(0.1f, 2f)]
    [Tooltip("Grey smoke lifetime after the flash.")]
    public float smokeSeconds = 0.75f;

    [Range(0f, 2f)]
    [Tooltip("From explosion start until popups, pip loss, and death land. Keep this inside the smoke window.")]
    public float feedbackDelaySeconds = 0.4f;

    public static ExplosionPresentationSettings CreateDefault()
    {
        return new ExplosionPresentationSettings();
    }
}
