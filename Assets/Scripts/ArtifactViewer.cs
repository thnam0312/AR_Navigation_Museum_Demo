
using UnityEngine;

public class ArtifactViewer : MonoBehaviour
{
    public Transform modelPivot;
    public float targetSize = 0.6f;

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

        // Tinh lai tam sau khi tang kich thuoc
        bounds = renderers[0].bounds;

        foreach (Renderer r in renderers)
        {
            bounds.Encapsulate(r.bounds);
        }

        // Dua tam mo hinh ve Model_Pivot
        model.position +=
            modelPivot.position - bounds.center;
    }
}
