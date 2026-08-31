using UnityEngine;

public class TeleGunAbility : Ability, IPreviewable, ITileReachQuery
{
    private readonly AbilityValidator abilityValidator;
    private readonly LOSSystem losSystem;
    private readonly MovementSystem movementSystem;
    private readonly EquipmentSystem equipmentSystem;

    public TeleGunAbility(
        TeleGunAbilityDefinition definition,
        AbilityValidator abilityValidator,
        LOSSystem losSystem,
        MovementSystem movementSystem,
        EquipmentSystem equipmentSystem) : base(definition)
    {
        this.abilityValidator = abilityValidator;
        this.losSystem = losSystem;
        this.movementSystem = movementSystem;
        this.equipmentSystem = equipmentSystem;
    }

    public override bool CanExecute(Unit user, AbilityTarget target)
    {
        return
            abilityValidator.IsAbilityAllowed(definition.Category) &&
            abilityValidator.CanUseAction(user, definition.Category) &&
            equipmentSystem.HasRemainingUse(user, definition) &&
            IsValidUnitTarget(user, target) &&
            IsTileInReach(user, target.GridPos);
    }

    public bool IsTileInReach(Unit user, Vector3Int tile)
    {
        if (user == null || tile == user.GridPos)
        {
            return false;
        }

        return losSystem.HasLineOfSight(user.GridPos, tile);
    }

    public override void Execute(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit enemy)
        {
            return;
        }

        movementSystem.Swap(user, enemy);
        user.FaceToward(enemy.GridPos);
        equipmentSystem.SpendUseGranting(user, definition);
    }

    public IPreviewData GetPreview(Unit user, AbilityTarget target)
    {
        Vector3Int otherPos = target.Occupant is Unit enemy ? enemy.GridPos : target.GridPos;
        return new SwapPreviewData
        {
            UserPos = user != null ? user.GridPos : Vector3Int.zero,
            TargetPos = otherPos
        };
    }

    private static bool IsValidUnitTarget(Unit user, AbilityTarget target)
    {
        if (target.Occupant is not Unit other || user == null)
        {
            return false;
        }

        return other != user && other.healthComponent.CurrentHealth > 0;
    }
}
