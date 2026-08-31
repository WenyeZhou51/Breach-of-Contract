using System.Collections.Generic;
using UnityEngine;

public class AstarPathFinder
{
    private readonly GridRegistry gridData;
    private readonly GridGeometry gridGeometry;

    List<AstarNode> open = new List<AstarNode>();
    HashSet<Vector3Int> closed = new HashSet<Vector3Int>();
    Dictionary<Vector3Int, AstarNode> lookUp = new Dictionary<Vector3Int, AstarNode>();

    public AstarPathFinder(GridRegistry gridData, GridGeometry gridGeometry)
    {
        this.gridData = gridData;
        this.gridGeometry = gridGeometry;
    }

    public List<Vector3Int> FindPath(Vector3Int start, Vector3Int end)
    {
        return FindPath(start, end, null, false, 0);
    }

    public List<Vector3Int> FindPath(Vector3Int start, Vector3Int end, Unit mover, bool flying, int flyExpand)
    {
        open.Clear();
        closed.Clear();
        lookUp.Clear();

        AstarNode startNode = new AstarNode(start);
        startNode.gCost = 0;
        startNode.hCost = gridGeometry.OctileInt(start, end);

        open.Add(startNode);
        lookUp[start] = startNode;

        while (open.Count > 0)
        {
            AstarNode currentNode = open[0];

            int lowestF = -1;
            
            foreach (AstarNode node in open)
            {
                if (lowestF < 0 || node.fCost < lowestF)
                {
                    lowestF = node.fCost;
                    currentNode = node;
                }
            }

            if (currentNode.pos == end)
            {
                return BuildPath(currentNode);
            }

            open.Remove(currentNode);
            closed.Add(currentNode.pos);

            List<Vector3Int> neighbours = gridData.GetNeighbours(currentNode.pos);

            foreach (Vector3Int neighbour in neighbours)
            {
                if (closed.Contains(neighbour) || !CanExplore(neighbour, end, mover, flying, flyExpand))
                {
                    continue;
                }

                if (!flying && IsDiagonal(currentNode.pos, neighbour))
                {
                    if (IsCornerBlocked(currentNode.pos, neighbour))
                    {
                        continue;
                    }
                }

                if (!lookUp.TryGetValue(neighbour, out AstarNode neighbourNode))
                {
                    neighbourNode = new AstarNode(neighbour);
                    lookUp[neighbour] = neighbourNode;
                }

                int moveCost = GetMoveCost(currentNode.pos, neighbour);
                int tempGCost = currentNode.gCost + moveCost;

                if (tempGCost < neighbourNode.gCost)
                {
                    neighbourNode.parent = currentNode;
                    neighbourNode.gCost = tempGCost;
                    neighbourNode.hCost = gridGeometry.OctileInt(neighbour, end);

                    if (!open.Contains(neighbourNode))
                    {
                        open.Add(neighbourNode);
                    }
                }
            }
        }
        return new List<Vector3Int>();
    }

    private bool CanExplore(Vector3Int pos, Vector3Int end, Unit mover, bool flying, int flyExpand)
    {
        if (!flying)
        {
            return gridData.IsWalkable(pos);
        }

        if (!gridData.IsInExpandedBounds(pos, flyExpand))
        {
            return false;
        }

        if (pos == end)
        {
            return gridData.CanLand(pos, mover);
        }

        return true;
    }

    private bool IsDiagonal(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);

        return dx == 1 && dy == 1;
    }

    private bool IsCornerBlocked(Vector3Int current, Vector3Int neighbour)
    {
        Vector3Int direction = neighbour - current;

        Vector3Int side1 = new Vector3Int(current.x + direction.x, current.y, 0);
        Vector3Int side2 = new Vector3Int(current.x, current.y + direction.y, 0);

        bool blockSide1 = !gridData.IsWalkable(side1);
        bool blockSide2 = !gridData.IsWalkable(side2);

        return blockSide1 || blockSide2;
    }

    private int GetMoveCost(Vector3Int a, Vector3Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        int baseCost = dx == 1 && dy == 1 ? 14 : 10;
        return baseCost * gridData.GetEnterCost(b);
    }

    /*
    private int Heuristic(Vector3Int start, Vector3Int end)
    {
        int dx = Mathf.Abs(start.x - end.x);
        int dy = Mathf.Abs(start.y - end.y);

        int diagonal = Mathf.Min(dx, dy);
        int straight = Mathf.Abs(dx - dy);

        return diagonal * 14 + straight * 10;
    }
    */

    private List<Vector3Int> BuildPath(AstarNode endNode)
    {
        List<Vector3Int> path = new List<Vector3Int>();

        AstarNode currentNode = endNode;
        
        while (currentNode != null)
        {
            path.Add(currentNode.pos);
            currentNode = currentNode.parent;
        }
        path.Reverse();
        return path;
    }
}
