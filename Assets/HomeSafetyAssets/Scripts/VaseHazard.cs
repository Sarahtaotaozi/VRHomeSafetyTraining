using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class VaseHazard : XRGrabInteractable
{
    [SerializeField] private string livingRoomSceneName = "HomeSafety";
    [SerializeField] private Vector3 tableCenter;
    [SerializeField] private float tableCenterTolerance = 0.25f;
    [SerializeField] private ProgressManager progressManager;

    private bool identified;
    private bool resolved;

    protected override void Awake()
    {
        base.Awake();

        if (SceneManager.GetActiveScene().name != livingRoomSceneName)
        {
            enabled = false;
            Rigidbody vaseRigidbody = GetComponent<Rigidbody>();
            if (vaseRigidbody != null)
            {
                vaseRigidbody.isKinematic = true;
                vaseRigidbody.useGravity = false;
            }

            return;
        }

        selectEntered.AddListener(OnVaseSelected);
        selectExited.AddListener(OnVaseReleased);
    }

    protected override void OnDestroy()
    {
        if (SceneManager.GetActiveScene().name != livingRoomSceneName)
        {
            base.OnDestroy();
            return;
        }

        selectEntered.RemoveListener(OnVaseSelected);
        selectExited.RemoveListener(OnVaseReleased);
        base.OnDestroy();
    }

    private void OnVaseSelected(SelectEnterEventArgs args)
    {
        if (resolved)
            return;

        identified = true;
        Debug.Log("Vase hazard identified: move the vase away from the table edge.");
    }

    private void OnVaseReleased(SelectExitEventArgs args)
    {
        if (!identified || resolved)
            return;

        Vector3 vasePosition = transform.position;
        vasePosition.y = 0;
        Vector3 targetPosition = tableCenter;
        targetPosition.y = 0;

        if (Vector3.Distance(vasePosition, targetPosition) <= tableCenterTolerance)
        {
            resolved = true;
            if (progressManager == null)
                progressManager = FindFirstObjectByType<ProgressManager>();

            progressManager?.HazardCompleted();
            Debug.Log("Vase hazard resolved.");
        }
    }
}
