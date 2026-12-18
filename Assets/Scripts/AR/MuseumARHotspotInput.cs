// Opens artifact hotspots from single-finger taps in the calibrated AR scene

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class MuseumARHotspotInput : MonoBehaviour
{
    [SerializeField] private MuseumARAlignment alignment;
    [SerializeField] private Camera arCamera;
    [SerializeField] private GameObject artifactPanel;

    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private bool startedInWorld;
    private int touchId;

    // Open a hotspot when a valid world tap hits its collider
    private void LateUpdate()
    {
        Touchscreen screen = Touchscreen.current;
        if (!alignment.Ready || artifactPanel.activeSelf || screen == null)
        {
            startedInWorld = false;
            return;
        }

        var touch = screen.primaryTouch;
        int currentId = touch.touchId.ReadValue();
        foreach (var finger in screen.touches)
        {
            if (finger.press.isPressed && finger.touchId.ReadValue() != currentId)
            {
                startedInWorld = false;
                return;
            }
        }

        Vector2 position = touch.position.ReadValue();
        if (touchId != currentId || touch.press.wasPressedThisFrame)
        {
            touchId = currentId;
            startedInWorld = touch.press.wasPressedThisFrame && !IsOverUI(touch.startPosition.ReadValue());
        }

        if (!touch.tap.wasPressedThisFrame)
            return;

        // Require the tap to begin and end outside the UI
        bool shouldOpen = startedInWorld && !IsOverUI(position);
        startedInWorld = false;
        if (shouldOpen && Physics.Raycast(arCamera.ScreenPointToRay(position), out RaycastHit hit, arCamera.farClipPlane))
            hit.collider.GetComponentInParent<ArtifactHotspot>()?.Open();
    }

    // Check whether a screen position hits a UI element
    private bool IsOverUI(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            return false;

        uiHits.Clear();
        eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, uiHits);
        return uiHits.Count > 0;
    }
}
