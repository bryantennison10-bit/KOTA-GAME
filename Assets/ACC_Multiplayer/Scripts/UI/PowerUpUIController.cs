using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>
/// Controls the UI that displays and allows activation of power-ups behind the car
/// </summary>
public class PowerUpUIController : MonoBehaviour
{
    [Header("System Reference")]
    [SerializeField] private PowerUpSystem powerUpSystem; // Assign the car's own PowerUpSystem (or leave empty for auto-detect)
    
    [Header("UI References")]
    [SerializeField] private GameObject powerUpSlotsParent;
    [SerializeField] private Button[] powerUpButtons; // Array of 3 buttons (for max 3 power-ups)
    [SerializeField] private Image[] powerUpIcons; // Icons to show which power-up
    
    [Header("Power-Up Sprites")]
    [SerializeField] private Sprite nitroSprite;
    [SerializeField] private Sprite shieldSprite;
    [SerializeField] private Sprite missileSprite;
    [SerializeField] private Sprite shockwaveSprite;
    [SerializeField] private Sprite bargeSprite;
    [SerializeField] private Sprite repairSprite;
    [SerializeField] private Sprite shuntRedSprite;
    [SerializeField] private Sprite mineSprite;
    [SerializeField] private Sprite thunderShockSprite;
    [SerializeField] private Sprite tripleMissile3Sprite; // 3 missiles remaining
    [SerializeField] private Sprite tripleMissile2Sprite; // 2 missiles remaining
    [SerializeField] private Sprite tripleMissile1Sprite; // 1 missile remaining
    [SerializeField] private Sprite emptySlotSprite;

    [Header("Visual Settings")]
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = new Color(1, 1, 1, 0.3f);
    [SerializeField] private float buttonScaleOnPress = 0.9f;
    [SerializeField] private bool allowSelectAnySlot = false; // If true, can click any slot. If false, only first slot works
    [SerializeField] private bool enableButtonClicks = true; // Enable/disable button clicking functionality

    private Queue<PowerUpType> displayedPowerUps = new Queue<PowerUpType>();
    private Dictionary<int, int> tripleMissileRemainingCount = new Dictionary<int, int>(); // Track remaining missiles per slot

    private void Start()
    {
        // Setup button listeners for mobile
        if (powerUpButtons != null)
        {
            for (int i = 0; i < powerUpButtons.Length; i++)
            {
                int index = i; // Capture index for closure
                if (powerUpButtons[i] != null)
                {
                    powerUpButtons[i].onClick.AddListener(() => OnPowerUpButtonClicked(index));
                }
            }
        }
        
        // If powerUpSystem not assigned, try to find it on this car (for car-based UI)
        if (powerUpSystem == null)
        {
            // Try to find PowerUpSystem on parent car (if this UI is child of car)
            powerUpSystem = GetComponentInParent<PowerUpSystem>();
            
            if (powerUpSystem != null)
            {
                Debug.Log($"PowerUpUIController: Auto-found PowerUpSystem on car: {powerUpSystem.gameObject.name}");
            }
            else
            {
                // Fallback: Find player car from GameController (for global UI)
                FindPowerUpSystem();
            }
        }
        
        if (powerUpSystem != null)
        {
            SubscribeToPowerUpEvents();
            UpdateUI();
        }
    }

    private void FindPowerUpSystem()
    {
        // Wait for player car to be spawned
        StartCoroutine(FindPlayerCar());
    }

    private System.Collections.IEnumerator FindPlayerCar()
    {
        // Wait for GameController to be available
        while (GameController.Instance == null)
        {
            yield return null;
        }

        // Wait for player car to be spawned
        while (GameController.PlayerCar == null)
        {
            yield return null;
        }

        // Use player car's system (for global UI)
        powerUpSystem = GameController.PlayerCar.GetComponent<PowerUpSystem>();
        
        if (powerUpSystem != null)
        {
            Debug.Log($"PowerUpUIController: Connected to player car's PowerUpSystem: {GameController.PlayerCar.name}");
            SubscribeToPowerUpEvents();
        }
        else
        {
            Debug.LogError("PowerUpSystem not found on player car!");
        }
        
        UpdateUI();
    }

    private void SubscribeToPowerUpEvents()
    {
        if (powerUpSystem != null)
        {
            // Subscribe to power-up events
            powerUpSystem.PowerUpCollectedEvent += OnPowerUpCollected;
            powerUpSystem.PowerUpUsedEvent += OnPowerUpUsed;
            powerUpSystem.TripleMissileUpdateEvent += OnTripleMissileUpdate;
        }
        else
        {
            Debug.LogError("PowerUpSystem not found on player car!");
        }
        
        UpdateUI();
    }

    private void OnPowerUpCollected(PowerUpType type, int count)
    {
        // Sync from PowerUpSystem to keep in sync
        SyncFromPowerUpSystem();
        UpdateUI();
    }

    private void OnPowerUpUsed(PowerUpType type, int remainingCount)
    {
        // Sync from PowerUpSystem to keep in sync
        SyncFromPowerUpSystem();
        UpdateUI();
    }
    
    private void OnTripleMissileUpdate(int slotIndex, int remainingMissiles)
    {
        // Update the remaining missile count for this slot
        tripleMissileRemainingCount[slotIndex] = remainingMissiles;
        UpdateUI();
    }

