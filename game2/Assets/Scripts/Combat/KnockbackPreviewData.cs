using UnityEngine;

public struct KnockbackPreviewData : IPreviewData
{
    public Vector3Int TargetPos;
    public Vector3Int DestinationPos;
    public int LeftoverDamage;
}
