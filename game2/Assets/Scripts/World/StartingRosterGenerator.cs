using System.Collections.Generic;
using UnityEngine;

public class StartingRosterGenerator
{
    private const string GrappleAssetPath = "Assets/Scripts/Equipment/Grapple.asset";
    private const string TeleGunAssetPath = "Assets/Scripts/Equipment/TeleGun.asset";

    private readonly UnitClassLibrary unitClassLibrary;
    private readonly UnitDataGenerator unitDataGenerator;
    private readonly EquipmentDefinition startingBootEquipment;
    private readonly EquipmentDefinition startingGrenadeEquipment;
    private readonly EquipmentDefinition startingGrappleEquipment;
    private readonly EquipmentDefinition startingTeleGunEquipment;

    private EquipmentDefinition runtimeGrapple;
    private EquipmentDefinition runtimeTeleGun;

    public StartingRosterGenerator(
        UnitClassLibrary unitClassLibrary,
        UnitDataGenerator unitDataGenerator,
        EquipmentDefinition startingBootEquipment,
        EquipmentDefinition startingGrenadeEquipment,
        EquipmentDefinition startingGrappleEquipment,
        EquipmentDefinition startingTeleGunEquipment)
    {
        this.unitClassLibrary = unitClassLibrary;
        this.unitDataGenerator = unitDataGenerator;
        this.startingBootEquipment = startingBootEquipment;
        this.startingGrenadeEquipment = startingGrenadeEquipment;
        this.startingGrappleEquipment = startingGrappleEquipment;
        this.startingTeleGunEquipment = startingTeleGunEquipment;
    }

    public IReadOnlyList<UnitSpawnData> GenerateStartingRoster(int count, int classMax)
    {
        int classCount = unitClassLibrary.UnitClasses.Count;

        if (count < 4)
        {
            Debug.LogWarning("Starting roster count is less than 4.");
        }

        if (count > classCount * classMax)
        {
            Debug.LogWarning("Requested roster exceeds the maximum allowed per class.");
        }

        Dictionary<UnitDefinition, int> numGeneratedClasses = new Dictionary<UnitDefinition, int>();
        List<UnitSpawnData> roster = new List<UnitSpawnData>();

        foreach (UnitDefinition unitClass in unitClassLibrary.UnitClasses)
        {
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(unitClass);
            roster.Add(spawnData);
            numGeneratedClasses[unitClass] = 1;
        }

        while (roster.Count < count)
        {
            UnitDefinition unitClass = GetRandomEligibleClass(numGeneratedClasses, classMax);
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(unitClass);
            roster.Add(spawnData);
            numGeneratedClasses[unitClass]++;
        }

        Shuffle(roster);
        return roster;
    }

    public IReadOnlyList<UnitSpawnData> GenerateUniformRoster(UnitDefinition definition, int count)
    {
        List<UnitSpawnData> roster = new List<UnitSpawnData>();
        if (definition == null || count <= 0)
        {
            return roster;
        }

        for (int i = 0; i < count; i++)
        {
            UnitSpawnData spawnData = unitDataGenerator.GenerateUnitData(definition);
            GrantStartingItems(spawnData, i);
            roster.Add(spawnData);
        }

        return roster;
    }

    private void GrantStartingItems(UnitSpawnData spawnData, int rosterIndex)
    {
        if (rosterIndex == 0 && startingBootEquipment != null)
        {
            spawnData.Equipments.Add(startingBootEquipment);
        }

        if (rosterIndex == 1 && startingGrenadeEquipment != null)
        {
            spawnData.Equipments.Add(startingGrenadeEquipment);
        }

        if (rosterIndex == 2)
        {
            spawnData.Equipments.Add(ResolveGrapple());
        }

        if (rosterIndex == 3)
        {
            spawnData.Equipments.Add(ResolveTeleGun());
        }
    }

    private EquipmentDefinition ResolveGrapple()
    {
        EquipmentDefinition authored = startingGrappleEquipment;
#if UNITY_EDITOR
        if (!HasGrantedAbility(authored))
        {
            authored = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(GrappleAssetPath);
        }
#endif
        if (HasGrantedAbility(authored))
        {
            return authored;
        }

        runtimeGrapple ??= CreateRuntimeGrapple();
        return runtimeGrapple;
    }

    private EquipmentDefinition ResolveTeleGun()
    {
        EquipmentDefinition authored = startingTeleGunEquipment;
#if UNITY_EDITOR
        if (!HasGrantedAbility(authored))
        {
            authored = UnityEditor.AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(TeleGunAssetPath);
        }
#endif
        if (HasGrantedAbility(authored))
        {
            return authored;
        }

        runtimeTeleGun ??= CreateRuntimeTeleGun();
        return runtimeTeleGun;
    }

    private static bool HasGrantedAbility(ItemDefinition item)
    {
        if (item == null)
        {
            return false;
        }

        foreach (AbilityDefinition ability in item.GetGrantedAbilities())
        {
            if (ability != null)
            {
                return true;
            }
        }

        return false;
    }

    private static EquipmentDefinition CreateRuntimeGrapple()
    {
        GrappleAbilityDefinition ability = ScriptableObject.CreateInstance<GrappleAbilityDefinition>();
        ability.Category = AbilityCategory.Free;
        ability.AbilityName = "GRAPPLE";
        ability.Range = 5;

        EquipmentDefinition equipment = ScriptableObject.CreateInstance<EquipmentDefinition>();
        equipment.ItemName = "Grapple";
        equipment.Description =
            "One-shot free action. Pull an enemy up to 5 tiles away along a straight line to the tile in front of you. Blocked by walls and obstacles; void in front yanks them off the map.";
        equipment.GrantedAbilities = new List<AbilityDefinition> { ability };
        return equipment;
    }

    private static EquipmentDefinition CreateRuntimeTeleGun()
    {
        TeleGunAbilityDefinition ability = ScriptableObject.CreateInstance<TeleGunAbilityDefinition>();
        ability.Category = AbilityCategory.Free;
        ability.AbilityName = "TELE-GUN";

        EquipmentDefinition equipment = ScriptableObject.CreateInstance<EquipmentDefinition>();
        equipment.ItemName = "Tele-gun";
        equipment.Description = "Free action. Infinite range, line of sight required. Swap places with the hit target.";
        equipment.GrantedAbilities = new List<AbilityDefinition> { ability };
        return equipment;
    }

    private UnitDefinition GetRandomEligibleClass(Dictionary<UnitDefinition, int> numGeneratedClasses, int classMax)
    {
        List<UnitDefinition> eligibleClasses = new List<UnitDefinition>();

        foreach (UnitDefinition unitClass in unitClassLibrary.UnitClasses)
        {
            if (numGeneratedClasses[unitClass] < classMax)
            {
                eligibleClasses.Add(unitClass);
            }
        }

        if (eligibleClasses.Count == 0)
        {
            Debug.LogWarning("No more eligible classes.");
        }

        int index = UnityEngine.Random.Range(0, eligibleClasses.Count);
        return eligibleClasses[index];
    }

    private void Shuffle(List<UnitSpawnData> roster) // extract to new script
    {
        for (int i = roster.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);

            (roster[i], roster[j]) = (roster[j], roster[i]);
        }
    }
}
