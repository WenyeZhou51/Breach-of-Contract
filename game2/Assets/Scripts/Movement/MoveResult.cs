using System.Collections.Generic;
using UnityEngine;

public struct MoveResult
{
    public bool Success;
    public float Cost;
    public Unit Mover;
    public Vector3Int Target;
    public List<Vector3Int> Path;

    public static MoveResult Fail()
    {
        return new MoveResult
        {
            Success = false,
            Path = new List<Vector3Int>(),
            Cost = 0
        };
    }
}
