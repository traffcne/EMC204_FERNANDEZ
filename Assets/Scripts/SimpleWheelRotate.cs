using UnityEngine;

public class SimpleWheelRotate : MonoBehaviour
{
    public Rigidbody carRigidbody;

    [Header("Wheel Transforms")]
    public Transform[] frontWheels;
    public Transform[] rearWheels;

    [Header("Settings")]
    public float wheelRadius = 0.35f;
    public float maxSteerAngle = 30f;
    public float steerSpeed = 10f;
    public KeyCode handbrakeKey = KeyCode.C;

    private float frontRollAngle = 0f;
    private float rearRollAngle = 0f;
    private float currentSteerAngle = 0f;

    private void Update()
    {
        if (carRigidbody == null) return;

        float forwardSpeed = Vector3.Dot(carRigidbody.linearVelocity, transform.forward);
        float rotationDelta = (forwardSpeed / wheelRadius) * Mathf.Rad2Deg * Time.deltaTime;

        frontRollAngle = (frontRollAngle + rotationDelta) % 360f;

        if (!Input.GetKey(handbrakeKey))
        {
            rearRollAngle = (rearRollAngle + rotationDelta) % 360f;
        }

        float steerInput = Input.GetAxis("Horizontal");
        float targetSteerAngle = steerInput * maxSteerAngle;
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetSteerAngle, Time.deltaTime * steerSpeed);

        if (frontWheels != null)
        {
            foreach (Transform wheel in frontWheels)
            {
                if (wheel != null)
                    wheel.localRotation = Quaternion.Euler(frontRollAngle, currentSteerAngle, 0f);
            }
        }

        if (rearWheels != null)
        {
            foreach (Transform wheel in rearWheels)
            {
                if (wheel != null)
                    wheel.localRotation = Quaternion.Euler(rearRollAngle, 0f, 0f);
            }
        }
    }
}