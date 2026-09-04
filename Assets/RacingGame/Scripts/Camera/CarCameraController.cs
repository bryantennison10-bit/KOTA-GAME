using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Dynamic racing follow camera (Ported from old project).
/// Low, dynamic racing camera angle like Assoluto Racing / NFS.
/// Press 'C' key to switch camera styles (Close, Far, Hood, Low).
/// </summary>
public class CarCameraController : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [Tooltip("GTA-style elevated view: height above roof, distance behind")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 2.35f, -5.6f);
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.85f, 1.0f);

    [Header("Camera Settings")]
    [SerializeField] private float fieldOfView = 68f;
    [SerializeField] private float followSpeed = 14f;
    [SerializeField] private float rotationSpeed = 8f;

    [Header("Dynamic Speed FOV")]
    [SerializeField] private bool enableSpeedFOV = false; // Disabled so car doesn't shrink away from camera!
    [SerializeField] private float maxSpeedFOVIncrease = 0f;
    [SerializeField] private float maxSpeedForFOV = 200f;

    [Header("Dynamic Surge Feel (Accel / Brake)")]
    [Tooltip("How much the car pulls slightly forward/backward during acceleration/braking (clamped)")]
    [SerializeField] private float maxAccelOffset = 0.55f;
    [SerializeField] private float maxBrakeOffset = 0.45f;
    [SerializeField] private float surgeDampSpeed = 4.0f;

    [Header("Camera Views")]
    [SerializeField] private CameraStyle currentStyle = CameraStyle.Close;

    private Camera cam;
    private CarController carController;
    private float baseFOV;
    private float currentFollowAngle = 0f;
    private float angleVelocity = 0f;
    private float currentSurgeOffset = 0f;
    private float surgeVelocity = 0f;

    private void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        baseFOV = fieldOfView;
        if (cam != null) cam.fieldOfView = fieldOfView;

        FindPlayerCar();
        ApplyStyle(currentStyle);

        if (target != null) currentFollowAngle = target.eulerAngles.y;
    }

    private void FindPlayerCar()
    {
        if (target == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null)
            {
                target = p.transform;
                carController = p.GetComponent<CarController>();
                currentFollowAngle = target.eulerAngles.y;
            }
        }
        else if (carController == null)
        {
            carController = target.GetComponent<CarController>();
        }
    }

    private void Update()
    {
        // Press C to switch camera views
        var kb = Keyboard.current;
        if (kb != null && kb.cKey.wasPressedThisFrame)
        {
            currentStyle = (CameraStyle)(((int)currentStyle + 1) % 4);
            ApplyStyle(currentStyle);
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            FindPlayerCar();
            if (target == null) return;
        }

        // 1. Smoothly follow the car's horizontal YAW angle (GTA style)
        float targetYaw = target.eulerAngles.y;
        currentFollowAngle = Mathf.SmoothDampAngle(currentFollowAngle, targetYaw, ref angleVelocity, 0.08f);
        Quaternion camRotation = Quaternion.Euler(0f, currentFollowAngle, 0f);

        // 2. Subtle GTA acceleration / braking surge feel (car pushes slightly away on gas, pulls back on brake)
        float targetSurge = 0f;
        if (carController != null)
        {
            float accelInput = carController.Acceleration;
            float brakeInput = carController.Brake > 0 ? 1f : (carController.IsHandBrake ? 1f : 0f);
            
            if (accelInput > 0.05f)
            {
                // Car accelerates forward: camera pulls back slightly (hlka sa aage jata feel ho ~0.55m max)
                targetSurge = -accelInput * maxAccelOffset;
            }
            else if (accelInput < -0.05f)
            {
                // Reverse
                targetSurge = accelInput * maxAccelOffset * 0.5f;
            }
            else if (brakeInput > 0.05f)
            {
                // Car brakes hard: camera moves slightly closer (hlka sa car ke paas aata feel ho ~0.45m max)
                targetSurge = brakeInput * maxBrakeOffset;
            }
        }

        currentSurgeOffset = Mathf.SmoothDamp(currentSurgeOffset, targetSurge, ref surgeVelocity, 1f / surgeDampSpeed);

        // 3. Lock camera position firmly with target + subtle surge offset
        Vector3 dynamicOffset = offset + new Vector3(0f, 0f, currentSurgeOffset);
        Vector3 desiredPosition = target.position + camRotation * dynamicOffset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * 35f);

        // 4. Look at target point
        Vector3 lookAtPoint = target.position + camRotation * lookAtOffset;
        transform.rotation = Quaternion.LookRotation(lookAtPoint - transform.position);

        // 5. Constant rock-solid FOV
        if (cam != null)
        {
            cam.fieldOfView = baseFOV;
        }
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (newTarget != null)
        {
            carController = newTarget.GetComponent<CarController>();
        }
    }

    public void ApplyStyle(CameraStyle style)
    {
        currentStyle = style;
        switch (style)
        {
            case CameraStyle.Close: // GTA Default Elevated
                offset = new Vector3(0f, 2.35f, -5.6f);
                lookAtOffset = new Vector3(0f, 0.85f, 1.0f);
                baseFOV = 68f;
                break;

            case CameraStyle.Far: // GTA High / Far
                offset = new Vector3(0f, 3.2f, -7.2f);
                lookAtOffset = new Vector3(0f, 1.0f, 1.5f);
                baseFOV = 65f;
                break;

            case CameraStyle.Hood:
                offset = new Vector3(0f, 0.75f, 0.5f);
                lookAtOffset = new Vector3(0f, 0.6f, 6.0f);
                baseFOV = 75f;
                break;

            case CameraStyle.Low:
                offset = new Vector3(0f, 1.6f, -4.8f);
                lookAtOffset = new Vector3(0f, 0.6f, 0.5f);
                baseFOV = 72f;
                break;
        }

        if (cam != null) cam.fieldOfView = baseFOV;
    }
}

public enum CameraStyle
{
    Close,
    Far,
    Hood,
    Low
}
