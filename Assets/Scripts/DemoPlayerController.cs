
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class DemoPlayerController : MonoBehaviour
{
    public Transform playerCamera;

    public float moveSpeed = 1.5f;
    public float mouseSensitivity = 0.15f;

    private float pitch;

    private void Start()
    {
        pitch = Mathf.DeltaAngle(
            0f, playerCamera.localEulerAngles.x
        );
    }

    private void Update()
    {
        HandleMovement();
        HandleRotation();
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null)
            return;

        float x = 0f;
        float z = 0f;

        if (Keyboard.current.wKey.isPressed) z += 1;
        if (Keyboard.current.sKey.isPressed) z -= 1;
        if (Keyboard.current.dKey.isPressed) x += 1;
        if (Keyboard.current.aKey.isPressed) x -= 1;

        Vector3 direction =
            transform.forward * z +
            transform.right * x;

        direction.y = 0f;
        direction = direction.normalized;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Vector3 nextPosition =
            transform.position +
            direction * moveSpeed * Time.deltaTime;

        if (NavMesh.SamplePosition(
            transform.position,
            out NavMeshHit startHit,
            0.3f,
            NavMesh.AllAreas))
        {
            if (NavMesh.SamplePosition(
                nextPosition,
                out NavMeshHit endHit,
                0.1f,
                NavMesh.AllAreas))
            {
                if (!NavMesh.Raycast(
                    startHit.position,
                    endHit.position,
                    out NavMeshHit hit,
                    NavMesh.AllAreas))
                {
                    transform.position =
                        endHit.position;
                }
            }
        }
    }

    private void HandleRotation()
    {
        if (Mouse.current == null ||
            playerCamera == null)
            return;

        if (!Mouse.current.rightButton.isPressed)
            return;

        Vector2 delta =
            Mouse.current.delta.ReadValue();

        transform.Rotate(
            0f, delta.x * mouseSensitivity, 0f
        );

        pitch -= delta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -80f, 80f);

        playerCamera.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);
    }
}
