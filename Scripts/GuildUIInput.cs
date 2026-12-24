using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class GuildUIInput
{
    public static bool TouchGestureBlocked { get; set; }

    private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

    // PhysicsRaycaster используется для выбора комнат, его попадания не блокируют камеру.
    public static bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null)
            return false;

        Hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
        {
            position = screenPosition
        }, Hits);
        foreach (var hit in Hits)
        {
            if (hit.module is GraphicRaycaster)
                return true;
        }
        return false;
    }
}

