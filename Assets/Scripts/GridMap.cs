// Stores and exports the navigation grid used to build the walkable floor

using UnityEngine;
using System.IO;
using System.Text;

public class GridMap : MonoBehaviour
{
    [Header("Grid Settings")]
    public int columns = 36;
    public int rows = 40;
    public float cellSize = 0.25f;

    [Header("Grid Origin")]
    public Vector3 origin = new Vector3(-4.5f, 0f, -5f);

    // Cell values use 0 for blocked space, 1 for walkable space, and higher values for artifact IDs
    [HideInInspector]
    public int[] cells;

    // Allocate storage for the configured grid dimensions
    public void Initialize()
    {
        cells = new int[columns * rows];
    }

    // Check that the grid dimensions, cell size, and storage agree
    public bool IsValid()
    {
        return columns > 0 && rows > 0 &&
               cellSize > 0 && cells != null &&
               cells.Length == columns * rows;
    }

    // Locate the center of a grid cell in world space
    public Vector3 GetCellCenter(int x, int z)
    {
        return transform.TransformPoint(
            origin + new Vector3(
                (x + 0.5f) * cellSize,
                0f,
                (z + 0.5f) * cellSize
            )
        );
    }

    // Read a cell's value from the grid
    public int GetCell(int x, int z)
    {
        return cells[z * columns + x];
    }

    // Update a cell's value in the grid
    public void SetCell(int x, int z, int value)
    {
        cells[z * columns + x] = value;
    }

    // Assign the same value to every cell
    public void Fill(int value)
    {
        if (!IsValid())
            Initialize();

        for (int i = 0; i < cells.Length; i++)
            cells[i] = value;
    }

    // Write the grid to the project's text map
    public void ExportMap()
    {
        if (!IsValid())
        {
            Debug.LogWarning("Grid is not initialized.");
            return;
        }

        StringBuilder sb = new StringBuilder();

        // Write the highest Z row first to match the map file format
        for (int z = rows - 1; z >= 0; z--)
        {
            for (int x = 0; x < columns; x++)
            {
                sb.Append(GetCell(x, z));

                if (x < columns - 1)
                    sb.Append(" ");
            }

            sb.AppendLine();
        }

        string folder = Path.Combine(
            Application.dataPath, "Maps"
        );

        Directory.CreateDirectory(folder);

        string path = Path.Combine(folder, "map.txt");

        File.WriteAllText(path, sb.ToString());

        Debug.Log("Exported map: " + path);
    }
}
