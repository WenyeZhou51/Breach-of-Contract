using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ScrollRect that ignores the mouse wheel so combat camera zoom keeps the wheel.
/// </summary>
public class HudScrollRect : ScrollRect
{
    public override void OnScroll(PointerEventData data)
    {
    }
}
