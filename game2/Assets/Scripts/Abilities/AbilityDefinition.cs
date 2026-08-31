using UnityEngine;

public abstract class AbilityDefinition : ScriptableObject
{
    public AbilityCategory Category;
    public string AbilityName;

    [Tooltip("CombatHUD extra box and inspect icon. Author this when creating the ability; do not add IconFor type switches.")]
    public HudIconType HudIcon = HudIconType.Equipment;
}
