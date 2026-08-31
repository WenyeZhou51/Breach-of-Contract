using System.Collections.Generic;
using UnityEngine;

public struct ChargePreviewData : IPreviewData
{
    public IReadOnlyList<Vector3Int> Path;
    public Vector3Int TargetPos;
    public Vector3Int KnockbackDestination;
}
