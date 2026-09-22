using UnityEngine;
using System.Collections;
using Photon.Pun;

/// <summary>
/// Shield powerup - creates protective barrier around car that absorbs damage/collisions
/// </summary>
[RequireComponent(typeof(CarController))]
public class ShieldPowerUp : MonoBehaviourPunCallbacks
{
    [Header("Shield Settings")]
    [SerializeField] private float shieldDuration = 5f;
    [SerializeField] private int shieldHealth = 3; // Number of hits shield can absorb
    [SerializeField] private float collisionDamageReduction = 0.8f; // 80% damage reduction
    
    [Header("Damage Settings")]
    [SerializeField] private int tripleMissileDamage = 1; // Triple missile does 1 damage (2 hits to break 3-health shield)
    [SerializeField] private int homingMissileDamage = 3; // Homing missile destroys shield instantly
    [SerializeField] private int mineDamage = 3; // Mine destroys shield instantly
    [SerializeField] private int thunderDamage = 3; // Thunder destroys shield instantly
    [SerializeField] private int shieldBargeDamage = 3; // Shield Barge destroys shield instantly
    
    [Header("Visual Effects")]
    [SerializeField] private GameObject shieldVisualPrefab; // Shield sphere/bubble
    [SerializeField] private ParticleSystem shieldActivateParticles;
    [SerializeField] private ParticleSystem shieldHitParticles;
    [SerializeField] private ParticleSystem shieldBreakParticles;
    
    [Header("Shield Visual Settings")]
    [SerializeField] private Color shieldColor = new Color(0.3f, 0.6f, 1f, 0.4f); // Blue transparent
    [SerializeField] private float shieldRadius = 2.5f;
    [SerializeField] private Vector3 shieldPositionOffset = Vector3.zero; // Offset shield position (use negative Y to lower)
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float pulseAmplitude = 0.1f;
    
    [Header("Audio")]
    [SerializeField] private AudioClip shieldActivateSound;
    [SerializeField] private AudioClip shieldHitSound;
    [SerializeField] private AudioClip shieldBreakSound;
    [SerializeField] private AudioSource audioSource;
    
    private CarController carController;
    private bool isShieldActive = false;
    private int currentShieldHealth;
    private GameObject spawnedShieldVisual;
    private Material shieldMaterial;
    private float shieldTimer;
    
    private System.Action onShieldComplete;

