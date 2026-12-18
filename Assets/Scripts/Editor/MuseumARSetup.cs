// Creates the mobile demo map, bakes its NavMesh, and validates routes and hotspots

using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class MuseumARSetup
{
    private const string SourceScenePath = "Assets/Scenes/Museum_Demo.unity";
    private const string ScenePath = "Assets/Scenes/Museum_Mobile_AR.unity";
    private const string MapPath = "Assets/Maps/map_cafe.txt";
    private const string NavMeshFolder = "Assets/Scenes/Museum_Mobile_AR";
    private const string NavMeshPath = NavMeshFolder + "/NavMesh-Generated_Floor.asset";
    private const int Columns = 12;
    private const int Rows = 18;
    private const float CellSize = 0.5f;
    private const float FloorY = 0f;
    private const int TableColumn = 10;
    private const float HotspotHeight = 1.25f;
    private const float PositionTolerance = 0.01f;

    private static readonly Vector2Int StartCell = new Vector2Int(5, 0);
    private static readonly int[] ArtifactIds = { 303, 404, 505 };

    // Build and save the cafe demo map from the desktop scene template
    [MenuItem("Museum AR/Setup Demo Map")]
    public static void SetupDemoMap()
    {
        if (!CanSwitchScenes())
            return;

        TextAsset mapFile = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
        int[,] cells = ReadMap(mapFile);

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            Require(AssetDatabase.CopyAsset(SourceScenePath, ScenePath), $"Cannot copy {SourceScenePath}.");

        Scene scene = OpenDemoScene();
        Require(FindAll<MuseumARAlignment>(scene).Length == 0,
            "This scene is configured for AR. Use Setup AR or Validate AR.");
        MapGenerator generator = FindSingle<MapGenerator>(scene);
        GridMap grid = generator.GetComponent<GridMap>();
        Transform floor = generator.generatedFloor;
        NavMeshSurface surface = floor.GetComponent<NavMeshSurface>();
        NavigationManager navigation = FindSingle<NavigationManager>(scene);
        NavigationUI navigationUI = FindSingle<NavigationUI>(scene);
        DemoPlayerController player = FindSingle<DemoPlayerController>(scene);
        ArtifactUI artifactUI = FindSingle<ArtifactUI>(scene);
        HotspotClickDetector hotspotDetector = FindSingle<HotspotClickDetector>(scene);
        Camera mainCamera = player.playerCamera.GetComponent<Camera>();
        ArtifactHotspot[] hotspots = FindAll<ArtifactHotspot>(scene);

        Transform museumModel = FindSingle<MuseumMeasure>(scene).transform;
        museumModel.gameObject.SetActive(false);
        grid.transform.parent.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        grid.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        floor.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

        grid.columns = Columns;
        grid.rows = Rows;
        grid.cellSize = CellSize;
        grid.origin = Vector3.zero;
        grid.Initialize();
        for (int z = 0; z < Rows; z++)
        {
            for (int x = 0; x < Columns; x++)
                grid.SetCell(x, z, cells[x, z]);
        }

        generator.gridMap = grid;
        generator.mapFile = mapFile;
        generator.showFloor = true;
        generator.GenerateMap();

        player.transform.SetPositionAndRotation(CellCenter(grid, StartCell), Quaternion.identity);
        navigation.player = player.transform;
        navigation.destination = null;
        navigation.floorY = FloorY;
        navigationUI.navigationManager = navigation;
        navigationUI.generatedFloor = floor;
        hotspotDetector.mainCamera = mainCamera;
        hotspotDetector.artifactPanel = artifactUI.artifactPanel;
        if (artifactUI.artifactCamera.TryGetComponent(out AudioListener artifactListener))
            artifactListener.enabled = false;

        foreach (int id in ArtifactIds)
        {
            ArtifactHotspot hotspot = GetHotspot(hotspots, id);
            hotspot.name = $"Hotspot_{id}";
            hotspot.artifactUI = artifactUI;
            hotspot.transform.position = GetHotspotPosition(grid, FindTargetCell(cells, id));
            HotspotBillboard billboard = hotspot.GetComponentInChildren<HotspotBillboard>();
            billboard.targetCamera = mainCamera;
            Canvas canvas = billboard.GetComponent<Canvas>();
            canvas.worldCamera = mainCamera;
            // Let the hotspot's 3D collider receive clicks through the decorative canvas
            if (canvas.TryGetComponent(out UnityEngine.UI.GraphicRaycaster raycaster))
                raycaster.enabled = false;
        }

        surface.RemoveData();
        surface.navMeshData = null;
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Physics.SyncTransforms();
        surface.BuildNavMesh();
        Require(surface.navMeshData != null, "NavMesh bake did not produce data.");
        ValidateScene(scene, cells, false);
        SaveNavMesh(surface);

        EditorSceneManager.MarkSceneDirty(scene);
        Require(EditorSceneManager.SaveScene(scene), $"Cannot save {ScenePath}.");
        Debug.Log($"[Museum AR] Setup complete: {ScenePath}");
    }

    // Open and validate the saved mobile demo map
    [MenuItem("Museum AR/Validate Demo Map")]
    public static void ValidateDemoMap()
    {
        if (!CanSwitchScenes())
            return;

        ValidateSavedMap(OpenDemoScene());
    }

    // Compare the saved scene and NavMesh with the source text map
    internal static void ValidateSavedMap(Scene scene)
    {
        int[,] cells = ReadMap(AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath));
        ValidateScene(scene, cells, true);
    }

    // Check editor state and handle unsaved scene changes before switching scenes
    private static bool CanSwitchScenes()
    {
        Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode before using Museum AR map tools.");
        return Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
    }

    // Open the mobile demo scene in isolation for NavMesh validation
    private static Scene OpenDemoScene()
    {
        Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null, "Run Setup Demo Map first.");
        return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    // Parse the demo map and validate its cells, start position, and artifact targets
    private static int[,] ReadMap(TextAsset mapFile)
    {
        Require(mapFile != null, $"Missing {MapPath}.");
        string[] lines = mapFile.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        Require(lines.Length == Rows, $"Expected {Rows} rows in {MapPath}.");
        int[,] cells = new int[Columns, Rows];
        HashSet<int> foundIds = new HashSet<int>();
        for (int row = 0; row < Rows; row++)
        {
            string[] tokens = lines[row].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            Require(tokens.Length == Columns, $"Expected {Columns} columns on row {row + 1}.");
            // The first text row corresponds to the highest Z coordinate
            int z = Rows - 1 - row;
            for (int x = 0; x < Columns; x++)
            {
                Require(int.TryParse(tokens[x], out int value) && value >= 0,
                    $"Invalid map cell ({x},{z}).");
                if (value > 1)
                    Require(ArtifactIds.Contains(value) && foundIds.Add(value), $"Unexpected or duplicate target {value}.");
                cells[x, z] = value;
            }
        }

        Require(foundIds.Count == ArtifactIds.Length, "Map is missing one or more artifact targets.");
        Require(cells[StartCell.x, StartCell.y] > 0, $"Start cell {StartCell} is blocked.");
        return cells;
    }

    // Save the baked NavMesh while preserving any existing asset reference
    private static void SaveNavMesh(NavMeshSurface surface)
    {
        if (!AssetDatabase.IsValidFolder(NavMeshFolder))
            AssetDatabase.CreateFolder("Assets/Scenes", "Museum_Mobile_AR");

        NavMeshData bakedData = surface.navMeshData;
        NavMeshData savedData = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
        if (savedData == null)
        {
            AssetDatabase.CreateAsset(bakedData, NavMeshPath);
            savedData = bakedData;
        }
        else
        {
            surface.RemoveData();
            EditorUtility.CopySerialized(bakedData, savedData);
            EditorUtility.SetDirty(savedData);
            surface.navMeshData = savedData;
            surface.AddData();
            UnityEngine.Object.DestroyImmediate(bakedData);
        }

        AssetDatabase.SaveAssetIfDirty(savedData);
    }

    // Check map geometry, route reachability, and artifact hotspot placement and interaction
    private static void ValidateScene(Scene scene, int[,] cells, bool requireSavedNavMesh)
    {
        MapGenerator generator = FindSingle<MapGenerator>(scene);
        GridMap grid = generator.gridMap;
        Transform floor = generator.generatedFloor;
        NavMeshSurface surface = floor.GetComponent<NavMeshSurface>();
        NavigationManager navigation = FindSingle<NavigationManager>(scene);
        NavigationUI navigationUI = FindSingle<NavigationUI>(scene);
        DemoPlayerController player = FindSingle<DemoPlayerController>(scene);
        ArtifactUI artifactUI = FindSingle<ArtifactUI>(scene);
        HotspotClickDetector detector = FindSingle<HotspotClickDetector>(scene);
        ArtifactHotspot[] hotspots = FindAll<ArtifactHotspot>(scene);
        Camera mainCamera = player.playerCamera.GetComponent<Camera>();
        bool arConfigured = FindAll<MuseumARAlignment>(scene).Length != 0;

        Require(AssetDatabase.GetAssetPath(generator.mapFile) == MapPath && grid.IsValid() &&
                grid.columns == Columns && grid.rows == Rows && Mathf.Approximately(grid.cellSize, CellSize) &&
                grid.origin == Vector3.zero && grid.transform.position == Vector3.zero,
            "Unexpected demo map or grid settings.");
        Require(surface.isActiveAndEnabled && surface.navMeshData != null, "Demo NavMesh data is missing.");
        if (requireSavedNavMesh)
            Require(AssetDatabase.GetAssetPath(surface.navMeshData) == NavMeshPath, "Scene must use its own baked NavMesh.");

        Require((arConfigured || (player.isActiveAndEnabled && navigation.player == player.transform)) &&
                Mathf.Approximately(navigation.floorY, FloorY) &&
                navigationUI.navigationManager == navigation && navigationUI.generatedFloor == floor &&
                navigationUI.destinationDropdown != null && navigationUI.startButton != null && navigationUI.stopButton != null,
            "Desktop navigation references are incomplete.");
        Vector3 start = CellCenter(grid, StartCell);
        Require(IsNear(player.transform.position, start) && IsNear(player.transform.forward, Vector3.forward),
            "Test player has the wrong spawn pose.");
        Require(NavMesh.SamplePosition(start, out NavMeshHit startHit, 0.05f, NavMesh.AllAreas),
            $"Start cell {StartCell} is outside the baked NavMesh.");

        Dictionary<string, Transform> generated = new Dictionary<string, Transform>();
        foreach (Transform child in floor)
            Require(generated.TryAdd(child.name, child), $"Duplicate generated object {child.name}.");
        int walkableCount = 0;
        for (int z = 0; z < Rows; z++)
        {
            for (int x = 0; x < Columns; x++)
            {
                Require(grid.GetCell(x, z) == cells[x, z], $"Grid differs from TXT at ({x},{z}).");
                if (cells[x, z] == 0)
                    continue;
                walkableCount++;
                Require(generated.TryGetValue($"Tile_{x}_{z}", out Transform tile) &&
                        tile.GetComponent<Collider>() != null &&
                        IsNear(tile.position + Vector3.up * (generator.tileThickness / 2f), grid.GetCellCenter(x, z)),
                    $"Missing or misplaced walkable tile ({x},{z}).");
            }
        }

        Require(generated.Count == walkableCount + ArtifactIds.Length && hotspots.Length == ArtifactIds.Length,
            "Unexpected tile, target or hotspot count.");
        Require((arConfigured || (detector.isActiveAndEnabled && detector.mainCamera == mainCamera)) &&
                detector.artifactPanel == artifactUI.artifactPanel &&
                artifactUI.artifactCamera != null && artifactUI.artifactCamera.targetTexture != null &&
                artifactUI.artifactViewer != null && artifactUI.closeButton != null,
            "Artifact camera, viewer or hotspot references are incomplete.");

        Physics.SyncTransforms();
        foreach (int id in ArtifactIds)
        {
            Vector2Int cell = FindTargetCell(cells, id);
            Require(generated.TryGetValue($"Target_{id}", out Transform target) &&
                    IsNear(target.position, CellCenter(grid, cell)), $"Target {id} is missing or off its walkable cell.");
            Require(NavMesh.SamplePosition(target.position, out NavMeshHit endHit, 0.05f, NavMesh.AllAreas),
                $"Target {id} is outside the baked NavMesh.");
            NavMeshPath path = new NavMeshPath();
            Require(NavMesh.CalculatePath(startHit.position, endHit.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete, $"No complete path to target {id}.");

            ArtifactHotspot hotspot = GetHotspot(hotspots, id);
            Vector3 tablePosition = GetHotspotPosition(grid, cell);
            Require(hotspot.enabled && (arConfigured || hotspot.gameObject.activeInHierarchy) && hotspot.artifactUI == artifactUI &&
                    IsNear(hotspot.transform.position, tablePosition) && cells[TableColumn, cell.y] == 0 &&
                    artifactUI.artifacts.Count(artifact => artifact.id == id && artifact.modelPrefab != null) == 1,
                $"Hotspot {id} must map to its artifact and sit outside the walkable floor.");
            Vector3 rayOrigin = target.position + Vector3.up * HotspotHeight;
            Vector3 rayDirection = tablePosition - rayOrigin;
            if (!hotspot.gameObject.activeInHierarchy)
            {
                Require(hotspot.GetComponent<Collider>() != null && hotspot.GetComponent<Collider>().enabled,
                    $"Hotspot {id} is missing its collider.");
                Debug.Log($"[Museum AR] {id}: target ({cell.x},{cell.y}), complete path, hotspot gated by tracking.");
                continue;
            }
            Require(Physics.Raycast(rayOrigin, rayDirection.normalized, out RaycastHit hit, detector.clickDistance) &&
                    hit.collider.GetComponentInParent<ArtifactHotspot>() == hotspot,
                $"Hotspot {id} is not clickable from its target.");

            Debug.Log($"[Museum AR] {id}: target ({cell.x},{cell.y}), complete path, hotspot raycast passed.");
        }

        Debug.Log($"[Museum AR] Validation passed: {walkableCount} walkable tiles, 3 targets, 3 hotspots, start {StartCell} facing +Z.");
    }

    // Place the hotspot above the table in the target's grid row
    private static Vector3 GetHotspotPosition(GridMap grid, Vector2Int target)
    {
        return grid.GetCellCenter(TableColumn, target.y) + Vector3.up * HotspotHeight;
    }

    // Locate the world-space center of a cell stored as grid coordinates
    private static Vector3 CellCenter(GridMap grid, Vector2Int cell)
    {
        return grid.GetCellCenter(cell.x, cell.y);
    }

    // Locate an artifact's target cell in the map data
    private static Vector2Int FindTargetCell(int[,] cells, int id)
    {
        for (int z = 0; z < Rows; z++)
        {
            for (int x = 0; x < Columns; x++)
            {
                if (cells[x, z] == id)
                    return new Vector2Int(x, z);
            }
        }

        throw new InvalidOperationException($"Missing target {id} in {MapPath}.");
    }

    // Find the unique hotspot linked to an artifact
    private static ArtifactHotspot GetHotspot(ArtifactHotspot[] hotspots, int id)
    {
        return hotspots.Single(hotspot => hotspot.artifactId == id);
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

    // Compare two positions using the map validation tolerance
    private static bool IsNear(Vector3 actual, Vector3 expected)
    {
        return (actual - expected).sqrMagnitude <= PositionTolerance * PositionTolerance;
    }

    // Raise an editor error when a map setup or validation check fails
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
