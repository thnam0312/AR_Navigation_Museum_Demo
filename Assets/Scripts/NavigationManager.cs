// Calculates and refreshes NavMesh routes and controls their arrow guidance

using UnityEngine;
using UnityEngine.AI;

public class NavigationManager : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform destination;
    public ArrowPathRenderer arrowRenderer;

    [Header("Navigation Settings")]
    public float floorY = 0f;
    public float sampleDistance = 0.5f;
    public float updateInterval = 0.5f;
    public float arrivalDistance = 0.4f;

    private NavMeshPath path;
    private bool isNavigating;
    private float timer;

    // Recalculate the active route at the configured interval
    private void Update()
    {
        if (!isNavigating)
            return;

        timer += Time.deltaTime;

        if (timer >= updateInterval)
        {
            timer = 0f;
            CalculatePath();
        }
    }

    // Begin routing to the current destination
    [ContextMenu("Start Navigation")]
    public void StartNavigation()
    {
        if (!isActiveAndEnabled)
            return;

        isNavigating = true;
        timer = 0f;
        CalculatePath();
    }

    // Select a destination and start navigation
    public void NavigateTo(Transform target)
    {
        destination = target;
        StartNavigation();
    }

    // Find a complete route and update guidance based on the remaining distance
    [ContextMenu("Calculate Path")]
    public void CalculatePath()
    {
        if (!isActiveAndEnabled)
            return;

        if (player == null ||
            destination == null ||
            arrowRenderer == null)
        {
            Debug.LogWarning(
                "Missing navigation references!"
            );
            return;
        }

        // Use the map floor height when sampling the player's position on the NavMesh
        Vector3 startPosition = player.position;
        startPosition.y = floorY;

        if (!NavMesh.SamplePosition(
            startPosition,
            out NavMeshHit startHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            arrowRenderer.ClearArrows();
            Debug.LogWarning("Player is outside NavMesh!");
            return;
        }

        if (!NavMesh.SamplePosition(
            destination.position,
            out NavMeshHit endHit,
            sampleDistance,
            NavMesh.AllAreas))
        {
            arrowRenderer.ClearArrows();
            Debug.LogWarning("Target is outside NavMesh!");
            return;
        }

        path = new NavMeshPath();

        bool found = NavMesh.CalculatePath(
            startHit.position,
            endHit.position,
            NavMesh.AllAreas,
            path
        );

        if (!found ||
            path.status != NavMeshPathStatus.PathComplete)
        {
            arrowRenderer.ClearArrows();
            Debug.LogWarning("No complete path found!");
            return;
        }

        float distance = 0f;

        for (int i = 0; i < path.corners.Length - 1; i++)
        {
            distance += Vector3.Distance(
                path.corners[i],
                path.corners[i + 1]
            );
        }

        if (distance <= arrivalDistance)
        {
            arrowRenderer.ClearArrows();
            return;
        }

        arrowRenderer.DrawPath(path.corners);

        Debug.Log(
            "Path found. Distance: " +
            distance.ToString("F2") + " m"
        );
    }

    // Stop route updates and clear the arrows
    [ContextMenu("Stop Navigation")]
    public void StopNavigation()
    {
        isNavigating = false;

        if (arrowRenderer != null)
            arrowRenderer.ClearArrows();
    }
}
