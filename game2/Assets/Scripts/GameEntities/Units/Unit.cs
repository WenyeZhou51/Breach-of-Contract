using System.Collections.Generic;

public class Unit : GameEntity, ITargetable, IHasTeam, IDamageable
{
    private AbilityFactory abilityFactory;

    public HealthComponent healthComponent = new HealthComponent();
    public Team Team { get; private set; }
    public int Vision { get; private set; }
    public int Initiative { get; private set; }
    public int MovementRange { get; private set; }
    public bool HasMoved { get; private set; }
    public bool HasAttacked { get; private set; }
    public bool HasEndedTurn { get; private set; }
    public bool IsHunkered { get; private set; }
    public bool IsTurnComplete => HasAttacked || HasEndedTurn;
    public UnitDefinition Definition { get; private set; }
    public EnemyBehaviorDefinition BehaviorDefinition { get; private set; }
    public UnitProgressionData ProgressionData { get; private set; }
    public EquipmentComponent Loadout { get; private set; }
    public Weapon EquippedWeapon => Loadout != null ? Loadout.Weapon : null;

    private List<AbilityDefinition> innateAbilityDefs;
    private List<Ability> abilities = new List<Ability>();

    public IReadOnlyList<Ability> Abilities => abilities;

    public void Initialise(UnitSpawnData entry, AbilityFactory abilityFactory, string name)
    {
        this.abilityFactory = abilityFactory;

        Name = name;
        Definition = entry.Definition;
        Team = entry.Definition.Team;
        Vision = entry.Vision;
        Initiative = entry.Initiative;
        MovementRange = entry.MovementRange;
        BehaviorDefinition = entry.Definition.EnemyBehavior;
        innateAbilityDefs = entry.Definition.InnateAbilitiesDef;

        healthComponent.Initialise(entry.MaxHealth);

        ProgressionData = entry.ProgressionData;
        Loadout = new EquipmentComponent();
    }

    public void StartTurn()
    {
        HasMoved = false;
        HasAttacked = false;
        HasEndedTurn = false;
    }

    public void OnRoundEnd()
    {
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

    public void MarkHunkered()
    {
        IsHunkered = true;
    }

    public void ClearHunker()
    {
        IsHunkered = false;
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

        foreach (Consumable consumable in Loadout.Consumables)
        {
            if (consumable.Charges > 0 && consumable.Definition != null)
            {
                AddAbilities(consumable.Definition.GetGrantedAbilities());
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

    public void AddProgressionPoints(int amount)
    {
        ProgressionData.AddPoints(amount);
    }

    public void AddPendingLevelUp(PendingLevelUp pendingLevelUp)
    {
        ProgressionData.AddPendingLevelUp(pendingLevelUp);
    }
}
