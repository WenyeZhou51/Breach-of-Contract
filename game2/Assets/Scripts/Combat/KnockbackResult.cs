using System.Collections.Generic;
using UnityEngine;

public struct KnockbackResult
{
    public Unit Target;
    public Vector3Int Origin;
    public Vector3Int Destination;
    public Vector3Int Direction;
    public List<Vector3Int> Path;
    public List<KnockbackResult> Cascades;
    public int Travelled;
    public int LeftoverDistance;
    public bool FellIntoVoid;
    public Vector3Int VoidPosition;
}
