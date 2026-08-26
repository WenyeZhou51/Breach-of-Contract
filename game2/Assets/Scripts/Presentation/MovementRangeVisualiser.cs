using System.Collections.Generic;
using UnityEngine;

public class MovementRangeVisualiser : MonoBehaviour
{
    private GridTileOverlay overlay;

    public void Initialise(GridCoordinateSystem gridCoordinateSystem)
    {
        overlay = new GridTileOverlay(transform, gridCoordinateSystem, 0.06f, false);
    }

    public void Show(IReadOnlyList<Vector3Int> tiles)
    {
        overlay?.Show(tiles, new Color(0.25f, 0.55f, 0.95f, 0.5f));
    }

    public void Clear()
    {
        overlay?.Clear();
    }
}
