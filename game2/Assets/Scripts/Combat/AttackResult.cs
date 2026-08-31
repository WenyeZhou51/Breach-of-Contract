using UnityEngine;

public struct AttackResult
{
    public Unit Source;
    public ITargetable Target;
    public float DefBonus;
    public bool Hit;
    public bool Immune;
    public bool IsCrit;
    public bool IgnoresArmor;
    public int FinalDamage;
}
