// Connects a scene hotspot to its artifact in the viewer

using UnityEngine;

public class ArtifactHotspot : MonoBehaviour
{
    public int artifactId;
    public ArtifactUI artifactUI;

    // Open the artifact linked to this hotspot
    public void Open()
    {
        if (artifactUI != null)
        {
            artifactUI.OpenArtifact(artifactId);
        }
    }
}
