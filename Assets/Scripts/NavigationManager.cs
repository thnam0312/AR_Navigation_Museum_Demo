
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

    [ContextMenu("Start Navigation")]
    public void StartNavigation()
    {
        isNavigating = true;
        timer = 0f;
        CalculatePath();
    }

    public void NavigateTo(Transform target)
    {
        destination = target;
        StartNavigation();
    }

    [ContextMenu("Calculate Path")]
    public void CalculatePath()
    {
        if (player == null ||
            destination == null ||
            arrowRenderer == null)
        {
            Debug.LogWarning(
                "Missing navigation references!"
            );
            return;
        }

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

    [ContextMenu("Stop Navigation")]
    public void StopNavigation()
    {
        isNavigating = false;

        if (arrowRenderer != null)
            arrowRenderer.ClearArrows();
    }
}
