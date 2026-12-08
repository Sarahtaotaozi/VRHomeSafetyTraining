using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[DefaultExecutionOrder(-1000)]
public class KitchenHazard : MonoBehaviour
{
    public enum HazardType
    {
        Stove,
        Oven,
        Refrigerator,
        Sink,
        Flammable,
        Knife
    }

    [SerializeField] private HazardType hazardType;

    public ProgressManager progressManager;

    [SerializeField]
    private string kitchenSceneName = "KitchenSafety";

    // Knife Accessibility
    [Header("Knife Accessibility")]
    public Renderer knifeRenderer;
    public Material knifeHighlightMaterial;
    public AudioSource knifeAudioSource;
    public AudioClip knifeWarningClip;

    private Material originalKnifeMaterial;
    private bool knifeAudioPlayed = false;

    [Header("Oven Audio Warning")]
    public AudioSource ovenAudioSource;
    public AudioClip ovenWarningClip;
    private bool ovenWarningPlayed = false;

    [Header("Stove Audio Warning")]
    public AudioSource stoveAudioSource;
    public AudioClip stoveWarningClip;
    private bool stoveWarningPlayed = false;

    [Header("Refrigerator Audio Warning")]
    public AudioSource refrigeratorAudioSource;
    public AudioClip refrigeratorWarningClip;
    private bool refrigeratorWarningPlayed = false;

    // Faucet / Sink audio warning
    [Header("Sink Audio Warning")]
    public AudioSource sinkAudioSource;
    public AudioClip sinkWarningClip;
    private bool sinkWarningPlayed = false;

    [Header("Flammable Audio Warning")]
    public AudioSource flammableAudioSource;
    public AudioClip flammableWarningClip;
    private bool flammableWarningPlayed = false;

    // Original variables
    private XRGrabInteractable interactable;
    private bool resolved;
    private Vector3 startPosition;
    private Quaternion closedRotation;
    private GameObject warningVisual;

    private static TextMeshProUGUI message;
    private static GameObject messagePanel;

    private void Awake()
    {
        if (gameObject.scene.name != kitchenSceneName)
        {
            enabled = false;
            return;
        }

        if (name == "FlammableMoneyHazard")
            hazardType = HazardType.Flammable;

        if (name == "KnifeHazard")
            hazardType = HazardType.Knife;

        startPosition = transform.position;
        closedRotation = transform.localRotation;

        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();

        Rigidbody body = GetComponent<Rigidbody>();

        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;

        interactable = GetComponent<XRGrabInteractable>();

        if (interactable == null)
            interactable = gameObject.AddComponent<XRGrabInteractable>();

        bool movable =
            hazardType == HazardType.Flammable ||
            hazardType == HazardType.Knife;

        interactable.trackPosition = movable;
        interactable.trackRotation = movable;
        interactable.throwOnDetach = false;

        interactable.selectEntered.AddListener(OnSelected);
        interactable.selectExited.AddListener(OnReleased);
    }

    private void Start()
    {
        if (hazardType == HazardType.Oven ||
            hazardType == HazardType.Refrigerator)
        {
            Animator animator = GetComponent<Animator>();

            if (animator != null)
                animator.enabled = false;

            transform.localRotation = closedRotation *
                (hazardType == HazardType.Oven
                    ? Quaternion.Euler(0f, 0f, -65f)
                    : Quaternion.Euler(0f, -65f, 0f));
        }

        if (hazardType == HazardType.Stove)
        {
            warningVisual = CreateIndicator(
                "Stove heat",
                new Color(1f, 0.25f, 0.02f),
                new Vector3(0.25f, 0.06f, 0.25f),
                new Vector3(-0.35f, 0.17f, 0f)
            );
        }

        if (hazardType == HazardType.Sink)
        {
            warningVisual = CreateIndicator(
                "Running water",
                new Color(0.2f, 0.7f, 1f, 1f),
                new Vector3(0.035f, 0.35f, 0.035f),
                new Vector3(0f, -0.2f, 0f)
            );
        }

        if (hazardType == HazardType.Flammable ||
            hazardType == HazardType.Knife)
        {
            ConvertMaterials();
        }

        // NEW: Save original Knife material
        if (hazardType == HazardType.Knife)
        {
            if (knifeRenderer == null)
                knifeRenderer = GetComponentInChildren<Renderer>();

            if (knifeRenderer != null)
                originalKnifeMaterial = knifeRenderer.sharedMaterial;
        }

        if (hazardType == HazardType.Flammable)
            CreateCandle();
    }

