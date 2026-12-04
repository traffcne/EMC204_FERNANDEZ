using System;
using UnityEngine;

public class CarThrust : MonoBehaviour
{
    [Header("Suspension & Ground")]
    [SerializeField] private LayerMask groundLayer = ~0;
    [SerializeField] private Transform[] wheelAnchor = Array.Empty<Transform>();
    [SerializeField] private float springStrength;
    [SerializeField] private float damperStrength;
    [SerializeField] private float restLength;
    [SerializeField] private float wheelRadius;

    [Header("Engine, Braking & Reverse")]
    [SerializeField] private float engineForce;
    [SerializeField] private float brakeForce;
    [SerializeField] private float reverseForce;
    [SerializeField] private float maxReverseSpeed;

    [Header("Steering & Grip")]
    [SerializeField] private float turnTorque;
    [SerializeField] private float damping;
    [SerializeField] private float forwardRollingFriction;
    [SerializeField] private float lateralGripFriction;

    [Header("Aerodynamics & High-Speed Handling")]
    [SerializeField] private float airDragCoefficient;
    [SerializeField] private float downforceCoefficient;
    [SerializeField] private float highSpeedTurnReduction;

    [Header("Drift Settings (C Key)")]
    [SerializeField] private KeyCode handbrakeKey = KeyCode.C;
    [SerializeField] private float driftLateralFriction;
    [SerializeField] private float driftBrakeDrag;
    [SerializeField] private float driftTurnMultiplier;
    [SerializeField] private float minDriftSpeed;

    [Header("Nitrous Settings (Left Shift)")]
    [SerializeField] private KeyCode nitrousKey = KeyCode.LeftShift;
    [SerializeField] private float nitrousForce;
    [SerializeField] private float nitrousDuration;
    [SerializeField] private float nitrousCooldown;
    [SerializeField] private float nitrousRefillDuration;

    private const int WHEEL_COUNT = 4;
    private Rigidbody rb;
    private float throttle;
    private float steering;
    private bool isHandbraking;
    private bool wantsNitrous;

    private float currentNitrous = 1f;
    private float cooldownTimer = 0f;

    private Vector3 thrustForce;

    private float TurnRate => Vector3.Dot(rb.angularVelocity, transform.up);
    private float MaxRayDistance => restLength + wheelRadius;
    private float ForwardSpeed => Vector3.Dot(rb.linearVelocity, transform.forward);

    private bool grounded;
    private int groundedWheels;
    private float normalForce;
    private float currentDownforce;
    private readonly bool[] wheelGrounded = new bool[WHEEL_COUNT];
    private readonly float[] hitDistance = new float[WHEEL_COUNT];
    private readonly float[] compression = new float[WHEEL_COUNT];
    private readonly float[] springForce = new float[WHEEL_COUNT];

    public bool IsDrifting { get; private set; }
    public bool IsBoosting { get; private set; }
    public float NitrousNormalized => currentNitrous;

    public Vector3 Velocity
    {
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        for (int i = 0; i < hitDistance.Length; i++)
            hitDistance[i] = MaxRayDistance;

        if (wheelAnchor.Length != WHEEL_COUNT)
        {
            Debug.LogError("Invalid Wheel Count");
            enabled = false;
        }

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        currentNitrous = 1f;
    }

    private void Update()
    {
        GetInputs();
    }

    private void FixedUpdate()
    {
        SimulateSuspension();
        ApplyAerodynamics();
        UpdateNitrous(Time.fixedDeltaTime);
        UpdateDriftState();
        ApplyDirectionalFriction();
        ApplyThrustAndBraking();
        ApplyTorque();
        ApplyTurnDamping();
    }

