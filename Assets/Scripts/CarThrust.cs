using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarThrust : MonoBehaviour
{
    public enum DriveType { FWD, RWD, AWD }

    [Header("Preset Physics")]
    [SerializeField] private float engineForce = 8500f;
    [SerializeField] private float tireGrip = 1.2f;
    [SerializeField] private float maxSteerAngle = 32f;
    [SerializeField] private DriveType driveType = DriveType.RWD;

    [Header("Suspension & Wheels")]
    [SerializeField] private Transform[] wheelAnchors = new Transform[4]; 
    [SerializeField] private Transform[] wheelMeshes = new Transform[4];  
    [SerializeField] private float springStrength = 24000f;
    [SerializeField] private float damperStrength = 4500f;
    [SerializeField] private float restLength = 0.5f;
    [SerializeField] private float wheelRadius = 0.35f;

    [Header("Derived Forces (Grip, Drag, Rolling Resistance & Nitrous)")]
    [SerializeField] private float handbrakeRearGripMultiplier = 0.25f;
    [SerializeField] private float airDragCoefficient = 0.45f;
    [SerializeField] private float rollingResistanceCoefficient = 18f;
    [SerializeField] private float brakeForce = 9000f;
    [SerializeField] private float downforceCoefficient = 14f;
    [SerializeField] private float nitrousForce = 6500f;
    [SerializeField] private float nitrousDrainRate = 0.35f;
    [SerializeField] private float nitrousRefillRate = 0.15f;

    [Header("Nitrous Visuals")]
    [SerializeField] private ParticleSystem[] nitrousFlames;
    [SerializeField] private float normalFov = 60f;
    [SerializeField] private float boostFov = 74f;
    [SerializeField] private float fovTransitionSpeed = 8f;

    [Header("Stability")]
    [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.5f, 0f);

    private Rigidbody rb;
    private Camera mainCam;
    private float steerInput;
    private float throttleInput;
    private bool handbrakeInput;
    private bool nitrousInput;
    private float nitrousAmount = 1f;
    private float wheelSpinAngle;
    private bool controlsLocked;

    public float CurrentSpeedKmh => rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;
    public float NitrousNormalized => nitrousAmount;
    public bool IsBoosting => nitrousInput;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearDamping = 0f; 
    }

    private void Start()
    {
        mainCam = Camera.main;
        SetNitrousFlames(false);
    }

    public void ApplyCarSettings(float engine, float grip, float steerAngle, DriveType drive, float drag = 0.45f)
    {
        engineForce = engine;
        tireGrip = grip;
        maxSteerAngle = steerAngle;
        driveType = drive;
        airDragCoefficient = drag;
    }

    public void LockControlsAfterFinish()
    {
        controlsLocked = true;
        throttleInput = 0f;
        steerInput = 0f;
        handbrakeInput = true;
        nitrousInput = false;
    }

    private void Update()
    {
        if (!controlsLocked)
        {
            steerInput = Input.GetAxis("Horizontal");
            throttleInput = Input.GetAxis("Vertical");
            handbrakeInput = Input.GetKey(KeyCode.Space);
            nitrousInput = Input.GetKey(KeyCode.LeftShift) && throttleInput > 0.1f && nitrousAmount > 0.01f;
        }

        if (nitrousInput)
            nitrousAmount = Mathf.Max(0f, nitrousAmount - nitrousDrainRate * Time.deltaTime);
        else
            nitrousAmount = Mathf.Min(1f, nitrousAmount + nitrousRefillRate * Time.deltaTime);

        SetNitrousFlames(nitrousInput);

        if (mainCam != null)
        {
            float targetFov = nitrousInput ? boostFov : normalFov;
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, targetFov, fovTransitionSpeed * Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        rb.linearDamping = 0f;
        int groundedWheels = 0;

        for (int i = 0; i < wheelAnchors.Length; i++)
        {
            if (wheelAnchors[i] == null) continue;
            if (SimulateWheel(i)) groundedWheels++;
        }

        Vector3 vel = rb.linearVelocity;
        float speed = vel.magnitude;

        if (speed > 0.01f)
        {
            Vector3 dragForce = -vel.normalized * (airDragCoefficient * speed * speed);
            rb.AddForce(dragForce, ForceMode.Force);
        }

        if (groundedWheels > 0)
        {
            rb.AddForce(-transform.up * (downforceCoefficient * speed * speed), ForceMode.Force);
        }

        if (nitrousInput && groundedWheels > 0)
        {
            rb.AddForce(transform.forward * nitrousForce, ForceMode.Force);
        }
    }

    private bool SimulateWheel(int index)
    {
        Transform anchor = wheelAnchors[index];
        bool isFront = index < 2;
        bool isRear = index >= 2;

        float currentSteer = isFront ? steerInput * maxSteerAngle : 0f;
        Quaternion steerRot = Quaternion.AngleAxis(currentSteer, transform.up);
        Vector3 wheelForward = steerRot * transform.forward;
        Vector3 wheelRight = steerRot * transform.right;

        float rayDistance = restLength + wheelRadius;
        bool hitGround = Physics.Raycast(anchor.position, -transform.up, out RaycastHit hit, rayDistance, ~0, QueryTriggerInteraction.Ignore);

        float visualCompression = restLength;

        if (hitGround)
        {
            float currentLength = hit.distance - wheelRadius;
            visualCompression = Mathf.Clamp(currentLength, 0f, restLength);
            float compression = restLength - currentLength;
            Vector3 wheelVel = rb.GetPointVelocity(anchor.position);
            float verticalVel = Vector3.Dot(wheelVel, transform.up);
            float normalLoad = Mathf.Max(0f, (compression * springStrength) - (verticalVel * damperStrength));

            rb.AddForceAtPosition(transform.up * normalLoad, anchor.position, ForceMode.Force);

            float lateralSpeed = Vector3.Dot(wheelVel, wheelRight);
            float effectiveGrip = tireGrip;
            if (isRear && handbrakeInput)
            {
                effectiveGrip *= handbrakeRearGripMultiplier;
            }

            float desiredLateralForce = -lateralSpeed * (rb.mass * 0.25f) / Time.fixedDeltaTime;
            float maxFrictionForce = normalLoad * effectiveGrip;
            float clampedLateralForce = Mathf.Clamp(desiredLateralForce, -maxFrictionForce, maxFrictionForce);

            rb.AddForceAtPosition(wheelRight * clampedLateralForce, anchor.position, ForceMode.Force);

            float forwardSpeed = Vector3.Dot(wheelVel, wheelForward);

            float rollingResistance = -forwardSpeed * rollingResistanceCoefficient;
            rb.AddForceAtPosition(wheelForward * rollingResistance, anchor.position, ForceMode.Force);

            bool isDriven = (driveType == DriveType.AWD) ||
                            (driveType == DriveType.FWD && isFront) ||
                            (driveType == DriveType.RWD && isRear);

            if (isRear && handbrakeInput)
            {
                float handbrakeResistance = -Mathf.Sign(forwardSpeed) * Mathf.Min(Mathf.Abs(forwardSpeed) * 2000f, brakeForce * 0.6f);
                if (Mathf.Abs(forwardSpeed) > 0.05f)
                    rb.AddForceAtPosition(wheelForward * handbrakeResistance, anchor.position, ForceMode.Force);
            }
            else if (isDriven && Mathf.Abs(throttleInput) > 0.01f)
            {
                float drivenWheelsCount = (driveType == DriveType.AWD) ? 4f : 2f;
                float driveForce = throttleInput * (engineForce / drivenWheelsCount);
                driveForce = Mathf.Clamp(driveForce, -maxFrictionForce, maxFrictionForce);
                rb.AddForceAtPosition(wheelForward * driveForce, anchor.position, ForceMode.Force);
            }
        }

        if (wheelMeshes != null && index < wheelMeshes.Length && wheelMeshes[index] != null)
        {
            wheelMeshes[index].position = anchor.position - transform.up * visualCompression;
            float forwardSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);
            wheelSpinAngle += (forwardSpeed / wheelRadius) * Mathf.Rad2Deg * Time.fixedDeltaTime;
            wheelMeshes[index].localRotation = Quaternion.Euler(wheelSpinAngle, currentSteer, 0f);
        }

        return hitGround;
    }

    private void SetNitrousFlames(bool active)
    {
        if (nitrousFlames == null) return;
        foreach (var flame in nitrousFlames)
        {
            if (flame == null) continue;
            if (active && !flame.isPlaying) flame.Play();
            else if (!active && flame.isPlaying) flame.Stop();
        }
    }
}