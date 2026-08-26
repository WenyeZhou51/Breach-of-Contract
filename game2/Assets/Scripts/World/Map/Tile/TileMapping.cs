using System;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public class TileMapping
{
    [Header("Source Tile")]
    public TileBase tile;

    [Header("Gameplay Data")]
    public FloorDefinition floor;
    public ObstacleDefinition obstacle;
}