    /// <summary>
    /// Sync the displayed power-ups from the actual PowerUpSystem inventory
    /// </summary>
    private void SyncFromPowerUpSystem()
    {
        if (powerUpSystem == null) return;

        // Get the current inventory from PowerUpSystem
        PowerUpType[] currentInventory = powerUpSystem.GetPowerUpInventory();
        
        // Rebuild our display queue
        displayedPowerUps.Clear();
        
        // Reset triple missile tracking for slots that no longer exist
        List<int> slotsToRemove = new List<int>();
        foreach (var slot in tripleMissileRemainingCount.Keys)
        {
            if (slot >= currentInventory.Length)
            {
                slotsToRemove.Add(slot);
            }
        }
        foreach (var slot in slotsToRemove)
        {
            tripleMissileRemainingCount.Remove(slot);
        }
        
        // Initialize triple missile counts (3 missiles by default)
        for (int i = 0; i < currentInventory.Length; i++)
        {
            displayedPowerUps.Enqueue(currentInventory[i]);
            
            // If it's a new triple missile slot, initialize with 3
            if (currentInventory[i] == PowerUpType.TripleMissile && !tripleMissileRemainingCount.ContainsKey(i))
            {
                tripleMissileRemainingCount[i] = 3;
            }
        }
    }

    private void OnPowerUpButtonClicked(int slotIndex)
    {
        if (!enableButtonClicks || powerUpSystem == null) return;

        // Convert queue to list to check if slot has a power-up
        PowerUpType[] powerUpsArray = displayedPowerUps.ToArray();
        
        if (slotIndex >= powerUpsArray.Length) return; // No power-up in this slot

        if (allowSelectAnySlot)
        {
            // Allow clicking any slot - use that specific power at that index
            powerUpSystem.UsePowerUpAtIndex(slotIndex);
        }
        else
        {
            // Only first slot is clickable (next power-up to use)
            if (slotIndex == 0)
            {
                powerUpSystem.UsePowerUp();
            }
        }
    }

    private void UpdateUI()
    {
        if (powerUpIcons == null || powerUpButtons == null) return;

        // Convert queue to array for display
        PowerUpType[] powerUpsArray = displayedPowerUps.ToArray();

        // Update each slot
        for (int i = 0; i < powerUpIcons.Length; i++)
        {
            if (powerUpIcons[i] == null) continue;

            if (i < powerUpsArray.Length)
            {
                // Show power-up icon (with special handling for triple missile)
                powerUpIcons[i].sprite = GetSpriteForPowerUp(powerUpsArray[i], i);
                powerUpIcons[i].color = activeColor;
                
                // Enable button based on settings
                if (powerUpButtons[i] != null)
                {
                    if (enableButtonClicks)
                    {
                        if (allowSelectAnySlot)
                        {
                            // All slots with power-ups are clickable
                            powerUpButtons[i].interactable = true;
                        }
                        else
                        {
                            // Only first slot is clickable
                            powerUpButtons[i].interactable = (i == 0);
                        }
                    }
                    else
                    {
                        // Buttons disabled - display only
                        powerUpButtons[i].interactable = false;
                    }
                }
            }
            else
            {
                // Show empty slot
                powerUpIcons[i].sprite = emptySlotSprite;
                powerUpIcons[i].color = inactiveColor;
                
                if (powerUpButtons[i] != null)
                {
                    powerUpButtons[i].interactable = false;
                }
            }
        }
    }

    private Sprite GetSpriteForPowerUp(PowerUpType type, int slotIndex = -1)
    {
        switch (type)
        {
            case PowerUpType.Nitro: return nitroSprite;
            case PowerUpType.Shield: return shieldSprite;
            case PowerUpType.Missile: return missileSprite;
            case PowerUpType.Shockwave: return shockwaveSprite;
            case PowerUpType.Barge: return bargeSprite;
            case PowerUpType.Repair: return repairSprite;
            case PowerUpType.ShuntRed: return shuntRedSprite;
            case PowerUpType.TripleMissile:
                // Return different sprite based on remaining missiles
                if (slotIndex >= 0 && tripleMissileRemainingCount.ContainsKey(slotIndex))
                {
                    int remaining = tripleMissileRemainingCount[slotIndex];
                    if (remaining == 3) return tripleMissile3Sprite != null ? tripleMissile3Sprite : missileSprite;
                    if (remaining == 2) return tripleMissile2Sprite != null ? tripleMissile2Sprite : missileSprite;
                    if (remaining == 1) return tripleMissile1Sprite != null ? tripleMissile1Sprite : missileSprite;
                }
                return tripleMissile3Sprite != null ? tripleMissile3Sprite : missileSprite; // Default to 3
            case PowerUpType.Mine: return mineSprite;
            case PowerUpType.ThunderShock: return thunderShockSprite;
            default: return emptySlotSprite;
        }
    }

    private void OnDestroy()
    {
        if (powerUpSystem != null)
        {
            powerUpSystem.PowerUpCollectedEvent -= OnPowerUpCollected;
            powerUpSystem.PowerUpUsedEvent -= OnPowerUpUsed;
            powerUpSystem.TripleMissileUpdateEvent -= OnTripleMissileUpdate;
        }
    }

    // Public method to manually trigger power-up usage (can be called from other scripts)
    public void UseFirstPowerUp()
    {
        if (powerUpSystem != null)
        {
            powerUpSystem.UsePowerUp();
        }
    }

    // Get current power-up count for external reference
    public int GetPowerUpCount()
    {
        return displayedPowerUps.Count;
    }
}
