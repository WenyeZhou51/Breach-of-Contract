#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class ChunkMapEditorWindow : EditorWindow
{
    private enum Brush
    {
        Void,
        Floor,
        Water,
        Wall,
        Cover,
        Barrel,
        Spawn
    }

    private ChunkDefinition chunk;
    private ChunkLibrary chunkLibrary;
    private FloorDefinition floorDefinition;
    private FloorDefinition waterDefinition;
    private ObstacleDefinition wallDefinition;
    private ObstacleDefinition coverDefinition;
    private ObstacleDefinition barrelDefinition;
    private EncounterDefinition encounterDefinition;

    private Brush brush = Brush.Floor;
    private int barrelDamage = 3;
    private int barrelRadius = 1;
    private int cellSize = 22;
    private Vector2 scroll;
    private bool painting;
    private Brush paintBrush;

    [MenuItem("Breach of Contract/Map Editor")]
    public static void Open()
    {
        ChunkMapEditorWindow window = GetWindow<ChunkMapEditorWindow>("Map Editor");
        window.minSize = new Vector2(720f, 520f);
        window.LoadDefaults();
    }

    private void OnEnable()
    {
        LoadDefaults();
    }

    private void LoadDefaults()
    {
        if (floorDefinition == null)
        {
            floorDefinition = Load<FloorDefinition>("Assets/Scripts/World/Map/Tile/testFloor.asset");
        }

        if (waterDefinition == null)
        {
            waterDefinition = Load<FloorDefinition>("Assets/Scripts/World/Map/Tile/waterFloor.asset");
        }

        if (wallDefinition == null)
        {
            wallDefinition = Load<ObstacleDefinition>("Assets/Scripts/World/Map/Tile/testWall.asset");
        }

        if (coverDefinition == null)
        {
            coverDefinition = Load<ObstacleDefinition>("Assets/Scripts/World/Map/Cover/testCover.asset");
        }

        if (barrelDefinition == null)
        {
            barrelDefinition = Load<ObstacleDefinition>("Assets/Scripts/World/Map/Tile/explosiveBarrel.asset");
        }

        if (chunkLibrary == null)
        {
            chunkLibrary = Load<ChunkLibrary>("Assets/Scripts/World/Map/Chunk/ChunkLibrary.asset");
        }

        if (encounterDefinition == null)
        {
            encounterDefinition = Load<EncounterDefinition>("Assets/Scripts/Encounters/testEncounter.asset");
        }
    }

    private static T Load<T>(string path) where T : Object
    {
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }

    private void OnGUI()
    {
        DrawToolbar();
        EditorGUILayout.Space(6f);
        using (new EditorGUILayout.HorizontalScope())
        {
            DrawPalette();
            DrawGrid();
        }

        HandlePaint();
    }

    private void DrawToolbar()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Chunk", EditorStyles.boldLabel);
            chunk = (ChunkDefinition)EditorGUILayout.ObjectField("Asset", chunk, typeof(ChunkDefinition), false);
            chunkLibrary = (ChunkLibrary)EditorGUILayout.ObjectField("Chunk Library", chunkLibrary, typeof(ChunkLibrary), false);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("New Chunk", GUILayout.Width(110f)))
                {
                    CreateChunk();
                }

                using (new EditorGUI.DisabledScope(chunk == null))
                {
                    if (GUILayout.Button("Save", GUILayout.Width(80f)))
                    {
                        SaveChunk();
                    }

                    if (GUILayout.Button("Add To Library", GUILayout.Width(120f)))
                    {
                        AddToLibrary();
                    }
                }
            }

            if (chunk == null)
            {
                EditorGUILayout.HelpBox(
                    "Create or select a ChunkDefinition. Unpainted cells are void: units knocked into them fall and die.",
                    MessageType.Info);
                return;
            }

            chunk.Name = EditorGUILayout.TextField("Name", chunk.Name);
            chunk.Type = (ChunkType)EditorGUILayout.EnumPopup("Type", chunk.Type);
            encounterDefinition = (EncounterDefinition)EditorGUILayout.ObjectField(
                "Encounter",
                encounterDefinition,
                typeof(EncounterDefinition),
                false);

            int width = EditorGUILayout.IntSlider("Width", chunk.Width, 4, 48);
            int height = EditorGUILayout.IntSlider("Height", chunk.Height, 4, 48);
            if (width != chunk.Width || height != chunk.Height)
            {
                Undo.RecordObject(chunk, "Resize Chunk");
                chunk.Resize(width, height);
                EditorUtility.SetDirty(chunk);
            }

            if (chunk.Tiles == null || chunk.Tiles.Length != chunk.Width * chunk.Height)
            {
                chunk.Resize(Mathf.Max(1, chunk.Width), Mathf.Max(1, chunk.Height));
            }
        }
    }

    private void DrawPalette()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(240f)))
        {
            EditorGUILayout.LabelField("Palette", EditorStyles.boldLabel);
            brush = (Brush)GUILayout.SelectionGrid((int)brush, System.Enum.GetNames(typeof(Brush)), 1);

            EditorGUILayout.Space(8f);
            floorDefinition = (FloorDefinition)EditorGUILayout.ObjectField("Floor", floorDefinition, typeof(FloorDefinition), false);
            waterDefinition = (FloorDefinition)EditorGUILayout.ObjectField("Water", waterDefinition, typeof(FloorDefinition), false);
            wallDefinition = (ObstacleDefinition)EditorGUILayout.ObjectField("Wall", wallDefinition, typeof(ObstacleDefinition), false);
            coverDefinition = (ObstacleDefinition)EditorGUILayout.ObjectField("Cover", coverDefinition, typeof(ObstacleDefinition), false);
            barrelDefinition = (ObstacleDefinition)EditorGUILayout.ObjectField("Barrel", barrelDefinition, typeof(ObstacleDefinition), false);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("Barrel explosion", EditorStyles.boldLabel);
            barrelDamage = EditorGUILayout.IntField("Damage", Mathf.Max(0, barrelDamage));
            barrelRadius = EditorGUILayout.IntField("Radius (Chebyshev)", Mathf.Max(0, barrelRadius));
            EditorGUILayout.HelpBox("Radius 1 is a 3x3 blast. Each painted barrel stores these values.", MessageType.None);

            EditorGUILayout.Space(6f);
            cellSize = EditorGUILayout.IntSlider("Cell Size", cellSize, 12, 36);
            EditorGUILayout.LabelField("LMB paint  ·  RMB void  ·  drag to paint");
        }
    }

    private void DrawGrid()
    {
        if (chunk == null)
        {
            GUILayout.FlexibleSpace();
            return;
        }

        int width = chunk.Width;
        int height = chunk.Height;
        float gridWidth = width * cellSize;
        float gridHeight = height * cellSize;

        scroll = EditorGUILayout.BeginScrollView(scroll);
        Rect gridRect = GUILayoutUtility.GetRect(gridWidth + 8f, gridHeight + 8f);
        Rect paintRect = new Rect(gridRect.x + 4f, gridRect.y + 4f, gridWidth, gridHeight);
        EditorGUI.DrawRect(paintRect, new Color(0.08f, 0.08f, 0.09f, 1f));

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int drawY = height - 1 - y;
                Rect cell = new Rect(
                    paintRect.x + x * cellSize,
                    paintRect.y + drawY * cellSize,
                    cellSize - 1,
                    cellSize - 1);
                EditorGUI.DrawRect(cell, CellColor(x, y));
                if (IsSpawn(x, y))
                {
                    EditorGUI.DrawRect(new Rect(cell.x + 2f, cell.y + 2f, 6f, 6f), new Color(1f, 0.85f, 0.2f, 1f));
                }
            }
        }

        HandleGridMouse(paintRect, width, height);
        EditorGUILayout.EndScrollView();
    }

    private void HandleGridMouse(Rect paintRect, int width, int height)
    {
        Event current = Event.current;
        if (!paintRect.Contains(current.mousePosition))
        {
            if (current.type == EventType.MouseUp)
            {
                painting = false;
            }

            return;
        }

        Vector2 local = current.mousePosition - paintRect.position;
        int x = Mathf.Clamp(Mathf.FloorToInt(local.x / cellSize), 0, width - 1);
        int y = Mathf.Clamp(height - 1 - Mathf.FloorToInt(local.y / cellSize), 0, height - 1);

        if (current.type == EventType.MouseDown && (current.button == 0 || current.button == 1))
        {
            painting = true;
            paintBrush = current.button == 1 ? Brush.Void : brush;
            Paint(x, y, paintBrush);
            current.Use();
            Repaint();
        }
        else if (current.type == EventType.MouseDrag && painting)
        {
            Paint(x, y, paintBrush);
            current.Use();
            Repaint();
        }
        else if (current.type == EventType.MouseUp)
        {
            painting = false;
        }
    }

    private void HandlePaint()
    {
        if (Event.current.type == EventType.MouseUp)
        {
            painting = false;
        }
    }

    private void Paint(int x, int y, Brush activeBrush)
    {
        if (chunk == null)
        {
            return;
        }

        Undo.RecordObject(chunk, "Paint Chunk");

        if (activeBrush == Brush.Spawn)
        {
            ToggleSpawn(x, y);
            EditorUtility.SetDirty(chunk);
            return;
        }

        TileDefinition current = chunk.GetTile(x, y) ?? new TileDefinition();
        TileDefinition painted = activeBrush switch
        {
            Brush.Void => new TileDefinition(),
            Brush.Floor => new TileDefinition { floor = floorDefinition },
            Brush.Water => new TileDefinition { floor = waterDefinition },
            Brush.Wall => new TileDefinition { floor = KeepFloor(current), obstacle = wallDefinition },
            Brush.Cover => new TileDefinition { floor = KeepFloor(current), obstacle = coverDefinition },
            Brush.Barrel => new TileDefinition
            {
                floor = KeepFloor(current),
                obstacle = barrelDefinition,
                explosionDamage = barrelDamage,
                explosionRadius = barrelRadius
            },
            _ => current
        };

        chunk.SetTile(x, y, painted);
        if (activeBrush == Brush.Void)
        {
            RemoveSpawn(x, y);
        }

        EditorUtility.SetDirty(chunk);
    }

    private FloorDefinition KeepFloor(TileDefinition current)
    {
        return current != null && current.floor != null ? current.floor : floorDefinition;
    }

    private Color CellColor(int x, int y)
    {
        TileDefinition tile = chunk.GetTile(x, y);
        if (tile == null || tile.floor == null)
        {
            return new Color(0.12f, 0.12f, 0.13f, 1f);
        }

        if (tile.obstacle != null && tile.obstacle.explosive)
        {
            return new Color(0.92f, 0.42f, 0.12f, 1f);
        }

        if (tile.obstacle != null && tile.obstacle.blocksVision)
        {
            return new Color(0.28f, 0.28f, 0.3f, 1f);
        }

        if (tile.obstacle != null)
        {
            return new Color(0.45f, 0.52f, 0.28f, 1f);
        }

        if (tile.floor.movementCost > 1)
        {
            return new Color(0.25f, 0.48f, 0.82f, 1f);
        }

        return new Color(0.72f, 0.68f, 0.58f, 1f);
    }

    private bool IsSpawn(int x, int y)
    {
        if (chunk.SpawnableTiles == null)
        {
            return false;
        }

        return chunk.SpawnableTiles.Contains(new Vector3Int(x, y, 0));
    }

    private void ToggleSpawn(int x, int y)
    {
        if (!chunk.IsPainted(x, y))
        {
            return;
        }

        chunk.SpawnableTiles ??= new List<Vector3Int>();
        Vector3Int pos = new Vector3Int(x, y, 0);
        if (!chunk.SpawnableTiles.Remove(pos))
        {
            chunk.SpawnableTiles.Add(pos);
        }
    }

    private void RemoveSpawn(int x, int y)
    {
        chunk.SpawnableTiles?.Remove(new Vector3Int(x, y, 0));
    }

    private void CreateChunk()
    {
        string path = EditorUtility.SaveFilePanelInProject(
            "New Combat Chunk",
            "combatChunk",
            "asset",
            "Choose where to save the chunk.",
            "Assets/Chunks");

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        ChunkDefinition created = ScriptableObject.CreateInstance<ChunkDefinition>();
        created.Name = System.IO.Path.GetFileNameWithoutExtension(path);
        created.Type = ChunkType.Combat;
        created.Width = 24;
        created.Height = 24;
        created.SpawnableTiles = new List<Vector3Int>();
        created.EncounterPool = encounterDefinition != null
            ? new List<EncounterDefinition> { encounterDefinition }
            : new List<EncounterDefinition>();
        created.Resize(24, 24);
        AssetDatabase.CreateAsset(created, path);
        AssetDatabase.SaveAssets();
        chunk = created;
        Selection.activeObject = created;
    }

    private void SaveChunk()
    {
        if (chunk == null)
        {
            return;
        }

        if (encounterDefinition != null)
        {
            chunk.EncounterPool ??= new List<EncounterDefinition>();
            if (!chunk.EncounterPool.Contains(encounterDefinition))
            {
                chunk.EncounterPool.Clear();
                chunk.EncounterPool.Add(encounterDefinition);
            }
        }

        EditorUtility.SetDirty(chunk);
        AssetDatabase.SaveAssets();
    }

    private void AddToLibrary()
    {
        if (chunk == null)
        {
            return;
        }

        if (chunkLibrary == null)
        {
            EditorUtility.DisplayDialog("Map Editor", "Assign a ChunkLibrary first.", "OK");
            return;
        }

        chunkLibrary.Chunks ??= new List<ChunkDefinition>();
        if (!chunkLibrary.Chunks.Contains(chunk))
        {
            Undo.RecordObject(chunkLibrary, "Add Chunk To Library");
            chunkLibrary.Chunks.Add(chunk);
            EditorUtility.SetDirty(chunkLibrary);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
