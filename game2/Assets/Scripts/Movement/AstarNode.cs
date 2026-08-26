using UnityEngine;

public class AstarNode
{
    public readonly Vector3Int pos;

    public int gCost;
    public int hCost;

    public int fCost => gCost + hCost; // total cost

    public AstarNode parent = null;

    public AstarNode(Vector3Int pos) // constructor
    {
        this.pos = pos;
        this.gCost = int.MaxValue;
    }
}
