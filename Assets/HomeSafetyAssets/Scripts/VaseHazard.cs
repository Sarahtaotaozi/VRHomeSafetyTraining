using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VaseHazard : XRGrabInteractable
{
    private const string TipTitle = "Vase Near the Edge";
    private const float PlacementSettleTime = 0.2f;
    private const float MaxPlacementSpeed = 0.05f;
    private const float MaxPlacementAngularSpeed = 0.2f;

    [SerializeField] private string livingRoomSceneName = "HomeSafety";
    [Tooltip("Safe tabletop position relative to the vase's starting parent.")]
    [SerializeField] private Vector3 tableCenter;
    [SerializeField] private float tableCenterTolerance = 0.3f;
    [SerializeField] private float tableHeightTolerance = 0.06f;
    [SerializeField] private ProgressManager progressManager;

    [Header("Safety Tip")]
    [SerializeField] private GameObject safetyTipPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text bodyText;

    private Rigidbody vaseRigidbody;
    private Transform placementFrame;
    private bool awaitingPlacement;
    private float stablePlacementTime;
    private bool resolved;

    protected override void Awake()
    {
        base.Awake();
        vaseRigidbody = GetComponent<Rigidbody>();

        if (gameObject.scene.name != livingRoomSceneName)
        {
            enabled = false;
            if (vaseRigidbody != null)
            {
                vaseRigidbody.isKinematic = true;
                vaseRigidbody.useGravity = false;
            }

            return;
        }

        // XR Grab Interactable can temporarily unparent the vase while it is held.
        placementFrame = transform.parent;
        selectEntered.AddListener(OnVaseSelected);
        selectExited.AddListener(OnVaseReleased);
    }

    protected override void OnDestroy()
    {
        selectEntered.RemoveListener(OnVaseSelected);
        selectExited.RemoveListener(OnVaseReleased);
        base.OnDestroy();
    }

    private void OnVaseSelected(SelectEnterEventArgs args)
    {
        awaitingPlacement = false;
        if (resolved)
            return;

        if (safetyTipPanel != null && titleText != null && bodyText != null)
        {
            titleText.text = TipTitle;
            bodyText.text = "A vase near the edge can fall and break.\n\nPlace it near the center of the table.";
            safetyTipPanel.SetActive(true);
        }

        Debug.Log("Vase hazard identified: move the vase away from the table edge.");
    }

    private void OnVaseReleased(SelectExitEventArgs args)
    {
        awaitingPlacement = !args.isCanceled && !isSelected && !resolved;
        stablePlacementTime = 0f;
    }

    private void FixedUpdate()
    {
        if (!awaitingPlacement)
            return;

        if (!IsRestingNearTableCenter())
        {
            stablePlacementTime = 0f;
            return;
        }

        stablePlacementTime += Time.fixedDeltaTime;
        if (stablePlacementTime < PlacementSettleTime)
            return;

        awaitingPlacement = false;
        if (progressManager == null)
            progressManager = FindFirstObjectByType<ProgressManager>();

        if (progressManager == null)
        {
            Debug.LogError("The vase hazard requires a ProgressManager.", this);
            return;
        }

        resolved = true;
        if (safetyTipPanel != null && titleText != null && titleText.text == TipTitle)
            safetyTipPanel.SetActive(false);

        progressManager.HazardCompleted();
        Debug.Log("Vase hazard resolved.");
    }

    private bool IsRestingNearTableCenter()
    {
        Vector3 targetPosition = placementFrame != null ? placementFrame.TransformPoint(tableCenter) : tableCenter;
        Vector3 offset = vaseRigidbody.position - targetPosition;
        if (Mathf.Abs(offset.y) > tableHeightTolerance)
            return false;

        offset.y = 0f;
        return offset.sqrMagnitude <= tableCenterTolerance * tableCenterTolerance &&
            vaseRigidbody.linearVelocity.sqrMagnitude <= MaxPlacementSpeed * MaxPlacementSpeed &&
            vaseRigidbody.angularVelocity.sqrMagnitude <= MaxPlacementAngularSpeed * MaxPlacementAngularSpeed;
    }
}
