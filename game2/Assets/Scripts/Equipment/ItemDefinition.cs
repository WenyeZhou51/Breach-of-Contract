using System.Collections.Generic;
using UnityEngine;

public abstract class ItemDefinition : ScriptableObject
{
    public string ItemName;
    [TextArea]
    public string Description;
    public List<AbilityDefinition> GrantedAbilities;

    [Tooltip("CombatHUD extra box and inspect icon. Author this when creating the item.")]
    public HudIconType HudIcon = HudIconType.Equipment;

    [Tooltip("Cybercity shop price in gold.")]
    public int Price = 20;

    public IEnumerable<AbilityDefinition> GetGrantedAbilities()
    {
        if (GrantedAbilities == null)
        {
            yield break;
        }

        foreach (AbilityDefinition ability in GrantedAbilities)
        {
            if (ability != null)
            {
                yield return ability;
            }
        }
    }
}
