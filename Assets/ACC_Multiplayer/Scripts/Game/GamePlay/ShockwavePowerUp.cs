using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;

/// <summary>
/// Shockwave/Barge powerup - Emits a short-range blast that pushes nearby cars away
/// </summary>
[RequireComponent(typeof(CarController))]
public class ShockwavePowerUp : MonoBehaviourPunCallbacks
{
    [Header("Shockwave Settings")]
    [SerializeField] private float shockwaveRadius = 25f; // Detection range (increased from 15)
    [SerializeField] private float shockwaveForce = 50f; // Push force (using VelocityChange, so much smaller values)
    [SerializeField] private float upwardForce = 25f; // Strong lift to launch cars up and away (using VelocityChange)
    [SerializeField] private float stunDuration = 1f; // How long cars are affected
    [SerializeField] private LayerMask carLayerMask; // What layers to affect
    
    [Header("Visual Effects")]
    [SerializeField] private GameObject shockwaveRingPrefab; // Purple expanding ring
    [SerializeField] private ParticleSystem[] sideBlastParticles; // Left and right side effects
    [SerializeField] private ParticleSystem groundImpactParticles;
    [SerializeField] private Color shockwaveColor = new Color(0.6f, 0.2f, 0.8f, 1f); // Purple
    [SerializeField] private int numberOfRings = 2; // Multiple expanding rings for density
    [SerializeField] private float ringDelay = 0.15f; // Delay between each ring
    
    [Header("Animation Settings")]
    [SerializeField] private float expansionSpeed = 25f; // How fast ring expands (increased)
    [SerializeField] private float ringDuration = 0.7f; // How long ring lasts (increased)
    [SerializeField] private AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    [SerializeField] private float emissionIntensity = 2.5f; // Glow intensity multiplier
    
    [Header("Audio")]
    [SerializeField] private AudioClip shockwaveSound;
    [SerializeField] private AudioClip impactSound;
    [SerializeField] private AudioSource audioSource;
    
    [Header("Camera Shake")]
    [SerializeField] private bool enableCameraShake = true;
    [SerializeField] private float shakeIntensity = 0.5f; // Increased for more impact
    [SerializeField] private float shakeDuration = 0.4f; // Longer shake duration
    
    private CarController carController;
    private bool isActive = false;
    
    private System.Action onComplete;

    private void Awake()
    {
        carController = GetComponent<CarController>();
        
        // Setup audio source
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0.8f;
            audioSource.maxDistance = 100f;
        }
        
        // Auto-detect car layer if not set
        if (carLayerMask == 0)
        {
            carLayerMask = LayerMask.GetMask("Default", "Car");
            Debug.Log($"ShockwavePowerUp: Auto-detected car layer mask = {carLayerMask}");
        }
        else
        {
            Debug.Log($"ShockwavePowerUp: Using configured car layer mask = {carLayerMask}");
        }

