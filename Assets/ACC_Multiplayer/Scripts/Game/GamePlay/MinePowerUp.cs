using UnityEngine;
using System.Collections;
using Photon.Pun;

/// <summary>
/// Mine powerup - Drops a mine behind the car that causes other cars to slip/spin out
/// </summary>
[RequireComponent(typeof(CarController))]
public class MinePowerUp : MonoBehaviourPunCallbacks
{
    [Header("Mine Settings")]
    [SerializeField] private GameObject minePrefab; // Assign custom mine visual
    [SerializeField] private float mineDropDistance = 8f; // Distance behind car to drop mine
    [SerializeField] private float mineLifetime = 120f; // How long mine stays active
    [SerializeField] private float mineDetectionRadius = 3f; // Trigger radius
    [SerializeField] private LayerMask carLayerMask;

    [Header("Explosion Effect Settings")]
    [SerializeField] private GameObject explosionEffectPrefab; // Explosion visual effect
    // Mine explosion forces - powerful upward lift from impact point
    [SerializeField] private float explosionUpwardForce = 8000f; // Strong upward lift
    [SerializeField] private float explosionOutwardForce = 3000f; // Push away from mine

    [Header("Visual Effects")]
    [SerializeField] private Color mineColor = new Color(1f, 0.3f, 0f, 1f); // Orange
    [SerializeField] private ParticleSystem explosionParticles;

    [Header("Audio")]
    [SerializeField] private AudioClip dropSound;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private AudioSource audioSource;

    private CarController carController;
    private bool isActive = false;
    private System.Action onComplete;

    private void Awake()
    {
        carController = GetComponent<CarController>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0.8f;
            audioSource.maxDistance = 100f;
        }

