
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

    [HideInInspector]
    public int[] cells;

    public void Initialize()
    {
        cells = new int[columns * rows];
    }

    public bool IsValid()
    {
        return columns > 0 && rows > 0 &&
               cellSize > 0 && cells != null &&
               cells.Length == columns * rows;
    }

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

    public int GetCell(int x, int z)
    {
        return cells[z * columns + x];
    }

    public void SetCell(int x, int z, int value)
    {
        cells[z * columns + x] = value;
    }

    public void Fill(int value)
    {
        if (!IsValid())
            Initialize();

        for (int i = 0; i < cells.Length; i++)
            cells[i] = value;
    }

    public void ExportMap()
    {
        if (!IsValid())
        {
            Debug.LogWarning("Grid is not initialized.");
            return;
        }

        StringBuilder sb = new StringBuilder();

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
