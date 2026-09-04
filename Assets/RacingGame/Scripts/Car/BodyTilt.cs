using UnityEngine;

/// <summary>
/// Tilts the car body visually during turns and weight-shifting (ported from old game).
/// </summary>
[RequireComponent(typeof(CarController))]
public class BodyTilt : MonoBehaviour
{
    [SerializeField] Transform body;
    [SerializeField] float maxAngle = 8f;
    [SerializeField] float angleVelocityMultiplier = 0.2f;
    [SerializeField] float maxTiltOnSpeed = 60f;

    CarController car;
    float currentAngle;

    void Awake()
    {
        car = GetComponent<CarController>();
        if (body == null)
        {
            var view = transform.Find("View");
            if (view != null) body = view;
        }
    }

    void Update()
    {
        if (car == null || body == null) return;

        float targetAngle = 0f;
        if (car.CarDirection != 0)
        {
            targetAngle = -car.VelocityAngle * angleVelocityMultiplier;
            float speedFactor = Mathf.Clamp01(car.SpeedInKPH / maxTiltOnSpeed);
            targetAngle *= speedFactor;
            targetAngle = Mathf.Clamp(targetAngle, -maxAngle, maxAngle);
        }

        currentAngle = Mathf.Lerp(currentAngle, targetAngle, Time.deltaTime * 10f);
        body.localRotation = Quaternion.Euler(0, 0, currentAngle);
    }
}
