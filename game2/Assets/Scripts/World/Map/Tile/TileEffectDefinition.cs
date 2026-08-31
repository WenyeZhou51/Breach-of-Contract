using UnityEngine;

/// <summary>
/// Authored tile-effect type. New battlefield effects are a new asset plus
/// flags here — TileEffectSystem applies them generically.
/// </summary>
[CreateAssetMenu(fileName = "TileEffectDefinition", menuName = "Tiles/TileEffectDefinition")]
public class TileEffectDefinition : ScriptableObject
{
    public string EffectName;

    [Tooltip("Rounds the effect stays after the round it was applied.")]
    public int DurationTurns = 2;

    [Tooltip("If greater than 0, units standing on this effect have their weapon range capped to this value.")]
    public int WeaponRangeCap;

    [Tooltip("Standing on or entering this tile applies burning to the occupant.")]
    public bool AppliesBurning;

    [Tooltip("Enemy AI avoids these tiles unless they are the only path to an attack.")]
    public bool AvoidedByEnemies;

    public Color OverlayColor = new Color(0.55f, 0.55f, 0.58f, 0.55f);
}
