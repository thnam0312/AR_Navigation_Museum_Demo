// Fits artifact models to a consistent size and centers them in the viewer

using UnityEngine;

public class ArtifactViewer : MonoBehaviour
{
    public Transform modelPivot;
    public float targetSize = 0.6f;

    // Scale and center the loaded model around the viewer pivot
    [ContextMenu("Fit Model")]
    public void FitModel()
    {
        if (modelPivot == null ||
            modelPivot.childCount == 0)
            return;

        modelPivot.localRotation = Quaternion.identity;

        Transform model = modelPivot.GetChild(0);

        model.localPosition = Vector3.zero;
        model.localScale = Vector3.one;

        Renderer[] renderers =
            model.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }

        float maxSize = Mathf.Max(
            bounds.size.x,
            bounds.size.y,
            bounds.size.z
        );

        if (maxSize <= 0.000001f)
            return;

        float scale = targetSize / maxSize;

        model.localScale *= scale;

        // Recalculate bounds after scaling to find the model's current world-space center
        bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }

        model.position +=
            modelPivot.position - bounds.center;
    }
}
