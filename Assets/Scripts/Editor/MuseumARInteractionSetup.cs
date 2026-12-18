// Configures mobile navigation controls, hotspot input, and the artifact viewer layout

using System;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class MuseumARProjectSetup
{
    // Configure, validate, and save mobile interaction in the AR scene
    [MenuItem("Museum AR/Setup AR Interaction")]
    public static void SetupARInteraction()
    {
        if (!CanOpenScene())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        FindSingle<MuseumARAlignment>(scene);
        if (!HasAndroidPlayerConfiguration())
            ConfigureAndroidPlayer();
        int mobileIndex = Array.IndexOf(QualitySettings.names, "Mobile");
        Require(mobileIndex >= 0, "The project's Mobile quality level is missing.");
        if (QualitySettings.GetRenderPipelineAssetAt(mobileIndex) !=
            AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ARPipeline))
            ConfigureRenderer();

        ConfigureInteraction(scene);
        ValidateSavedAR(scene);
        ValidateInteraction(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "Could not save the AR interactions.");
        AssetDatabase.SaveAssets();
        Debug.Log("[Museum AR] Mobile navigation and artifact controls saved.");
    }

    // Connect the AR camera and touch input to navigation and artifact controls
    private static void ConfigureInteraction(Scene scene)
    {
        XROrigin origin = FindSingle<XROrigin>(scene);
        NavigationManager navigation = FindSingle<NavigationManager>(scene);
        navigation.player = origin.Camera.transform;
        navigation.updateInterval = 0.25f;

        ArtifactHotspot[] hotspots = FindAll<ArtifactHotspot>(scene);
        Require(hotspots.Length == 3 && hotspots.Select(item => item.artifactId).OrderBy(id => id)
            .SequenceEqual(new[] { 303, 404, 505 }), "Unexpected artifact hotspots.");
        Transform hotspotRoot = hotspots[0].transform.parent;
        Require(hotspots.All(item => item.transform.parent == hotspotRoot), "Hotspots must share their existing map parent.");
        foreach (ArtifactHotspot hotspot in hotspots)
        {
            HotspotBillboard billboard = hotspot.GetComponentInChildren<HotspotBillboard>(true);
            billboard.targetCamera = origin.Camera;
            billboard.GetComponent<Canvas>().worldCamera = origin.Camera;
        }
        hotspotRoot.gameObject.SetActive(false);
        AssignReferences(FindSingle<MuseumARAlignment>(scene), ("hotspotRoot", hotspotRoot.gameObject));

        FindSingle<InputSystemUIInputModule>(scene).pointerBehavior =
            UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
        ConfigureNavigationLayout(FindSingle<NavigationUI>(scene));
        ConfigureArtifactLayout(scene, FindSingle<ArtifactUI>(scene));
    }

    // Arrange calibration and navigation controls within the mobile safe area
    private static void ConfigureNavigationLayout(NavigationUI navigation)
    {
        ConfigureCanvas(navigation.GetComponent<CanvasScaler>());
        RectTransform safeArea = GetRect(navigation.transform, "Mobile Navigation Safe Area");
        AddSafeArea(safeArea);
        RectTransform hud = FindRect(navigation.transform, "AR Calibration HUD");
        Reparent(hud, safeArea);
        Place(hud, new Vector2(0f, 1f), Vector2.one, new Vector2(28f, -322f), new Vector2(-28f, -20f));
        TMP_Text status = FindRect(hud, "Tracking Status").GetComponent<TMP_Text>();
        status.enableAutoSizing = true;
        status.fontSizeMin = 25f;
        status.fontSizeMax = 36f;

        RectTransform dropdown = (RectTransform)navigation.destinationDropdown.transform;
        Reparent(dropdown, safeArea);
        Place(dropdown, Vector2.zero, Vector2.right, new Vector2(28f, 138f), new Vector2(-28f, 242f));
        RectTransform start = (RectTransform)navigation.startButton.transform;
        Reparent(start, safeArea);
        Place(start, Vector2.zero, new Vector2(0.5f, 0f), new Vector2(28f, 22f), new Vector2(-12f, 122f));
        RectTransform stop = (RectTransform)navigation.stopButton.transform;
        Reparent(stop, safeArea);
        Place(stop, new Vector2(0.5f, 0f), Vector2.right, new Vector2(12f, 22f), new Vector2(-28f, 122f));
    }

    // Lay out the artifact viewer and wire its touch and scrolling controls
    private static void ConfigureArtifactLayout(Scene scene, ArtifactUI artifact)
    {
        RectTransform panel = (RectTransform)artifact.artifactPanel.transform;
        ConfigureCanvas(panel.GetComponentInParent<CanvasScaler>(true));
        RectTransform safeArea = GetRect(panel, "Mobile Artifact Safe Area");
        AddSafeArea(safeArea);

        RectTransform title = artifact.artifactTitle.rectTransform;
        Reparent(title, safeArea);
        Place(title, new Vector2(0f, 0.88f), Vector2.one, new Vector2(28f, 6f), new Vector2(-162f, -12f));
        artifact.artifactTitle.enableAutoSizing = true;
        artifact.artifactTitle.fontSizeMin = 28f;
        artifact.artifactTitle.fontSizeMax = 58f;
        RectTransform close = (RectTransform)artifact.closeButton.transform;
        Reparent(close, safeArea);
        Place(close, new Vector2(1f, 0.88f), Vector2.one, new Vector2(-150f, 8f), new Vector2(-24f, -14f));
        RectTransform titleLine = FindRect(panel, "Title_Line");
        Reparent(titleLine, safeArea);
        Place(titleLine, new Vector2(0f, 0.88f), new Vector2(1f, 0.88f),
            new Vector2(28f, 0f), new Vector2(-28f, 3f));

        RectTransform modelArea = GetRect(safeArea, "Mobile Model Area");
        Place(modelArea, new Vector2(0f, 0.44f), new Vector2(1f, 0.87f),
            new Vector2(28f, 4f), new Vector2(-28f, -4f));
        RectTransform modelView = FindRect(panel, "Artifact_Model_View");
        Reparent(modelView, modelArea);
        var aspect = GetOrAdd<AspectRatioFitter>(modelView.gameObject);
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        RenderTexture texture = artifact.artifactCamera.targetTexture;
        aspect.aspectRatio = (float)texture.width / texture.height;
        modelView.GetComponent<RawImage>().raycastTarget = true;

        RectTransform description = FindRect(panel, "Description_Box");
        Reparent(description, safeArea);
        Place(description, Vector2.zero, new Vector2(1f, 0.43f), new Vector2(28f, 20f), new Vector2(-28f, 0f));
        RectTransform header = FindRect(description, "Description_Header");
        Place(header, new Vector2(0f, 1f), Vector2.one, new Vector2(20f, -82f), new Vector2(-20f, -10f));
        RectTransform divider = FindRect(description, "Description_Line");
        Place(divider, new Vector2(0f, 1f), Vector2.one, new Vector2(20f, -88f), new Vector2(-20f, -85f));
        ScrollRect scroll = ConfigureDescriptionScroll(description, artifact.descriptionText);

        // Disable legacy pointer handlers so the mobile gesture component controls the viewer
        foreach (ArtifactInteraction existing in FindAll<ArtifactInteraction>(scene))
            existing.enabled = false;
        ArtifactInteraction interaction = modelView.GetComponent<ArtifactInteraction>();
        interaction.artifactCamera = artifact.artifactCamera;
        interaction.modelPivot = artifact.modelPivot;
        AssignReferences(GetOrAdd<MuseumARArtifactGestures>(modelView.gameObject),
            ("interaction", interaction), ("descriptionScroll", scroll));
    }

    // Build a vertically scrollable viewport for artifact descriptions
    private static ScrollRect ConfigureDescriptionScroll(RectTransform description, TMP_Text text)
    {
        RectTransform viewport = GetRect(description, "Mobile Description Viewport");
        Place(viewport, Vector2.zero, Vector2.one, new Vector2(22f, 16f), new Vector2(-22f, -98f));
        GetOrAdd<RectMask2D>(viewport.gameObject);
        // Use a transparent viewport image to receive scroll input
        Image inputArea = GetOrAdd<Image>(viewport.gameObject);
        inputArea.color = Color.clear;
        inputArea.raycastTarget = true;

        RectTransform content = text.rectTransform;
        Reparent(content, viewport);
        Place(content, new Vector2(0f, 1f), Vector2.one, Vector2.zero, Vector2.zero);
        content.pivot = new Vector2(0.5f, 1f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.enableAutoSizing = false;
        text.fontSize = 40f;
        text.raycastTarget = false;
        GetOrAdd<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect scroll = GetOrAdd<ScrollRect>(viewport.gameObject);
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        return scroll;
    }

    // Verify hotspot visibility, mobile safe areas, and viewer gesture setup
    private static void ValidateInteraction(Scene scene)
    {
        MuseumARAlignment alignment = FindSingle<MuseumARAlignment>(scene);
        var alignmentData = new SerializedObject(alignment);
        var hotspotRoot = (GameObject)alignmentData.FindProperty("hotspotRoot").objectReferenceValue;
        Require(hotspotRoot != null && !hotspotRoot.activeSelf &&
                hotspotRoot.GetComponentsInChildren<ArtifactHotspot>(true).Length == 3,
            "Hotspots must start hidden and share the tracking gate.");
        Require(FindAll<MuseumARSafeArea>(scene).Length == 2 &&
                FindSingle<MuseumARArtifactGestures>(scene).GetComponent<RawImage>().raycastTarget &&
                !FindAll<ArtifactInteraction>(scene).Any(item => item.enabled),
            "Mobile safe area or viewer gestures are incomplete.");
    }

    // Set canvas scaling for the portrait reference resolution
    private static void ConfigureCanvas(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    // Make a full-size UI container adapt to the device's safe area
    private static void AddSafeArea(RectTransform rect)
    {
        Place(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        GetOrAdd<MuseumARSafeArea>(rect.gameObject);
    }

    // Find the uniquely named UI element in a hierarchy
    private static RectTransform FindRect(Transform root, string name)
    {
        return root.GetComponentsInChildren<RectTransform>(true).Single(item => item.name == name);
    }

    // Move a UI element to its intended parent when needed
    private static void Reparent(RectTransform rect, RectTransform parent)
    {
        if (rect.parent != parent)
            rect.SetParent(parent, false);
    }

    // Set a UI element's anchors and offsets
    private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 insetMin, Vector2 insetMax)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = insetMin;
        rect.offsetMax = insetMax;
    }
}
