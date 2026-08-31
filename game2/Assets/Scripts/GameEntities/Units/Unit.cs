using System.Collections.Generic;
using UnityEngine;

public class Unit : GameEntity, ITargetable, IHasTeam, IDamageable
{
    public const int ActionPointsPerTurn = 2;

    private AbilityFactory abilityFactory;

    public HealthComponent healthComponent = new HealthComponent();
    public Team Team { get; private set; }
    public int Vision { get; private set; }
    public int Initiative { get; private set; }
    public int TurnOrder { get; private set; }
    public Vector3Int Facing { get; private set; }
    public bool BlocksAttacksFromFront { get; private set; }
    public int MovementRange { get; private set; }
    public bool HasMoved { get; private set; }
    public bool HasAttacked { get; private set; }
    public bool HasEndedTurn { get; private set; }
    public bool IsHunkered { get; private set; }
    public bool IsStunned { get; private set; }
    public bool IsBurning { get; private set; }
    public bool IsControlled { get; private set; }
    public int TemporaryArmor { get; private set; }
    public bool IsDecoy { get; private set; }
    public int KillsThisCombat { get; private set; }
    public int MaxActionPoints { get; private set; }
    public int RemainingActionPoints { get; private set; }
    public bool IsTurnComplete => HasEndedTurn;
    public event System.Action ActionPointsChanged;
    public UnitDefinition Definition { get; private set; }
    public EnemyBehaviorDefinition BehaviorDefinition { get; private set; }
    public UnitProgressionData ProgressionData { get; private set; }
    public EquipmentComponent Loadout { get; private set; }
    public IReadOnlyList<QuirkDefinition> Quirks => quirks;
    public string RosterId { get; private set; }
    public Weapon EquippedWeapon => Loadout != null ? Loadout.Weapon : null;
    public int Capacity { get; private set; }
    public int UsedCapacity => Loadout == null
        ? 0
        : (Loadout.Weapon != null ? 1 : 0) + Loadout.Augmentations.Count + Loadout.Equipments.Count;
    public int WeaponActionPointCost => EquippedWeapon != null ? EquippedWeapon.ActionPointCost : 1;

    private List<AbilityDefinition> innateAbilityDefs;
    private List<Ability> abilities = new List<Ability>();
    private List<QuirkDefinition> quirks = new List<QuirkDefinition>();

    public IReadOnlyList<Ability> Abilities => abilities;

    public void Initialise(UnitSpawnData entry, AbilityFactory abilityFactory, string name)
    {
        this.abilityFactory = abilityFactory;

        Name = name;
        Definition = entry.Definition;
        Team = entry.Definition.Team;
        Vision = entry.Vision;
        Initiative = entry.Initiative;
        TurnOrder = entry.Initiative;
        Facing = Team == Team.Enemy ? Vector3Int.left : Vector3Int.right;
        BlocksAttacksFromFront = entry.Definition != null && entry.Definition.BlocksAttacksFromFront;
        MovementRange = entry.MovementRange;
        BehaviorDefinition = entry.Definition.EnemyBehavior;
        innateAbilityDefs = entry.Definition.InnateAbilitiesDef;
        RosterId = entry.RosterId;
        IsDecoy = entry.IsDecoy;

        quirks = entry.Quirks != null
            ? new List<QuirkDefinition>(entry.Quirks)
            : new List<QuirkDefinition>();

        healthComponent.Initialise(
            entry.MaxHealth,
            entry.CurrentHealth > 0 ? entry.CurrentHealth : entry.MaxHealth);

        ProgressionData = entry.ProgressionData;
        Loadout = new EquipmentComponent();
        int authoredCapacity = entry.Capacity;
        Capacity = Team == Team.Player
            ? (authoredCapacity > 0 ? authoredCapacity : 3)
            : authoredCapacity;
        MaxActionPoints = ActionPointsPerTurn;
        RemainingActionPoints = MaxActionPoints;
    }

