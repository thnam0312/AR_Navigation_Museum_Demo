// Handles drag and pinch gestures in the mobile artifact viewer and resets description scrolling

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MuseumARArtifactGestures : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler, IScrollHandler
{
    [SerializeField] private ArtifactInteraction interaction;
    [SerializeField] private ScrollRect descriptionScroll;

    private readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
    private float previousSpan;
    private bool resetScroll;

    // Schedule a scroll reset when the viewer opens
    private void OnEnable()
    {
        resetScroll = true;
    }

    // Clear active touches when the viewer closes
    private void OnDisable()
    {
        pointers.Clear();
        previousSpan = 0f;
    }

    // Discard gesture state when the app pauses
    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            pointers.Clear();
            previousSpan = 0f;
        }
    }

    // Allow model rotation to begin without a drag threshold
    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    // Track a new pointer and refresh the pinch baseline
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        pointers[eventData.pointerId] = eventData.position;
        previousSpan = GetPinchSpan();
    }

    // Remove a released pointer and refresh the pinch baseline
    public void OnPointerUp(PointerEventData eventData)
    {
        if (pointers.Remove(eventData.pointerId))
            previousSpan = GetPinchSpan();
    }

    // Rotate the model during a single-pointer drag
    public void OnDrag(PointerEventData eventData)
    {
        if (!pointers.ContainsKey(eventData.pointerId))
            return;

        pointers[eventData.pointerId] = eventData.position;
        if (pointers.Count == 1)
            interaction.OnDrag(eventData);
    }

    // Forward wheel zoom when a pinch gesture is inactive
    public void OnScroll(PointerEventData eventData)
    {
        if (pointers.Count < 2)
            interaction.OnScroll(eventData);
    }

    // Apply pending scroll resets and update pinch zoom
    private void LateUpdate()
    {
        if (resetScroll)
        {
            resetScroll = false;
            // Refresh the layout before scrolling the new description to its top
            Canvas.ForceUpdateCanvases();
            descriptionScroll.StopMovement();
            descriptionScroll.verticalNormalizedPosition = 1f;
        }

        if (pointers.Count != 2)
            return;

        float span = GetPinchSpan();
        if (span > 1f && previousSpan > 1f)
        {
            Transform camera = interaction.artifactCamera.transform;
            Vector3 position = camera.localPosition;
            // Scale camera distance by the inverse change in finger separation
            position.z = -Mathf.Clamp(-position.z * previousSpan / span,
                interaction.minDistance, interaction.maxDistance);
            camera.localPosition = position;
        }
        previousSpan = span;
    }

    // Measure the distance between the two active pointers
    private float GetPinchSpan()
    {
        if (pointers.Count != 2)
            return 0f;

        var positions = pointers.Values.GetEnumerator();
        positions.MoveNext();
        Vector2 first = positions.Current;
        positions.MoveNext();
        return Vector2.Distance(first, positions.Current);
    }
}
