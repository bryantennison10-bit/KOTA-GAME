using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// AI for drift regime.
/// </summary>
public class DriftAIControl :AIControlBase
{
	[Header("AI Power-Up Settings")]
	[SerializeField] private float autoUsePowerUpDelay = 5f; // Auto-use power-up after this many seconds
	
	[Header("AI Racing Line Variation")]
	[SerializeField] private float lateralOffset = 0f; // Offset from center: negative=left, 0=center, positive=right
	[SerializeField] private float maxLateralOffset = 5f; // Maximum offset range for randomization
	[SerializeField] private bool randomizeLateralOffset = true; // Randomize racing line on start
	
	[Header("AI Spacing Control")]
	[SerializeField] private bool maintainCarSpacing = true; // Keep distance from car ahead
	[SerializeField] private float minSpacingDistance = 15f; // Minimum distance to maintain
	[SerializeField] private float spacingCheckDistance = 30f; // How far ahead to check
	[SerializeField] private float spacingBrakeMultiplier = 0.5f; // How much to slow down when too close
	
	private PowerUpSystem powerUpSystem;
	
	GameBalance.RegimeSettings.AiConfig AiConfig;
	float MaxSpeed { get { return AiConfig.MaxSpeed; } }
	float MinSpeed { get { return AiConfig.MinSpeed; } }
	private float AccelSensitivity { get { return AiConfig.AccelSensitivity; } }
	private float BrakeSensitivity { get { return AiConfig.BrakeSensitivity; } }
	private float ReverceWaitTime { get { return AiConfig.ReverceWaitTime; } }
	private float ReverceTime { get { return AiConfig.ReverceTime; } }
	private float BetweenReverceTimeForReset { get { return AiConfig.BetweenReverceTimeForReset; } }

	float LookAheadForTargetOffset1 { get { return AiConfig.OffsetToFirstTargetPoint; } }
	float LookAheadForTargetFactor1 { get { return AiConfig.SpeedFactorToFirstTargetPoint; } }
	float LookAheadForTargetOffset2 { get { return AiConfig.OffsetToSecondTargetPoint; } } 
	float LookAheadForTargetFactor2 { get { return AiConfig.SpeedFactorToSecondTargetPoint; } }
	float LookAngleSppedFactor { get { return AiConfig.LookAngleSppedFactor; } }
	float SetSteerAngleSensitivity { get { return AiConfig.SetSteerAngleSensitivity; } }

	private CarController Car;
	private bool Reverse;
	private float ReverseTimer = 0;
	private float PrevSpeed = 0;
	private float LastReverceTime;

	public float TargetDist { get; private set; }
	public Vector3 TargetPoint { get; private set; }
	public WaypointCircuit.RoutePoint TargetPoint1 { get; private set; }
	public WaypointCircuit.RoutePoint TargetPoint2 { get; private set; }

	private PositioningCar PositioningCar { get { return Car.PositioningCar; } }
	private Rigidbody RB { get { return Car.RB; } }
	private WaypointCircuit Circuit { get { return PositioningSystem.PositioningAndAiPath; } }

	private void Start ()
	{
		Car = GetComponent<CarController> ();
		AiConfig = WorldLoading.RegimeSettings.GetAiConfig;
		
		// Randomize racing line for variety - some AI go left, some right, some center
		if (randomizeLateralOffset)
		{
			lateralOffset = Random.Range(-maxLateralOffset, maxLateralOffset);
			string position = lateralOffset < -1f ? "LEFT" : (lateralOffset > 1f ? "RIGHT" : "CENTER");
			Debug.Log($"[DriftAIControl {name}] Racing line: {position} (offset: {lateralOffset:F2})");
		}
		
		// Get PowerUpSystem component
		powerUpSystem = GetComponent<PowerUpSystem>();
		
		if (powerUpSystem != null)
		{
			// Subscribe to power-up collection event
			powerUpSystem.PowerUpCollectedEvent += OnPowerUpCollected;
			Debug.Log($"[DriftAIControl {name}] ✓ AI Controller enabled with auto-use after {autoUsePowerUpDelay}s");
		}
		else
		{
			Debug.LogWarning($"[DriftAIControl {name}] PowerUpSystem not found!");
		}
	}
	
