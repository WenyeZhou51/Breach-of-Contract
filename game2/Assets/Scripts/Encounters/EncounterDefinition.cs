using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EncounterDefinition", menuName = "Encounter")]
public class EncounterDefinition: ScriptableObject
{
    public List<UnitDefinition> composition;
}
