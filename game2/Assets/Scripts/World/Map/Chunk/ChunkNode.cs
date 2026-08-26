using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class ChunkNode
{
    public Vector2Int GridPosition;
    public List<ChunkNode> Connections = new List<ChunkNode>();

    public ChunkInstance Instance;
}
