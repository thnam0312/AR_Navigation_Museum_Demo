// Builds walkable floor tiles and artifact targets from a text map

using UnityEngine;
using System;

public class MapGenerator : MonoBehaviour
{
    [Header("Map References")]
    public TextAsset mapFile;
    public GridMap gridMap;
    public GameObject tilePrefab;
    public Transform generatedFloor;

    [Header("Floor Settings")]
    public float tileThickness = 0.02f;
    public bool showFloor = true;

    // Generate the walkable floor and navigation targets from the map file
    [ContextMenu("Generate Map")]
    public void GenerateMap()
    {
        if (mapFile == null || gridMap == null ||
            tilePrefab == null || generatedFloor == null)
        {
            Debug.LogError("Missing map references!");
            return;
        }

        string[] lines = mapFile.text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries
        );

        int rows = lines.Length;

        if (rows != gridMap.rows)
        {
            Debug.LogError("Invalid map row count!");
            return;
        }

        int[,] values = new int[rows, gridMap.columns];

        // Validate all cells before replacing the existing floor
        for (int r = 0; r < rows; r++)
        {
            string[] tokens = lines[r].Split(
                new[] { ' ', '\t' },
                StringSplitOptions.RemoveEmptyEntries
            );

            if (tokens.Length != gridMap.columns)
            {
                Debug.LogError("Invalid columns at row " + r);
                return;
            }

            for (int x = 0; x < tokens.Length; x++)
            {
                if (!int.TryParse(tokens[x], out int value)
                    || value < 0)
                {
                    Debug.LogError("Invalid cell value!");
                    return;
                }

                values[r, x] = value;
            }
        }

        ClearMap();

        int tileCount = 0;
        int targetCount = 0;

        for (int r = 0; r < rows; r++)
        {
            // The first text row corresponds to the highest Z coordinate
            int z = rows - 1 - r;

            for (int x = 0; x < gridMap.columns; x++)
            {
                int value = values[r, x];

                if (value == 0)
                    continue;

                Vector3 center =
                    gridMap.GetCellCenter(x, z);

                // Lower each tile so its top surface stays at the grid height
                Vector3 position = center -
                    gridMap.transform.up *
                    (tileThickness / 2f);

                GameObject tile = Instantiate(
                    tilePrefab,
                    position,
                    gridMap.transform.rotation,
                    generatedFloor
                );

                tile.name = $"Tile_{x}_{z}";

                tile.transform.localScale = new Vector3(
                    gridMap.cellSize,
                    tileThickness,
                    gridMap.cellSize
                );

                foreach (Renderer renderer in
                    tile.GetComponentsInChildren<Renderer>())
                {
                    renderer.enabled = showFloor;
                }

                tileCount++;

                if (value > 1)
                {
                    GameObject target = new GameObject(
                        "Target_" + value
                    );

                    target.transform.SetParent(
                        generatedFloor
                    );

                    target.transform.position = center;
                    target.transform.rotation =
                        gridMap.transform.rotation;

                    targetCount++;
                }
            }
        }

        Debug.Log(
            "MAP GENERATED SUCCESSFULLY\n" +
            "Tiles: " + tileCount + "\n" +
            "Targets: " + targetCount
        );
    }

    // Remove all generated tiles and targets
    [ContextMenu("Clear Map")]
    public void ClearMap()
    {
        if (generatedFloor == null)
            return;

        for (int i = generatedFloor.childCount - 1;
             i >= 0; i--)
        {
            GameObject child =
                generatedFloor.GetChild(i).gameObject;

            if (Application.isPlaying)
            {
                // Deactivate the child while Unity defers its destruction
                child.SetActive(false);
                Destroy(child);
            }
            else
            {
                DestroyImmediate(child);
            }
        }
    }

    // Hide the generated floor surfaces
    [ContextMenu("Hide Floor")]
    public void HideFloor()
    {
        showFloor = false;
        SetFloorVisibility(false);
    }

    // Show the generated floor surfaces
    [ContextMenu("Show Floor")]
    public void ShowFloor()
    {
        showFloor = true;
        SetFloorVisibility(true);
    }

    // Apply visibility to the generated floor renderers
    private void SetFloorVisibility(bool visible)
    {
        if (generatedFloor == null)
            return;

        foreach (Renderer renderer in
            generatedFloor.GetComponentsInChildren<Renderer>())
        {
            renderer.enabled = visible;
        }
    }
}
