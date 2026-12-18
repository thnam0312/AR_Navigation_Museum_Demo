// Measures the museum model using its combined renderer bounds

using UnityEngine;

public class MuseumMeasure : MonoBehaviour
{
    // Log the museum model's world-space dimensions and bounds
    [ContextMenu("Measure Museum")]
    public void MeasureMuseum()
    {
        Renderer[] renderers =
            GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
        {
            Debug.LogWarning("No mesh found!");
            return;
        }

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }

        Debug.Log(
            "===== MUSEUM SIZE =====\n" +
            "Width X: " + bounds.size.x + "\n" +
            "Height Y: " + bounds.size.y + "\n" +
            "Length Z: " + bounds.size.z + "\n" +
            "Min: " + bounds.min + "\n" +
            "Max: " + bounds.max + "\n" +
            "Center: " + bounds.center
        );
    }
}

