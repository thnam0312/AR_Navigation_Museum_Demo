// Aligns AR tracking with the navigation map and enables guidance after calibration

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[DefaultExecutionOrder(-100)]
public sealed class MuseumARAlignment : MonoBehaviour
{
    [SerializeField] private Transform xrOrigin;
    [SerializeField] private Camera arCamera;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private ARRaycastManager raycastManager;
    [SerializeField] private NavigationManager navigation;
    [SerializeField] private Button startNavigation;
    [SerializeField] private Button calibrateButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private GameObject calibrationReticle;
    [SerializeField] private GameObject hotspotRoot;
    [SerializeField] private Vector3 mapStart = new Vector3(2.75f, 0f, 0.25f);

    private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private Pose initialOrigin;
    private bool aligned;
    private string alignmentMessage = "Stand at the start mark and face along the aisle (+Z).";
    private float nextStatusUpdate;

    public bool Ready => aligned && ARSession.state == ARSessionState.SessionTracking;

    // Save the initial XR origin pose and set the initial navigation state
    private void Awake()
    {
        initialOrigin = new Pose(xrOrigin.position, xrOrigin.rotation);
        RefreshNavigation();
    }

    // Subscribe to calibration controls and tracking changes
    private void OnEnable()
    {
        calibrateButton.onClick.AddListener(Calibrate);
        resetButton.onClick.AddListener(ResetCalibration);
        ARSession.stateChanged += OnTrackingChanged;
    }

    // Unsubscribe from AR events and clear calibration
    private void OnDisable()
    {
        ARSession.stateChanged -= OnTrackingChanged;
        calibrateButton.onClick.RemoveListener(Calibrate);
        resetButton.onClick.RemoveListener(ResetCalibration);
        aligned = false;
        RefreshNavigation();
    }

    // Invalidate calibration when the app pauses
    private void OnApplicationPause(bool paused)
    {
        if (paused)
            InvalidateAlignment();
    }

    // Clear calibration after tracking loss and schedule a status refresh
    private void OnTrackingChanged(ARSessionStateChangedEventArgs state)
    {
        if (state.state != ARSessionState.SessionTracking && aligned)
            InvalidateAlignment();
        nextStatusUpdate = 0f;
    }

    // Refresh navigation controls, the calibration reticle, and tracking status
    private void Update()
    {
        RefreshNavigation();
        calibrateButton.interactable = ARSession.state == ARSessionState.SessionTracking && !aligned;
        calibrationReticle.SetActive(calibrateButton.interactable);

        if (Time.unscaledTime < nextStatusUpdate)
            return;
        nextStatusUpdate = Time.unscaledTime + 0.15f;

        Vector3 position = arCamera.transform.position;
        string coordinateSpace = Ready ? "Map" : "AR";
        string calibration = Ready ? "Aligned" : "Required";
        statusText.text = FormattableString.Invariant(
            $"Tracking: {ARSession.state} / {ARSession.notTrackingReason}\nCalibration: {calibration}\n{coordinateSpace} XYZ: ({position.x:F2}, {position.y:F2}, {position.z:F2}) m\n{alignmentMessage}");
    }

    // Align the XR origin with the map using the tracked floor and device heading
    public void Calibrate()
    {
        if (ARSession.state != ARSessionState.SessionTracking || aligned)
            return;

        Transform sensor = arCamera.transform;
        Vector3 forward = Vector3.ProjectOnPlane(sensor.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.09f)
        {
            SetMessage("Tilt the phone slightly up while facing +Z.");
            return;
        }

        if (!TryGetFloorHeight(out float floorY))
        {
            SetMessage("Scan the real floor and aim the crosshair at it.");
            return;
        }

        Pose origin = new Pose(xrOrigin.position, xrOrigin.rotation);
        Pose alignedOrigin = AlignOrigin(origin, sensor.position, forward, floorY, mapStart);
        xrOrigin.SetPositionAndRotation(alignedOrigin.position, alignedOrigin.rotation);
        aligned = true;
        SetMessage("Aligned. Choose a destination.");
        RefreshNavigation();
    }

    // Restore the original XR pose and prompt for recalibration
    public void ResetCalibration()
    {
        aligned = false;
        RefreshNavigation();
        xrOrigin.SetPositionAndRotation(initialOrigin.position, initialOrigin.rotation);
        SetMessage("Reset. Return to the start mark and face +Z.");
    }

    // Align the floor position and heading with the map while preserving camera height
    public static Pose AlignOrigin(Pose origin, Vector3 cameraPosition, Vector3 horizontalForward,
        float detectedFloorY, Vector3 mapStart)
    {
        float angle = Vector3.SignedAngle(horizontalForward, Vector3.forward, Vector3.up);
        Quaternion yaw = Quaternion.AngleAxis(angle, Vector3.up);
        Vector3 floorAtCamera = new Vector3(cameraPosition.x, detectedFloorY, cameraPosition.z);
        // Rotate around the camera's floor projection and place that point at the map start
        return new Pose(mapStart + yaw * (origin.position - floorAtCamera), yaw * origin.rotation);
    }

    // Find a tracked floor plane below the camera using the crosshair
    private bool TryGetFloorHeight(out float floorY)
    {
        Vector2 crosshair = arCamera.pixelRect.center;
        if (raycastManager.Raycast(crosshair, hits, TrackableType.PlaneWithinPolygon))
        {
            foreach (ARRaycastHit hit in hits)
            {
                ARPlane plane = planeManager.GetPlane(hit.trackableId);
                if (plane != null && plane.trackingState == TrackingState.Tracking &&
                    plane.alignment == PlaneAlignment.HorizontalUp && hit.pose.position.y < arCamera.transform.position.y)
                {
                    floorY = hit.pose.position.y;
                    return true;
                }
            }
        }

        floorY = 0f;
        return false;
    }

    // Enable navigation and hotspots only during calibrated tracking
    private void RefreshNavigation()
    {
        bool available = Ready;
        if (!available && navigation.enabled)
            navigation.StopNavigation();
        navigation.enabled = available;
        startNavigation.interactable = available;
        if (hotspotRoot != null && hotspotRoot.activeSelf != available)
            hotspotRoot.SetActive(available);
    }

    // Disable navigation and prompt the visitor to recalibrate
    private void InvalidateAlignment()
    {
        aligned = false;
        RefreshNavigation();
        SetMessage("Tracking interrupted. Return to the start and calibrate again.");
    }

    // Update the calibration message and schedule a status refresh
    private void SetMessage(string message)
    {
        alignmentMessage = message;
        nextStatusUpdate = 0f;
    }
}
