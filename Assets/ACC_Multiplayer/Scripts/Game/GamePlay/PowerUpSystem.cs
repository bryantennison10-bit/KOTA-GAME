using UnityEngine;
using Photon.Pun;
using System.Collections.Generic;

/// <summary>
/// Manages powerups on the car - collecting, storing, and using them
/// </summary>
[RequireComponent(typeof(CarController))]
public class PowerUpSystem : MonoBehaviourPunCallbacks
{
    [Header("Powerup Settings")]
    [SerializeField] private int maxPowerUps = 3;
    [SerializeField] private KeyCode usePowerUpKey = KeyCode.Space;

    [Header("References")]
    [SerializeField] private CarController carController;
    [SerializeField] private AudioSource audioSource;

    [Header("Audio")]
    [SerializeField] private AudioClip powerUpPickupSound;

    // Current powerups in inventory
    private Queue<PowerUpType> powerUpInventory = new Queue<PowerUpType>();
    private bool isPowerUpActive = false;

    // Powerup components
    private NitroBoost nitroBoost;
    private ShieldPowerUp shieldPowerUp;
    private ShockwavePowerUp shockwavePowerUp;
    private ShuntRedPowerUp shuntRedPowerUp;
    private TripleMissilePowerUp tripleMissilePowerUp;
    private MinePowerUp minePowerUp;
    private ThunderShockPowerUp thunderShockPowerUp;

    // Events for UI updates
    public delegate void OnPowerUpCollected(PowerUpType type, int count);
    public event OnPowerUpCollected PowerUpCollectedEvent;

    public delegate void OnPowerUpUsed(PowerUpType type, int remainingCount);
    public event OnPowerUpUsed PowerUpUsedEvent;
    
    public delegate void OnTripleMissileUpdate(int slotIndex, int remainingMissiles);
    public event OnTripleMissileUpdate TripleMissileUpdateEvent;
    
    private int activeTripleMissileSlot = -1; // Track which slot has active triple missile

