using UnityEngine;

public interface ITileReachQuery
{
    bool IsTileInReach(Unit user, Vector3Int tile);
}
