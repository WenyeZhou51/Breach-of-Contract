using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "TileLibrary", menuName = "Libraries/TileLibrary")]
public class TileLibrary: ScriptableObject
{
    [SerializeField] private List<TileMapping> tileMappings = new List<TileMapping>(); // use dict later?

    public TileMapping GetMapping(TileBase tile)
    {
        if (tile == null)
        {
            return null;
        }
        
        foreach (TileMapping mapping in tileMappings)
        {
            if (mapping.tile == tile)
            {
                return mapping;
            }
        }

        Debug.LogError($"TileLibrary: No mapping found for tile '{tile.name}'");

        return null;
    }

    public TileDefinition GetTileDefinition(TileBase tile)
    {
        TileMapping mapping = GetMapping(tile);
        if (mapping == null)
        {
            return new TileDefinition
            {
                floor = null,
                obstacle = null
            };
        }

        return new TileDefinition
        {
            floor = mapping.floor,
            obstacle = mapping.obstacle
        };
    }
}
