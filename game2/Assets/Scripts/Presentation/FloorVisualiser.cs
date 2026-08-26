using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.WSA;
using static UnityEditor.PlayerSettings;

public class FloorVisualiser : MonoBehaviour
{
    [SerializeField] private Tilemap floorTilemap;

    private GridRegistry gridRegistry;

    public void Initialise(GridRegistry gridRegistry)
    {
        this.gridRegistry = gridRegistry;
    }

    public void Refresh()
    {
        floorTilemap.ClearAllTiles();

        foreach (var kvp in gridRegistry.GetAllTiles())
        {
            Vector3Int pos = kvp.Key;
            TileData data = kvp.Value;

            RenderTile(pos, data);
        }
    }

    public void RenderTile(Vector3Int pos, TileData tileData)
    {
        if (tileData.Floor != null)
        {
            floorTilemap.SetTile(pos, tileData.Floor.tile);
        }
    }

    public void Clear()
    {
        floorTilemap.ClearAllTiles();
    }
}
