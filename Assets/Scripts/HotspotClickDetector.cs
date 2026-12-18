// Detects mouse clicks on artifact hotspots in the desktop demo

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class HotspotClickDetector : MonoBehaviour
{
    public Camera mainCamera;
    public GameObject artifactPanel;

    public float clickDistance = 100f;

    // Raycast into the scene for clicks outside the UI while the viewer is closed
    void Update()
    {
        if (artifactPanel.activeSelf)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null &&
            EventSystem.current.IsPointerOverGameObject())
            return;

        Ray ray = mainCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (Physics.Raycast(ray, out RaycastHit hit,
            clickDistance))
        {
            ArtifactHotspot hotspot =
                hit.collider.GetComponentInParent
                <ArtifactHotspot>();

            if (hotspot != null)
            {
                hotspot.Open();
            }
        }
    }
}
