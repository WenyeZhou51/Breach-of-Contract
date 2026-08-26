using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChunkNodeView : MonoBehaviour
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Button button;

    [SerializeField] private Color currentNodeColor;
    [SerializeField] private Color nodeColor;
    [SerializeField] private Color nextNodeColor;

    public ChunkNode Node { get; private set; }

    public event Action<ChunkNode> OnNodeClicked;

    public void Initialise(ChunkNode node)
    {
        this.Node = node;

        button.onClick.AddListener(OnClicked);
    }

    private void OnClicked()
    {
        OnNodeClicked?.Invoke(Node);
    }

    public void SetSelectable(bool value)
    {
        button.interactable = value;

        if (value)
        {
            backgroundImage.color = nextNodeColor;
        }
    }

    public void SetCurrent(bool value)
    {
        if (value)
        {
            backgroundImage.color = currentNodeColor;
        }
        else
        {
            backgroundImage.color = nodeColor;
        }
    }

    public void SetPosition(Vector2 pos)
    {
        rectTransform.anchoredPosition = pos;
    }
}