        if (carLayerMask == 0)
        {
            carLayerMask = LayerMask.GetMask("Default", "Car");
        }
    }

    public void ActivateMine(System.Action callback = null)
    {
        if (isActive)
        {
            callback?.Invoke();
            return;
        }

        onComplete = callback;
        StartCoroutine(DropMine());
    }

    private IEnumerator DropMine()
    {
        isActive = true;

        // Calculate drop position behind car
        Vector3 dropPos = transform.position - transform.forward * mineDropDistance + Vector3.up * 0.5f;

        Debug.Log($"Mine: Dropping at position {dropPos}");

        // Create mine
        GameObject mineObj = CreateMine(dropPos);

        // Play drop sound
        PlaySound(dropSound);

        // Sync with network if multiplayer
        if (PhotonNetwork.IsConnected && photonView != null)
        {
            photonView.RPC("RPC_DropMineEffect", RpcTarget.Others, dropPos);
        }

        yield return new WaitForSeconds(0.2f);

        isActive = false;
        onComplete?.Invoke();
    }

    private GameObject CreateMine(Vector3 position)
    {
        GameObject mine;

        // Use assigned prefab if available, otherwise create default mine
        if (minePrefab != null)
        {
            mine = Instantiate(minePrefab, position, Quaternion.identity);
            mine.name = "Mine";
        }
        else
        {
            // Create default mine (cylinder/disc shape)
            mine = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mine.name = "Mine";
            mine.transform.position = position;
            mine.transform.localScale = new Vector3(2f, 0.3f, 2f); // Flat disc

            // Visual setup
            Renderer renderer = mine.GetComponent<Renderer>();
            Material mat = new Material(Shader.Find("Standard"));
            mat.color = mineColor;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", mineColor * 2f);
            mat.SetFloat("_Metallic", 0.8f);
            renderer.material = mat;

            // Remove default collider
            Destroy(mine.GetComponent<Collider>());
        }

        // Add trigger collider
        SphereCollider triggerCollider = mine.AddComponent<SphereCollider>();
        triggerCollider.radius = mineDetectionRadius;
        triggerCollider.isTrigger = true;

        Debug.Log($"💣 Mine created at {position} with trigger radius {mineDetectionRadius}");

        // Add Rigidbody (kinematic to stay in place)
        Rigidbody rb = mine.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = mine.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;

        // Add mine component
        MineObject mineComponent = mine.AddComponent<MineObject>();
        mineComponent.Initialize(mineLifetime, carController, explosionSound, explosionParticles, explosionEffectPrefab, explosionUpwardForce, explosionOutwardForce, this);

        return mine;
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    #region Photon RPC

    [PunRPC]
    private void RPC_DropMineEffect(Vector3 position)
    {
        // Create mine for other players (NOT visual-only - collision should work!)
        GameObject mineObj = CreateMine(position);
        
        // Don't set visual-only mode - let collision detection work on all clients
        // Collision handling will check which client should process it
        
        PlaySound(dropSound);
    }

    [PunRPC]
    public void RPC_ApplyMineImpact(int targetViewID, Vector3 minePosition, Vector3 explosionForce, Vector3 impactPoint)
    {
        PhotonView targetView = PhotonView.Find(targetViewID);
        if (targetView != null)
        {
            CarController targetCar = targetView.GetComponent<CarController>();
            if (targetCar != null && targetCar.RB != null)
            {
                // Check if car has active shield on remote client
                ShieldPowerUp shield = targetCar.GetComponent<ShieldPowerUp>();
                if (shield != null && shield.IsShieldActive())
                {
                    Debug.Log($"Mine RPC: Blocked by {targetCar.name}'s shield! No force applied.");
                    // Don't apply forces - shield is protecting
                    return;
                }
                
                // Apply mine explosion
                targetCar.RB.AddForceAtPosition(explosionForce, impactPoint, ForceMode.Impulse);
                
                // Camera shake only for the player who got hit
                PhotonView carPhotonView = targetCar.GetComponent<PhotonView>();
                if (carPhotonView != null && carPhotonView.IsMine)
                {
                    CameraShakeUtility.ShakeCamera(0.4f, 0.5f);
                }
                
                Debug.Log($"Mine RPC: Applied MINE EXPLOSION to {targetCar.name}");
            }
        }
        
        // Show explosion effect
        ShowExplosionAt(minePosition);
    }

    [PunRPC]
    public void RPC_DestroyMine(Vector3 minePosition)
    {
        // Find and destroy visual-only mine at this position on remote clients
        MineObject[] allMines = FindObjectsOfType<MineObject>();
        foreach (MineObject mine in allMines)
        {
            float distance = Vector3.Distance(mine.transform.position, minePosition);
            if (distance < 1f) // Within 1 meter
            {
                Debug.Log($"🗑️ RPC: Destroying visual mine at {minePosition}");
                Destroy(mine.gameObject);
                break;
            }
        }
        
        // Show explosion effect
        ShowExplosionAt(minePosition);
    }

    [PunRPC]
    public void RPC_DestroyMineNoExplosion(Vector3 minePosition)
    {
        // Find and destroy mine at this position WITHOUT explosion effects (shield blocked it)
        MineObject[] allMines = FindObjectsOfType<MineObject>();
        foreach (MineObject mine in allMines)
        {
            float distance = Vector3.Distance(mine.transform.position, minePosition);
            if (distance < 1f) // Within 1 meter
            {
                Debug.Log($"🗑️ RPC: Destroying mine blocked by shield at {minePosition} (no explosion)");
                Destroy(mine.gameObject);
                break;
            }
        }
        
        // No explosion effects - shield absorbed the mine
    }

    private void ShowExplosionAt(Vector3 position)
    {
        // Play explosion particles
        if (explosionParticles != null)
        {
            GameObject effect = Instantiate(explosionParticles.gameObject, position, Quaternion.identity);
            Destroy(effect, 3f);
        }

        // Play explosion sound
        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(explosionSound, position);
        }
    }

    #endregion
}

/// <summary>
/// Mine object component - handles collision and explosion
/// </summary>
public class MineObject : MonoBehaviour
{
    private float lifetime;
    private CarController ownerCar;
    private AudioClip explosionSound;
    private ParticleSystem explosionParticles;
    private GameObject explosionEffectPrefab;
    private float explosionUpwardForce;
    private float explosionOutwardForce;
    private MinePowerUp minePowerUp;
    private bool hasTriggered = false;
    private bool isVisualOnly = false;
    private float pulseTimer = 0f;
    private Material mineMaterial;