    private void UpdateNitrous(float dt)
    {
        bool canBoost = wantsNitrous && throttle > 0.01f && currentNitrous > 0f && cooldownTimer <= 0f;

        if (canBoost)
        {
            IsBoosting = true;
            float drainRate = nitrousDuration > 0f ? 1f / nitrousDuration : 1f;
            currentNitrous = Mathf.Max(0f, currentNitrous - drainRate * dt);

            if (currentNitrous <= 0f && nitrousCooldown > 0f)
            {
                cooldownTimer = nitrousCooldown;
            }
        }
        else
        {
            if (IsBoosting && nitrousCooldown > 0f && currentNitrous < 1f)
            {
                cooldownTimer = nitrousCooldown;
            }

            IsBoosting = false;

            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);
            }
            else if (currentNitrous < 1f)
            {
                float refillRate = nitrousRefillDuration > 0f ? 1f / nitrousRefillDuration : 1f;
                currentNitrous = Mathf.Min(1f, currentNitrous + refillRate * dt);
            }
        }
    }

    public void ResetNitrous()
    {
        currentNitrous = 1f;
        cooldownTimer = 0f;
        IsBoosting = false;
    }

    private void SimulateSuspension()
    {
        groundedWheels = 0;
        normalForce = 0f;

        for (int i = 0; i < WHEEL_COUNT; i++)
        {
            SimulateWheel(i);
            if (wheelGrounded[i]) groundedWheels++;
            normalForce += springForce[i];
        }

        grounded = groundedWheels > 0;
        if (grounded)
            normalForce = (rb.mass * Physics.gravity.magnitude) + currentDownforce;
    }

    private void ApplyAerodynamics()
    {
        Vector3 horizontalVel = Vector3.ProjectOnPlane(Velocity, Vector3.up);
        float speedSqr = horizontalVel.sqrMagnitude;

        if (speedSqr < 0.001f)
        {
            currentDownforce = 0f;
            return;
        }

        Vector3 dragForce = -horizontalVel.normalized * (airDragCoefficient * speedSqr);
        rb.AddForce(dragForce);

        float forwardSpeed = Mathf.Max(0f, ForwardSpeed);
        currentDownforce = downforceCoefficient * (forwardSpeed * forwardSpeed);

        if (grounded)
        {
            rb.AddForce(-transform.up * currentDownforce);
            normalForce = (rb.mass * Physics.gravity.magnitude) + currentDownforce;
        }
    }

    private void SimulateWheel(int i)
    {
        var wheel = wheelAnchor[i];
        var up = transform.up;
        springForce[i] = 0;

        float castOffset = 0.2f;
        float castRadius = wheelRadius * 0.5f;
        Vector3 rayOrigin = wheel.position + up * castOffset;
        float totalCastDistance = MaxRayDistance + castOffset - castRadius;

        var hitGround = Physics.SphereCast(rayOrigin, castRadius, -up, out var hit, totalCastDistance, groundLayer,
            QueryTriggerInteraction.Ignore);

        if (!hitGround)
        {
            wheelGrounded[i] = false;
            hitDistance[i] = MaxRayDistance;
            compression[i] = 0;
            return;
        }

        wheelGrounded[i] = true;
        float adjustedDistance = Mathf.Max(0f, hit.distance - castOffset + castRadius);
        hitDistance[i] = adjustedDistance;
        compression[i] = MaxRayDistance - adjustedDistance;

        float cornerSpeed = Vector3.Dot(rb.GetPointVelocity(wheel.position), up);
        float force = springStrength * compression[i] - cornerSpeed * damperStrength;
        springForce[i] = Mathf.Max(0, force);

        rb.AddForceAtPosition(up * force, wheel.position);
    }

    private void UpdateDriftState()
    {
        float horizontalSpeed = Vector3.ProjectOnPlane(Velocity, Vector3.up).magnitude;
        IsDrifting = grounded && isHandbraking && horizontalSpeed >= minDriftSpeed;
    }

    private void ApplyDirectionalFriction()
    {
        if (!grounded) return;

        Vector3 flatVelocity = Vector3.ProjectOnPlane(Velocity, Vector3.up);

        Vector3 forwardVel = Vector3.Project(flatVelocity, transform.forward);
        Vector3 lateralVel = Vector3.Project(flatVelocity, transform.right);

        float currentForwardCoeff = isHandbraking ? driftBrakeDrag : forwardRollingFriction;
        ApplyAxisFriction(forwardVel, currentForwardCoeff);

        float currentLateralCoeff = IsDrifting ? driftLateralFriction : lateralGripFriction;
        ApplyAxisFriction(lateralVel, currentLateralCoeff);
    }

    private void ApplyAxisFriction(Vector3 axisVelocity, float coeff)
    {
        float speed = axisVelocity.magnitude;
        if (speed < 0.0001f) return;

        float friction = coeff * normalForce;
        float stoppingForce = rb.mass * speed / Time.fixedDeltaTime;
        friction = Mathf.Min(friction, stoppingForce);

        Vector3 frictionForce = -(axisVelocity / speed) * friction;
        rb.AddForce(frictionForce);
    }

    private void ApplyThrustAndBraking()
    {
        if (!grounded) return;

        float forwardSpeed = ForwardSpeed;
        thrustForce = Vector3.zero;

        if (throttle > 0.01f)
        {
            float activeForce = engineForce + (IsBoosting ? nitrousForce : 0f);
            thrustForce = transform.forward * (throttle * activeForce);
        }
        else if (throttle < -0.01f)
        {
            if (forwardSpeed > 0.5f)
            {
                float maxBrake = (rb.mass * forwardSpeed) / Time.fixedDeltaTime;
                float appliedBrake = Mathf.Min(Mathf.Abs(throttle) * brakeForce, maxBrake);
                thrustForce = -transform.forward * appliedBrake;
            }
            else if (Mathf.Abs(forwardSpeed) < maxReverseSpeed)
            {
                thrustForce = transform.forward * (throttle * reverseForce);
            }
        }

        if (isHandbraking && !IsDrifting && Mathf.Abs(forwardSpeed) > 0.01f)
        {
            float stopForce = Mathf.Min(brakeForce, (rb.mass * Mathf.Abs(forwardSpeed)) / Time.fixedDeltaTime);
            thrustForce += -Mathf.Sign(forwardSpeed) * transform.forward * stopForce;
        }

        rb.AddForce(thrustForce);
    }

    private void ApplyTorque()
    {
        if (!grounded) return;

        float reverseSign = ForwardSpeed < -0.5f ? -1f : 1f;
        float turnMultiplier = IsDrifting ? driftTurnMultiplier : 1f;
        float speedFactor = 1f / (1f + Mathf.Abs(ForwardSpeed) * highSpeedTurnReduction);

        rb.AddTorque(transform.up * (steering * reverseSign * turnTorque * turnMultiplier * speedFactor));
    }

    private void ApplyTurnDamping()
    {
        if (!grounded) return;
        rb.AddTorque(-transform.up * (damping * TurnRate));
    }

    private void GetInputs()
    {
        throttle = Input.GetAxisRaw("Vertical");
        steering = Input.GetAxisRaw("Horizontal");
        isHandbraking = Input.GetKey(handbrakeKey);
        wantsNitrous = Input.GetKey(nitrousKey);
    }
}