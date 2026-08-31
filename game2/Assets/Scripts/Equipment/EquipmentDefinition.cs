using UnityEngine;

[CreateAssetMenu(fileName = "EquipmentDefinition", menuName = "Equipment/EquipmentDefinition")]
public class EquipmentDefinition : ItemDefinition
{
    [Tooltip("Uses available each combat. 0 means unlimited.")]
    public int UsesPerCombat;
}
