using UnityEngine;

public struct PullResult
{
    public bool Success;
    public Unit Target;
    public Vector3Int Origin;
    public Vector3Int Destination;
    public bool FellIntoVoid;
    public Vector3Int VoidPosition;
}
