using UnityEngine;

/// <summary>
/// Camera controller that follows the car with smooth movement
/// Configured for low, dynamic racing camera angle like Assoluto Racing
/// </summary>
public class CarCameraController : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.2f, -4f);
    [SerializeField] private Vector3 lookAtOffset = new Vector3(0f, 0.5f, 0f);

    [Header("Camera Settings")]
    [SerializeField] private float fieldOfView = 75f;
    [SerializeField] private float followSpeed = 10f;
    [SerializeField] private float rotationSpeed = 5f;

    [Header("Dynamic Effects")]
    [SerializeField] private bool enableSpeedFOV = true;
    [SerializeField] private float maxSpeedFOVIncrease = 15f;
    [SerializeField] private float maxSpeedForFOV = 200f;

    private Camera cam;
    private CarController carController;
    private float baseFOV;

    private void Start()
    {
        cam = GetComponent<Camera>();
        baseFOV = fieldOfView;
        cam.fieldOfView = fieldOfView;

        // Auto-find player car if target not set
        FindPlayerCar();
    }

    private void FindPlayerCar()
    {
        if (target == null)
        {
            // Try to get player car from GameController
            if (GameController.Instance != null && GameController.PlayerCar != null)
            {
                target = GameController.PlayerCar.transform;
                carController = GameController.PlayerCar;
                Debug.Log("Camera auto-locked to player car: " + target.name);
            }
        }
        else if (carController == null)
        {
            carController = target.GetComponent<CarController>();
        }
    }

    private void LateUpdate()
    {
        // Keep trying to find player car if not found yet
        if (target == null)
        {
            FindPlayerCar();
            if (target == null) return;
        }

        // Calculate desired position
        Vector3 desiredPosition = target.position + target.rotation * offset;

        // Smoothly move camera
        transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * followSpeed);

        // Calculate look at point
        Vector3 lookAtPoint = target.position + target.rotation * lookAtOffset;

        // Smoothly rotate camera
        Quaternion desiredRotation = Quaternion.LookRotation(lookAtPoint - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, Time.deltaTime * rotationSpeed);

        // Dynamic FOV based on speed
        if (enableSpeedFOV && carController != null)
        {
            float speedRatio = Mathf.Clamp01(carController.SpeedInHour / maxSpeedForFOV);
            float targetFOV = baseFOV + (maxSpeedFOVIncrease * speedRatio);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, Time.deltaTime * 3f);
        }
    }

    // Call this to set the target car
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        if (newTarget != null)
        {
            carController = newTarget.GetComponent<CarController>();
        }
    }

    // Adjust camera settings at runtime
    public void ApplyStyle(CameraStyle style) => SetCameraStyle(style);
    public void SetCameraStyle(CameraStyle style)
    {
        switch (style)
        {
            case CameraStyle.Close:
                offset = new Vector3(0f, 1.2f, -3.5f);
                lookAtOffset = new Vector3(0f, 0.5f, 0f);
                baseFOV = 75f;
                break;

            case CameraStyle.Far:
                offset = new Vector3(0f, 2f, -6f);
                lookAtOffset = new Vector3(0f, 0.8f, 0f);
                baseFOV = 65f;
                break;

            case CameraStyle.Hood:
                offset = new Vector3(0f, 0.6f, 0.5f);
                lookAtOffset = new Vector3(0f, 0.5f, 2f);
                baseFOV = 70f;
                break;

            case CameraStyle.Low:
                offset = new Vector3(0f, 0.8f, -4f);
                lookAtOffset = new Vector3(0f, 0.3f, 0f);
                baseFOV = 78f;
                break;
        }
    }
}

public enum CameraStyle
{
    Close,
    Far,
    Hood,
    Low
}