    private void ConvertMaterials()
    {
        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit");

        if (shader == null)
            return;

        foreach (Renderer item
                 in GetComponentsInChildren<Renderer>())
        {
            Material[] materials = item.materials;

            foreach (Material material in materials)
            {
                if (material == null)
                    continue;

                Texture texture = material.mainTexture;
                Color color = material.color;

                material.shader = shader;
                material.SetTexture("_BaseMap", texture);
                material.SetColor("_BaseColor", color);
            }

            item.materials = materials;
        }
    }

    private void CreateCandle()
    {
        GameObject candle =
            GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        candle.name = "Candle near paper";

        candle.transform.position =
            startPosition + new Vector3(0.2f, 0.08f, 0f);

        candle.transform.localScale =
            new Vector3(0.06f, 0.08f, 0.06f);

        Destroy(candle.GetComponent<Collider>());

        GameObject flame =
            GameObject.CreatePrimitive(PrimitiveType.Sphere);

        flame.name = "Candle flame";
        flame.transform.SetParent(candle.transform, false);

        flame.transform.localPosition =
            new Vector3(0f, 1.25f, 0f);

        flame.transform.localScale =
            new Vector3(0.65f, 0.5f, 0.65f);

        Destroy(flame.GetComponent<Collider>());

        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit");

        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = new Color(1f, 0.45f, 0.02f);

            flame.GetComponent<Renderer>().material = mat;
        }
    }

    private GameObject CreateIndicator(
        string label,
        Color color,
        Vector3 size,
        Vector3 offset)
    {
        GameObject indicator =
            GameObject.CreatePrimitive(PrimitiveType.Cylinder);

        indicator.name = label;
        indicator.transform.SetParent(transform, false);
        indicator.transform.localPosition = offset;
        indicator.transform.localScale = size;

        Destroy(indicator.GetComponent<Collider>());

        Shader shader =
            Shader.Find("Universal Render Pipeline/Lit");

        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = color;

            indicator.GetComponent<Renderer>().material = mat;
        }

        return indicator;
    }

    private void OnDestroy()
    {
        if (interactable != null)
        {
            interactable.selectEntered.RemoveListener(OnSelected);
            interactable.selectExited.RemoveListener(OnReleased);
        }
    }

    // UPDATED: Safety Tip + Knife highlight + audio
    private void OnSelected(SelectEnterEventArgs args)
    {
        if (resolved)
            return;

        // Existing Safety Tip
        ShowMessage(GetInstructions());

        // Stove warning audio
        if (hazardType == HazardType.Stove && !stoveWarningPlayed &&
            stoveAudioSource != null && stoveWarningClip != null)
        {
            stoveAudioSource.PlayOneShot(stoveWarningClip);
            stoveWarningPlayed = true;
        }

        // Oven door warning audio
        if (hazardType == HazardType.Oven && !ovenWarningPlayed &&
            ovenAudioSource != null && ovenWarningClip != null)
        {
            ovenAudioSource.PlayOneShot(ovenWarningClip);
            ovenWarningPlayed = true;
        }

        // Refrigerator door warning audio
        if (hazardType == HazardType.Refrigerator && !refrigeratorWarningPlayed &&
            refrigeratorAudioSource != null && refrigeratorWarningClip != null)
        {
            refrigeratorAudioSource.PlayOneShot(refrigeratorWarningClip);
            refrigeratorWarningPlayed = true;
        }

        // Running faucet / blocked drain warning audio
        if (hazardType == HazardType.Sink && !sinkWarningPlayed &&
            sinkAudioSource != null && sinkWarningClip != null)
        {
            sinkAudioSource.PlayOneShot(sinkWarningClip);
            sinkWarningPlayed = true;
        }

        // Flammable items near candle warning audio
        if (hazardType == HazardType.Flammable && !flammableWarningPlayed &&
            flammableAudioSource != null && flammableWarningClip != null)
        {
            flammableAudioSource.PlayOneShot(flammableWarningClip);
            flammableWarningPlayed = true;
        }

        // Knife Accessibility
        if (hazardType == HazardType.Knife)
        {
            // Yellow highlight
            if (knifeRenderer != null &&
                knifeHighlightMaterial != null)
            {
                knifeRenderer.sharedMaterial =
                    knifeHighlightMaterial;
            }

            // Play warning audio once
            if (!knifeAudioPlayed &&
                knifeAudioSource != null &&
                knifeWarningClip != null)
            {
                knifeAudioSource.PlayOneShot(knifeWarningClip);
                knifeAudioPlayed = true;
            }
        }
    }

    // UPDATED: Restore Knife color when resolved
    private void OnReleased(SelectExitEventArgs args)
    {
        if (resolved)
            return;

        if (hazardType == HazardType.Flammable ||
            hazardType == HazardType.Knife)
        {
            if (Vector3.Distance(
                    startPosition,
                    transform.position) < 0.5f)
            {
                ShowMessage(
                    GetInstructions() +
                    "\n\nMove it farther away before releasing."
                );

                return;
            }
        }

        // NEW: Restore Knife original material
        if (hazardType == HazardType.Knife)
        {
            if (knifeRenderer != null &&
                originalKnifeMaterial != null)
            {
                knifeRenderer.sharedMaterial =
                    originalKnifeMaterial;
            }
        }

        // Original Oven and Refrigerator logic
        if (hazardType == HazardType.Oven ||
            hazardType == HazardType.Refrigerator)
        {
            transform.localRotation = closedRotation;
        }

        if (warningVisual != null)
            Destroy(warningVisual);

        resolved = true;

        // Original Progress system
        if (progressManager == null)
        {
            progressManager =
                FindFirstObjectByType<ProgressManager>();
        }

        if (progressManager != null)
            progressManager.HazardCompleted();

        if (progressManager != null && progressManager.IsCompletionMenuVisible)
            HideMessage();
        else
            ShowMessage("Hazard resolved.\n\n" + GetInstructions());
    }

    private string GetInstructions()
    {
        switch (hazardType)
        {
            case HazardType.Stove:
                return "Stove left on\n\n" +
                    "An unattended burner can cause burns or a fire. " +
                    "Select and release the control to turn it off.";

            case HazardType.Oven:
                return "Oven door open\n\n" +
                    "An open oven door can cause burns or trips. " +
                    "Select and release the door to close it.";

            case HazardType.Refrigerator:
                return "Refrigerator door open\n\n" +
                    "An open door can obstruct the walkway and allow food to warm. " +
                    "Select and release the door to close it.";

            case HazardType.Sink:
                return "Running water and blocked drain\n\n" +
                    "A blocked drain with running water can overflow " +
                    "and make the floor slippery. " +
                    "Select and release the faucet to stop the water.";

            case HazardType.Flammable:
                return "Flammable items near a flame\n\n" +
                    "Paper can catch fire near a candle. " +
                    "Move the paper at least half a metre away " +
                    "from the flame and release it.";

            case HazardType.Knife:
                return "Knife left on the counter\n\n" +
                    "An exposed knife can cause cuts. " +
                    "Move it at least half a metre to a safe " +
                    "storage area and release it.";

            default:
                return "Unknown hazard.";
        }
    }

    private void ShowMessage(string text)
    {
        if (messagePanel == null)
        {
            Camera camera = Camera.main;

            if (camera == null)
                return;

            GameObject canvasObject = new GameObject(
                "Kitchen Safety Message",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );

            canvasObject.transform.SetParent(
                camera.transform, false);

            canvasObject.transform.localPosition =
                new Vector3(0f, 0f, 1.5f);

            canvasObject.transform.localScale =
                Vector3.one * 0.0015f;

            Canvas canvas =
                canvasObject.GetComponent<Canvas>();

            canvas.renderMode = RenderMode.WorldSpace;

            RectTransform rect =
                canvasObject.GetComponent<RectTransform>();

            rect.sizeDelta = new Vector2(600f, 250f);

            messagePanel = new GameObject(
                "Panel",
                typeof(RectTransform),
                typeof(Image)
            );

            messagePanel.transform.SetParent(
                canvasObject.transform, false);

            RectTransform panelRect =
                messagePanel.GetComponent<RectTransform>();

            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            messagePanel.GetComponent<Image>().color =
                new Color(0.04f, 0.06f, 0.1f, 0.9f);

            GameObject textObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(TextMeshProUGUI)
            );

            textObject.transform.SetParent(
                messagePanel.transform, false);

            RectTransform textRect =
                textObject.GetComponent<RectTransform>();

            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;

            textRect.offsetMin =
                new Vector2(20f, 15f);

            textRect.offsetMax =
                new Vector2(-20f, -15f);

            message =
                textObject.GetComponent<TextMeshProUGUI>();

            message.fontSize = 28f;
            message.enableWordWrapping = true;
            message.color = Color.white;

            messagePanel.AddComponent<HazardAdviceOverlay>();
        }

        messagePanel.SetActive(true);
        message.text = text;

        CancelInvoke(nameof(HideMessage));
        Invoke(nameof(HideMessage), 8f);
    }

    private void HideMessage()
    {
        if (messagePanel != null)
            messagePanel.SetActive(false);
    }
}
