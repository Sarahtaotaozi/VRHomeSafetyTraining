using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Keeps world-space advice readable when scene geometry is between it and the headset.
public class HazardAdviceOverlay : MonoBehaviour
{
    private readonly List<Material> textMaterials = new List<Material>();

    private void Awake()
    {
        Apply(gameObject);
    }

    public void Apply(GameObject root)
    {
        Material graphicTemplate = Resources.Load<Material>("HazardOverlayGraphic");
        Material textTemplate = Resources.Load<Material>("HazardOverlayText");
        if (graphicTemplate == null || textTemplate == null)
        {
            Debug.LogError("Hazard advice overlay materials are missing.", this);
            return;
        }

        Canvas canvas = root.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = 100;
        }

        foreach (Graphic graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic is TMP_Text text)
            {
                Material source = text.fontSharedMaterial;
                if (source == null) continue;
                Material material = new Material(source);
                material.shader = textTemplate.shader;
                material.renderQueue = 4001;
                text.fontSharedMaterial = material;
                textMaterials.Add(material);
            }
            else
            {
                graphic.material = graphicTemplate;
            }
        }
    }

    private void OnDestroy()
    {
        foreach (Material material in textMaterials)
            if (material != null) Destroy(material);
    }
}
