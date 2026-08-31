#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One-shot repair for equipment combat buttons. Menu command only.
/// Do not hook this to OnPostprocessAllAssets; saving these assets from an
/// importer reimports them forever.
/// </summary>
public static class EquipmentHudAuthoring
{
    private const string SmokeLauncherPath = "Assets/Scripts/Equipment/SmokeLauncher.asset";
    private const string SmokeGrenadePath = "Assets/Scripts/Equipment/SmokeGrenade.asset";
    private const string FireGrenadePath = "Assets/Scripts/Equipment/FireGrenade.asset";
    private const string ShockGrenadePath = "Assets/Scripts/Equipment/ShockGrenade.asset";
    private const string PanicPlatingPath = "Assets/Scripts/Equipment/PanicPlating.asset";
    private const string PsionicCorePath = "Assets/Scripts/Equipment/PsionicCore.asset";

    private const string SmokeLauncherAbilityPath = "Assets/Scripts/Abilities/smokeLauncherAbility.asset";
    private const string SmokeGrenadeAbilityPath = "Assets/Scripts/Abilities/smokeGrenadeAbility.asset";
    private const string FireGrenadeAbilityPath = "Assets/Scripts/Abilities/fireGrenadeAbility.asset";
    private const string ShockGrenadeAbilityPath = "Assets/Scripts/Abilities/shockGrenadeAbility.asset";
    private const string PanicPlatingAbilityPath = "Assets/Scripts/Abilities/panicPlatingAbility.asset";
    private const string PsionicCoreAbilityPath = "Assets/Scripts/Abilities/psionicCoreAbility.asset";

    private const string SmokeEffectPath = "Assets/Scripts/World/Map/Tile/smokeTileEffect.asset";
    private const string BurnEffectPath = "Assets/Scripts/World/Map/Tile/burnTileEffect.asset";

    private static bool binding;

    [MenuItem("Breach of Contract/Bind Equipment HUD")]
    public static void BindEquipmentHud()
    {
        if (binding)
        {
            return;
        }

        binding = true;
        try
        {
            BindEquipmentHudUnchecked();
        }
        finally
        {
            binding = false;
        }
    }

    private static void BindEquipmentHudUnchecked()
    {
        bool dirty = false;
        TileEffectDefinition smoke =
            AssetDatabase.LoadAssetAtPath<TileEffectDefinition>(SmokeEffectPath);
        TileEffectDefinition burn =
            AssetDatabase.LoadAssetAtPath<TileEffectDefinition>(BurnEffectPath);

        TileEffectAbilityDefinition smokeLauncher =
            AssetDatabase.LoadAssetAtPath<TileEffectAbilityDefinition>(SmokeLauncherAbilityPath);
        TileEffectAbilityDefinition smokeGrenade =
            AssetDatabase.LoadAssetAtPath<TileEffectAbilityDefinition>(SmokeGrenadeAbilityPath);
        TileEffectAbilityDefinition fireGrenade =
            AssetDatabase.LoadAssetAtPath<TileEffectAbilityDefinition>(FireGrenadeAbilityPath);
        ShockGrenadeAbilityDefinition shockGrenade =
            AssetDatabase.LoadAssetAtPath<ShockGrenadeAbilityDefinition>(ShockGrenadeAbilityPath);
        PanicPlatingAbilityDefinition panicPlating =
            AssetDatabase.LoadAssetAtPath<PanicPlatingAbilityDefinition>(PanicPlatingAbilityPath);
        PsionicCoreAbilityDefinition psionicCore =
            AssetDatabase.LoadAssetAtPath<PsionicCoreAbilityDefinition>(PsionicCoreAbilityPath);

        dirty |= Commit(smokeLauncher, ConfigureTileEffect(smokeLauncher, "SMOKE LAUNCHER", HudIconType.Smoke, 6, 0, smoke));
        dirty |= Commit(smokeGrenade, ConfigureTileEffect(smokeGrenade, "SMOKE GRENADE", HudIconType.Smoke, 5, 1, smoke));
        dirty |= Commit(fireGrenade, ConfigureTileEffect(fireGrenade, "FIRE GRENADE", HudIconType.Fire, 5, 1, burn));
        dirty |= Commit(shockGrenade, ConfigureShock(shockGrenade));
        dirty |= Commit(panicPlating, ConfigurePanic(panicPlating));
        dirty |= Commit(psionicCore, ConfigurePsionic(psionicCore));

        dirty |= BindEquipment(SmokeLauncherPath, smokeLauncher, HudIconType.Smoke);
        dirty |= BindEquipment(SmokeGrenadePath, smokeGrenade, HudIconType.Smoke);
        dirty |= BindEquipment(FireGrenadePath, fireGrenade, HudIconType.Fire);
        dirty |= BindEquipment(ShockGrenadePath, shockGrenade, HudIconType.Shock);
        dirty |= BindEquipment(PanicPlatingPath, panicPlating, HudIconType.Armor);
        dirty |= BindEquipment(PsionicCorePath, psionicCore, HudIconType.Psionic);

        dirty |= StampExistingHudIcons();
        if (dirty)
        {
            AssetDatabase.SaveAssets();
        }
    }