    public void Initialize(float maxLifetime, CarController owner, AudioClip explosion, ParticleSystem particles, GameObject explosionPrefab, float upwardForce, float outwardForce, MinePowerUp powerUp)
    {
        lifetime = maxLifetime;
        ownerCar = owner;
        explosionSound = explosion;
        explosionParticles = particles;
        explosionEffectPrefab = explosionPrefab;
        explosionUpwardForce = upwardForce;
        explosionOutwardForce = outwardForce;
        minePowerUp = powerUp;

        // Get material for pulsing effect
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null)
        {
            mineMaterial = renderer.material;
        }

        // Auto-destroy after lifetime
        Destroy(gameObject, lifetime);
    }

    public void SetVisualOnly(bool visualOnly)
    {
        isVisualOnly = visualOnly;
        if (visualOnly)
        {
            Debug.Log("Mine: Set to visual-only mode (remote client)");
        }
    }

    private void Update()
    {
        // Pulsing glow effect
        if (mineMaterial != null)
        {
            pulseTimer += Time.deltaTime * 3f;
            float emission = 2f + Mathf.Sin(pulseTimer) * 1.5f;
            Color emissionColor = mineMaterial.color * emission;
            mineMaterial.SetColor("_EmissionColor", emissionColor);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Debug.Log($"🔍 Mine collision detected with: {other.name}, Tag: {other.tag}, Layer: {LayerMask.LayerToName(other.gameObject.layer)}");
        
        if (hasTriggered)
        {
            Debug.Log("⏭️ Mine already triggered, skipping");
            return;
        }
        
        // Check if it's a car
        CarController car = other.GetComponent<CarController>();
        if (car == null)
        {
            car = other.GetComponentInParent<CarController>();
        }

        if (car != null)
        {
            Debug.Log($"✅ CarController found: {car.name}");
            
            // In multiplayer, only let the car owner trigger the mine (avoid duplicate triggers)
            PhotonView carPhotonView = car.GetComponent<PhotonView>();
            if (PhotonNetwork.IsConnected && carPhotonView != null)
            {
                // Only process on the car owner's client
                if (!carPhotonView.IsMine)
                {
                    Debug.Log($"🚫 Mine collision ignored - not car owner (car: {car.name}, IsMine: {carPhotonView.IsMine})");
                    return; // Not our car, ignore
                }
                Debug.Log($"✅ Car is owned by this client, proceeding with trigger");
            }
            else
            {
                Debug.Log($"✅ No PhotonView or offline mode, proceeding with trigger");
            }
            
            Debug.Log($"🚀 Calling TriggerMine for {car.name}!");
            TriggerMine(car);
        }
        else
        {
            Debug.Log($"❌ No CarController found on {other.name} or its parents");
        }
    }

    private void TriggerMine(CarController car)
    {
        hasTriggered = true;

        Vector3 explosionPos = transform.position;

        Debug.Log($"💥💥💥 Mine TRIGGERED by {car.name}!");

        // Check if car has active shield
        ShieldPowerUp shield = car.GetComponent<ShieldPowerUp>();
        if (shield != null && shield.IsShieldActive())
        {
            Debug.Log($"🛡️ Mine blocked by {car.name}'s shield! Shield will be destroyed to protect car.");
            
            // Damage shield with mine damage amount (instant break)
            // Shield.TakeDamage() will handle shield flash effects automatically
            int mineDamage = shield.GetMineDamage();
            shield.TakeDamage(explosionPos, mineDamage);
            
            // ❌ DON'T show full mine explosion effects when shield blocks
            // Player should only see shield flash/break effects, not mine explosion
            // This ensures attacker doesn't see false impact on shielded car
            
            Debug.Log($"✅ Car {car.name} protected! Shield absorbed mine - no explosion effects.");
            
            // Destroy mine locally (no explosion)
            Destroy(gameObject);
            
            // Sync mine destruction with network if multiplayer (no explosion effects)
            if (PhotonNetwork.IsConnected && minePowerUp != null && minePowerUp.photonView != null)
            {
                // Send RPC to destroy mine on all clients without explosion effects
                minePowerUp.photonView.RPC("RPC_DestroyMineNoExplosion", RpcTarget.Others, explosionPos);
                Debug.Log($"📡 Mine destroyed by shield - sent RPC to destroy for all clients");
            }
            
            Debug.Log($"✅ Car {car.name} protected! Shield sacrificed, NO mine explosion or car impact forces applied.");
            
            // Don't apply impact forces to car - shield protected it!
            return;
        }

        // Calculate explosion forces from mine position to car
        Vector3 mineToCarDir = (car.transform.position - explosionPos).normalized;
        Vector3 explosionForce = (Vector3.up * explosionUpwardForce) + (mineToCarDir * explosionOutwardForce);
        Vector3 impactPoint = car.transform.position; // Apply at car center

        // Check if target is a remote car (not owned by this client)
        PhotonView carPhotonView = car.GetComponent<PhotonView>();
        bool isRemoteCar = PhotonNetwork.IsConnected && carPhotonView != null && !carPhotonView.IsMine;
        
        if (isRemoteCar)
        {
            // ✅ Remote car - ONLY send RPC, don't apply forces/effects locally
            Debug.Log($"🌐 Mine hit REMOTE car {car.name} - sending RPC only, no local explosion");
            
            if (minePowerUp != null && minePowerUp.photonView != null)
            {
                minePowerUp.photonView.RPC("RPC_ApplyMineImpact", RpcTarget.Others, carPhotonView.ViewID, explosionPos, explosionForce, impactPoint);
                minePowerUp.photonView.RPC("RPC_DestroyMine", RpcTarget.Others, explosionPos);
                Debug.Log($"📡 Sent RPC for remote car mine explosion");
            }
        }
        else
        {
            // ✅ Local/owned car - apply forces/effects locally AND sync with network
            Debug.Log($"🎯 Mine hit LOCAL car {car.name} - applying explosion locally");
            
            // Apply MINE EXPLOSION locally - powerful lift from impact point
            if (car.RB != null)
            {
                Debug.Log($"⚡ Applying MINE EXPLOSION LIFT to {car.name} RB");
                car.RB.AddForceAtPosition(explosionForce, impactPoint, ForceMode.Impulse);
                Debug.Log($"💥💥 Mine: Applied EXPLOSION to {car.name}: Force={explosionForce}, Point={impactPoint}");
            }
            else
            {
                Debug.LogError($"❌ Car {car.name} has NO RIGIDBODY!");
            }

            // Play explosion effects locally
            if (explosionParticles != null)
            {
                GameObject effect = Instantiate(explosionParticles.gameObject, explosionPos, Quaternion.identity);
                Destroy(effect, 3f);
            }

            if (explosionEffectPrefab != null)
            {
                GameObject explosionObj = Instantiate(explosionEffectPrefab, explosionPos, Quaternion.identity);
                Destroy(explosionObj, 5f);
            }

            if (explosionSound != null)
            {
                AudioSource.PlayClipAtPoint(explosionSound, explosionPos, 1f);
            }

            // Sync explosion with network if multiplayer
            if (PhotonNetwork.IsConnected && minePowerUp != null && carPhotonView != null)
            {
                if (minePowerUp.photonView != null)
                {
                    minePowerUp.photonView.RPC("RPC_ApplyMineImpact", RpcTarget.Others, carPhotonView.ViewID, explosionPos, explosionForce, impactPoint);
                    minePowerUp.photonView.RPC("RPC_DestroyMine", RpcTarget.Others, explosionPos);
                    Debug.Log($"📡 Sent RPC for MINE EXPLOSION to other clients");
                }
            }
        }

        // Destroy mine locally
        Debug.Log($"🗑️ Destroying mine locally");
        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 3f); // Detection radius
    }
}
