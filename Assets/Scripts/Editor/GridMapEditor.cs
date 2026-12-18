// Adds Unity Editor tools for painting, previewing, and exporting the navigation grid

using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(GridMap))]
public class GridMapEditor : Editor
{
    private int paintValue = 1;
    private bool paintMode = false;

    // Draw the grid setup, painting, and export controls in the Inspector
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GridMap map = (GridMap)target;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            "Grid Map Tools", EditorStyles.boldLabel
        );

        if (GUILayout.Button("Initialize Grid"))
        {
            Undo.RecordObject(map, "Initialize Grid");
            map.Initialize();
            EditorUtility.SetDirty(map);
            SceneView.RepaintAll();
        }

        if (!map.IsValid())
        {
            EditorGUILayout.HelpBox(
                "Initialize Grid first.",
                MessageType.Warning
            );
            return;
        }

        paintMode = EditorGUILayout.Toggle(
            "Paint Mode", paintMode
        );

        paintValue = Mathf.Max(0,
            EditorGUILayout.IntField(
                "Paint Value", paintValue
            )
        );

        if (GUILayout.Button("Fill All Walkable (1)"))
        {
            Undo.RecordObject(map, "Fill Grid");
            map.Fill(1);
            EditorUtility.SetDirty(map);
        }

        if (GUILayout.Button("Clear All (0)"))
        {
            Undo.RecordObject(map, "Clear Grid");
            map.Fill(0);
            EditorUtility.SetDirty(map);
        }

        if (GUILayout.Button("Export map.txt"))
        {
            map.ExportMap();
            AssetDatabase.Refresh();
        }

        SceneView.RepaintAll();
    }

    // Draw the grid overlay and handle cell painting in the Scene view
    private void OnSceneGUI()
    {
        GridMap map = (GridMap)target;

        if (!map.IsValid())
            return;

        for (int z = 0; z < map.rows; z++)
        {
            for (int x = 0; x < map.columns; x++)
            {
                Vector3 center =
                    map.GetCellCenter(x, z);

                // Lift the overlay slightly above the map to avoid depth conflicts
                center += map.transform.up * 0.015f;

                float half = map.cellSize / 2f;

                Vector3 right =
                    map.transform.right * half;

                Vector3 forward =
                    map.transform.forward * half;

                Vector3[] corners =
                {
                    center - right - forward,
                    center - right + forward,
                    center + right + forward,
                    center + right - forward
                };

                int value = map.GetCell(x, z);

                Color fill;

                if (value == 0)
                    fill = new Color(1f, 0f, 0f, 0.12f);
                else if (value == 1)
                    fill = new Color(0f, 1f, 0f, 0.25f);
                else
                    fill = new Color(0f, 0.5f, 1f, 0.65f);

                Handles.DrawSolidRectangleWithOutline(
                    corners,
                    fill,
                    new Color(1f, 1f, 1f, 0.35f)
                );

                if (value > 1)
                    Handles.Label(
                        center, value.ToString()
                    );
            }
        }

        if (!paintMode)
            return;

        Event e = Event.current;

        HandleUtility.AddDefaultControl(
            GUIUtility.GetControlID(FocusType.Passive)
        );

        if ((e.type == EventType.MouseDown ||
             e.type == EventType.MouseDrag) &&
             e.button == 0 && !e.alt)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(
                e.mousePosition
            );

            // Project the mouse ray onto the grid plane to locate the painted cell
            Plane plane = new Plane(
                map.transform.up,
                map.transform.TransformPoint(map.origin)
            );

            if (plane.Raycast(ray, out float distance))
            {
                Vector3 local =
                    map.transform.InverseTransformPoint(
                        ray.GetPoint(distance)
                    ) - map.origin;

                int x = Mathf.FloorToInt(
                    local.x / map.cellSize
                );

                int z = Mathf.FloorToInt(
                    local.z / map.cellSize
                );

                if (x >= 0 && x < map.columns &&
                    z >= 0 && z < map.rows)
                {
                    if (map.GetCell(x, z) != paintValue)
                    {
                        Undo.RecordObject(
                            map, "Paint Cell"
                        );

                        map.SetCell(x, z, paintValue);

                        EditorUtility.SetDirty(map);
                    }

                    e.Use();
                    SceneView.RepaintAll();
                }
            }
        }
    }
}
