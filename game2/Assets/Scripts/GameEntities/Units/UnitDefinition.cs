using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "UnitDefinition", menuName = "Units/UnitDefinition")]
public class UnitDefinition : ScriptableObject
{
    public string ClassName;
    public Team Team;

    public IntRange MaxHealth;
    public IntRange Vision;
    public IntRange Initiative;
    public IntRange MovementRange;

    public List<AbilityDefinition> InnateAbilitiesDef;
    public WeaponDefinition StartingWeaponDef;
    public List<AugmentationDefinition> StartingAugmentations;
    public List<EquipmentDefinition> StartingEquipment;
    public List<ConsumableDefinition> StartingConsumables;
    public EnemyBehaviorDefinition EnemyBehavior;

    public UnitView ViewPrefab;
}
