// Displays and animates directional arrows along the active navigation route

using UnityEngine;
using System.Collections.Generic;

public class ArrowPathRenderer : MonoBehaviour
{
    [Header("References")]
    public GameObject arrowPrefab;
    public Transform arrowContainer;

    [Header("Arrow Settings")]
    public float spacing = 0.5f;
    public float heightOffset = 0.02f;

    [Header("Animation")]
    public float moveSpeed = 0.6f;

    private Vector3[] pathCorners;
    private float totalLength;
    private float offset;

    private List<GameObject> arrows =
        new List<GameObject>();

    // Set the route and refresh its arrows
    public void DrawPath(Vector3[] corners)
    {
        pathCorners = corners;
        totalLength = 0f;

        if (corners == null || corners.Length < 2)
        {
            ClearArrows();
            return;
        }

        for (int i = 0; i < corners.Length - 1; i++)
        {
            totalLength += Vector3.Distance(
                corners[i], corners[i + 1]
            );
        }

        UpdateArrows();
    }

    // Advance the arrows along the route each frame
    private void Update()
    {
        if (pathCorners == null ||
            pathCorners.Length < 2)
            return;

        offset = Mathf.Repeat(
            offset + moveSpeed * Time.deltaTime,
            Mathf.Max(spacing, 0.01f)
        );

        UpdateArrows();
    }

    // Position and orient pooled arrows along the route
    private void UpdateArrows()
    {
        float step = Mathf.Max(spacing, 0.01f);
        int index = 0;

        for (float distance = offset;
             distance < totalLength;
             distance += step)
        {
            Vector3 position;
            Vector3 direction;

            GetPointOnPath(
                distance,
                out position,
                out direction
            );

            if (index >= arrows.Count)
            {
                GameObject arrow = Instantiate(
                    arrowPrefab, arrowContainer
                );

                arrows.Add(arrow);
            }

            GameObject current = arrows[index];

            current.SetActive(true);

            current.transform.position =
                position + Vector3.up * heightOffset;

            // Keep the arrows level where the route changes height
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
            {
                current.transform.rotation =
                    Quaternion.LookRotation(direction);
            }

            index++;
        }

        for (int i = index; i < arrows.Count; i++)
        {
            arrows[i].SetActive(false);
        }
    }

    // Locate a point and its direction along the route
    private void GetPointOnPath(
        float distance,
        out Vector3 position,
        out Vector3 direction)
    {
        for (int i = 0; i < pathCorners.Length - 1; i++)
        {
            Vector3 start = pathCorners[i];
            Vector3 end = pathCorners[i + 1];

            float length = Vector3.Distance(start, end);

            if (length < 0.0001f)
                continue;

            if (distance <= length)
            {
                position = Vector3.Lerp(
                    start, end, distance / length
                );

                direction = (end - start).normalized;
                return;
            }

            distance -= length;
        }

        int last = pathCorners.Length - 1;

        position = pathCorners[last];

        direction = (
            pathCorners[last] - pathCorners[last - 1]
        ).normalized;
    }

    // Remove the arrows and reset the route
    public void ClearArrows()
    {
        pathCorners = null;
        totalLength = 0f;
        offset = 0f;

        foreach (GameObject arrow in arrows)
        {
            if (arrow != null)
                Destroy(arrow);
        }

        arrows.Clear();
    }
}
