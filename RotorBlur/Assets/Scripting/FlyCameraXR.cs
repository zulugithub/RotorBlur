
using UnityEngine;

public class FlyCameraXR : MonoBehaviour
{
    [Header("Movement")]
    public float acceleration = 5f;
    public float accSprintMultiplier = 4f;
    public float dampingCoefficient = 5f;

    [Header("References")]
    public Transform xrCamera;

    private Vector3 velocity;

    void Awake()
    {
        // Automatically find the XR camera if not assigned
        if (xrCamera == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                xrCamera = cam.transform;
        }
    }

    void Update()
    {
        // Calculate movement direction
        Vector3 moveInput = Vector3.zero;

        if (Input.GetKey(KeyCode.W))
            moveInput += Vector3.forward;

        if (Input.GetKey(KeyCode.S))
            moveInput += Vector3.back;

        if (Input.GetKey(KeyCode.D))
            moveInput += Vector3.right;

        if (Input.GetKey(KeyCode.A))
            moveInput += Vector3.left;

        if (Input.GetKey(KeyCode.E))
            moveInput += Vector3.up;

        if (Input.GetKey(KeyCode.Q))
            moveInput += Vector3.down;

        // Use headset's horizontal forward/right direction
        Vector3 forward = xrCamera != null
            ? Vector3.ProjectOnPlane(xrCamera.forward, Vector3.up).normalized
            : transform.forward;

        Vector3 right = xrCamera != null
            ? Vector3.ProjectOnPlane(xrCamera.right, Vector3.up).normalized
            : transform.right;

        Vector3 direction =
            forward * moveInput.z +
            right * moveInput.x +
            Vector3.up * moveInput.y;

        direction = direction.normalized;

        // Sprint
        float speed = acceleration;

        if (Input.GetKey(KeyCode.LeftShift))
            speed *= accSprintMultiplier;

        // Acceleration
        velocity += direction * speed * Time.deltaTime;

        // Damping
        velocity = Vector3.Lerp(
            velocity,
            Vector3.zero,
            dampingCoefficient * Time.deltaTime
        );

        // Move XR Origin's Camera Offset
        transform.position += velocity * Time.deltaTime;
    }
}
