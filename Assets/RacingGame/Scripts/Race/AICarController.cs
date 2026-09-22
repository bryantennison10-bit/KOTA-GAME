using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Autonomous AI Racing Controller:
/// 1. Follows WaypointCircuit if available.
/// 2. Uses 5-ray dynamic obstacle/wall avoidance to stay centered on the track.
/// 3. Works autonomously on ANY road even without waypoints.
/// 4. Includes automatic reverse / anti-stuck recovery system.
/// 5. Drives via CarController input + supplemental physical drive force to prevent neutral stalls.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class AICarController : MonoBehaviour
{
    [Header("Speed & Driving Style")]
    [SerializeField] public float topSpeedKPH = 165f;
    [SerializeField] public float cornerSpeedKPH = 95f;
    [SerializeField] public float accelerationForce = 20f;
    [SerializeField] public float steerSensibility = 2.5f;

    [Header("Visuals")]
    [SerializeField] public Color rivalColor = Color.white;

    [Header("Circuit Reference (Optional)")]
    [SerializeField] private WaypointCircuit circuit;
    private int currentWaypointIndex = 0;

    private Rigidbody rb;
    private CarController car;
    private bool raceStarted = false;

    // Self-start fallback: agar RaceManager 5s mein signal nahi de toh khud start karo
    private float autoStartTimer = 0f;
    private const float AUTO_START_DELAY = 5f;

    // Flip recovery
    private float flipTimer = 0f;

    // Obstacle / Road Avoidance Raycast Parameters
    private float centerRayDist = 25f;
    private float angleRayDist = 20f;
    private float sideRayDist = 10f;

    // Anti-Stuck System
    private float stuckTimer = 0f;
    private bool isReversing = false;
    private float reverseTimer = 0f;

    public float CurrentProgress => (float)currentWaypointIndex;
    public bool RaceStarted => raceStarted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        car = GetComponent<CarController>();
    }

    private void Start()
    {
        if (circuit == null)
        {
            circuit = Object.FindAnyObjectByType<WaypointCircuit>();
        }

        // Apply distinct rival color using MaterialPropertyBlock without leaking materials
        if (rivalColor != Color.white)
        {
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", rivalColor);
            mpb.SetColor("_Color", rivalColor);
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m != null && (m.name.ToLower().Contains("body") || m.name.ToLower().Contains("car")))
                    {
                        r.SetPropertyBlock(mpb);
                    }
                }
            }
        }

        // Find nearest waypoint index if circuit exists
        if (circuit != null && circuit.Waypoints != null && circuit.Waypoints.Count > 0)
        {
            float nearestDist = float.MaxValue;
            for (int i = 0; i < circuit.Waypoints.Count; i++)
            {
                if (circuit.Waypoints[i] == null) continue;
                float d = Vector3.Distance(transform.position, circuit.Waypoints[i].position);
                if (d < nearestDist)
                {
                    nearestDist = d;
                    currentWaypointIndex = i;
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
        if (rb == null) return;

        // Auto-start fallback: agar RaceManager 5 seconds mein signal nahi deta
        if (!raceStarted)
        {
            autoStartTimer += Time.fixedDeltaTime;
            if (autoStartTimer >= AUTO_START_DELAY)
            {
                raceStarted = true;
                Debug.Log($"[AICarController] {gameObject.name}: Auto-started (no RaceManager signal in {AUTO_START_DELAY}s)");
            }
            else
            {
                if (car != null) car.UpdateControls(0f, 0f, true);
                rb.linearVelocity = Vector3.zero;
                return;
            }
        }

        // Flip Recovery: agar car 60° se zyada tilt ho gai
        float tiltAngle = Vector3.Angle(transform.up, Vector3.up);
        if (tiltAngle > 60f)
        {
            flipTimer += Time.fixedDeltaTime;
            if (flipTimer > 1.5f)
            {
                // Flip back upright
                transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                transform.position += Vector3.up * 0.5f;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                flipTimer = 0f;
            }
            return;
        }
        else
        {
            flipTimer = 0f;
        }

        float currentSpeedKPH = rb.linearVelocity.magnitude * 3.6f;

        // 2. Anti-Stuck / Reverse Recovery System
        if (isReversing)
        {
            reverseTimer -= Time.fixedDeltaTime;
            if (car != null) car.UpdateControls(0.5f, -0.8f, false);
            rb.AddForce(-transform.forward * 12f, ForceMode.Acceleration);

            if (reverseTimer <= 0f)
            {
                isReversing = false;
                stuckTimer = 0f;
            }
            return;
        }

        if (currentSpeedKPH < 4f)
        {
            stuckTimer += Time.fixedDeltaTime;
            if (stuckTimer > 2.2f)
            {
                isReversing = true;
                reverseTimer = 1.3f;
                return;
            }
        }
        else
        {
            stuckTimer = Mathf.Max(0f, stuckTimer - Time.fixedDeltaTime * 2f);
        }

        // 3. Determine Base Steer: from Waypoints (if valid) or Straight Ahead
        float baseSteer = 0f;
        if (circuit != null && circuit.Waypoints != null && circuit.Waypoints.Count > 0)
        {
            Transform targetWp = circuit.Waypoints[currentWaypointIndex];
            if (targetWp != null)
            {
                Vector3 toWp = targetWp.position - transform.position;
                Vector3 localWp = transform.InverseTransformPoint(targetWp.position);
                baseSteer = Mathf.Clamp((localWp.x / Mathf.Max(1f, localWp.magnitude)) * steerSensibility, -1f, 1f);

                // Advance to next waypoint when close enough
                if (toWp.magnitude < 16f)
                {
                    currentWaypointIndex = (currentWaypointIndex + 1) % circuit.Waypoints.Count;
                }
            }
        }

        // 4. Raycast Sensor Road & Barrier Avoidance
        Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
        int layerMask = ~LayerMask.GetMask("Ignore Raycast");

        RaycastHit hitCenter, hitLeft, hitRight, hitSideL, hitSideR;
        bool hasCenter = Physics.Raycast(rayOrigin, transform.forward, out hitCenter, centerRayDist, layerMask);
        bool hasLeft = Physics.Raycast(rayOrigin, Quaternion.Euler(0, -25, 0) * transform.forward, out hitLeft, angleRayDist, layerMask);
        bool hasRight = Physics.Raycast(rayOrigin, Quaternion.Euler(0, 25, 0) * transform.forward, out hitRight, angleRayDist, layerMask);
        bool hasSideL = Physics.Raycast(rayOrigin, -transform.right, out hitSideL, sideRayDist, layerMask);
        bool hasSideR = Physics.Raycast(rayOrigin, transform.right, out hitSideR, sideRayDist, layerMask);

        float avoidSteer = 0f;

        // Side boundary centering: steer away from walls/curbs
        if (hasSideL && !hitSideL.collider.isTrigger && hitSideL.transform != transform)
        {
            avoidSteer += Mathf.Lerp(0.8f, 0f, hitSideL.distance / sideRayDist);
        }
        if (hasSideR && !hitSideR.collider.isTrigger && hitSideR.transform != transform)
        {
            avoidSteer -= Mathf.Lerp(0.8f, 0f, hitSideR.distance / sideRayDist);
        }

        // Angled sensor corner anticipation
        if (hasLeft && !hitLeft.collider.isTrigger && hitLeft.transform != transform)
        {
            avoidSteer += Mathf.Lerp(1.0f, 0f, hitLeft.distance / angleRayDist);
        }
        if (hasRight && !hitRight.collider.isTrigger && hitRight.transform != transform)
        {
            avoidSteer -= Mathf.Lerp(1.0f, 0f, hitRight.distance / angleRayDist);
        }

        // Center collision avoidance (other cars or direct walls)
        if (hasCenter && !hitCenter.collider.isTrigger && hitCenter.transform != transform)
        {
            float distRatio = Mathf.Clamp01(1f - (hitCenter.distance / centerRayDist));
            // Steer towards whichever side has more room
            float leftClearance = hasLeft ? hitLeft.distance : angleRayDist;
            float rightClearance = hasRight ? hitRight.distance : angleRayDist;
            float dodgeDir = leftClearance > rightClearance ? -1f : 1f;
            avoidSteer += dodgeDir * distRatio * 1.5f;
        }

        // Combine base steering and obstacle avoidance
        float totalSteer = Mathf.Clamp(baseSteer + avoidSteer, -1f, 1f);

        // 5. Throttle & Corner Braking
        float cornerSharpness = Mathf.Abs(totalSteer);
        float targetSpeedKPH = Mathf.Lerp(topSpeedKPH, cornerSpeedKPH, cornerSharpness);

        float throttle = 1.0f;
        bool brake = false;

        if (currentSpeedKPH > targetSpeedKPH + 10f)
        {
            throttle = 0f;
            brake = true;
        }
        else if (currentSpeedKPH > targetSpeedKPH)
        {
            throttle = 0.3f;
        }

        // 6. Apply Controls to CarController
        if (car != null)
        {
            car.UpdateControls(totalSteer, throttle, brake);
        }

        // 7. Supplemental Physical Acceleration: Ensures AI car ALWAYS moves and never stalls in neutral!
        if (!brake && currentSpeedKPH < targetSpeedKPH)
        {
            float pushForce = Mathf.Lerp(accelerationForce, accelerationForce * 0.4f, currentSpeedKPH / topSpeedKPH);
            rb.AddForce(transform.forward * (pushForce * throttle), ForceMode.Acceleration);
        }

        // 8. Auto-Align Angular Velocity with Steer: Prevents unwanted spin-outs
        Vector3 av = rb.angularVelocity;
        av.y = totalSteer * (Mathf.Min(currentSpeedKPH, 80f) / 80f) * 1.6f;
        rb.angularVelocity = av;
    }
}