	private void OnDestroy()
	{
		// Unsubscribe from events
		if (powerUpSystem != null)
		{
			powerUpSystem.PowerUpCollectedEvent -= OnPowerUpCollected;
		}
	}
	
	/// <summary>
	/// Called when AI collects a power-up - starts auto-use timer
	/// </summary>
	private void OnPowerUpCollected(PowerUpType type, int count)
	{
		Debug.Log($"[DriftAIControl {name}] ★ Collected {type}, will auto-use after {autoUsePowerUpDelay}s");
		StartCoroutine(AutoUsePowerUpAfterDelay());
	}
	
	/// <summary>
	/// Auto-use power-up after delay
	/// </summary>
	private IEnumerator AutoUsePowerUpAfterDelay()
	{
		Debug.Log($"[DriftAIControl {name}] ⏳ Waiting {autoUsePowerUpDelay}s to auto-use power-up...");
		
		yield return new WaitForSeconds(autoUsePowerUpDelay);
		
		Debug.Log($"[DriftAIControl {name}] ⏰ {autoUsePowerUpDelay}s passed! Checking if can use...");
		
		if (powerUpSystem == null)
		{
			Debug.LogError($"[DriftAIControl {name}] ✗ PowerUpSystem is NULL!");
			yield break;
		}
		
		int count = powerUpSystem.GetPowerUpCount();
		
		Debug.Log($"[DriftAIControl {name}] PowerUp Count={count}");
		
		if (count > 0)
		{
			Debug.Log($"[DriftAIControl {name}] ✓ AUTO-USING power-up NOW!");
			powerUpSystem.UsePowerUp();
		}
		else
		{
			Debug.Log($"[DriftAIControl {name}] ✗ Cannot use: No power-ups in inventory");
		}
	}

	private void FixedUpdate ()
	{
		if (!GameController.RaceIsStarted)
			return;
		if (Reverse)
		{
			ReverseMove ();
		}
		else
		{
			ForwardMove ();
		}
	}

	/// <summary>
	/// All behavior of bots is defined in this method.
	/// The target point is the point between two points calculated from the parameters from AIConfig.
	/// The acceleration is calculated from the angle of the car to the target point.
	/// </summary>
	private void ForwardMove ()
	{
		var angleFactor = (Car.VelocityAngle.Abs () / 55).Clamp ();
		TargetPoint1 = Circuit.GetRoutePoint (PositioningCar.ProgressDistance + LookAheadForTargetOffset1 + (LookAheadForTargetFactor1 * Car.CurrentSpeed));
		TargetPoint2 = Circuit.GetRoutePoint (PositioningCar.ProgressDistance + LookAheadForTargetOffset2 + (LookAheadForTargetFactor2 * Car.CurrentSpeed));
		TargetPoint = (TargetPoint1.position + TargetPoint2.position) * 0.5f;
		
		// Apply lateral offset to create different racing lines (left/center/right)
		if (lateralOffset != 0)
		{
			Vector3 trackDirection = (TargetPoint2.direction).normalized;
			Vector3 lateralDirection = Vector3.Cross(trackDirection, Vector3.up).normalized;
			TargetPoint += lateralDirection * lateralOffset;
		}

		var angleToTargetPoint = Vector3.SignedAngle (Vector3.forward,
													transform.InverseTransformPoint (TargetPoint),
													Vector3.up).AbsClamp (0, LookAngleSppedFactor);

		float desiredSpeed = 0;

		if (HasLimit)
		{
			desiredSpeed = SpeedLimit;
		}
		else
		{
			desiredSpeed = (1 - (angleToTargetPoint / LookAngleSppedFactor)).AbsClamp ();
			desiredSpeed = desiredSpeed * (MaxSpeed - MinSpeed) + MinSpeed;
			desiredSpeed = desiredSpeed.Clamp (MinSpeed, MaxSpeed);
		}
		
		// Check for cars ahead and maintain spacing
		if (maintainCarSpacing)
		{
			float spacingAdjustment = CheckCarSpacing();
			desiredSpeed *= spacingAdjustment;
		}

		// Acceleration and brake logic
		float accelBrakeSensitivity = (desiredSpeed < Car.SpeedInHour) ? BrakeSensitivity : AccelSensitivity;

		if (NeedBrake)
		{
			Vertical = ((desiredSpeed - Car.SpeedInHour) * accelBrakeSensitivity).Clamp (-1, 1);
		} 
		else
		{
			Vertical = ((desiredSpeed - Car.SpeedInHour) * accelBrakeSensitivity).Clamp (0, 1);
		}

		//Steer angle logic
		Vector3 localTarget = transform.InverseTransformPoint (TargetPoint);
		float targetAngle = Mathf.Atan2 (localTarget.x, localTarget.z) * Mathf.Rad2Deg;
		Horizontal = Mathf.MoveTowards (Horizontal, (targetAngle / Car.GetCarConfig.MaxSteerAngle).Clamp (-1, 1), Time.deltaTime * SetSteerAngleSensitivity);

		//Apply controls to a controlled car
		Car.UpdateControls (Horizontal, Vertical, false);

		//Reverse logic
		var deltaSpeed = Mathf.Abs (Car.SpeedInHour - PrevSpeed);
		if (Vertical > 0.1f && deltaSpeed < 1 && Car.SpeedInHour < 10)
		{
			if (ReverseTimer < ReverceWaitTime)
			{
				ReverseTimer += Time.fixedDeltaTime;
			}
			else if (Time.time - LastReverceTime <= BetweenReverceTimeForReset)
			{
				Horizontal = 0;
				Vertical = 0;
				Car.ResetPosition ();
				ReverseTimer = 0;
			}
			else
			{
				Horizontal = -Horizontal;
				Vertical = -Vertical;
				ReverseTimer = 0;
				Reverse = true;
			}
		}
		else
		{
			ReverseTimer = 0;
		}
	}