    private static bool Commit(ScriptableObject asset, bool changed)
    {
        if (asset == null || !changed)
        {
            return false;
        }

        EditorUtility.SetDirty(asset);
        return true;
    }

    private static bool ConfigureTileEffect(
        TileEffectAbilityDefinition ability,
        string name,
        HudIconType icon,
        int throwRange,
        int radius,
        TileEffectDefinition effect)
    {
        if (ability == null)
        {
            return false;
        }

        bool dirty = false;
        dirty |= Set(ref ability.Category, AbilityCategory.Attack);
        dirty |= Set(ref ability.AbilityName, name);
        dirty |= Set(ref ability.HudIcon, icon);
        dirty |= Set(ref ability.ThrowRange, throwRange);
        dirty |= Set(ref ability.Radius, radius);
        dirty |= Set(ref ability.RequiresLineOfSight, true);
        dirty |= SetObject(ref ability.Effect, effect);
        return dirty;
    }

    private static bool ConfigureShock(ShockGrenadeAbilityDefinition ability)
    {
        if (ability == null)
        {
            return false;
        }

        bool dirty = false;
        dirty |= Set(ref ability.Category, AbilityCategory.Attack);
        dirty |= Set(ref ability.AbilityName, "SHOCK GRENADE");
        dirty |= Set(ref ability.HudIcon, HudIconType.Shock);
        dirty |= Set(ref ability.ThrowRange, 5);
        dirty |= Set(ref ability.KnockbackDistance, 1);
        dirty |= Set(ref ability.RequiresLineOfSight, true);
        return dirty;
    }

    private static bool ConfigurePanic(PanicPlatingAbilityDefinition ability)
    {
        if (ability == null)
        {
            return false;
        }

        bool dirty = false;
        dirty |= Set(ref ability.Category, AbilityCategory.Attack);
        dirty |= Set(ref ability.AbilityName, "PANIC PLATING");
        dirty |= Set(ref ability.HudIcon, HudIconType.Armor);
        dirty |= Set(ref ability.ArmorBonus, 2);
        return dirty;
    }

    private static bool ConfigurePsionic(PsionicCoreAbilityDefinition ability)
    {
        if (ability == null)
        {
            return false;
        }

        bool dirty = false;
        dirty |= Set(ref ability.Category, AbilityCategory.Attack);
        dirty |= Set(ref ability.AbilityName, "PSIONIC CORE");
        dirty |= Set(ref ability.HudIcon, HudIconType.Psionic);
        dirty |= Set(ref ability.Range, 6);
        dirty |= Set(ref ability.RequiresLineOfSight, true);
        return dirty;
    }

