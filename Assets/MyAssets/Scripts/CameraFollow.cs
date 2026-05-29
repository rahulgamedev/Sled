using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;

    [Header("Position Settings")]
    public Vector3 offset;
    public float followSpeed;

    [Header("Height Control")]
    public float minHeight; // prevents camera going too low

    [Header("Rotation Settings")]
    public float rotationSpeed;

    [Header("Smoothing")]
    public float smoothTime;

    private Vector3 velocity;
    [HideInInspector] public bool follow;
    private PlayerController playerController;

    void Start()
    {
        playerController = target.GetComponent<PlayerController>();
    }

    void LateUpdate()
    {
        if (!follow) return;

        // Get a stable forward direction
        // When flipping, we use playerController.moveDir to avoid jitter.
        // When moving normally (including slopes), we use target.forward to follow the terrain.
        Vector3 followForward = target.forward;
        if (playerController != null && playerController.hasShot && playerController.isFlipping)
        {
            followForward = playerController.moveDir;
        }

        // 🔹 Get direction-based offset
        Vector3 desiredPosition = target.position
                                + followForward * offset.z
                                + Vector3.up * offset.y;

        // 🔹 Clamp height so camera doesn't go too low
        if (desiredPosition.y < target.position.y + minHeight)
        {
            desiredPosition.y = target.position.y + minHeight;
        }

        // 🔹 Smooth movement
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            smoothTime
        );

        // Smooth rotation towards player
        // During a flip, we stabilize the look target to the player's center
        Vector3 lookDirection = target.position - transform.position;

        Quaternion lookRotation = Quaternion.LookRotation(lookDirection);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            lookRotation,
            rotationSpeed * Time.deltaTime
        );
    }
}