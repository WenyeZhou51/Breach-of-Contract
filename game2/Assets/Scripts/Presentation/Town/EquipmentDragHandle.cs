using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Drag source for a piece of roster equipment on the contract prep screen.
/// </summary>
public class EquipmentDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public RosterMemberData Owner;
    public EquipmentDefinition Equipment;
    public ContractPrepView Host;

    private Canvas canvas;
    private RectTransform ghost;
    private CanvasGroup canvasGroup;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (Host == null || Equipment == null)
        {
            return;
        }

        canvasGroup = gameObject.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        canvasGroup.alpha = 0.45f;
        canvasGroup.blocksRaycasts = false;

        canvas = GetComponentInParent<Canvas>();
        GameObject ghostObject = new GameObject("DragGhost", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        ghost = (RectTransform)ghostObject.transform;
        ghost.SetParent(canvas != null ? canvas.transform : transform.root, false);
        ghost.sizeDelta = ((RectTransform)transform).rect.size;
        Image image = ghostObject.GetComponent<Image>();
        image.color = new Color(0.16f, 0.16f, 0.2f, 0.92f);
        image.raycastTarget = false;
        ghost.position = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (ghost != null)
        {
            ghost.position = eventData.position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        if (ghost != null)
        {
            Destroy(ghost.gameObject);
            ghost = null;
        }
    }
}
