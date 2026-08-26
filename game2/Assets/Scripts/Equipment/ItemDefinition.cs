using System.Collections.Generic;
using UnityEngine;

public abstract class ItemDefinition : ScriptableObject
{
    public string ItemName;
    [TextArea]
    public string Description;
    public List<AbilityDefinition> GrantedAbilities;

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
