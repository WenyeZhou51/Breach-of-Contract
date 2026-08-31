using UnityEngine;
using UnityEngine.EventSystems;

public class InspectCapacitySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private SelectedUnitInspectView host;
    private string title;
    private string body;
    private bool hasItem;

    public void Bind(SelectedUnitInspectView host, string title, string body, bool hasItem)
    {
        this.host = host;
        this.title = title;
        this.body = body;
        this.hasItem = hasItem;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hasItem)
        {
            host?.ShowSlotTooltip(title, body, (RectTransform)transform);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        host?.HideSlotTooltip();
    }
}
