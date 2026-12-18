// Manages artifact details, model display, and the transition between browsing and navigation

using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ArtifactUI : MonoBehaviour
{
    [System.Serializable]
    public class ArtifactInfo
    {
        public int id;
        public string artifactName;

        [TextArea(5, 15)]
        public string description;

        public GameObject modelPrefab;
    }

    public ArtifactInfo[] artifacts;

    public GameObject artifactPanel;
    public GameObject navigationCanvas;

    public TMP_Text artifactTitle;
    public TMP_Text descriptionText;

    public Button closeButton;

    public Transform modelPivot;
    public Camera artifactCamera;
    public ArtifactViewer artifactViewer;

    public DemoPlayerController playerController;

    private GameObject currentModel;

    // Wire the close button and initialize the viewer in its closed state
    void Start()
    {
        closeButton.onClick.AddListener(CloseArtifact);
        CloseArtifact();
    }

    // Load an artifact and show its model and details
    public void OpenArtifact(int id)
    {
        ArtifactInfo info = System.Array.Find(
            artifacts, a => a.id == id
        );

        if (info == null || info.modelPrefab == null)
        {
            Debug.LogWarning("Khong tim thay hien vat: " + id);
            return;
        }

        ClearModel();

        modelPivot.localRotation = Quaternion.identity;

        currentModel = Instantiate(
            info.modelPrefab, modelPivot
        );

        artifactViewer.FitModel();

        artifactCamera.transform.localPosition =
            new Vector3(0, 0, -1);

        artifactTitle.text = info.artifactName;
        descriptionText.text = info.description;

        artifactPanel.SetActive(true);
        artifactCamera.enabled = true;

        navigationCanvas.SetActive(false);

        if (playerController != null)
            playerController.enabled = false;
    }

    // Close the viewer and restore navigation controls
    public void CloseArtifact()
    {
        ClearModel();

        artifactPanel.SetActive(false);
        artifactCamera.enabled = false;

        navigationCanvas.SetActive(true);

        if (playerController != null)
            playerController.enabled = true;
    }

    // Remove the current artifact model from the viewer
    private void ClearModel()
    {
        if (currentModel != null)
        {
            // Detach the model before deferred destruction so fitting can find the next model
            currentModel.transform.SetParent(null);
            currentModel.SetActive(false);
            Destroy(currentModel);
            currentModel = null;
        }
    }

    // Open artifact 303 in Play Mode for testing
    [ContextMenu("Test Open 303")]
    public void TestOpen303()
    {
        if (Application.isPlaying)
            OpenArtifact(303);
    }
}