	private void ReverseMove ()
	{
		var deltaSpeed = Mathf.Abs (Car.SpeedInHour - PrevSpeed);
		if (ReverseTimer < ReverceTime)
		{
			ReverseTimer += Time.fixedDeltaTime;
			Car.UpdateControls (Horizontal, Vertical, false);
		}
		else
		{
			LastReverceTime = Time.time;
			ReverseTimer = 0;
			Reverse = false;
		}
	}
	
	/// <summary>
	/// Check for cars ahead and return speed adjustment factor
	/// </summary>
	private float CheckCarSpacing()
	{
		// Raycast forward to detect cars ahead
		RaycastHit hit;
		Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
		Vector3 rayDirection = transform.forward;
		
		if (Physics.Raycast(rayOrigin, rayDirection, out hit, spacingCheckDistance))
		{
			// Check if we hit another car
			CarController carAhead = hit.collider.GetComponent<CarController>();
			if (carAhead == null)
			{
				carAhead = hit.collider.GetComponentInParent<CarController>();
			}
			
			if (carAhead != null && carAhead != Car)
			{
				float distanceToCarAhead = Vector3.Distance(transform.position, hit.point);
				
				// If too close, slow down
				if (distanceToCarAhead < minSpacingDistance)
				{
					// Gradual slowdown based on distance
					float slowdownFactor = (distanceToCarAhead / minSpacingDistance) * spacingBrakeMultiplier;
					return Mathf.Clamp(slowdownFactor, 0.3f, 1f);
				}
				else if (distanceToCarAhead < spacingCheckDistance)
				{
					// Slight slowdown when approaching
					float approachFactor = (distanceToCarAhead - minSpacingDistance) / (spacingCheckDistance - minSpacingDistance);
					return Mathf.Lerp(0.8f, 1f, approachFactor);
				}
			}
		}
		
		// No car ahead or far enough - full speed
		return 1f;
	}

	private void OnDrawGizmosSelected ()
	{
		if (Application.isPlaying && this.enabled)
		{

			Gizmos.color = Color.green;
			Gizmos.DrawLine (transform.position, TargetPoint);
			Gizmos.DrawWireSphere (TargetPoint, 0.5f);

			Gizmos.color = Color.yellow;
			Gizmos.DrawWireSphere (TargetPoint1.position, 0.5f);
			Gizmos.DrawWireSphere (TargetPoint2.position, 0.5f);
		}
	}
}

