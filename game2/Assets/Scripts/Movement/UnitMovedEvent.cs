using System.Collections.Generic;
using UnityEngine;

public struct UnitMovedEvent
{
    public Unit Unit;
    public List<Vector3Int> GridPath;

    public UnitMovedEvent(Unit unit, List<Vector3Int> path)
    {
        Unit = unit;
        GridPath = path;
    }
}
