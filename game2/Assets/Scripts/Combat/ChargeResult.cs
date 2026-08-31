using System.Collections.Generic;
using UnityEngine;

public struct ChargeResult
{
    public bool Success;
    public Unit Charger;
    public Vector3Int Origin;
    public Vector3Int Landing;
    public Vector3Int TargetPos;
    public List<Vector3Int> Path;
}
