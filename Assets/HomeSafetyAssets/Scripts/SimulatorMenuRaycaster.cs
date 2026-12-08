#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public sealed class SimulatorMenuRaycaster : GraphicRaycaster
{
    public override void Raycast(PointerEventData eventData, List<RaycastResult> results)
    {
        if (eventData is TrackedDeviceEventData)
            return;

        int firstMenuHit = results.Count;
        base.Raycast(eventData, results);
        for (int i = firstMenuHit; i < results.Count; i++)
        {
            RaycastResult hit = results[i];
            // Match the overlay's draw order when the simulator compares UI hits to room colliders.
            // Keep a positive distance so it sends a trigger press and aims at the original world position.
            hit.distance = 0.001f;
            results[i] = hit;
        }
    }
}
#endif
