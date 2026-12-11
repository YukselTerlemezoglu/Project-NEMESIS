using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private float smoothSpeed = 7f;
    [SerializeField] private float cameraY = 0f;

    [Header("Kamera Sinirlari")]
    [SerializeField] private float minX = -8f;
    [SerializeField] private float maxX = 8f;

    void LateUpdate()
    {
        if (player == null)
            return;

        float targetX = Mathf.Clamp(
            player.position.x, minX, maxX
        );

        Vector3 targetPosition = new Vector3(
            targetX,
            cameraY,
            transform.position.z
        );

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            smoothSpeed * Time.deltaTime
        );
    }
}