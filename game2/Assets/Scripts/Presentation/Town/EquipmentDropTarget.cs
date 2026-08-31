using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Drop a dragged equipment chip onto a deployed unit on the prep screen.
/// </summary>
public class EquipmentDropTarget : MonoBehaviour, IDropHandler
{
    public RosterMemberData Owner;
    public ContractPrepView Host;

    public void OnDrop(PointerEventData eventData)
    {
        if (Host == null || eventData.pointerDrag == null)
        {
            return;
        }

        EquipmentDragHandle handle = eventData.pointerDrag.GetComponent<EquipmentDragHandle>();
        if (handle == null)
        {
            return;
        }

        Host.TryDropEquipment(handle.Owner, Owner, handle.Equipment);
    }
}
