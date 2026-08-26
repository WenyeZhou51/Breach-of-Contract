using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UI;

public class ChunkSelectionUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup UICanvas;
    [SerializeField] private Transform mapContainer;
    [SerializeField] private ChunkNodeView chunkNodePrefab;

    private readonly List<ChunkNodeView> spawnedNodes = new List<ChunkNodeView>();

    public event Action<ChunkNode> OnChunkNodeClicked;

    public void BuildMap(ChunkGraph chunkGraph, ChunkNode currentNode, IReadOnlyList<ChunkNode> selectableChunks)
    {
        ClearNodes();

        foreach (ChunkNode node in chunkGraph.Nodes)
        {
            ChunkNodeView nodeView = Instantiate(chunkNodePrefab, mapContainer);

            nodeView.Initialise(node);
            nodeView.SetCurrent(node == currentNode);
            nodeView.SetSelectable(selectableChunks.Contains(node));
            nodeView.SetPosition(MapGridToUIPosition(node.GridPosition));

            Debug.Log($"Instantiated node at {MapGridToUIPosition(node.GridPosition)}");

            nodeView.OnNodeClicked += OnNodeClicked;

            spawnedNodes.Add(nodeView);
        }
    }

    private void OnNodeClicked(ChunkNode chunkNode)
    {
        OnChunkNodeClicked?.Invoke(chunkNode);
    }

    private void ClearNodes()
    {
        foreach (ChunkNodeView nodeView in spawnedNodes)
        {
            Destroy(nodeView.gameObject);
        }

        spawnedNodes.Clear();
    }

    public void Show()
    {
        UICanvas.alpha = 1;
        UICanvas.interactable = true;
        UICanvas.blocksRaycasts = true;
    }

    public void Hide()
    {
        UICanvas.alpha = 0;
        UICanvas.interactable = false;
        UICanvas.blocksRaycasts = false;
    }

    private Vector3 MapGridToUIPosition(Vector2Int gridPos)
    {
        return new Vector2(gridPos.x *  50, gridPos.y * 50);
    }

    public void OnStateChanged(GameState state)
    {
        if (state == GameState.SelectingChunk)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }
}
