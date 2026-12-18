// Validates scene references, artifact assets, and portrait layout before an Android build

using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class MuseumARProjectSetup
{
    // Run the preflight checks for the mobile AR scene and its artifacts
    private static void ValidateDeployment(Scene scene)
    {
        ValidateSavedAR(scene);
        ValidateInteraction(scene);
        Require(PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait,
            "The Android demo must be built in Portrait.");

        foreach (GameObject root in scene.GetRootGameObjects())
            ValidateReferences(root);

        ArtifactUI artifacts = FindSingle<ArtifactUI>(scene);
        foreach (ArtifactUI.ArtifactInfo artifact in artifacts.artifacts)
        {
            Require(artifact.modelPrefab != null &&
                    artifact.modelPrefab.GetComponentInChildren<Renderer>(true) != null &&
                    !string.IsNullOrWhiteSpace(artifact.artifactName) &&
                    !string.IsNullOrWhiteSpace(artifact.description),
                $"Artifact {artifact.id} is missing its model or description.");
            ValidateReferences(artifact.modelPrefab);
        }

        RawImage view = FindSingle<MuseumARArtifactGestures>(scene).GetComponent<RawImage>();
        Require(view.texture == artifacts.artifactCamera.targetTexture &&
                artifacts.modelPivot != null && artifacts.closeButton != null,
            "The viewer must use the artifact camera's RenderTexture and existing controls.");

        ValidatePortraitLayout(scene, artifacts);
        Debug.Log("[Museum AR] Deployment preflight passed: scene and prefab references, 9:16 layout and Portrait settings.");
    }

    // Detect missing scripts and broken serialized references in a hierarchy
    private static void ValidateReferences(GameObject root)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) == 0,
                $"Missing Script on {child.name}.");
            foreach (Component component in child.GetComponents<Component>())
            {
                using var serialized = new SerializedObject(component);
                using SerializedProperty property = serialized.GetIterator();
                while (property.Next(true))
                {
                    // A stored entity ID with no resolved object indicates a broken reference
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None)
                    {
                        throw new System.InvalidOperationException(
                            $"Missing Reference on {child.name}/{component.GetType().Name}: {property.propertyPath}.");
                    }
                }
            }
        }
    }

    // Check that mobile canvases and controls fit the portrait layout
    private static void ValidatePortraitLayout(Scene scene, ArtifactUI artifacts)
    {
        Rect screen = new Rect(0f, 0f, 1080f, 1920f);
        NavigationUI navigation = FindSingle<NavigationUI>(scene);
        var navigationScaler = navigation.GetComponent<CanvasScaler>();
        RectTransform panel = (RectTransform)artifacts.artifactPanel.transform;
        var artifactScaler = panel.GetComponentInParent<CanvasScaler>(true);
        Require(navigationScaler.referenceResolution == screen.size &&
                artifactScaler.referenceResolution == screen.size &&
                navigationScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                artifactScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize,
            "Both mobile canvases must scale from a 9:16 reference.");

        Rect hud = MeasureRect(FindRect(navigation.transform, "AR Calibration HUD"), screen);
        RequireDisjointAndWithin(screen, hud,
            MeasureRect((RectTransform)navigation.destinationDropdown.transform, screen),
            MeasureRect((RectTransform)navigation.startButton.transform, screen),
            MeasureRect((RectTransform)navigation.stopButton.transform, screen));
        RequireDisjointAndWithin(hud,
            MeasureRect(FindRect(navigation.transform, "Tracking Status"), hud),
            MeasureRect(FindRect(navigation.transform, "Calibrate"), hud),
            MeasureRect(FindRect(navigation.transform, "Reset Calibration"), hud));
        RequireDisjointAndWithin(screen,
            MeasureRect(artifacts.artifactTitle.rectTransform, screen),
            MeasureRect((RectTransform)artifacts.closeButton.transform, screen),
            MeasureRect(FindRect(panel, "Mobile Model Area"), screen),
            MeasureRect(FindRect(panel, "Description_Box"), screen));
    }

    // Resolve UI anchors and offsets into a rectangle within the parent
    private static Rect MeasureRect(RectTransform item, Rect parent)
    {
        Vector2 min = parent.min + Vector2.Scale(parent.size, item.anchorMin) + item.offsetMin;
        Vector2 max = parent.min + Vector2.Scale(parent.size, item.anchorMax) + item.offsetMax;
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    // Ensure that all controls stay within their layout region without overlap
    private static void RequireDisjointAndWithin(Rect parent, params Rect[] items)
    {
        for (int i = 0; i < items.Length; i++)
        {
            Rect item = items[i];
            Require(item.width > 0 && item.height > 0 && item.xMin >= parent.xMin &&
                    item.xMax <= parent.xMax && item.yMin >= parent.yMin && item.yMax <= parent.yMax &&
                    !items.Take(i).Any(other => other.Overlaps(item)),
                "Mobile controls overlap or fall outside their 9:16 layout region.");
        }
    }
}
