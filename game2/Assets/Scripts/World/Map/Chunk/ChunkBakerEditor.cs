#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using static UnityEngine.GraphicsBuffer;

[CustomEditor(typeof(Tilemap))]
public class ChunkBakerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        if (GUILayout.Button("Bake Chunk"))
        {
            var tilemap = (Tilemap)target;
            var source = tilemap.GetComponent<ChunkSource>();

            if (source == null || source.tileLibrary == null)
            {
                Debug.LogError("Missing ChunkSource or TileLibrary on Tilemap object.");
                return;
            }


            ChunkBaker.BakeChunk(tilemap, tilemap.name, source.tileLibrary);
        }
    }
}
#endif
