using UnityEngine;

public class FPCameraFollow : MonoBehaviour
{
    public enum CameraMode
    {
        Gameplay,
        Placement
    }

    [Header("Modo")]
    public CameraMode mode;

    [Header("Objetos gameplay")]
    public Transform whiteBall;
    public Transform cue;

    [Header("Objetos placement")]
    public Transform placementTarget;

    [Header("Offsets gameplay")]
    public float distanceBehindCue = 1.0f;
    public float height = 0.25f;

    [Header("Offsets placement")]
    public Vector3 placementOffset = new Vector3(0, 1.2f, -1.2f);

    [Header("Suavizado")]
    public float positionSmoothSpeed = 10f;
    public float rotationSmoothSpeed = 12f;

    void LateUpdate() {
        if (mode == CameraMode.Gameplay) {
            FollowGameplay();
        } else {
            FollowPlacement();
        }
    }

    void FollowGameplay() {
        if (whiteBall == null || cue == null) return;

        Vector3 forwardDirection = -cue.up;

        Vector3 desiredPosition =
            whiteBall.position
            - forwardDirection * distanceBehindCue
            + Vector3.up * height;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            Time.deltaTime * positionSmoothSpeed
        );

        Quaternion targetRotation = Quaternion.LookRotation(forwardDirection);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            Time.deltaTime * rotationSmoothSpeed
        );
    }

    void FollowPlacement() {
        if (placementTarget == null) return;

        Vector3 desiredPosition = placementTarget.position + placementOffset;

        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            Time.deltaTime * positionSmoothSpeed
        );
        transform.LookAt(placementTarget);
    }

    public void SetPlacementTarget(Transform t) {
        placementTarget = t;
        mode = CameraMode.Placement;
    }

    public void SetGameplayMode() {
        mode = CameraMode.Gameplay;
        placementTarget = null;
    }
}