using UnityEngine;

[CreateAssetMenu(fileName = "AugmentationDefinition", menuName = "Equipment/AugmentationDefinition")]
public class AugmentationDefinition : ItemDefinition
{
    [Tooltip("When this unit kills an enemy, all living allies heal this much HP.")]
    public int AllyHealOnKill;

    [Tooltip("Can move over allies, enemies, obstacles, and the void. Cannot end the move on those tiles.")]
    public bool GrantsFlight;

    [Tooltip("Weapon attacks against adjacent enemies from behind deal double damage.")]
    public bool CritsAdjacentFromBack;

    [Tooltip("Added to knockback distance this unit deals.")]
    public int ExtraKnockback;

    [Tooltip("Units this unit knocks back also knock back the first unit they hit by this many tiles.")]
    public int RippleKnockback;

    [Tooltip("Incoming damage reduced by this amount, to a minimum of 0. Persistent.")]
    public int Armor;
}
