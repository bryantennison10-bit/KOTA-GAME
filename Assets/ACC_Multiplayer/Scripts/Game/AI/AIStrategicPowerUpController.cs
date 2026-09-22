using UnityEngine;
using System.Collections;
using Photon.Pun;

/// <summary>
/// AI controller for strategic power-up usage - AUTO-DETECTS at runtime if car is AI or Player
/// Makes AI cars use power-ups intelligently based on game situation
/// </summary>
public class AIStrategicPowerUpController : MonoBehaviour
{
    [Header("AI Settings (Auto-Detected at Runtime)")]
    [SerializeField] private bool isAI = false; // Auto-detected: true for AI, false for player
    [SerializeField] private bool useRandomModeOnly = true; // TRUE = pure random (1-10s), FALSE = strategic decisions
    [SerializeField] private float minAutoUseDelay = 1f; // Min auto-use delay (random range)
    [SerializeField] private float maxAutoUseDelay = 10f; // Max auto-use delay (random range)
    [SerializeField] private float decisionInterval = 1.5f; // How often AI decides to use power-up (ignored if random mode)
    [SerializeField] private float minUseDelay = 0.5f; // Min delay after collecting (strategic mode only)
    [SerializeField] private float maxUseDelay = 2f; // Max delay after collecting (strategic mode only)
    
    [Header("Strategy Settings")]
    [SerializeField] private float missileUseDistance = 50f; // Use missile if player within this distance ahead
    [SerializeField] private float mineUseDistance = 30f; // Use mine if player within this distance behind
    [SerializeField] private float shockwaveUseDistance = 15f; // Use shockwave if player very close
    [SerializeField] private float nitroUseMinSpeed = 20f; // Use nitro if speed above this
    [SerializeField] private float shieldUseDangerDistance = 25f; // Use shield if player close (defense)
    
    [Header("References (Auto-found)")]
    [SerializeField] private PowerUpSystem powerUpSystem;
    [SerializeField] private Transform aiTransform;
    [SerializeField] private Rigidbody aiRigidbody;
    [SerializeField] private Transform playerTransform;
    
    private float nextDecisionTime;
    private bool waitingToUse = false;
    private float useAtTime;

    private void Awake()
    {
        Debug.Log($"[AIStrategicPowerUpController] AWAKE called on {name}");
        
        // Auto-find components
        if (powerUpSystem == null)
        {
            powerUpSystem = GetComponent<PowerUpSystem>();
            if (powerUpSystem != null)
            {
                Debug.Log($"[AIStrategicPowerUpController] ✓ Found PowerUpSystem on {name}");
            }
            else
            {
                Debug.LogError($"[AIStrategicPowerUpController] ✗ PowerUpSystem NOT found on {name}!");
            }
        }
        
        if (aiTransform == null)
        {
            aiTransform = transform;
        }
        
        if (aiRigidbody == null)
        {
            aiRigidbody = GetComponent<Rigidbody>();
        }
    }

    private void Start()
    {
        Debug.Log($"[AIStrategicPowerUpController] START called on {name}");
        
        // Auto-detect if this car is AI or Player at runtime
        DetectCarType();
        
        if (!isAI)
        {
            Debug.Log($"[AIStrategicPowerUpController] {name} is NOT AI - disabling");
            enabled = false; // Disable this component entirely
            return;
        }
        
        Debug.Log($"[AI {name}] IS AI CAR - Starting initialization");
        
        // Find player
        FindPlayer();
        
        // Set first decision time
        nextDecisionTime = Time.time + Random.Range(minUseDelay, maxUseDelay);
        
        // Subscribe to power-up collection events for auto-use
        if (powerUpSystem != null)
        {
            powerUpSystem.PowerUpCollectedEvent += OnPowerUpCollected;
            Debug.Log($"[AI {name}] ✓ Subscribed to PowerUpCollectedEvent for auto-use (random: {minAutoUseDelay}-{maxAutoUseDelay}s)");
        }
        else
        {
            Debug.LogError($"[AI {name}] PowerUpSystem is NULL! Cannot subscribe to events!");
        }
    }

    /// <summary>
    /// Called when this AI car collects a power-up
    /// </summary>
    private void OnPowerUpCollected(PowerUpType type, int count)
    {
        Debug.Log($"[AI {name}] ★ EVENT RECEIVED: OnPowerUpCollected - Type={type}, Count={count}, isAI={isAI}");
        
        if (!isAI)
        {
            Debug.LogWarning($"[AI {name}] Event received but isAI=false! Ignoring.");
            return;
        }
        
        // Randomize delay between min and max
        float randomDelay = Random.Range(minAutoUseDelay, maxAutoUseDelay);
        Debug.Log($"[AI {name}] ✓ Collected {type}, starting coroutine to auto-use after {randomDelay:F1}s");
        
        // Start coroutine to auto-use after randomized delay
        StartCoroutine(AutoUsePowerUpAfterDelay(randomDelay));
    }

