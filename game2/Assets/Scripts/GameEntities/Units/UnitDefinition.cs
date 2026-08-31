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
    public EnemyBehaviorDefinition EnemyBehavior;
    public bool BlocksAttacksFromFront;
    public int Capacity = 3;

    public UnitView ViewPrefab;
}
