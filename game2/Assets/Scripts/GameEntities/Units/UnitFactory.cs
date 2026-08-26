public class UnitFactory
{
    private readonly AbilityFactory abilityFactory;
    private readonly EquipmentSystem equipmentSystem;

    private int unitCounter = 0;

    public UnitFactory(AbilityFactory abilityFactory, EquipmentSystem equipmentSystem)
    {
        this.abilityFactory = abilityFactory;
        this.equipmentSystem = equipmentSystem;
    }

    public Unit CreateUnit(UnitSpawnData entry)
    {
        Unit unit = new Unit();

        unitCounter++;
        string name = $"{entry.Definition.ClassName}_{unitCounter}";

        unit.Initialise(entry, abilityFactory, name);
        equipmentSystem.ApplySpawnLoadout(unit, entry);

        return unit;
    }
}
