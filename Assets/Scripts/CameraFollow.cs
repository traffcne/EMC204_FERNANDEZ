using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Car Targets (Assign Pickup, Police, Taxi)")]
    [SerializeField] private Transform[] targets;

    [Header("Framing & Lens")]
    [SerializeField] private float distance;
    [SerializeField] private float height;
    [SerializeField] private float lookHeight;
    [SerializeField] private float lookAheadDistance;
    [SerializeField] private float fieldOfView;

    [Header("Responsiveness")]
    [SerializeField] private float positionSmoothTime = 0.05f;
    [SerializeField] private float rotationSharpness = 12f;

    private Camera cam;
    private Transform currentTarget;
    private Vector3 lastFlatForward = Vector3.forward;
    private Vector3 currentCameraVelocity;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.fieldOfView = fieldOfView;
        }
    }

    private void LateUpdate()
    {
    
        if (currentTarget == null || !currentTarget.gameObject.activeInHierarchy)
        {
            Transform newTarget = GetActiveCar();
            if (newTarget == null) return;

            SnapToTarget(newTarget);
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            DesiredPosition(),
            ref currentCameraVelocity,
            positionSmoothTime
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            DesiredRotation(),
            SmoothFactor(rotationSharpness)
        );
    }

    public void SnapToTarget(Transform newTarget)
    {
        currentTarget = newTarget;
        currentCameraVelocity = Vector3.zero;

        Vector3 flat = Vector3.ProjectOnPlane(currentTarget.forward, Vector3.up);
        lastFlatForward = flat.sqrMagnitude > 0.001f ? flat.normalized : Vector3.forward;

        transform.position = DesiredPosition();
        transform.rotation = DesiredRotation();
    }

    private Transform GetActiveCar()
    {
        if (targets == null) return null;

        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null && targets[i].gameObject.activeInHierarchy)
            {
                return targets[i];
            }
        }

        return null;
    }

    private Quaternion DesiredRotation()
    {
        Vector3 lookPoint = currentTarget.position
                            + FlatForward() * lookAheadDistance
                            + Vector3.up * lookHeight;

        Vector3 direction = lookPoint - transform.position;
        if (direction.sqrMagnitude < 0.0001f) return transform.rotation;

        return Quaternion.LookRotation(direction, Vector3.up);
    }

    private Vector3 DesiredPosition()
    {
        return currentTarget.position - FlatForward() * distance + Vector3.up * height;
    }

    private Vector3 FlatForward()
    {
        Vector3 flat = Vector3.ProjectOnPlane(currentTarget.forward, Vector3.up);

        if (flat.sqrMagnitude > 0.001f)
            lastFlatForward = flat.normalized;

        return lastFlatForward;
    }

    private float SmoothFactor(float sharpness)
    {
        return 1f - Mathf.Exp(-sharpness * Time.deltaTime);
    }
}