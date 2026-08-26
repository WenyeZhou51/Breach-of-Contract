using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class GridGeometry
{
    private readonly Dictionary<int, Vector3Int[]> rangeMasks;

    public GridGeometry(int maxRange)
    {
        this.rangeMasks = GenerateRangeMasks(maxRange);
    }

    public int OctileInt(Vector3Int start, Vector3Int end)
    {
        int dx = Mathf.Abs(start.x - end.x);
        int dy = Mathf.Abs(start.y - end.y);

        int diagonal = Mathf.Min(dx, dy);
        int straight = Mathf.Abs(dx - dy);

        return diagonal * 14 + straight * 10;
    }

    public float Octile(Vector3Int start, Vector3Int end)
    {
        int dx = Mathf.Abs(start.x - end.x);
        int dy = Mathf.Abs(start.y - end.y);

        int diagonal = Mathf.Min(dx, dy);
        int straight = Mathf.Abs(dx - dy);

        return diagonal * 1.4f + straight;
    }

    public int Chebyshev(Vector3Int start, Vector3Int end)
    {
        return Mathf.Max(Mathf.Abs(start.x - end.x), Mathf.Abs(start.y - end.y));
    }

    public IEnumerable<Vector3Int> GetTilesInChebyshev(Vector3Int origin, int radius)
    {
        int range = Mathf.Max(0, radius);

        for (int x = -range; x <= range; x++)
        {
            for (int y = -range; y <= range; y++)
            {
                yield return origin + new Vector3Int(x, y, 0);
            }
        }
    }

    public IEnumerable<Vector3Int> GetTilesInRange(Vector3Int origin, int range)
    {
        foreach (Vector3Int offset in rangeMasks[range])
        {
            yield return origin + offset;
        }
    }

    private Dictionary<int, Vector3Int[]> GenerateRangeMasks(int maxRange)
    {
        Dictionary<int, List<Vector3Int>> tempMasks = new Dictionary<int, List<Vector3Int>>();

        for (int range = 0; range <= maxRange; range++)
        {
            tempMasks[range] = new List<Vector3Int>();
        }

        for (int x = -maxRange; x <= maxRange; x++)
        {
            for (int y = -maxRange; y <= maxRange; y++)
            {
                Vector3Int offset = new Vector3Int(x, y, 0);

                float distance = Octile(Vector3Int.zero, offset);

                int rounded = Mathf.CeilToInt(distance);

                for(int range = rounded; range <= maxRange; range++)
                {
                    tempMasks[range].Add(offset);
                }
            }
        }

        return tempMasks.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.ToArray());
    }
}
