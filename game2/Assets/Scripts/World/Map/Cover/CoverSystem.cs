using UnityEngine;

public class CoverSystem
{
    private readonly GridRegistry gridData;

    public enum OctDirection
    {
        E, NE, N, NW, W, SW, S, SE
    }

    public CoverSystem(GridRegistry gridData)
    {
        this.gridData = gridData;
    }

    public int CalculateDefenseBonus(Vector3Int attacker, Vector3Int defender)
    {
        float angle = GetIncomingAngle(attacker, defender);
        OctDirection incomingDirection = GetIncomingDirection(angle);

        return incomingDirection switch
        {
            OctDirection.N => ResolveNorth(defender),
            OctDirection.S => ResolveSouth(defender),
            OctDirection.E => ResolveEast(defender),
            OctDirection.W => ResolveWest(defender),
            OctDirection.NE => ResolveNorthEast(defender),
            OctDirection.SE => ResolveSouthEast(defender),
            OctDirection.NW => ResolveNorthWest(defender),
            OctDirection.SW => ResolveSouthWest(defender),
            _ => GetCoverValue(CoverType.None)
        };
    }

    private int ResolveNorth(Vector3Int defender)
    {
        CoverData cover = gridData.GetCoverData(defender + Vector3Int.up);
        return GetCoverValue(cover.South);
    }

    private int ResolveSouth(Vector3Int defender)
    {
        CoverData cover = gridData.GetCoverData(defender + Vector3Int.down);
        return GetCoverValue(cover.North);
    }

    private int ResolveEast(Vector3Int defender)
    {
        CoverData cover = gridData.GetCoverData(defender + Vector3Int.right);
        return GetCoverValue(cover.West);
    }

    private int ResolveWest(Vector3Int defender)
    {
        CoverData cover = gridData.GetCoverData(defender + Vector3Int.left);
        return GetCoverValue(cover.East);
    }

    private int ResolveNorthEast(Vector3Int defender)
    {
        CoverData ne = gridData.GetCoverData(defender + new Vector3Int(1, 1, 0));
        CoverData n = gridData.GetCoverData(defender + Vector3Int.up);
        CoverData e = gridData.GetCoverData(defender + Vector3Int.right);

        int diagonal = AverageCover(ne.North, ne.East);
        int orthogonal = AverageCover(n.South, e.West);

        return Mathf.Max(diagonal, orthogonal);
    }

    private int ResolveSouthEast(Vector3Int defender)
    {
        CoverData se = gridData.GetCoverData(defender + new Vector3Int(1, -1, 0));
        CoverData s = gridData.GetCoverData(defender + Vector3Int.down);
        CoverData e = gridData.GetCoverData(defender + Vector3Int.right);

        int diagonal = AverageCover(se.South, se.East);
        int orthogonal = AverageCover(s.North, e.West);

        return Mathf.Max(diagonal, orthogonal);
    }

    private int ResolveNorthWest(Vector3Int defender)
    {
        CoverData nw = gridData.GetCoverData(defender + new Vector3Int(-1, 1, 0));
        CoverData n = gridData.GetCoverData(defender + Vector3Int.up);
        CoverData w = gridData.GetCoverData(defender + Vector3Int.left);

        int diagonal = AverageCover(nw.North, nw.West);
        int orthogonal = AverageCover(n.South, w.East);

        return Mathf.Max(diagonal, orthogonal);
    }

    private int ResolveSouthWest(Vector3Int defender)
    {
        CoverData sw = gridData.GetCoverData(defender + new Vector3Int(-1, -1, 0));
        CoverData s = gridData.GetCoverData(defender + Vector3Int.down);
        CoverData w = gridData.GetCoverData(defender + Vector3Int.left);

        int diagonal = AverageCover(sw.South, sw.West);
        int orthogonal = AverageCover(s.North, w.East);

        return Mathf.Max(diagonal, orthogonal);
    }

    private float GetIncomingAngle(Vector3Int attacker, Vector3Int defender)
    {
        Vector3 delta = defender - attacker;
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;

        if (angle < 0)
        {
            angle += 360f;
        }

        return angle;
    }

    private OctDirection GetIncomingDirection(float angle)
    {
        angle %= 360f;

        if (angle < 0)
        {
            angle += 360f;
        }

        if (angle < 30f || angle >= 330f)
            return OctDirection.W;
        if (angle < 60f)
            return OctDirection.SW;
        if (angle < 120f)
            return OctDirection.S;
        if (angle < 150f)
            return OctDirection.SE;
        if (angle < 210f)
            return OctDirection.E;
        if (angle < 240f)
            return OctDirection.NE;
        if (angle < 300f)
            return OctDirection.N;
        return OctDirection.NW;
    }

    private int GetCoverValue(CoverType cover)
    {
        return cover switch
        {
            CoverType.None => 0,
            CoverType.Low => 20,
            CoverType.High => 40,
            _ => 0
        };
    }

    private int AverageCover(CoverType a, CoverType b)
    {
        return Mathf.RoundToInt((GetCoverValue(a) + GetCoverValue(b)) * 0.5f);
    }
}
