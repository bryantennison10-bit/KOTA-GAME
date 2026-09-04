using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Main car controller — physics, gears, steering, braking.
/// Ported from old CAR RACING project. Photon/networking removed for standalone use.
/// Works entirely with Unity WheelColliders.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    // ─── Wheel References ────────────────────────────────────────────────────
    [Header("Wheel References")]
    [SerializeField] Wheel FrontLeftWheel;
    [SerializeField] Wheel FrontRightWheel;
    [SerializeField] Wheel RearLeftWheel;
    [SerializeField] Wheel RearRightWheel;

    [Header("Setup")]
    [Tooltip("Empty transform placed at car's center of mass")]
    [SerializeField] Transform COM;

    // ─── Car Config ──────────────────────────────────────────────────────────
    [Header("Car Config")]
    [SerializeField] CarConfig CarConfig = new CarConfig();

    [Header("Drift Config")]
    [SerializeField] CarDriftConfig DriftConfig = new CarDriftConfig();

    // ─── Public Properties ───────────────────────────────────────────────────
    public Wheel[] Wheels { get; private set; }

    public float CurrentSpeed   { get; private set; }   // m/s
    public float SpeedInKPH     => CurrentSpeed * 3.6f;
    public float SpeedInHour    => SpeedInKPH;
    public int   CurrentGear    { get; private set; }
    public float EngineRPM      { get; private set; }
    public float VelocityAngle  { get; private set; }

    /// <summary>Direction: 1 forward, -1 reverse, 0 stationary.</summary>
    public int CarDirection => CurrentSpeed < 1f ? 0
                             : (VelocityAngle < 90f && VelocityAngle > -90f ? 1 : -1);

    public float Acceleration => currentAcceleration;
    public float Brake => currentBrake;
    public bool IsHandBrake => inHandBrake;
    public float GetMaxRPM => MaxRPM;

    // ─── Rigidbody ───────────────────────────────────────────────────────────
    Rigidbody rb;
    public Rigidbody RB => rb;

    // ─── Private Fields ───────────────────────────────────────────────────────
    float[] allGearsRatio;
    int     firstDriveWheel, lastDriveWheel;

    float currentSteerAngle;
    float currentAcceleration;
    float currentBrake;
    bool  inHandBrake;
    bool  inCutOff;
    float cutOffTimer;
    float maxMotorTorque;

    // Reset position
    Coroutine resetCoroutine;
    float     lastResetTime;
    Transform lastResetTransform;   // Last known safe position (set from outside or spawn point)

    // ─── Shortcuts from config ───────────────────────────────────────────────
    float MaxSteerAngle              => CarConfig.MaxSteerAngle;
    DriveType DriveType              => CarConfig.DriveType;
    bool  AutomaticGearBox           => CarConfig.AutomaticGearBox;
    AnimationCurve TorqueCurve       => CarConfig.MotorTorqueFromRpmCurve;
    float MaxRPM                     => CarConfig.MaxRPM;
    float MinRPM                     => CarConfig.MinRPM;
    float CutOffRPM                  => CarConfig.CutOffRPM;
    float CutOffOffsetRPM            => CarConfig.CutOffOffsetRPM;
    float RpmToNextGear              => CarConfig.RpmToNextGear;
    float RpmToPrevGear              => CarConfig.RpmToPrevGear;
    float MaxForwardSlipToBlockGear  => CarConfig.MaxForwardSlipToBlockChangeGear;
    float RpmLerpSpeed               => CarConfig.RpmEngineToRpmWheelsLerpSpeed;
    float[] GearsRatio               => CarConfig.GearsRatio;
    float MainRatio                  => CarConfig.MainRatio;
    float ReversGearRatio            => CarConfig.ReversGearRatio;
    float MaxBrakeTorque             => CarConfig.MaxBrakeTorque;

    // Drift shortcuts
    bool  EnableSteerMultiplier      => DriftConfig.EnableSteerAngleMultiplier;
    float MinSteerMultiplier         => DriftConfig.MinSteerAngleMultiplier;
    float MaxSteerMultiplier         => DriftConfig.MaxSteerAngleMultiplier;
    float MaxSpeedForMinMultiplier   => DriftConfig.MaxSpeedForMinAngleMultiplier;
    float SteerChangeSpeed           => DriftConfig.SteerAngleChangeSpeed;
    float MinSpeedForSteerHelp       => DriftConfig.MinSpeedForSteerHelp;
    float HelpSteerPower             => DriftConfig.HelpSteerPower;
    float OppositeAngVelHelpPower    => DriftConfig.OppositeAngularVelocityHelpPower;
    float PositiveAngVelHelpPower    => DriftConfig.PositiveAngularVelocityHelpPower;
    float MaxAngVelHelpAngle         => DriftConfig.MaxAngularVelocityHelpAngle;
    float AngVelInMaxAngle           => DriftConfig.AngularVelocityInMaxAngle;
    float AngVelInMinAngle           => DriftConfig.AngularVelocityInMinAngle;

    // ─── Unity Lifecycle ─────────────────────────────────────────────────────
    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (COM != null)
            rb.centerOfMass = COM.localPosition;

        // Wheel array
        Wheels = new Wheel[4] { FrontLeftWheel, FrontRightWheel, RearLeftWheel, RearRightWheel };

        foreach (var w in Wheels)
            w.WheelCollider.ConfigureVehicleSubsteps(40, 13, 8);

        // Drive wheel range
        switch (DriveType)
        {
            case DriveType.AWD: firstDriveWheel = 0; lastDriveWheel = 3; break;
            case DriveType.FWD: firstDriveWheel = 0; lastDriveWheel = 1; break;
            case DriveType.RWD: firstDriveWheel = 2; lastDriveWheel = 3; break;
        }

        maxMotorTorque = CarConfig.MaxMotorTorque / (lastDriveWheel - firstDriveWheel + 1);

        // Build full gear array: [Reverse, Neutral, Gear1, Gear2, ...]
        allGearsRatio = new float[GearsRatio.Length + 2];
        allGearsRatio[0] = ReversGearRatio * MainRatio;
        allGearsRatio[1] = 0f;
        for (int i = 0; i < GearsRatio.Length; i++)
            allGearsRatio[i + 2] = GearsRatio[i] * MainRatio;

        // Store spawn transform as default reset point
        var go = new GameObject("_ResetPoint");
        go.transform.SetPositionAndRotation(transform.position, transform.rotation);
        lastResetTransform = go.transform;
    }

    void Update()
    {
        foreach (var w in Wheels)
            w.UpdateVisual();
    }

    void FixedUpdate()
    {
        CurrentSpeed = rb.linearVelocity.magnitude;

        // ── GTA-style Aerodynamic Downforce (plants car to road, prevents flips) ──
        rb.AddForce(-transform.up * (CurrentSpeed * 45f));

        UpdateSteerLogic();
        UpdateRpmAndTorque();

        // Apply handbrake
        if (inHandBrake)
        {
            RearLeftWheel.WheelCollider.brakeTorque  = MaxBrakeTorque * 1.5f;
            RearRightWheel.WheelCollider.brakeTorque = MaxBrakeTorque * 1.5f;
            FrontLeftWheel.WheelCollider.brakeTorque = 0;
            FrontRightWheel.WheelCollider.brakeTorque = 0;
        }

        for (int i = 0; i < Wheels.Length; i++)
        {
            if (!inHandBrake)
                Wheels[i].WheelCollider.brakeTorque = currentBrake;
            Wheels[i].FixedUpdate();
        }
    }

    // ─── Input ───────────────────────────────────────────────────────────────
    /// <summary>
    /// Called every frame by UserControl (or AI) to feed input.
    /// horizontal: -1 left, +1 right
    /// vertical:   -1 reverse, +1 accelerate
    /// brake:      handbrake (Space)
    /// </summary>
    public void UpdateControls(float horizontal, float vertical, bool brake)
    {
        // GTA speed-sensitive steering:
        // Sharp turn-in at low speed, rock-solid stability at high speed
        float steerFactor = Mathf.Lerp(1.0f, 0.52f, Mathf.Clamp01(SpeedInKPH / 130f));
        float targetSteer = horizontal * (MaxSteerAngle * steerFactor);

        // Snap back to center 2.5x faster when key is released!
        float steerSpeed = Mathf.Abs(horizontal) < 0.05f ? SteerChangeSpeed * 2.5f : SteerChangeSpeed;
        currentSteerAngle = Mathf.MoveTowards(currentSteerAngle, targetSteer, Time.deltaTime * steerSpeed);
        currentAcceleration = vertical;

        // Handbrake: smoothly kick out rear on drift
        if (inHandBrake != brake)
        {
            float fwdStiff  = brake ? 0.7f : 1.0f;
            float sideStiff = brake ? 0.45f : 1.0f;
            RearLeftWheel.PG_WheelCollider.UpdateStiffness(fwdStiff, sideStiff);
            RearRightWheel.PG_WheelCollider.UpdateStiffness(fwdStiff, sideStiff);
        }

        inHandBrake = brake;
    }

    // ─── Clean Steering & Auto-Straightening ──────────────────────────────────
    void UpdateSteerLogic()
    {
        VelocityAngle = -Vector3.SignedAngle(rb.linearVelocity,
                          transform.TransformDirection(Vector3.forward), Vector3.up);

        // Front wheels turn cleanly
        Wheels[0].WheelCollider.steerAngle = currentSteerAngle;
        Wheels[1].WheelCollider.steerAngle = currentSteerAngle;

        // Auto-Straightening: When player releases steering (or is nearly centered),
        // rapidly damp angular spin so car goes laser-straight and NEVER gets stuck turning!
        if (Mathf.Abs(currentSteerAngle) < 1.5f)
        {
            var av = rb.angularVelocity;
            av.y = Mathf.Lerp(av.y, 0f, Time.fixedDeltaTime * 7f);
            rb.angularVelocity = av;
        }
    }

    // ─── RPM & Torque ────────────────────────────────────────────────────────
    void UpdateRpmAndTorque()
    {
        // CutOff handling
        if (inCutOff)
        {
            if (cutOffTimer > 0)
            {
                cutOffTimer -= Time.fixedDeltaTime;
                EngineRPM = Mathf.Lerp(EngineRPM, CutOffRPM - CutOffOffsetRPM,
                                       RpmLerpSpeed * Time.fixedDeltaTime);
            }
            else inCutOff = false;
        }

        // Average drive wheel RPM
        float minRPM = 0f;
        for (int i = firstDriveWheel + 1; i <= lastDriveWheel; i++)
            minRPM += Wheels[i].WheelCollider.rpm;
        minRPM /= (lastDriveWheel - firstDriveWheel + 1);

        if (!inCutOff)
        {
            float targetRPM = Mathf.Abs((minRPM + 20f) * allGearsRatio[CurrentGear + 1]);
            targetRPM  = Mathf.Clamp(targetRPM, MinRPM, MaxRPM);
            EngineRPM  = Mathf.Lerp(EngineRPM, targetRPM, RpmLerpSpeed * Time.fixedDeltaTime);
        }

        // Cut-off check
        if (EngineRPM >= CutOffRPM)
        {
            inCutOff   = true;
            cutOffTimer = CarConfig.CutOffTime;
            return;
        }

        // Apply torque / braking
        if (!Mathf.Approximately(currentAcceleration, 0))
        {
            if (CarDirection * currentAcceleration >= 0)
            {
                currentBrake = 0;
                float torqueFromRPM = TorqueCurve != null
                    ? TorqueCurve.Evaluate(EngineRPM * 0.001f)
                    : 1f;
                float motorTorque = currentAcceleration *
                    (torqueFromRPM * (maxMotorTorque * allGearsRatio[CurrentGear + 1]));

                if (Mathf.Abs(minRPM) * allGearsRatio[CurrentGear + 1] > MaxRPM)
                    motorTorque = 0;

                float maxWheelRPM = allGearsRatio[CurrentGear + 1] * EngineRPM;
                for (int i = firstDriveWheel; i <= lastDriveWheel; i++)
                {
                    Wheels[i].WheelCollider.motorTorque = Wheels[i].WheelCollider.rpm <= maxWheelRPM
                        ? motorTorque : 0;
                }
            }
            else
            {
                currentBrake = MaxBrakeTorque;
                for (int i = firstDriveWheel; i <= lastDriveWheel; i++)
                    Wheels[i].WheelCollider.motorTorque = 0;
            }
        }
        else
        {
            currentBrake = 0;
            for (int i = firstDriveWheel; i <= lastDriveWheel; i++)
                Wheels[i].WheelCollider.motorTorque = 0;
        }

        // Automatic gearbox
        if (AutomaticGearBox)
        {
            bool forwardSlipping = false;
            for (int i = firstDriveWheel; i <= lastDriveWheel; i++)
            {
                if (Wheels[i].CurrentForwardSlip > MaxForwardSlipToBlockGear)
                { forwardSlipping = true; break; }
            }

            if (!forwardSlipping && EngineRPM > RpmToNextGear
                && CurrentGear >= 0 && CurrentGear < (allGearsRatio.Length - 2))
                CurrentGear++;
            else if (EngineRPM < RpmToPrevGear && CurrentGear > 0
                     && (EngineRPM <= MinRPM || CurrentGear != 1))
                CurrentGear--;

            if (CarDirection <= 0 && currentAcceleration < 0)
                CurrentGear = -1;
            else if (CurrentGear <= 0 && CarDirection >= 0 && currentAcceleration > 0)
                CurrentGear = 1;
            else if (CarDirection == 0 && currentAcceleration == 0)
                CurrentGear = 0;
        }
    }

    // ─── Reset Position ───────────────────────────────────────────────────────
    public void SetResetTransform(Transform t) => lastResetTransform = t;

    public void ResetPosition()
    {
        if (resetCoroutine != null) StopCoroutine(resetCoroutine);
        resetCoroutine = StartCoroutine(DoReset());
    }

    IEnumerator DoReset()
    {
        if (Time.time - lastResetTime < 3f) yield break;
        lastResetTime = Time.time;

        CurrentGear        = 0;
        EngineRPM          = MinRPM;
        rb.linearVelocity  = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        if (lastResetTransform != null)
        {
            transform.position = lastResetTransform.position + Vector3.up * 0.5f;
            transform.rotation = lastResetTransform.rotation;
        }

        yield return new WaitForFixedUpdate();
        resetCoroutine = null;
    }

    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying || rb == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position,
                        transform.position + Vector3.ClampMagnitude(rb.linearVelocity, 4f));
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position,
                        transform.TransformPoint(Vector3.forward * 3f));
    }
}

