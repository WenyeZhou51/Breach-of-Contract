using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;

public class ChunkGraph
{
    public ChunkNode StartNode;
    public ChunkNode EndNode;

    private readonly Dictionary<Vector2Int, ChunkNode> nodes = new Dictionary<Vector2Int, ChunkNode>();

    public IEnumerable<ChunkNode> Nodes => nodes.Values;

    public void AddNode(ChunkNode node)
    {
        nodes.Add(node.GridPosition, node);
    }

    public bool TryGetNode(Vector2Int position, out ChunkNode node)
    {
        return nodes.TryGetValue(position, out node);
    }

    public void AddConnection(ChunkNode from, ChunkNode to)
    {
        from.Connections.Add(to);
    }

    public IEnumerable<ChunkNode> GetConnections(ChunkNode node)
    {
        return node.Connections;
    }
}