        // Stop all particles on startup to prevent auto-play
        if (sideBlastParticles != null)
        {
            foreach (var particles in sideBlastParticles)
            {
                if (particles != null)
                {
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        if (groundImpactParticles != null)
        {
            groundImpactParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    /// <summary>
    /// Activate the shockwave blast
    /// </summary>
    public void ActivateShockwave(System.Action callback = null)
    {
        if (isActive)
        {
            Debug.Log("Shockwave already active!");
            // Still call the callback to reset PowerUpSystem state
            callback?.Invoke();
            return;
        }

        onComplete = callback;
        StartCoroutine(ShockwaveCoroutine());

        // Sync across network to show effects to other players
        if (PhotonNetwork.IsConnected && photonView != null && photonView.IsMine)
        {
            photonView.RPC("RPC_ActivateShockwave", RpcTarget.Others, transform.position);
        }
    }

    private IEnumerator ShockwaveCoroutine()
    {
        isActive = true;
        Debug.Log("Shockwave Activated!");

        // Play sound
        PlaySound(shockwaveSound);

        // Start visual effects
        StartShockwaveEffects();

        // Apply force to nearby cars
        ApplyShockwaveForce();

        // Camera shake for local player
        if (enableCameraShake && carController != null && carController.photonView != null && carController.photonView.IsMine)
        {
            StartCoroutine(CameraShake());
        }

        // Wait for effect duration (account for multiple rings)
        float totalDuration = ringDuration + (numberOfRings - 1) * ringDelay;
        yield return new WaitForSeconds(totalDuration);

        isActive = false;
        Debug.Log("Shockwave Complete!");

        // Notify completion
        onComplete?.Invoke();
    }

    /// <summary>
    /// Apply force to all nearby cars
    /// </summary>
    private void ApplyShockwaveForce()
    {
        // Find all colliders in range
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, shockwaveRadius, carLayerMask);
        
        Debug.Log($"Shockwave detected {hitColliders.Length} colliders in range {shockwaveRadius}m");
        
        List<CarController> affectedCars = new List<CarController>();
        List<ShockwaveHitData> hitDataList = new List<ShockwaveHitData>();

        foreach (var hitCollider in hitColliders)
        {
            // Skip self
            if (hitCollider.transform == transform || hitCollider.transform.root == transform.root) continue;

            // Check if it's a car
            CarController targetCar = hitCollider.GetComponent<CarController>();
            if (targetCar == null)
            {
                targetCar = hitCollider.GetComponentInParent<CarController>();
            }
            
            if (targetCar != null && targetCar != carController && !affectedCars.Contains(targetCar))
            {
                affectedCars.Add(targetCar);
                
                // ✅ CHECK SHIELD FIRST - BEFORE calculating or applying any forces
                ShieldPowerUp shield = targetCar.GetComponent<ShieldPowerUp>();
                if (shield != null && shield.IsShieldActive())
                {
                    Debug.Log($"🛡️ Barge/Shockwave detected shield on {targetCar.name}! Shield will absorb hit.");
                    
                    Vector3 hitPos = targetCar.transform.position;
                    
                    // Damage shield with barge damage amount (instant break)
                    int bargeDamage = shield.GetShieldBargeDamage();
                    shield.TakeDamage(hitPos, bargeDamage);
                    
                    // Play impact sound at shield location (visual feedback)
                    PlaySoundAtPosition(impactSound, targetCar.transform.position);
                    
                    Debug.Log($"✅ Car {targetCar.name} protected! Shield blocked Barge - skipping force calculation & RPC.");
                    
                    // Skip this car - no force calculation, no RPC
                    continue;
                }
                
                // Calculate direction from this car to target
                Vector3 direction = (targetCar.transform.position - transform.position);
                
                // Calculate distance-based force multiplier (closer = stronger)
                float distance = Vector3.Distance(transform.position, targetCar.transform.position);
                float distanceMultiplier = Mathf.Clamp(1f - (distance / shockwaveRadius), 0.3f, 1f);
                
                // Separate horizontal and vertical forces for better control
                // Horizontal: push away from source
                Vector3 horizontalDirection = new Vector3(direction.x, 0, direction.z).normalized;
                Vector3 horizontalForce = horizontalDirection * shockwaveForce * distanceMultiplier;
                
                // Vertical: strong upward lift to launch cars in the air
                Vector3 verticalForce = Vector3.up * upwardForce * distanceMultiplier;
                
                // Combine: cars go UP and AWAY
                Vector3 force = horizontalForce + verticalForce;
                
                // Calculate torque
                Vector3 torque = new Vector3(
                    Random.Range(-3f, 3f),
                    Random.Range(-5f, 5f),
                    Random.Range(-3f, 3f)
                ) * distanceMultiplier * 2f;
                
                // Get PhotonView for network sync
                PhotonView targetPhotonView = targetCar.GetComponent<PhotonView>();
                
                // Check if this is a multiplayer game
                if (PhotonNetwork.IsConnected && targetPhotonView != null)
                {
                    // Check if this car is owned by us
                    if (targetPhotonView.IsMine)
                    {
                        // Our car - apply force locally (we have physics authority)
                        Debug.Log($"👊 Barge hit OUR car {targetCar.name} - applying force locally");
                        ApplyShockwaveForceToRigidbody(targetCar, force, torque);
                    }
                    else
                    {
                        // Remote car - send RPC to owner to apply force on their side
                        Debug.Log($"🌐 Barge hit REMOTE car {targetCar.name} (ViewID: {targetPhotonView.ViewID}) - queuing RPC");
                        
                        hitDataList.Add(new ShockwaveHitData
                        {
                            viewID = targetPhotonView.ViewID,
                            force = force,
                            torque = torque
                        });
                    }
                }
                else
                {
                    // Single player or AI car: apply force locally
                    Debug.Log($"🎯 Single player/AI: Barge hit {targetCar.name} - applying forces locally");
                    ApplyShockwaveForceToRigidbody(targetCar, force, torque);
                }
                
                // Play impact sound at hit location
                PlaySoundAtPosition(impactSound, targetCar.transform.position);
            }
        }

        // Sync with network if multiplayer (send to OTHER clients only)
        if (PhotonNetwork.IsConnected && photonView != null && hitDataList.Count > 0)
        {
            // Send hit data to other clients - they will apply force to cars they own
            int[] viewIDs = new int[hitDataList.Count];
            Vector3[] forces = new Vector3[hitDataList.Count];
            Vector3[] torques = new Vector3[hitDataList.Count];
            
            for (int i = 0; i < hitDataList.Count; i++)
            {
                viewIDs[i] = hitDataList[i].viewID;
                forces[i] = hitDataList[i].force;
                torques[i] = hitDataList[i].torque;
            }
            
            Debug.Log($"📤 Sending RPC_ApplyShockwaveForces to OTHER clients with {hitDataList.Count} remote cars");
            photonView.RPC("RPC_ApplyShockwaveForces", RpcTarget.Others, viewIDs, forces, torques);
        }

        Debug.Log($"Shockwave affected {affectedCars.Count} cars");
    }

    /// <summary>
    /// Apply force to a single rigidbody (used locally and via RPC)
    /// NOTE: Shield check happens BEFORE this function is called (in ApplyShockwaveForce)
    ///       so no need to check again here. This ensures attacker doesn't see false impact.
    /// </summary>
    private void ApplyShockwaveForceToRigidbody(CarController targetCar, Vector3 force, Vector3 torque)
    {
        
        Rigidbody targetRB = targetCar.RB;
        if (targetRB == null)
        {
            targetRB = targetCar.GetComponent<Rigidbody>();
        }
        
        if (targetRB != null)
        {
            // Wake up the rigidbody if sleeping
            targetRB.WakeUp();
            
            // Use VelocityChange to ignore mass - gives consistent force regardless of car weight
            targetRB.AddForce(force, ForceMode.VelocityChange);
            targetRB.AddTorque(torque, ForceMode.VelocityChange);
            
            Debug.Log($"Shockwave hit: {targetCar.name} with force {force.magnitude}");
        }
        else
        {
            Debug.LogWarning($"Shockwave hit {targetCar.name} but no Rigidbody found!");
        }
    }

    /// <summary>
    /// Data structure for network sync
    /// </summary>
    private struct ShockwaveHitData
    {
        public int viewID;
        public Vector3 force;
        public Vector3 torque;
    }

    /// <summary>
    /// Create expanding shockwave ring visual with multiple rings for density
    /// </summary>
    private void StartShockwaveEffects()
    {
        // Create multiple expanding rings for density
        StartCoroutine(CreateMultipleRings());

        // Activate side blast particles with increased intensity
        if (sideBlastParticles != null)
        {
            foreach (var particles in sideBlastParticles)
            {
                if (particles != null)
                {
                    // Increase particle size and emission rate
                    var main = particles.main;
                    main.startSize = new ParticleSystem.MinMaxCurve(main.startSize.constant * 1.2f);
                    
                    var emission = particles.emission;
                    emission.rateOverTime = new ParticleSystem.MinMaxCurve(emission.rateOverTime.constant * 1.5f);
                    
                    particles.Play();
                }
            }
        }

        // Ground impact particles with increased intensity
        if (groundImpactParticles != null)
        {
            groundImpactParticles.transform.position = transform.position;
            
            var main = groundImpactParticles.main;
            main.startSize = new ParticleSystem.MinMaxCurve(main.startSize.constant * 1.2f);
            
            var emission = groundImpactParticles.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(emission.rateOverTime.constant * 1.8f);
            
            groundImpactParticles.Play();
        }

        // Create additional impact burst for extra visual punch
        // CreateImpactBurst(); // Disabled - was creating pink squares due to missing material
    }

    /// <summary>
    /// Create multiple expanding rings for visual density
    /// </summary>
    private IEnumerator CreateMultipleRings()
    {
        // Only create rings if a prefab is assigned
        if (shockwaveRingPrefab == null)
        {
            Debug.Log("No shockwave ring prefab assigned - skipping ring creation");
            yield break;
        }

        for (int i = 0; i < numberOfRings; i++)
        {
            GameObject ring = Instantiate(shockwaveRingPrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity);
            StartCoroutine(AnimateShockwaveRing(ring, i * 0.15f));
            
            yield return new WaitForSeconds(ringDelay);
        }
    }

    /// <summary>
    /// Create intense impact burst particle effect
    /// </summary>
    private void CreateImpactBurst()
    {
        GameObject burstObj = new GameObject("ImpactBurst");
        burstObj.transform.position = transform.position + Vector3.up * 0.5f;
        
        ParticleSystem burst = burstObj.AddComponent<ParticleSystem>();
        var main = burst.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 15f;
        main.startSize = 2f;
        main.startColor = new Color(0.8f, 0.4f, 1f, 1f); // Bright purple
        main.maxParticles = 100;
        
        var emission = burst.emission;
        emission.enabled = true;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 50) });
        
        var shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 2f;
        
        var colorOverLifetime = burst.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] { new GradientColorKey(shockwaveColor, 0f), new GradientColorKey(shockwaveColor, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = grad;
        
        burst.Play();
        Destroy(burstObj, 2f);
    }

    /// <summary>
    /// Animate the expanding shockwave ring with enhanced visuals and pulsing effect
    /// </summary>
    private IEnumerator AnimateShockwaveRing(GameObject ring, float timeOffset = 0f)
    {
        float elapsed = -timeOffset;
        Vector3 startScale = Vector3.one * 2.5f; // Bigger starting scale
        Vector3 endScale = Vector3.one * shockwaveRadius * 2.3f; // Much larger expansion
        
        Renderer renderer = ring.GetComponent<Renderer>();
        Material mat = renderer?.material;
        
        if (mat != null)
        {
            mat.color = shockwaveColor;
            // Add strong emission for intense glow
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", shockwaveColor * emissionIntensity);
            }
        }

        while (elapsed < ringDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ringDuration);

            // Smooth expansion with ease-out
            float easedT = 1f - Mathf.Pow(1f - t, 3f); // Cubic ease-out
            ring.transform.localScale = Vector3.Lerp(startScale, endScale, easedT);
            
            // Fade out with pulsing effect for more impact
            if (mat != null)
            {
                Color c = shockwaveColor;
                float alpha = alphaCurve.Evaluate(t);
                // Add pulse effect
                alpha *= 1f + Mathf.Sin(t * Mathf.PI * 5f) * 0.25f;
                c.a = Mathf.Clamp01(alpha);
                mat.color = c;
                
                // Pulsing emission for dramatic effect
                if (mat.HasProperty("_EmissionColor"))
                {
                    float emissionPulse = 1f + Mathf.Sin(t * Mathf.PI * 7f) * 0.4f;
                    mat.SetColor("_EmissionColor", shockwaveColor * emissionIntensity * emissionPulse * (1f - t * 0.5f));
                }
            }

            yield return null;
        }