    private static bool BindEquipment(
        string equipmentPath,
        AbilityDefinition ability,
        HudIconType icon)
    {
        EquipmentDefinition equipment =
            AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(equipmentPath);
        if (equipment == null || ability == null)
        {
            return false;
        }

        bool dirty = false;
        dirty |= Set(ref equipment.HudIcon, icon);

        if (equipment.GrantedAbilities == null)
        {
            equipment.GrantedAbilities = new List<AbilityDefinition>();
            dirty = true;
        }

        if (equipment.GrantedAbilities.Count != 1 ||
            equipment.GrantedAbilities[0] != ability)
        {
            equipment.GrantedAbilities = new List<AbilityDefinition> { ability };
            dirty = true;
        }

        if (dirty)
        {
            EditorUtility.SetDirty(equipment);
        }

        return dirty;
    }

    private static bool StampExistingHudIcons()
    {
        bool dirty = false;
        dirty |= StampAbility("Assets/Scripts/Abilities/hunkerAbility.asset", HudIconType.Hunker);
        dirty |= StampAbility("Assets/Scripts/Abilities/kickAbility.asset", HudIconType.Kick);
        dirty |= StampAbility("Assets/Scripts/Abilities/grenadeAbility.asset", HudIconType.Grenade);
        dirty |= StampAbility("Assets/Scripts/Abilities/flashbangAbility.asset", HudIconType.Flashbang);
        dirty |= StampAbility("Assets/Scripts/Abilities/grappleAbility.asset", HudIconType.Grapple);
        dirty |= StampAbility("Assets/Scripts/Abilities/teleGunAbility.asset", HudIconType.TeleGun);
        dirty |= StampAbility("Assets/Scripts/Abilities/backMortarAbility.asset", HudIconType.BackMortar);
        dirty |= StampAbility("Assets/Scripts/Abilities/chronosphereAbility.asset", HudIconType.Chronosphere);
        dirty |= StampAbility("Assets/Scripts/Abilities/beaconAbility.asset", HudIconType.Beacon);

        dirty |= StampItem("Assets/Scripts/Equipment/TheBoot.asset", HudIconType.Kick);
        dirty |= StampItem("Assets/Scripts/Equipment/FragGrenade.asset", HudIconType.Grenade);
        dirty |= StampItem("Assets/Scripts/Equipment/Flashbang.asset", HudIconType.Flashbang);
        dirty |= StampItem("Assets/Scripts/Equipment/Grapple.asset", HudIconType.Grapple);
        dirty |= StampItem("Assets/Scripts/Equipment/TeleGun.asset", HudIconType.TeleGun);
        dirty |= StampItem("Assets/Scripts/Equipment/BackMortar.asset", HudIconType.BackMortar);
        dirty |= StampItem("Assets/Scripts/Equipment/Chronosphere.asset", HudIconType.Chronosphere);
        dirty |= StampItem("Assets/Scripts/Equipment/MBeacon.asset", HudIconType.Beacon);
        return dirty;
    }

    private static bool StampAbility(string path, HudIconType icon)
    {
        AbilityDefinition ability = AssetDatabase.LoadAssetAtPath<AbilityDefinition>(path);
        if (ability == null || ability.HudIcon == icon)
        {
            return false;
        }

        ability.HudIcon = icon;
        EditorUtility.SetDirty(ability);
        return true;
    }

    private static bool StampItem(string path, HudIconType icon)
    {
        ItemDefinition item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
        if (item == null || item.HudIcon == icon)
        {
            return false;
        }

        item.HudIcon = icon;
        EditorUtility.SetDirty(item);
        return true;
    }

    private static bool Set<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        return true;
    }

    private static bool SetObject<T>(ref T field, T value) where T : UnityEngine.Object
    {
        if (field == value)
        {
            return false;
        }

        field = value;
        return true;
    }
}
#endif
