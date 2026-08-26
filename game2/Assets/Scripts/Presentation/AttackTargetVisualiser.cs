using System.Collections.Generic;
using UnityEngine;

public class AttackTargetVisualiser : MonoBehaviour
{
    private GridTileOverlay reachOverlay;
    private GridTileOverlay targetOverlay;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        reachOverlay = new GridTileOverlay(transform, gridCoordinateSystem, 0.07f, true);
        targetOverlay = new GridTileOverlay(transform, gridCoordinateSystem, 0.08f, false);
    }

    public void Show(IReadOnlyList<Vector3Int> reachTiles, IReadOnlyList<Vector3Int> targetTiles)
    {
        reachOverlay?.Show(reachTiles, new Color(1f, 0.88f, 0.1f, 0.95f));
        targetOverlay?.Show(targetTiles, new Color(0.86f, 0.12f, 0.1f, 0.72f));
    }

    public void Clear()
    {
        reachOverlay?.Clear();
        targetOverlay?.Clear();
    }
}
