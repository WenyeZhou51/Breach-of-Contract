using UnityEngine;

public struct AttackTargetPreviewData : IPreviewData
{
    public Unit Source;
    public AbilityTarget Target;
    public int MinDamage;
    public int MaxDamage;
    public bool Immune;
    public bool IsCrit;
}
