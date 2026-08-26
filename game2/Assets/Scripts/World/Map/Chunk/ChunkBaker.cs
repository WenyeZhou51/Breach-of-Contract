#if UNITY_EDITOR
using System.Xml.Linq;
using Unity.VisualScripting;
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.WSA;

public class ChunkBaker
{
    public static ChunkDefinition BakeChunk(Tilemap tilemap, string chunkName, TileLibrary tileLibrary)
    {
        int width = 24;
        int height = 24;
        
        ChunkDefinition chunkDef = ScriptableObject.CreateInstance<ChunkDefinition>();

        chunkDef.Name = chunkName;
        chunkDef.Width = width;
        chunkDef.Height = height;
        chunkDef.Tiles = new TileDefinition[width * height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);

                TileBase unityTile = tilemap.GetTile(pos);

                chunkDef.Tiles[(y * width) + x] = ConvertTile(unityTile, tileLibrary);
            }
        }

#if UNITY_EDITOR
        AssetDatabase.CreateAsset(chunkDef, $"Assets/Chunks/{chunkName}.asset");
        AssetDatabase.SaveAssets();
#endif

        return chunkDef;
    }

    private static TileDefinition ConvertTile(TileBase unityTile, TileLibrary tileLibrary)
    {
        return tileLibrary.GetTileDefinition(unityTile);
    }
}
