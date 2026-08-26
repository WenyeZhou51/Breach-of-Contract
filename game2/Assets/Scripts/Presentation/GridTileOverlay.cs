using System.Collections.Generic;
using UnityEngine;

public sealed class GridTileOverlay
{
    private readonly Transform root;
    private readonly GridCoordinateSystem grid;
    private readonly float yOffset;
    private readonly bool border;
    private readonly List<GameObject> pool = new List<GameObject>();
    private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    private int used;

    public GridTileOverlay(Transform parent, GridCoordinateSystem grid, float yOffset, bool border)
    {
        this.grid = grid;
        this.yOffset = yOffset;
        this.border = border;
        GameObject rootObject = new GameObject(border ? "TileBorderOverlay" : "TileFillOverlay");
        rootObject.transform.SetParent(parent, false);
        root = rootObject.transform;
    }

    public void Show(IReadOnlyList<Vector3Int> tiles, Color color)
    {
        Clear();
        if (tiles == null || grid == null)
        {
            return;
        }

        float size = Mathf.Max(0.05f, grid.CellSize * (border ? 0.99f : 0.92f));
        Texture texture = border ? PresentationMaterials.RingTexture() : PresentationMaterials.WhiteTexture();
        for (int i = 0; i < tiles.Count; i++)
        {
            GameObject tile = Rent();
            tile.transform.position = grid.GridToWorld(tiles[i]) + Vector3.up * yOffset;
            tile.transform.localScale = new Vector3(size, 1f, size);
            MeshRenderer renderer = tile.GetComponent<MeshRenderer>();
            PresentationMaterials.ApplyBlock(renderer, block, color, texture);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < pool.Count; i++)
        {
            if (pool[i] != null)
            {
                pool[i].SetActive(false);
            }
        }

        used = 0;
    }

    private GameObject Rent()
    {
        GameObject tile;
        if (used < pool.Count)
        {
            tile = pool[used];
        }
        else
        {
            tile = new GameObject(border ? "BorderTile" : "FillTile");
            tile.transform.SetParent(root, false);
            MeshFilter filter = tile.AddComponent<MeshFilter>();
            filter.sharedMesh = PresentationMaterials.WorldQuad();
            MeshRenderer renderer = tile.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = border
                ? PresentationMaterials.SharedTileBorder()
                : PresentationMaterials.SharedTileFill();
            pool.Add(tile);
        }

        used++;
        tile.SetActive(true);
        return tile;
    }
}