    private void Awake()
    {
        if (carController == null)
        {
            carController = GetComponent<CarController>();
        }

        // Get or create AudioSource
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 1f; // 3D sound
            }
        }

        // Get or create powerup components
        nitroBoost = GetComponent<NitroBoost>();
        if (nitroBoost == null)
        {
            nitroBoost = gameObject.AddComponent<NitroBoost>();
        }

        shieldPowerUp = GetComponent<ShieldPowerUp>();
        if (shieldPowerUp == null)
        {
            shieldPowerUp = gameObject.AddComponent<ShieldPowerUp>();
        }

        shockwavePowerUp = GetComponent<ShockwavePowerUp>();
        if (shockwavePowerUp == null)
        {
            shockwavePowerUp = gameObject.AddComponent<ShockwavePowerUp>();
        }

        // ShuntRedPowerUp - auto-create like other powerups
        shuntRedPowerUp = GetComponent<ShuntRedPowerUp>();
        if (shuntRedPowerUp == null)
        {
            shuntRedPowerUp = gameObject.AddComponent<ShuntRedPowerUp>();
        }

        // TripleMissilePowerUp - get component (user adds manually to configure)
        tripleMissilePowerUp = GetComponent<TripleMissilePowerUp>();

        // MinePowerUp - auto-create like other powerups
        minePowerUp = GetComponent<MinePowerUp>();
        if (minePowerUp == null)
        {
            minePowerUp = gameObject.AddComponent<MinePowerUp>();
        }

        // ThunderShockPowerUp - auto-create like other powerups
        thunderShockPowerUp = GetComponent<ThunderShockPowerUp>();
        if (thunderShockPowerUp == null)
        {
            thunderShockPowerUp = gameObject.AddComponent<ThunderShockPowerUp>();
        }
    }

    private void Update()
    {
        // Only allow input for player car, not AI
        // In multiplayer: Check if this is local player's car
        if (PhotonNetwork.IsConnected && photonView != null && !photonView.IsMine) 
            return;
        
        // In singleplayer: Check if this is THE player car (not AI)
        if (!PhotonNetwork.IsConnected)
        {
            if (GameController.Instance != null && GameController.PlayerCar != null)
            {
                // Only allow input if this is the player car
                if (gameObject != GameController.PlayerCar)
                {
                    return; // This is AI car, ignore input
                }
            }
            // If GameController not ready yet, allow input (fallback for player)
        }

        // Check for powerup usage input (only player reaches here)
        if (Input.GetKeyDown(usePowerUpKey))
        {
            Debug.Log($"[{gameObject.name}] Space pressed, attempting to use power-up. Count: {powerUpInventory.Count}");
            UsePowerUp();
        }

        // TEST: Press M to directly fire missile
        if (Input.GetKeyDown(KeyCode.M))
        {
            ActivateShuntRed();
        }
    }

    /// <summary>
    /// Check if the car can collect more powerups
    /// Now always returns true - we use FIFO (remove oldest when full)
    /// </summary>
    public bool CanCollectPowerUp()
    {
        return true; // Always allow collection, FIFO handles overflow
    }

    /// <summary>
    /// Collect a powerup and add it to inventory
    /// FIFO: If inventory is full, removes the oldest powerup
    /// </summary>
    public void CollectPowerUp(PowerUpType type)
    {
        // FIFO: If inventory is full, remove the first (oldest) powerup
        if (powerUpInventory.Count >= maxPowerUps)
        {
            PowerUpType removedPowerUp = powerUpInventory.Dequeue();
            Debug.Log($"[{gameObject.name}] PowerUp inventory full! Removed oldest: {removedPowerUp}");
        }

        powerUpInventory.Enqueue(type);
        Debug.Log($"[{gameObject.name}] Collected {type} powerup! Total: {powerUpInventory.Count}");

        // Play pickup sound
        if (powerUpPickupSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(powerUpPickupSound);
        }

        // Trigger event for UI update
        PowerUpCollectedEvent?.Invoke(type, powerUpInventory.Count);

        // Sync with network if multiplayer AND if this is our car (not AI in singleplayer)
        if (PhotonNetwork.IsConnected && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_PowerUpCollected", RpcTarget.Others, (int)type, powerUpInventory.Count);
        }
    }

    /// <summary>
    /// Use the next powerup in the queue
    /// </summary>
    public void UsePowerUp()
    {
        if (powerUpInventory.Count == 0)
        {
            Debug.Log("No powerups available!");
            return;
        }

        // Allow multiple power-ups to be active simultaneously
        // Removed isPowerUpActive check to allow rapid fire

        PowerUpType type = powerUpInventory.Peek(); // Peek instead of Dequeue
        
        // For TripleMissile, check if already active
        if (type == PowerUpType.TripleMissile)
        {
            // If triple missile is already active, fire next missile
            if (tripleMissilePowerUp != null && tripleMissilePowerUp.IsActive())
            {
                Debug.Log("Triple Missile active - firing next missile!");
                tripleMissilePowerUp.TryFireMissile();
                return; // Don't dequeue or activate
            }
            // If not active, keep in queue and activate normally
        }
        else
        {
            powerUpInventory.Dequeue(); // Remove immediately for instant powerups
        }
        
        ActivatePowerUp(type);

        Debug.Log($"[{gameObject.name}] Used {type} powerup! Remaining: {powerUpInventory.Count}");

        // Only trigger UI event for non-TripleMissile (TripleMissile handles its own event when finished)
        if (type != PowerUpType.TripleMissile)
        {
            PowerUpUsedEvent?.Invoke(type, powerUpInventory.Count);
        }

        // Sync with network if multiplayer AND if this is our car
        if (PhotonNetwork.IsConnected && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_PowerUpUsed", RpcTarget.Others, (int)type, powerUpInventory.Count);
        }
    }

    /// <summary>
    /// Use a powerup at a specific index in the queue
    /// </summary>
    public void UsePowerUpAtIndex(int index)
    {
        if (powerUpInventory.Count == 0)
        {
            Debug.Log("No powerups available!");
            return;
        }

        if (index < 0 || index >= powerUpInventory.Count)
        {
            Debug.Log($"Invalid index {index}! Only {powerUpInventory.Count} powerups available.");
            return;
        }

        // Allow multiple power-ups to be active simultaneously
        // Removed isPowerUpActive check to allow rapid fire

        // Convert queue to list to access by index
        List<PowerUpType> powerUpsList = new List<PowerUpType>(powerUpInventory);
        PowerUpType type = powerUpsList[index];
        
        // For TripleMissile, check if one is already active
        if (type == PowerUpType.TripleMissile)
        {
            // Check if triple missile is already being used
            if (tripleMissilePowerUp != null && tripleMissilePowerUp.IsActive())
            {
                // Triple Missile already active - fire next missile instead of activating new one
                Debug.Log("Triple Missile active - firing next missile!");
                tripleMissilePowerUp.TryFireMissile();
                return;
            }
            
            // Keep it in queue until all missiles are used
            // Pass the index to ActivateTripleMissile so it knows which slot to remove from
            ActivateTripleMissile(index);
        }
        else
        {
            // Remove the used powerup immediately for instant powerups
            powerUpsList.RemoveAt(index);
            
            // Rebuild the queue
            powerUpInventory.Clear();
            foreach (var powerUp in powerUpsList)
            {
                powerUpInventory.Enqueue(powerUp);
            }
            
            // Activate the powerup
            ActivatePowerUp(type);
        }

        Debug.Log($"Used {type} powerup at slot {index + 1}! Remaining: {powerUpInventory.Count}");

        // Only trigger UI event for non-TripleMissile (TripleMissile handles its own event when finished)
        if (type != PowerUpType.TripleMissile)
        {
            PowerUpUsedEvent?.Invoke(type, powerUpInventory.Count);
        }

        // Sync with network if multiplayer AND if this is our car
        if (PhotonNetwork.IsConnected && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_PowerUpUsed", RpcTarget.Others, (int)type, powerUpInventory.Count);
        }
    }

    /// <summary>
    /// Activate the specific powerup effect
    /// </summary>
    private void ActivatePowerUp(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Nitro:
                ActivateNitro();
                break;
            case PowerUpType.Shield:
                ActivateShield();
                break;
            case PowerUpType.Shockwave:
            case PowerUpType.Barge:
                ActivateShockwave(); // Barge and Shockwave use same system
                break;
            case PowerUpType.Missile:
                ActivateShuntRed(); // Fire homing missile
                break;
            case PowerUpType.Repair:
                // TODO: Implement repair
                Debug.Log("Repair not implemented yet");
                break;
            case PowerUpType.ShuntRed:
                ActivateShuntRed();
                break;
            case PowerUpType.TripleMissile:
                ActivateTripleMissile();
                break;
            case PowerUpType.Mine:
                ActivateMine();
                break;
            case PowerUpType.ThunderShock:
                ActivateThunderShock();
                break;
        }
    }

    /// <summary>
    /// Activate nitro boost
    /// </summary>
    private void ActivateNitro()
    {
        if (nitroBoost == null)
        {
            Debug.LogWarning("NitroBoost component not found!");
            return;
        }

        isPowerUpActive = true;
        nitroBoost.ActivateBoost(() => {
            isPowerUpActive = false;
        });
    }

    /// <summary>
    /// Activate shield
    /// </summary>
    private void ActivateShield()
    {
        if (shieldPowerUp == null)
        {
            Debug.LogWarning("ShieldPowerUp component not found!");
            return;
        }

        isPowerUpActive = true;
        shieldPowerUp.ActivateShield(() => {
            isPowerUpActive = false;
        });
    }

    /// <summary>
    /// Activate shockwave/barge
    /// </summary>
    private void ActivateShockwave()
    {
        if (shockwavePowerUp == null)
        {
            Debug.LogWarning("ShockwavePowerUp component not found!");
            return;
        }

        isPowerUpActive = true;
        shockwavePowerUp.ActivateShockwave(() => {
            isPowerUpActive = false;
        });
    }

    /// <summary>
    /// Activate Shunt Red homing missile
    /// </summary>
    private void ActivateShuntRed()
    {
        if (shuntRedPowerUp == null)
        {
            Debug.LogWarning("ShuntRedPowerUp component not found!");
            return;
        }

        isPowerUpActive = true;
        shuntRedPowerUp.ActivateShuntRed(() => {
            isPowerUpActive = false;
        });
    }

    /// <summary>
    /// Activate Triple Missile (3 shots) - from first slot (using UsePowerUp)
    /// </summary>
    private void ActivateTripleMissile()
    {
        ActivateTripleMissile(0); // First slot by default
    }

    /// <summary>
    /// Activate Triple Missile (3 shots) - from specific slot index
    /// </summary>
    private void ActivateTripleMissile(int slotIndex)
    {
        if (tripleMissilePowerUp == null)
        {
            Debug.LogWarning("TripleMissilePowerUp component not found!");
            return;
        }

        // Check if a triple missile is already active - must finish it first!
        if (tripleMissilePowerUp.IsActive())
        {
            Debug.Log("⚠️ Triple Missile already active! Complete all 3 missiles first before using another.");
            return;
        }

        isPowerUpActive = true;
        activeTripleMissileSlot = slotIndex; // Track which slot is active
        
        // Subscribe to missile fired event
        tripleMissilePowerUp.MissileFiredEvent += OnTripleMissileFired;
        
        tripleMissilePowerUp.ActivateTripleMissile(() => {
            isPowerUpActive = false;
            
            // Remove TripleMissile from inventory after all missiles are used
            // IMPORTANT: Find the FIRST occurrence of TripleMissile in current inventory
            // (inventory may have shifted if other powerups were used in between)
            List<PowerUpType> powerUpsList = new List<PowerUpType>(powerUpInventory);
            
            // Find first TripleMissile in current inventory
            int currentTripleMissileIndex = powerUpsList.FindIndex(p => p == PowerUpType.TripleMissile);
            
            if (currentTripleMissileIndex >= 0)
            {
                // Update the tracked slot to current position
                activeTripleMissileSlot = currentTripleMissileIndex;
                
                powerUpsList.RemoveAt(currentTripleMissileIndex);
                
                // Rebuild the queue
                powerUpInventory.Clear();
                foreach (var powerUp in powerUpsList)
                {
                    powerUpInventory.Enqueue(powerUp);
                }
                
                // Trigger event for UI update
                PowerUpUsedEvent?.Invoke(PowerUpType.TripleMissile, powerUpInventory.Count);
                Debug.Log($"Triple Missile completed! Removed from inventory. Remaining: {powerUpInventory.Count}");
                
                // Unsubscribe from event and reset tracking
                tripleMissilePowerUp.MissileFiredEvent -= OnTripleMissileFired;
                activeTripleMissileSlot = -1;
            }
            else
            {
                Debug.LogWarning($"Triple Missile not found in inventory after completion!");
                // Still clean up
                tripleMissilePowerUp.MissileFiredEvent -= OnTripleMissileFired;
                activeTripleMissileSlot = -1;
            }
        });
    }

    /// <summary>
    /// Handle when a missile is fired from Triple Missile
    /// </summary>
    private void OnTripleMissileFired(int remainingMissiles)
    {
        // Find current position of Triple Missile in inventory (it may have shifted)
        List<PowerUpType> powerUpsList = new List<PowerUpType>(powerUpInventory);
        int currentIndex = powerUpsList.FindIndex(p => p == PowerUpType.TripleMissile);
        
        if (currentIndex >= 0)
        {
            // Update tracked slot to current position
            activeTripleMissileSlot = currentIndex;
            
            // Notify UI to update sprite for the current slot
            TripleMissileUpdateEvent?.Invoke(currentIndex, remainingMissiles);
            Debug.Log($"Triple Missile in slot {currentIndex + 1} fired! Remaining: {remainingMissiles}");
        }
        else
        {
            Debug.LogWarning("Triple Missile not found in inventory when missile fired!");
        }
    }
    
    /// <summary>
    /// Activate Mine (drop behind car)
    /// </summary>
    private void ActivateMine()
    {
        if (minePowerUp == null)
        {
            Debug.LogWarning("MinePowerUp component not found!");
            return;
        }

        isPowerUpActive = true;
        minePowerUp.ActivateMine(() => {
            isPowerUpActive = false;
        });
    }

    /// <summary>
    /// Activate Thunder Shock (place thunder zones ahead)
    /// </summary>
    private void ActivateThunderShock()
    {
        if (thunderShockPowerUp == null)
        {
            Debug.LogWarning("ThunderShockPowerUp component not found!");
            return;
        }

        isPowerUpActive = true;
        thunderShockPowerUp.ActivateThunderShock(() => {
            isPowerUpActive = false;
        });
    }

    // Public getters
    public int GetPowerUpCount()
    {
        return powerUpInventory.Count;
    }

    public int GetMaxPowerUps()
    {
        return maxPowerUps;
    }

    public bool IsPowerUpActive()
    {
        return isPowerUpActive;
    }

    /// <summary>
    /// Get a copy of the current power-up inventory as an array
    /// </summary>
    public PowerUpType[] GetPowerUpInventory()
    {
        return powerUpInventory.ToArray();
    }

    #region Photon RPC

    [PunRPC]
    private void RPC_PowerUpCollected(int typeInt, int count)
    {
        PowerUpType type = (PowerUpType)typeInt;
        
        // Only add to inventory on remote clients, not on the sender
        // Local player already added via CollectPowerUp()
        if (photonView != null && !photonView.IsMine)
        {
            // Add to inventory on remote client
            powerUpInventory.Enqueue(type);
            
            // Trigger event for UI update with the ACTUAL local inventory count
            PowerUpCollectedEvent?.Invoke(type, powerUpInventory.Count);
            
            Debug.Log($"[RPC] Other player collected {type} powerup! Their total: {count}, Our display count: {powerUpInventory.Count}");
        }
    }

    [PunRPC]
    private void RPC_PowerUpUsed(int typeInt, int count)
    {
        PowerUpType type = (PowerUpType)typeInt;
        
        // Only modify inventory on remote clients, not on the sender
        if (photonView != null && !photonView.IsMine)
        {
            // Remove from inventory on remote client
            if (powerUpInventory.Count > 0)
            {
                // Try to remove the matching power-up type
                List<PowerUpType> tempList = new List<PowerUpType>(powerUpInventory);
                if (tempList.Contains(type))
                {
                    tempList.Remove(type);
                    powerUpInventory.Clear();
                    foreach (var powerUp in tempList)
                    {
                        powerUpInventory.Enqueue(powerUp);
                    }
                }
                else if (powerUpInventory.Count > 0)
                {
                    // If specific type not found, just remove first one
                    powerUpInventory.Dequeue();
                }
            }
            
            // Trigger event for UI update on remote client
            PowerUpUsedEvent?.Invoke(type, count);
            
            Debug.Log($"[RPC] Other player used {type} powerup! Their remaining: {count}");
        }
    }

    [PunRPC]
    private void RPC_PowerUpCollectedAtPosition(Vector3 powerUpPosition)
    {
        // Find power-up at this position and collect it on all clients
        PowerUpPickup[] allPowerUps = FindObjectsOfType<PowerUpPickup>();
        
        foreach (PowerUpPickup powerUp in allPowerUps)
        {
            // Check if this is the power-up at the specified position (with small tolerance)
            if (Vector3.Distance(powerUp.transform.position, powerUpPosition) < 0.5f)
            {
                powerUp.CollectFromNetwork();
                Debug.Log($"🎁 [RPC] Power-up destroyed at position {powerUpPosition} on all clients!");
                break;
            }
        }
    }

    #endregion
}
