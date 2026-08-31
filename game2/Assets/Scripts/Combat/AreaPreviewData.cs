using System.Collections.Generic;
using UnityEngine;

public struct AreaPreviewData : IPreviewData
{
    public Vector3Int Origin;
    public List<Vector3Int> Tiles;
    public Color Color;
}
