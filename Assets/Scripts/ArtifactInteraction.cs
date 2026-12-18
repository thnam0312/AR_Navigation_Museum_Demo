// Handles pointer controls for rotating and zooming the artifact model

using UnityEngine;
using UnityEngine.EventSystems;

public class ArtifactInteraction : MonoBehaviour,
    IDragHandler, IScrollHandler
{
    public Transform modelPivot;
    public Camera artifactCamera;

    public float rotationSpeed = 0.5f;
    public float zoomSpeed = 0.1f;

    public float minDistance = 0.5f;
    public float maxDistance = 2.5f;

    // Rotate the artifact model in response to a drag
    public void OnDrag(PointerEventData eventData)
    {
        if (modelPivot == null)
            return;

        float rotationX =
            eventData.delta.y * rotationSpeed;

        float rotationY =
            -eventData.delta.x * rotationSpeed;

        modelPivot.Rotate(
            Vector3.up,
            rotationY,
            Space.World
        );

        modelPivot.Rotate(
            Vector3.right,
            rotationX,
            Space.World
        );
    }

    // Zoom the artifact camera within its allowed range
    public void OnScroll(PointerEventData eventData)
    {
        if (artifactCamera == null)
            return;

        Vector3 position =
            artifactCamera.transform.localPosition;

        float distance = -position.z;

        distance -=
            eventData.scrollDelta.y * zoomSpeed;

        distance = Mathf.Clamp(
            distance,
            minDistance,
            maxDistance
        );

        position.z = -distance;

        artifactCamera.transform.localPosition =
            position;
    }
}