// ─── Enums ───────────────────────────────────────────────────────────────────
public enum DriveType { RWD, FWD, AWD }

// ─── Car Config ──────────────────────────────────────────────────────────────
[System.Serializable]
public class CarConfig
{
    [Header("Steering")]
    public float MaxSteerAngle = 30f;

    [Header("Engine & Gears")]
    public DriveType DriveType           = DriveType.RWD;
    public bool      AutomaticGearBox    = true;
    public float     MaxMotorTorque      = 200f;
    public AnimationCurve MotorTorqueFromRpmCurve;
    public float MaxRPM                  = 7000f;
    public float MinRPM                  = 700f;
    public float CutOffRPM               = 6800f;
    public float CutOffOffsetRPM         = 500f;
    public float CutOffTime              = 0.1f;
    public float RpmToNextGear           = 6500f;
    public float RpmToPrevGear           = 4500f;
    public float MaxForwardSlipToBlockChangeGear = 0.5f;
    public float RpmEngineToRpmWheelsLerpSpeed   = 15f;
    public float[] GearsRatio            = new float[] { 3.36f, 2.10f, 1.48f, 1.16f, 0.94f };
    public float MainRatio               = 3.7f;
    public float ReversGearRatio         = 3.36f;

    [Header("Braking")]
    public float MaxBrakeTorque          = 2000f;
    public float TargetSpeedIfBrakingGround = 20f;
    public float BrakingSpeedOneWheelTime   = 2f;
}

// ─── Drift Config ─────────────────────────────────────────────────────────────
[System.Serializable]
public class CarDriftConfig
{
    public bool  EnableSteerAngleMultiplier    = true;
    public float MinSteerAngleMultiplier       = 0.05f;
    public float MaxSteerAngleMultiplier       = 1f;
    public float MaxSpeedForMinAngleMultiplier = 250f;

    public float SteerAngleChangeSpeed         = 120f;
    public float MinSpeedForSteerHelp          = 20f;
    [Range(0,1)] public float HelpSteerPower   = 0.1f;
    public float OppositeAngularVelocityHelpPower = 0.1f;
    public float PositiveAngularVelocityHelpPower = 0.1f;
    public float MaxAngularVelocityHelpAngle   = 90f;
    public float AngularVelocityInMaxAngle     = 0.5f;
    public float AngularVelocityInMinAngle     = 4f;
    public float HandBrakeForwardStiffness     = 0.5f;
    public float HandBrakeSidewaysStiffness    = 0.5f;
}