        Destroy(ring);
    }

    /// <summary>
    /// Create default shockwave ring if no prefab assigned - Enhanced with brighter glow
    /// </summary>
    private void CreateDefaultShockwaveRing(float timeOffset = 0f)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "ShockwaveRing";
        ring.transform.position = transform.position + Vector3.up * 0.2f;
        ring.transform.localScale = new Vector3(3f, 0.2f, 3f); // Thicker and bigger
        
        // Remove collider
        Destroy(ring.GetComponent<Collider>());
        
        // Setup material with intense glow
        Renderer renderer = ring.GetComponent<Renderer>();
        Material mat = new Material(Shader.Find("Standard"));
        mat.SetFloat("_Mode", 3); // Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); // Additive blending for brighter glow
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        mat.color = shockwaveColor;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", shockwaveColor * emissionIntensity); // Strong emission
        mat.SetFloat("_Metallic", 0.7f);
        mat.SetFloat("_Glossiness", 0.9f);
        renderer.material = mat;
        
        StartCoroutine(AnimateShockwaveRing(ring, timeOffset));
    }

    /// <summary>
    /// Camera shake effect
    /// </summary>
    private IEnumerator CameraShake()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null) yield break;

        Vector3 originalPos = mainCam.transform.localPosition;
        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            float x = Random.Range(-1f, 1f) * shakeIntensity;
            float y = Random.Range(-1f, 1f) * shakeIntensity;

            mainCam.transform.localPosition = originalPos + new Vector3(x, y, 0);

            elapsed += Time.deltaTime;
            yield return null;
        }

        mainCam.transform.localPosition = originalPos;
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

    /// <summary>
    /// Play sound at specific position
    /// </summary>
    private void PlaySoundAtPosition(AudioClip clip, Vector3 position)
    {
        if (clip != null)
        {
            AudioSource.PlayClipAtPoint(clip, position);
        }
    }

    public bool IsActive()
    {
        return isActive;
    }

    /// <summary>
    /// RPC to activate shockwave on other players' screens
    /// </summary>
    [PunRPC]
    void RPC_ActivateShockwave(Vector3 position)
    {
        // Temporarily set position for effects
        Vector3 originalPos = transform.position;
        transform.position = position;
        
        StartShockwaveEffectsVisual();
        
        // Restore original position after a frame
        StartCoroutine(RestorePositionAfterFrame(originalPos));
    }

    /// <summary>
    /// RPC to apply shockwave forces to multiple cars (network sync)
    /// Called on ALL clients, but only the owner of each car applies the force
    /// </summary>
    [PunRPC]
    void RPC_ApplyShockwaveForces(int[] viewIDs, Vector3[] forces, Vector3[] torques)
    {
        Debug.Log($"📥 RPC_ApplyShockwaveForces received with {viewIDs.Length} targets");
        
        for (int i = 0; i < viewIDs.Length; i++)
        {
            PhotonView targetView = PhotonView.Find(viewIDs[i]);
            if (targetView != null)
            {
                CarController targetCar = targetView.GetComponent<CarController>();
                if (targetCar != null)
                {
                    // Only apply force if WE own this car (physics authority)
                    if (targetView.IsMine)
                    {
                        Debug.Log($"✅ RPC: Applying barge force to OUR car {targetCar.name}");
                        
                        // ✅ CHECK SHIELD before applying force
                        ShieldPowerUp shield = targetCar.GetComponent<ShieldPowerUp>();
                        if (shield != null && shield.IsShieldActive())
                        {
                            Debug.Log($"🛡️ RPC: Shield active on {targetCar.name}! Blocking shockwave force.");
                            
                            // Damage shield (visual feedback)
                            int bargeDamage = shield.GetShieldBargeDamage();
                            shield.TakeDamage(targetCar.transform.position, bargeDamage);
                            
                            // Skip force application - shield protected
                            continue;
                        }
                        
                        // Apply the force (we own this car's physics)
                        ApplyShockwaveForceToRigidbody(targetCar, forces[i], torques[i]);
                        
                        // Camera shake for local player
                        if (enableCameraShake)
                        {
                            CameraShakeUtility.ShakeCamera(0.4f, 0.6f);
                        }
                    }
                    else
                    {
                        Debug.Log($"⏭️ RPC: Skipping force on {targetCar.name} - not owned by us");
                    }
                }
            }
        }
    }

    private IEnumerator RestorePositionAfterFrame(Vector3 originalPos)
    {
        yield return null;
        // Don't restore if this was called on remote - position is already synced by Photon Transform
    }

    /// <summary>
    /// Visual effects only (no force applied for remote players)
    /// </summary>
    void StartShockwaveEffectsVisual()
    {
        PlaySound(shockwaveSound);
        StartShockwaveEffects();
        
        // Add camera shake for nearby players
        if (enableCameraShake)
        {
            StartCoroutine(CameraShake());
        }
    }

    private void OnDrawGizmosSelected()
    {
        // Draw shockwave radius in editor
        Gizmos.color = new Color(0.6f, 0.2f, 0.8f, 0.3f);
        Gizmos.DrawWireSphere(transform.position, shockwaveRadius);
    }
}