    public void StartTurn()
    {
        HasMoved = false;
        HasAttacked = false;
        HasEndedTurn = false;
        RemainingActionPoints = MaxActionPoints;
        ActionPointsChanged?.Invoke();
    }

    public void SpendActionPoints(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        RemainingActionPoints = Mathf.Max(0, RemainingActionPoints - amount);
        ActionPointsChanged?.Invoke();
    }

    public void OnRoundEnd()
    {
        TemporaryArmor = 0;
    }

    public void RecordKill()
    {
        KillsThisCombat++;
    }

    public void MarkMoved()
    {
        HasMoved = true;
    }

    public void MarkAttacked()
    {
        HasAttacked = true;
    }

    public void MarkTurnEnded()
    {
        HasEndedTurn = true;
    }

    public void SetTurnOrder(int turnOrder)
    {
        TurnOrder = turnOrder;
    }

    public void FaceToward(Vector3Int tile)
    {
        FaceDirection(tile - GridPos);
    }

    public void FaceDirection(Vector3Int delta)
    {
        if (delta.x == 0 && delta.y == 0)
        {
            return;
        }

        Facing = new Vector3Int(Sign(delta.x), Sign(delta.y), 0);
    }

    private static int Sign(int value)
    {
        if (value > 0)
        {
            return 1;
        }

        return value < 0 ? -1 : 0;
    }

    public void MarkHunkered()
    {
        IsHunkered = true;
    }

    public void ClearHunker()
    {
        IsHunkered = false;
    }

    public void MarkStunned()
    {
        IsStunned = true;
    }

    public void ClearStun()
    {
        IsStunned = false;
    }

    public void MarkBurning()
    {
        IsBurning = true;
    }

    public void ClearBurning()
    {
        IsBurning = false;
    }

    public void MarkControlled()
    {
        IsControlled = true;
    }

    public void ClearControlled()
    {
        IsControlled = false;
    }

    public void AddTemporaryArmor(int amount)
    {
        TemporaryArmor += Mathf.Max(0, amount);
    }

    public void RebuildAbilities()
    {
        abilities.Clear();

        AddAbilities(innateAbilityDefs);

        if (Loadout == null)
        {
            return;
        }

        if (Loadout.Weapon != null)
        {
            AddAbilities(Loadout.Weapon.GetAbilities());
        }

        foreach (Augmentation augmentation in Loadout.Augmentations)
        {
            if (augmentation.Definition != null)
            {
                AddAbilities(augmentation.Definition.GetGrantedAbilities());
            }
        }

        foreach (Equipment equipment in Loadout.Equipments)
        {
            if (equipment.Definition != null)
            {
                AddAbilities(equipment.Definition.GetGrantedAbilities());
            }
        }
    }

    private void AddAbilities(IEnumerable<AbilityDefinition> definitions)
    {
        if (definitions == null)
        {
            return;
        }

        foreach (AbilityDefinition abilityDef in definitions)
        {
            if (abilityDef == null)
            {
                continue;
            }

            Ability ability = abilityFactory.CreateAbility(abilityDef);
            if (ability != null)
            {
                abilities.Add(ability);
            }
        }
    }

    public void TakeDamage(int dmgInfo)
    {
        healthComponent.TakeDamage(dmgInfo);
    }

    public int Heal(int amount)
    {
        return healthComponent.Heal(amount);
    }

    public bool TryAddQuirk(QuirkDefinition quirk)
    {
        if (quirk == null || quirks.Contains(quirk))
        {
            return false;
        }

        quirks.Add(quirk);
        MovementRange = Mathf.Max(1, MovementRange + quirk.MovementModifier);
        if (quirk.MaxHealthModifier != 0)
        {
            healthComponent.AdjustMaxHealth(quirk.MaxHealthModifier);
        }

        return true;
    }

    public void AddProgressionPoints(int amount)
    {
        ProgressionData.AddPoints(amount);
    }

    public void AddPendingLevelUp(PendingLevelUp pendingLevelUp)
    {
        ProgressionData.AddPendingLevelUp(pendingLevelUp);
    }
}
