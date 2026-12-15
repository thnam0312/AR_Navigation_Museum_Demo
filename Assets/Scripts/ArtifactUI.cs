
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

    void Start()
    {
        closeButton.onClick.AddListener(CloseArtifact);
        CloseArtifact();
    }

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

    public void CloseArtifact()
    {
        ClearModel();

        artifactPanel.SetActive(false);
        artifactCamera.enabled = false;

        navigationCanvas.SetActive(true);

        if (playerController != null)
            playerController.enabled = true;
    }

    private void ClearModel()
    {
        if (currentModel != null)
        {
            currentModel.transform.SetParent(null);
            currentModel.SetActive(false);
            Destroy(currentModel);
            currentModel = null;
        }
    }

    [ContextMenu("Test Open 303")]
    public void TestOpen303()
    {
        if (Application.isPlaying)
            OpenArtifact(303);
    }
}
