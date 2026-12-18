// Configures the mobile AR scene, Android and rendering settings, and development APK builds

using System;
using System.IO;
using System.Linq;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARCore;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

public static partial class MuseumARProjectSetup
{
    private const string ScenePath = "Assets/Scenes/Museum_Mobile_AR.unity";
    private const string PackageId = "com.museumarnavigation.test";
    private const string ApkPath = "Builds/Android/Museum_AR_Demo.apk";
    private const string MobileRenderer = "Assets/Settings/Mobile_Renderer.asset";
    private const string MobilePipeline = "Assets/Settings/Mobile_RPAsset.asset";
    private const string ARRenderer = "Assets/Settings/Mobile_AR_Renderer.asset";
    private const string ARPipeline = "Assets/Settings/Mobile_AR_RPAsset.asset";
    private const int ARRendererIndex = 1;
    private static readonly Vector3 MapStart = new Vector3(2.75f, 0f, 0.25f);

    // Configure and save the mobile AR scene and its project settings
    [MenuItem("Museum AR/Setup AR")]
    public static void SetupAR()
    {
        if (!CanOpenScene())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        ConfigureAndroid();
        ConfigureRenderer();
        ConfigureScene(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), "Could not save the AR scene.");
        AssetDatabase.SaveAssets();
        ValidateSavedAR(scene);
    }

    // Run deployment validation for the mobile AR scene
    [MenuItem("Museum AR/Validate AR")]
    public static void ValidateAR()
    {
        if (CanOpenScene())
            ValidateDeployment(EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single));
    }

    // Validate the scene and build an Android development APK
    [MenuItem("Museum AR/Build Test APK")]
    public static void BuildTestAPK()
    {
        if (!CanOpenScene())
            return;

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        ValidateDeployment(scene);
        Require(BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android),
            "Android Build Support is unavailable.");
        Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
        bool previousBundle = EditorUserBuildSettings.buildAppBundle;
        bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
        string previousBeeThreads = Environment.GetEnvironmentVariable("BEE_BUILD_THREADS");
        try
        {
            // Limit IL2CPP build workers to reduce peak memory use
            if (!int.TryParse(previousBeeThreads, out int threads) || threads < 1 || threads > 2)
                Environment.SetEnvironmentVariable("BEE_BUILD_THREADS", "2");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Require(!Application.isBatchMode && EditorUserBuildSettings.SwitchActiveBuildTarget(
                        BuildTargetGroup.Android, BuildTarget.Android),
                    "Activate Android before building. In batch mode pass -buildTarget Android.");
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            });
            Require(report.summary.result == BuildResult.Succeeded && File.Exists(ApkPath),
                $"Test APK build ended with {report.summary.result}. See the build log for details.");
            var apk = new FileInfo(ApkPath);
            Debug.Log($"[Museum AR] Test APK: {apk.FullName} ({apk.Length:N0} bytes)");
        }
        finally
        {
            EditorUserBuildSettings.buildAppBundle = previousBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
            Environment.SetEnvironmentVariable("BEE_BUILD_THREADS", previousBeeThreads);
        }
    }

    // Check editor state and handle unsaved scene changes before opening the AR scene
    private static bool CanOpenScene()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before configuring AR.");
        return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    // Set up the Android player and initialize ARCore on launch
    private static void ConfigureAndroid()
    {
        ConfigureAndroidPlayer();

        const string xrSettingsPath = "Assets/XR/XRGeneralSettings.asset";
        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey,
                out XRGeneralSettingsPerBuildTarget xrSettings))
        {
            xrSettings = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(xrSettingsPath);
            if (xrSettings == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/XR"))
                    AssetDatabase.CreateFolder("Assets", "XR");
                xrSettings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(xrSettings, xrSettingsPath);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, xrSettings, true);
        }

        XRGeneralSettings android = xrSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
        if (android == null || android.Manager == null)
            xrSettings.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);
        android = xrSettings.SettingsForBuildTarget(BuildTargetGroup.Android);
        android.InitManagerOnStart = true;
        if (!android.Manager.activeLoaders.Any(loader => loader is ARCoreLoader))
            Require(XRPackageMetadataStore.AssignLoader(android.Manager, typeof(ARCoreLoader).FullName,
                BuildTargetGroup.Android), "Could not assign the Android ARCore loader.");
        EditorUtility.SetDirty(android);
        EditorUtility.SetDirty(xrSettings);

        const string arCorePath = "Assets/XR/ARCoreSettings.asset";
        ARCoreSettings arCore = ARCoreSettings.currentSettings ??
                                AssetDatabase.LoadAssetAtPath<ARCoreSettings>(arCorePath);
        if (arCore == null)
        {
            arCore = ScriptableObject.CreateInstance<ARCoreSettings>();
            AssetDatabase.CreateAsset(arCore, arCorePath);
        }
        arCore.requirement = ARCoreSettings.Requirement.Required;
        arCore.depth = ARCoreSettings.Requirement.Optional;
        ARCoreSettings.currentSettings = arCore;
    }

    // Apply the Android app identifier, SDK, architecture, graphics, and orientation settings
    private static void ConfigureAndroidPlayer()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
    }

    // Check the Android graphics API, architecture, and scripting backend
    private static bool HasAndroidPlayerConfiguration()
    {
        return !PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) &&
               PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).SequenceEqual(new[] { GraphicsDeviceType.OpenGLES3 }) &&
               PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64 &&
               PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP;
    }

    // Set up a mobile URP renderer for the AR camera background
    private static void ConfigureRenderer()
    {
        UniversalRendererData renderer = CopyAssetIfMissing<UniversalRendererData>(MobileRenderer, ARRenderer);
        if (!renderer.rendererFeatures.Any(feature => feature is ARBackgroundRendererFeature))
        {
            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "AR Background Renderer Feature";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            renderer.rendererFeatures.Add(feature);
            Require(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long fileId),
                "Could not persist the AR background renderer feature.");
            var data = new SerializedObject(renderer);
            // Store the feature's local file ID so URP can reload it from the renderer asset
            SerializedProperty featureMap = data.FindProperty("m_RendererFeatureMap");
            featureMap.arraySize = renderer.rendererFeatures.Count;
            featureMap.GetArrayElementAtIndex(featureMap.arraySize - 1).longValue = fileId;
            data.ApplyModifiedPropertiesWithoutUndo();
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
        }

        UniversalRenderPipelineAsset pipeline = CopyAssetIfMissing<UniversalRenderPipelineAsset>(MobilePipeline, ARPipeline);
        var pipelineData = new SerializedObject(pipeline);
        SerializedProperty renderers = pipelineData.FindProperty("m_RendererDataList");
        // Keep the standard mobile renderer as default and reserve a separate slot for AR
        renderers.arraySize = 2;
        renderers.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRenderer);
        renderers.GetArrayElementAtIndex(ARRendererIndex).objectReferenceValue = renderer;
        pipelineData.FindProperty("m_DefaultRendererIndex").intValue = 0;
        pipelineData.ApplyModifiedPropertiesWithoutUndo();

        int mobileIndex = Array.IndexOf(QualitySettings.names, "Mobile");
        Require(mobileIndex >= 0, "The project's Mobile quality level is missing.");
        var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        quality.FindProperty("m_QualitySettings").GetArrayElementAtIndex(mobileIndex)
            .FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
        quality.ApplyModifiedPropertiesWithoutUndo();
    }

    // Configure AR tracking, calibration, navigation, and hotspot input in the scene
    private static void ConfigureScene(Scene scene)
    {
        DemoPlayerController desktopPlayer = FindSingle<DemoPlayerController>(scene);
        Camera desktopCamera = desktopPlayer.playerCamera.GetComponent<Camera>();
        desktopCamera.enabled = false;
        desktopCamera.tag = "Untagged";
        desktopPlayer.gameObject.SetActive(false);
        FindSingle<HotspotClickDetector>(scene).enabled = false;

        MapGenerator map = FindSingle<MapGenerator>(scene);
        map.showFloor = false;
        foreach (Renderer renderer in map.generatedFloor.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;

        GameObject sessionObject = GetRoot(scene, "AR Session");
        GetOrAdd<ARSession>(sessionObject).attemptUpdate = true;
        GetOrAdd<ARInputManager>(sessionObject);

        GameObject originObject = GetRoot(scene, "XR Origin");
        XROrigin origin = GetOrAdd<XROrigin>(originObject);
        GameObject offset = GetChild(origin.transform, "Camera Offset");
        Camera camera = GetOrAdd<Camera>(GetChild(offset.transform, "AR Camera"));
        camera.tag = "MainCamera";
        camera.nearClipPlane = 0.05f;
        camera.farClipPlane = desktopCamera.farClipPlane;
        camera.cullingMask = desktopCamera.cullingMask;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        GetOrAdd<AudioListener>(camera.gameObject);

        origin.Origin = originObject;
        origin.CameraFloorOffsetObject = offset;
        origin.Camera = camera;
        origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.NotSpecified;
        origin.CameraYOffset = 0f;
        GetOrAdd<ARCameraManager>(camera.gameObject);
        GetOrAdd<ARCameraBackground>(camera.gameObject);
        UniversalAdditionalCameraData arCameraData = GetOrAdd<UniversalAdditionalCameraData>(camera.gameObject);
        arCameraData.SetRenderer(ARRendererIndex);
        arCameraData.renderPostProcessing = false;

        TrackedPoseDriver poseDriver = GetOrAdd<TrackedPoseDriver>(camera.gameObject);
        poseDriver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
        poseDriver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
        poseDriver.positionInput = PoseInput("AR Position", "devicePosition", "Vector3");
        poseDriver.rotationInput = PoseInput("AR Rotation", "deviceRotation", "Quaternion");
        poseDriver.ignoreTrackingState = true;

        ARPlaneManager planeManager = GetOrAdd<ARPlaneManager>(originObject);
        planeManager.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        ARRaycastManager raycastManager = GetOrAdd<ARRaycastManager>(originObject);

        ArtifactUI artifacts = FindSingle<ArtifactUI>(scene);
        artifacts.playerController = null;
        foreach (HotspotBillboard billboard in FindAll<HotspotBillboard>(scene))
        {
            billboard.targetCamera = camera;
            billboard.GetComponent<Canvas>().worldCamera = camera;
        }

        NavigationManager navigation = FindSingle<NavigationManager>(scene);
        navigation.player = camera.transform;
        navigation.enabled = false;
        NavigationUI navigationUI = FindSingle<NavigationUI>(scene);
        navigationUI.startButton.interactable = false;
        MuseumARAlignment alignment = GetOrAdd<MuseumARAlignment>(originObject);
        if (navigationUI.transform.Find("Mobile Navigation Safe Area") == null)
            ConfigureHud(navigationUI, artifacts.artifactTitle.font, alignment, origin, camera, planeManager, raycastManager);
        else
            ConfigureInteraction(scene);
        AssignReferences(GetOrAdd<MuseumARHotspotInput>(originObject),
            ("alignment", alignment), ("arCamera", camera), ("artifactPanel", artifacts.artifactPanel));
    }

    // Create the calibration controls, tracking status, and floor crosshair
    private static void ConfigureHud(NavigationUI navUI, TMP_FontAsset font, MuseumARAlignment alignment,
        XROrigin origin, Camera camera, ARPlaneManager planeManager, ARRaycastManager raycastManager)
    {
        RectTransform hud = GetRect(navUI.transform, "AR Calibration HUD");
        hud.anchorMin = new Vector2(0f, 1f);
        hud.anchorMax = Vector2.one;
        hud.pivot = new Vector2(0.5f, 1f);
        hud.sizeDelta = new Vector2(-64f, 255f);
        hud.anchoredPosition = new Vector2(0f, -72f);
        Image background = GetOrAdd<Image>(hud.gameObject);
        background.color = new Color(0.03f, 0.08f, 0.12f, 0.9f);
        background.raycastTarget = false;

        RectTransform statusRect = GetRect(hud, "Tracking Status");
        statusRect.anchorMin = new Vector2(0f, 0.38f);
        statusRect.anchorMax = Vector2.one;
        statusRect.offsetMin = new Vector2(24f, 0f);
        statusRect.offsetMax = new Vector2(-24f, -14f);
        TMP_Text status = CreateLabel(statusRect, font, "Waiting for AR tracking", 31f);
        status.alignment = TextAlignmentOptions.TopLeft;

        Button calibrate = CreateButton(hud, "Calibrate", font, 0f, 0.5f);
        Button reset = CreateButton(hud, "Reset Calibration", font, 0.5f, 1f);
        calibrate.interactable = false;
        RectTransform crosshair = GetRect(navUI.transform, "Floor Crosshair");
        crosshair.anchorMin = crosshair.anchorMax = new Vector2(0.5f, 0.5f);
        crosshair.anchoredPosition = Vector2.zero;
        crosshair.sizeDelta = new Vector2(100f, 100f);
        CreateLabel(crosshair, font, "+", 70f);
        crosshair.gameObject.SetActive(false);

        AssignReferences(alignment, ("xrOrigin", origin.transform), ("arCamera", camera),
            ("planeManager", planeManager), ("raycastManager", raycastManager),
            ("navigation", navUI.navigationManager), ("startNavigation", navUI.startButton),
            ("calibrateButton", calibrate), ("resetButton", reset), ("statusText", status),
            ("calibrationReticle", crosshair.gameObject));
        var alignmentData = new SerializedObject(alignment);
        alignmentData.FindProperty("mapStart").vector3Value = MapStart;
        alignmentData.ApplyModifiedPropertiesWithoutUndo();
    }

    // Create or configure a labeled button in the calibration panel
    private static Button CreateButton(RectTransform parent, string name, TMP_FontAsset font, float left, float right)
    {
        RectTransform rect = GetRect(parent, name);
        rect.anchorMin = new Vector2(left, 0f);
        rect.anchorMax = new Vector2(right, 0.36f);
        rect.offsetMin = new Vector2(20f, 16f);
        rect.offsetMax = new Vector2(-20f, 0f);
        Image image = GetOrAdd<Image>(rect.gameObject);
        image.color = new Color(0.08f, 0.4f, 0.49f);
        Button button = GetOrAdd<Button>(rect.gameObject);
        button.targetGraphic = image;
        RectTransform label = GetRect(rect, "Label");
        label.anchorMin = Vector2.zero;
        label.anchorMax = Vector2.one;
        label.offsetMin = label.offsetMax = Vector2.zero;
        CreateLabel(label, font, name, 35f);
        return button;
    }

    // Configure a TextMesh Pro label for the calibration UI
    private static TMP_Text CreateLabel(RectTransform rect, TMP_FontAsset font, string text, float fontSize)
    {
        TextMeshProUGUI label = GetOrAdd<TextMeshProUGUI>(rect.gameObject);
        label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    // Verify AR scene setup, Android settings, rendering, and alignment
    private static void ValidateSavedAR(Scene scene)
    {
        MuseumARSetup.ValidateSavedMap(scene);
        XROrigin origin = FindSingle<XROrigin>(scene);
        Require(FindSingle<ARSession>(scene).isActiveAndEnabled &&
                FindSingle<ARInputManager>(scene).isActiveAndEnabled &&
                origin.Camera != null && origin.Camera.CompareTag("MainCamera") &&
                origin.Camera.GetComponent<ARCameraManager>() != null &&
                origin.Camera.GetComponent<ARCameraBackground>() != null &&
                origin.Camera.GetComponent<TrackedPoseDriver>() != null &&
                origin.GetComponent<ARPlaneManager>() != null && origin.GetComponent<ARRaycastManager>() != null,
            "AR Session, camera tracking or plane raycasting is incomplete.");
        Require(!FindSingle<DemoPlayerController>(scene).gameObject.activeSelf &&
                !FindSingle<HotspotClickDetector>(scene).enabled &&
                FindSingle<MapGenerator>(scene).generatedFloor.GetComponentsInChildren<Renderer>(true).All(item => !item.enabled),
            "Desktop input or floor renderers are still active.");

        NavigationManager navigation = FindSingle<NavigationManager>(scene);
        Require(navigation.player == origin.Camera.transform && !navigation.enabled &&
                !FindSingle<NavigationUI>(scene).startButton.interactable,
            "Navigation must start disabled and use the AR camera.");
        var alignment = new SerializedObject(FindSingle<MuseumARAlignment>(scene));
        foreach (string field in new[] { "xrOrigin", "arCamera", "planeManager", "raycastManager", "navigation",
                     "startNavigation", "calibrateButton", "resetButton", "statusText", "calibrationReticle" })
            Require(alignment.FindProperty(field).objectReferenceValue != null, $"AR alignment reference '{field}' is missing.");
        Require(alignment.FindProperty("mapStart").vector3Value == MapStart, "Unexpected AR spawn pose.");

        XRGeneralSettings android = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        Require(android != null && android.InitManagerOnStart && android.Manager != null &&
                android.Manager.activeLoaders.Any(loader => loader is ARCoreLoader) &&
                ARCoreSettings.currentSettings != null &&
                ARCoreSettings.currentSettings.requirement == ARCoreSettings.Requirement.Required,
            "Android must initialize ARCore in AR Required mode.");
        Require(HasAndroidPlayerConfiguration(),
            "Android must build with OpenGLES3, ARM64 and IL2CPP.");
        var mobile = QualitySettings.GetRenderPipelineAssetAt(Array.IndexOf(QualitySettings.names, "Mobile"));
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ARRenderer);
        Require(mobile == AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(ARPipeline) &&
                renderer != null && renderer.rendererFeatures.Any(feature => feature is ARBackgroundRendererFeature && feature.isActive),
            "The mobile renderer is missing the camera background.");

        ValidateAlignmentMath();
        Debug.Log("[Museum AR] AR scene, navigation gate, alignment math, Android loader and URP validation passed.");
    }

    // Check that calibration preserves camera height and aligns the map position and heading
    private static void ValidateAlignmentMath()
    {
        Pose original = new Pose(new Vector3(1f, 2f, 3f), Quaternion.Euler(0f, 20f, 0f));
        Vector3 camera = new Vector3(-1f, 4f, 7f);
        Vector3 forward = Quaternion.Euler(0f, 80f, 0f) * Vector3.forward;
        Vector3 floor = new Vector3(camera.x, 2.5f, camera.z);
        Pose aligned = MuseumARAlignment.AlignOrigin(original, camera, forward, floor.y, MapStart);
        Quaternion change = aligned.rotation * Quaternion.Inverse(original.rotation);
        Vector3 mappedFloor = aligned.position + change * (floor - original.position);
        Vector3 mappedCamera = aligned.position + change * (camera - original.position);
        Require(Vector3.Distance(mappedFloor, MapStart) < 0.001f &&
                Vector3.Distance(change * forward, Vector3.forward) < 0.001f &&
                Mathf.Abs(mappedCamera.y - 1.5f) < 0.001f,
            "The XR Origin alignment did not map the spawn, yaw and floor height correctly.");
    }

    // Bind an input action to handheld AR device tracking
    private static InputActionProperty PoseInput(string name, string path, string control)
    {
        return new InputActionProperty(new InputAction(name, InputActionType.PassThrough,
            "<HandheldARInputDevice>/" + path, expectedControlType: control));
    }

    // Set serialized object references on a component
    private static void AssignReferences(Component component, params (string field, UnityEngine.Object value)[] references)
    {
        var data = new SerializedObject(component);
        foreach (var reference in references)
            data.FindProperty(reference.field).objectReferenceValue = reference.value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // Reuse an existing asset or copy it from the source
    private static T CopyAssetIfMissing<T>(string source, string destination) where T : UnityEngine.Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(destination) == null)
            Require(AssetDatabase.CopyAsset(source, destination), $"Could not copy {source}.");
        return AssetDatabase.LoadAssetAtPath<T>(destination);
    }

    // Find or create a named UI child
    private static RectTransform GetRect(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
            return (RectTransform)child;
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    // Find or create a named child object
    private static GameObject GetChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
            return child.gameObject;
        var result = new GameObject(name);
        result.transform.SetParent(parent, false);
        return result;
    }

    // Find or create a named scene root
    private static GameObject GetRoot(Scene scene, string name)
    {
        return scene.GetRootGameObjects().SingleOrDefault(item => item.name == name) ?? new GameObject(name);
    }

    // Reuse an existing component or attach a new one
    private static T GetOrAdd<T>(GameObject owner) where T : Component
    {
        return owner.TryGetComponent(out T component) ? component : owner.AddComponent<T>();
    }

    // Find the only component of its type in the scene
    private static T FindSingle<T>(Scene scene) where T : Component
    {
        return FindAll<T>(scene).Single();
    }

    // Find matching components across scene roots, including inactive objects
    private static T[] FindAll<T>(Scene scene) where T : Component
    {
        return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    }

    // Raise an editor error when a setup or validation check fails
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