    /// <summary>
    /// Auto-use power-up after delay if strategic system hasn't used it
    /// </summary>
    private IEnumerator AutoUsePowerUpAfterDelay(float delay)
    {
        Debug.Log($"[AI {name}] ⏳ Coroutine started, waiting {delay:F1}s...");
        
        yield return new WaitForSeconds(delay);
        
        Debug.Log($"[AI {name}] ⏰ {delay:F1}s passed! Checking if can use...");
        
        // Check if we still have power-ups and none are active
        if (powerUpSystem == null)
        {
            Debug.LogError($"[AI {name}] ✗ PowerUpSystem is NULL!");
            yield break;
        }
        
        int count = powerUpSystem.GetPowerUpCount();
        bool active = powerUpSystem.IsPowerUpActive();
        
        Debug.Log($"[AI {name}] PowerUp Count={count}, Active={active}");
        
        if (count > 0 && !active)
        {
            Debug.Log($"[AI {name}] ✓ AUTO-USING power-up NOW!");
            powerUpSystem.UsePowerUp();
            
            // Wait a bit for power-up to activate/complete
            yield return new WaitForSeconds(0.5f);
            
            // Check if we have more power-ups - if yes, use them too!
            int remainingCount = powerUpSystem.GetPowerUpCount();
            if (remainingCount > 0)
            {
                // Generate new random delay and continue using power-ups
                float nextRandomDelay = Random.Range(minAutoUseDelay, maxAutoUseDelay);
                Debug.Log($"[AI {name}] 🔄 Still have {remainingCount} power-ups! Using next after {nextRandomDelay:F1}s");
                StartCoroutine(AutoUsePowerUpAfterDelay(nextRandomDelay));
            }
            else
            {
                Debug.Log($"[AI {name}] ✓ All power-ups used!");
            }
        }
        else
        {
            Debug.Log($"[AI {name}] ✗ Cannot use: Count={count}, Active={active}");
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
    /// Auto-detect if this car is AI or Player at runtime
    /// </summary>
    private void DetectCarType()
    {
        // Method 1: Check if this is the player car via GameController
        if (GameController.Instance != null && GameController.PlayerCar != null)
        {
            if (gameObject == GameController.PlayerCar)
            {
                isAI = false;
                Debug.Log($"{name}: Detected as PLAYER CAR - AI controller disabled");
                return;
            }
        }
        
        // Method 2: Check if this is local player in multiplayer via PhotonView
        PhotonView photonView = GetComponent<PhotonView>();
        if (photonView != null)
        {
            if (photonView.IsMine)
            {
                isAI = false;
                Debug.Log($"{name}: Detected as LOCAL PLAYER (Multiplayer) - AI controller disabled");
                return;
            }
            else
            {
                // Remote player in multiplayer - also disable AI (controlled by other player)
                isAI = false;
                Debug.Log($"{name}: Detected as REMOTE PLAYER (Multiplayer) - AI controller disabled");
                return;
            }
        }
        
        // Method 3: Check by tag
        if (gameObject.CompareTag("Player"))
        {
            isAI = false;
            Debug.Log($"{name}: Detected as PLAYER (via tag) - AI controller disabled");
            return;
        }
        
        // Default: If none of above, it's an AI car
        isAI = true;
        Debug.Log($"{name}: Detected as AI CAR - AI controller enabled");
    }

    private void Update()
    {
        if (!isAI) return; // Only AI uses this
        
        // Skip strategic system if using pure random mode
        if (useRandomModeOnly) return;
        
        // Check if waiting to use power-up after delay
        if (waitingToUse && Time.time >= useAtTime)
        {
            if (powerUpSystem != null && powerUpSystem.GetPowerUpCount() > 0)
            {
                Debug.Log($"[AI {name}] Using power-up now! Count before: {powerUpSystem.GetPowerUpCount()}");
                powerUpSystem.UsePowerUp();
            }
            waitingToUse = false;
        }
        
        // Strategic decision making (only in strategic mode)
        if (Time.time >= nextDecisionTime)
        {
            MakeStrategicDecision();
            nextDecisionTime = Time.time + decisionInterval;
        }
    }

    private void FindPlayer()
    {
        // Find player car via GameController
        if (GameController.Instance != null && GameController.PlayerCar != null)
        {
            playerTransform = GameController.PlayerCar.transform;
            Debug.Log($"AI {name}: Found player car");
        }
        else
        {
            // Fallback: Find by tag
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                Debug.Log($"AI {name}: Found player via tag");
            }
            else
            {
                Debug.LogWarning($"AI {name}: Could not find player!");
            }
        }
    }

    private void MakeStrategicDecision()
    {
        if (powerUpSystem == null)
        {
            Debug.LogWarning($"[AI {name}] PowerUpSystem is null!");
            return;
        }
        
        int powerUpCount = powerUpSystem.GetPowerUpCount();
        
        if (powerUpCount == 0)
        {
            // Debug.Log($"[AI {name}] No power-ups available");
            return; // No power-ups
        }
        
        if (powerUpSystem.IsPowerUpActive())
        {
            Debug.Log($"[AI {name}] Power-up already active, waiting...");
            return; // Already using one
        }
        
        if (waitingToUse)
        {
            // Debug.Log($"[AI {name}] Already scheduled to use power-up");
            return; // Already scheduled to use
        }
        
        // Re-find player if lost
        if (playerTransform == null)
        {
            FindPlayer();
            return;
        }
        
        // Get current power-up types
        PowerUpType[] inventory = powerUpSystem.GetPowerUpInventory();
        if (inventory.Length == 0) return;
        
        Debug.Log($"[AI {name}] Making decision with {powerUpCount} power-ups available");
        
        // Analyze situation
        float distanceToPlayer = Vector3.Distance(aiTransform.position, playerTransform.position);
        Vector3 directionToPlayer = (playerTransform.position - aiTransform.position).normalized;
        bool playerIsAhead = Vector3.Dot(aiTransform.forward, directionToPlayer) > 0.3f;
        bool playerIsBehind = Vector3.Dot(aiTransform.forward, directionToPlayer) < -0.3f;
        float aiSpeed = aiRigidbody != null ? aiRigidbody.linearVelocity.magnitude : 0f;
        
        // Check each power-up and decide if we should use it
        for (int i = 0; i < inventory.Length; i++)
        {
            PowerUpType type = inventory[i];
            bool shouldUse = false;
            
            switch (type)
            {
                case PowerUpType.Missile:
                case PowerUpType.ShuntRed:
                case PowerUpType.TripleMissile:
                    // Use missile when player is ahead and within range
                    shouldUse = playerIsAhead && distanceToPlayer < missileUseDistance;
                    break;
                    
                case PowerUpType.Mine:
                    // Use mine when player is behind (chasing us)
                    shouldUse = playerIsBehind && distanceToPlayer < mineUseDistance;
                    break;
                    
                case PowerUpType.ThunderShock:
                    // Use thunder shock when player is ahead (place obstacles)
                    shouldUse = playerIsAhead && distanceToPlayer < missileUseDistance * 0.8f;
                    break;
                    
                case PowerUpType.Shield:
                    // Use shield defensively when player is close (might attack us)
                    shouldUse = distanceToPlayer < shieldUseDangerDistance;
                    break;
                    
                case PowerUpType.Shockwave:
                case PowerUpType.Barge:
                    // Use shockwave when player is very close
                    shouldUse = distanceToPlayer < shockwaveUseDistance;
                    break;
                    
                case PowerUpType.Nitro:
                    // Use nitro on clear track (good speed) or when behind player
                    shouldUse = (aiSpeed > nitroUseMinSpeed) || (playerIsAhead && distanceToPlayer > 20f);
                    break;
                    
                case PowerUpType.Repair:
                    // Always use repair (health restore)
                    shouldUse = true;
                    break;
            }
            
            if (shouldUse)
            {
                // Add random delay before using (more natural)
                float delay = Random.Range(minUseDelay, maxUseDelay);
                useAtTime = Time.time + delay;
                waitingToUse = true;
                
                Debug.Log($"AI {name}: Decided to use {type} in {delay:F1}s (Distance: {distanceToPlayer:F1}m, Ahead: {playerIsAhead})");
                break; // Only decide on one power-up at a time
            }
        }
    }

    // Public method to force AI to use power-up immediately (for testing)
    public void ForceUsePowerUp()
    {
        if (powerUpSystem != null && powerUpSystem.GetPowerUpCount() > 0)
        {
            powerUpSystem.UsePowerUp();
        }
    }

    // Enable/disable AI behavior at runtime
    public void SetAIEnabled(bool enabled)
    {
        isAI = enabled;
    }
}