    private void Awake()
    {
        carController = GetComponent<CarController>();
        
        // Setup audio source
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0.7f;
            audioSource.maxDistance = 50f;
        }
    }

    /// <summary>
    /// Activate the shield
    /// </summary>
    public void ActivateShield(System.Action callback = null)
    {
        if (isShieldActive)
        {
            Debug.Log("Shield already active!");
            // Still call the callback to reset PowerUpSystem state
            callback?.Invoke();
            return;
        }

        onShieldComplete = callback;
        StartCoroutine(ShieldCoroutine());

        // Sync visual effects across network for other players
        if (PhotonNetwork.IsConnected && photonView != null)
        {
            photonView.RPC("RPC_StartShieldEffects", RpcTarget.Others);
        }
    }

    private IEnumerator ShieldCoroutine()
    {
        isShieldActive = true;
        currentShieldHealth = shieldHealth;
        shieldTimer = shieldDuration;

        Debug.Log("Shield Activated!");

        // Start visual effects
        StartShieldEffects();

        // Play activation sound
        PlaySound(shieldActivateSound);

        // NOTE: Shield no longer subscribes to collision events
        // Shield only takes damage from powerup hits, not from collisions

        // Shield active duration with health check
        while (shieldTimer > 0 && currentShieldHealth > 0)
        {
            shieldTimer -= Time.deltaTime;
            
            // Pulse effect
            if (spawnedShieldVisual != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
                spawnedShieldVisual.transform.localScale = Vector3.one * shieldRadius * pulse;
                
                // Flash faster when shield is low
                if (currentShieldHealth == 1)
                {
                    float alpha = Mathf.PingPong(Time.time * 5f, 0.4f);
                    if (shieldMaterial != null)
                    {
                        Color c = shieldColor;
                        c.a = alpha;
                        shieldMaterial.color = c;
                    }
                }
            }
            
            yield return null;
        }
        
        Debug.Log($"🛑 Shield coroutine ended - Health: {currentShieldHealth}, Timer: {shieldTimer}");

        // NOTE: No need to unsubscribe - we never subscribed to collision events

        // End visual effects
        EndShieldEffects();

        // Play break or end sound
        if (currentShieldHealth <= 0)
        {
            PlaySound(shieldBreakSound);
            if (shieldBreakParticles != null)
            {
                shieldBreakParticles.Play();
            }
        }

        isShieldActive = false;
        Debug.Log("Shield Deactivated!");

        // Sync effect end across network for other players
        if (PhotonNetwork.IsConnected && photonView != null)
        {
            photonView.RPC("RPC_EndShieldEffects", RpcTarget.Others);
        }

        // Notify completion
        onShieldComplete?.Invoke();
    }

    /// <summary>
    /// Take damage to the shield (called locally and via RPC)
    /// Only called from powerup hits (missiles, mines, thunder, shockwave, etc.)
    /// </summary>
    public void TakeDamage(Vector3 hitPoint, int damageAmount = 1)
    {
        if (!isShieldActive) return;

        currentShieldHealth -= damageAmount;
        Debug.Log($"Shield hit! Damage: {damageAmount}, Health remaining: {currentShieldHealth}");

        // Play hit effect
        if (shieldHitParticles != null)
        {
            shieldHitParticles.transform.position = hitPoint;
            shieldHitParticles.Play();
        }

        PlaySound(shieldHitSound);

        // Flash shield on hit
        if (spawnedShieldVisual != null && shieldMaterial != null)
        {
            StartCoroutine(FlashShield());
        }

        // If shield broke, end it immediately
        if (currentShieldHealth <= 0)
        {
            shieldTimer = 0;
        }

        // Sync shield hit across network
        if (PhotonNetwork.IsConnected && photonView != null)
        {
            photonView.RPC("RPC_ShieldHit", RpcTarget.Others, hitPoint, currentShieldHealth);
        }
    }

    /// <summary>
    /// Instantly destroy shield (for missiles)
    /// </summary>
    public void DestroyShield(Vector3 hitPoint, bool syncNetwork = true)
    {
        if (!isShieldActive)
        {
            Debug.Log("DestroyShield called but shield not active - forcing destruction anyway for RPC sync");
            // Don't return - still show effects even if shield appears inactive
            // This can happen due to network timing
        }

        Debug.Log($"💥 Shield instantly destroyed by missile!");

        // Play hit effect
        if (shieldHitParticles != null)
        {
            shieldHitParticles.transform.position = hitPoint;
            shieldHitParticles.Play();
        }

        PlaySound(shieldHitSound);
        PlaySound(shieldBreakSound);

        // Flash shield on hit
        if (spawnedShieldVisual != null && shieldMaterial != null)
        {
            StartCoroutine(FlashShield());
        }

        // Play break particles
        if (shieldBreakParticles != null)
        {
            shieldBreakParticles.Play();
        }

        // Instantly destroy shield - set both to 0 to break the while loop
        currentShieldHealth = 0;
        shieldTimer = 0f;
        
        Debug.Log($"✅ Shield destroyed! Health: {currentShieldHealth}, Timer: {shieldTimer}");

        // Only sync if requested (avoid duplicate RPCs when called from RPC)
        if (syncNetwork && PhotonNetwork.IsConnected && photonView != null)
        {
            photonView.RPC("RPC_ShieldHit", RpcTarget.Others, hitPoint, 0);
        }
    }

    /// <summary>
    /// Flash shield white on impact
    /// </summary>
    private IEnumerator FlashShield()
    {
        if (shieldMaterial == null) yield break;

        Color originalColor = shieldMaterial.color;
        shieldMaterial.color = Color.white;
        yield return new WaitForSeconds(0.1f);
        shieldMaterial.color = originalColor;
    }

    /// <summary>
    /// Start shield visual effects
    /// </summary>
    private void StartShieldEffects()
    {
        // Create shield visual
        if (shieldVisualPrefab != null)
        {
            spawnedShieldVisual = Instantiate(shieldVisualPrefab, transform.position, Quaternion.identity, transform);
            spawnedShieldVisual.transform.localPosition = shieldPositionOffset;
            spawnedShieldVisual.transform.localScale = Vector3.one * shieldRadius;
            
            // Scale down all child objects proportionally
            foreach (Transform child in spawnedShieldVisual.transform)
            {
                child.localScale = child.localScale * shieldRadius;
            }
            
            // Get and configure material
            Renderer renderer = spawnedShieldVisual.GetComponent<Renderer>();
            if (renderer != null)
            {
                shieldMaterial = renderer.material;
                shieldMaterial.color = shieldColor;
            }
        }
        else
        {
            // Create default sphere shield if no prefab assigned
            CreateDefaultShield();
        }

        // Play activation particles
        if (shieldActivateParticles != null)
        {
            shieldActivateParticles.Play();
        }
    }

    /// <summary>
    /// Create default shield sphere if no prefab is assigned
    /// </summary>
    private void CreateDefaultShield()
    {
        spawnedShieldVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        spawnedShieldVisual.name = "Shield";
        spawnedShieldVisual.transform.SetParent(transform);
        spawnedShieldVisual.transform.localPosition = shieldPositionOffset;
        spawnedShieldVisual.transform.localScale = Vector3.one * shieldRadius;
        
        // Remove collider (we don't want shield to collide)
        Destroy(spawnedShieldVisual.GetComponent<Collider>());
        
        // Setup material
        Renderer renderer = spawnedShieldVisual.GetComponent<Renderer>();
        shieldMaterial = new Material(Shader.Find("Standard"));
        shieldMaterial.SetFloat("_Mode", 3); // Transparent
        shieldMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        shieldMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        shieldMaterial.SetInt("_ZWrite", 0);
        shieldMaterial.DisableKeyword("_ALPHATEST_ON");
        shieldMaterial.EnableKeyword("_ALPHABLEND_ON");
        shieldMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        shieldMaterial.renderQueue = 3000;
        shieldMaterial.color = shieldColor;
        shieldMaterial.SetFloat("_Metallic", 0.5f);
        shieldMaterial.SetFloat("_Glossiness", 0.8f);
        renderer.material = shieldMaterial;
    }

    /// <summary>
    /// End shield visual effects
    /// </summary>
    private void EndShieldEffects()
    {
        if (spawnedShieldVisual != null)
        {
            Destroy(spawnedShieldVisual, 0.5f); // Delay to show break animation
        }
    }

    /// <summary>
    /// Play audio clip
    /// </summary>
    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    public bool IsShieldActive()
    {
        return isShieldActive;
    }

    public float GetShieldDuration()
    {
        return shieldDuration;
    }

    public int GetCurrentShieldHealth()
    {
        return currentShieldHealth;
    }
    
    // Get damage amounts for different powerups
    public int GetTripleMissileDamage() => tripleMissileDamage;
    public int GetHomingMissileDamage() => homingMissileDamage;
    public int GetMineDamage() => mineDamage;
    public int GetThunderDamage() => thunderDamage;
    public int GetShieldBargeDamage() => shieldBargeDamage;

    /// <summary>
    /// RPC to start shield effects on other players' screens
    /// </summary>
    [PunRPC]
    void RPC_StartShieldEffects()
    {
        StartShieldEffectsVisual();
        Invoke(nameof(RPC_EndShieldEffects), shieldDuration);
    }

    /// <summary>
    /// RPC to end shield effects on other players' screens
    /// </summary>
    [PunRPC]
    void RPC_EndShieldEffects()
    {
        EndShieldEffectsVisual();
    }

    /// <summary>
    /// RPC to sync shield hit across network
    /// </summary>
    [PunRPC]
    void RPC_ShieldHit(Vector3 hitPoint, int remainingHealth)
    {
        if (!isShieldActive) return;

        // Update health
        currentShieldHealth = remainingHealth;

        // Play hit effect
        if (shieldHitParticles != null)
        {
            shieldHitParticles.transform.position = hitPoint;
            shieldHitParticles.Play();
        }

        PlaySound(shieldHitSound);

        // Flash shield on hit
        if (spawnedShieldVisual != null && shieldMaterial != null)
        {
            StartCoroutine(FlashShield());
        }

        // If shield broke, end it
        if (currentShieldHealth <= 0)
        {
            shieldTimer = 0;
        }
    }

    /// <summary>
    /// Start visual effects only (no gameplay changes)
    /// </summary>
    void StartShieldEffectsVisual()
    {
        StartShieldEffects();
        PlaySound(shieldActivateSound);
    }

    /// <summary>
    /// End visual effects only (no gameplay changes)
    /// </summary>
    void EndShieldEffectsVisual()
    {
        EndShieldEffects();
    }

    private void OnDestroy()
    {
        // No cleanup needed - we don't subscribe to collision events anymore
    }
}
