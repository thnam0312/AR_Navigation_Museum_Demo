// Keeps hotspot graphics aligned with the viewing camera

using UnityEngine;

public class HotspotBillboard : MonoBehaviour
{
    public Camera targetCamera;

    // Align the hotspot with its assigned camera or the main camera
    void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
            return;

        transform.rotation = targetCamera.transform.rotation;
    }
}