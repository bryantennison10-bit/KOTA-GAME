using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI Controller for Competitor Cars:
/// Follows WaypointCircuit around the track, steers towards upcoming target waypoints,
/// modulates throttle and brakes dynamically for corners, and avoids colliding with other cars.
/// </summary>
[RequireComponent(typeof(CarController))]
public class AICarController : MonoBehaviour
{
    [Header("Circuit Reference")]
    [SerializeField] private WaypointCircuit circuit;
    [SerializeField] private float lookAheadDistance = 18f; // Lookahead distance along circuit

    [Header("Speed & Driving Style")]
    [SerializeField] private float topSpeedKPH = 180f;
    [SerializeField] private float cornerSpeedKPH = 90f;
    [SerializeField] private float steerSensitivity = 1.0f;
    [SerializeField] private float avoidSideForce = 0.5f;

    [Header("Racing Line Variation")]
    [SerializeField] private float lateralOffset = 0f; // Random offset: -2m left to +2m right

    private CarController car;
    private float currentProgress = 0f;
    private bool raceStarted = false;

    public float CurrentProgress => currentProgress;

    private void Awake()
    {
        car = GetComponent<CarController>();
        lateralOffset = Random.Range(-1.8f, 1.8f);
    }

    private void Start()
    {
        if (circuit == null)
        {
            circuit = Object.FindFirstObjectByType<WaypointCircuit>();
        }

        // Find nearest point on circuit to start tracking progress
        if (circuit != null && circuit.Waypoints.Count > 0)
        {
            float nearestDist = float.MaxValue;
            for (int i = 0; i < circuit.Waypoints.Count; i++)
            {
                float d = Vector3.Distance(transform.position, circuit.Waypoints[i].position);
                if (d < nearestDist)
                {
                    nearestDist = d;
                    // Approximate progress based on waypoint index
                    currentProgress = (float)i / circuit.Waypoints.Count * circuit.Length;
                }
            }
        }
    }

    public void SetRaceStarted(bool started)
    {
        raceStarted = started;
    }

    private void FixedUpdate()
    {
        if (circuit == null || car == null) return;

        if (!raceStarted)
        {
            car.UpdateControls(0f, 0f, true); // Hold handbrake on starting grid
            return;
        }

        // 1. Advance progress along the circuit
        Vector3 carPos = transform.position;
        WaypointCircuit.RoutePoint currentPt = circuit.GetRoutePoint(currentProgress);
        
        // Project car position onto track to step progress forward
        Vector3 toCar = carPos - currentPt.position;
        float forwardDot = Vector3.Dot(toCar, currentPt.direction);
        if (forwardDot > 0f)
        {
            currentProgress = Mathf.Repeat(currentProgress + forwardDot, circuit.Length);
        }

        // 2. Look ahead point for steering target
        float targetProgress = Mathf.Repeat(currentProgress + lookAheadDistance, circuit.Length);
        WaypointCircuit.RoutePoint targetPt = circuit.GetRoutePoint(targetProgress);

        // Apply lateral offset (different racing lines for different AI)
        Vector3 trackRight = Vector3.Cross(Vector3.up, targetPt.direction).normalized;
        Vector3 targetPos = targetPt.position + trackRight * lateralOffset;

        // 3. Compute Steering Angle
        Vector3 localTarget = transform.InverseTransformPoint(targetPos);
        float targetSteer = Mathf.Clamp(localTarget.x / localTarget.magnitude * steerSensitivity, -1f, 1f);

        // 4. Simple Obstacle Avoidance (Raycasts ahead to avoid hitting other cars)
        float avoid = 0f;
        RaycastHit hit;
        Vector3 rayStart = transform.position + Vector3.up * 0.5f;
        if (Physics.Raycast(rayStart, transform.forward + transform.right * 0.35f, out hit, 12f))
        {
            if (hit.transform != transform && !hit.collider.isTrigger) avoid -= avoidSideForce;
        }
        if (Physics.Raycast(rayStart, transform.forward - transform.right * 0.35f, out hit, 12f))
        {
            if (hit.transform != transform && !hit.collider.isTrigger) avoid += avoidSideForce;
        }
        targetSteer = Mathf.Clamp(targetSteer + avoid, -1f, 1f);

        // 5. Speed & Cornering Throttle / Brake
        float cornerSharpness = Mathf.Abs(targetSteer);
        float targetSpeedKPH = Mathf.Lerp(topSpeedKPH, cornerSpeedKPH, cornerSharpness);

        float currentSpeedKPH = car.SpeedInKPH;
        float throttle = 0f;
        bool brake = false;

        if (currentSpeedKPH < targetSpeedKPH)
        {
            throttle = Mathf.Clamp01((targetSpeedKPH - currentSpeedKPH) / 25f);
            if (throttle < 0.3f) throttle = 0.3f;
        }
        else if (currentSpeedKPH > targetSpeedKPH + 15f)
        {
            throttle = 0f;
            brake = true;
        }

        // Apply controls to car
        car.UpdateControls(targetSteer, throttle, brake);
    }
}