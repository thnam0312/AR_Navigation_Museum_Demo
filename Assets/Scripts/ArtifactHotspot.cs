
using UnityEngine;

public class ArtifactHotspot : MonoBehaviour
{
    public int artifactId;
    public ArtifactUI artifactUI;

    public void Open()
    {
        if (artifactUI != null)
        {
            artifactUI.OpenArtifact(artifactId);
        }
    }
}
