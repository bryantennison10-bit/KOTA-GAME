using UnityEngine;

/// <summary>
/// AICarAudio - AI car ke engine sound ko distance-based banata hai.
/// Player paas aaye → loud. Door jaye → dheema.
///
/// Attach: Each AI car GameObject par (AICar_Rival_1, 2, 3)
/// AudioClip: AI car ke Inspector mein engine sound clip assign karo.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AICarAudio : MonoBehaviour
{
    [Header("Engine Sound")]
    [Tooltip("AI car ka engine sound clip (loop hoga)")]
    public AudioClip engineClip;

    [Header("Distance Settings")]
    [Tooltip("Is distance tak full volume (meters)")]
    public float minDistance = 8f;

    [Tooltip("Is distance par sound bilkul band (meters)")]
    public float maxDistance = 80f;

    [Header("Volume & Pitch")]
    [Tooltip("Maximum volume (player bilkul paas ho)")]
    [Range(0f, 1f)]
    public float maxVolume = 0.75f;

    [Tooltip("Speed 0 par pitch")]
    public float minPitch = 0.85f;

    [Tooltip("Top speed par pitch")]
    public float maxPitch = 1.6f;

    [Tooltip("Top speed reference (km/h) for pitch calculation")]
    public float topSpeedKPH = 160f;

    // ── Private ────────────────────────────────────────────────────────────────
    private AudioSource _audio;
    private Rigidbody   _rb;
    private Transform   _listener;   // Player's AudioListener position

    void Awake()
    {
        // If CarAudio is already present on this car, let CarAudio handle full audio
        if (GetComponent<CarAudio>() != null)
        {
            enabled = false;
            return;
        }

#if UNITY_EDITOR
        if (engineClip == null)
            engineClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/Engine2_Idle.ogg");
#endif

        _rb    = GetComponent<Rigidbody>();
        _audio = GetComponent<AudioSource>();

        // ── Configure for 3D Spatial Audio ────────────────────────────────────
        _audio.spatialBlend    = 1f;          // 100% 3D (0=2D flat, 1=full 3D)
        _audio.rolloffMode     = AudioRolloffMode.Linear;
        _audio.minDistance     = minDistance;
        _audio.maxDistance     = maxDistance;
        _audio.loop            = true;
        _audio.playOnAwake     = false;
        _audio.volume          = 0f;
        _audio.pitch           = minPitch;
        _audio.dopplerLevel    = 0.4f;        // Slight doppler for realism

        if (engineClip != null)
        {
            _audio.clip = engineClip;
            _audio.Play();
        }
    }

    void Start()
    {
        // Find the player's AudioListener (attached to main camera or player car)
        var listener = FindAnyObjectByType<AudioListener>();
        if (listener != null)
            _listener = listener.transform;

        // If no clip assigned, try to copy from PlayerCar's AudioSource
        if (engineClip == null)
        {
            TryCopyEngineClipFromPlayer();
        }
    }

    void Update()
    {
        if (_listener == null)
        {
            var listener = FindAnyObjectByType<AudioListener>();
            if (listener != null) _listener = listener.transform;
            return;
        }

        // ── Distance Calculation ───────────────────────────────────────────────
        float dist = Vector3.Distance(transform.position, _listener.position);

        // ── Volume: Linear falloff between minDistance and maxDistance ─────────
        float volumeRatio = 1f - Mathf.Clamp01((dist - minDistance) / (maxDistance - minDistance));
        _audio.volume = maxVolume * volumeRatio;

        // ── Pitch: Scales with car speed ───────────────────────────────────────
        if (_rb != null)
        {
            float speedKPH  = _rb.linearVelocity.magnitude * 3.6f;
            float speedRatio = Mathf.Clamp01(speedKPH / topSpeedKPH);
            _audio.pitch = Mathf.Lerp(minPitch, maxPitch, speedRatio);
        }

        // ── If sound stopped, restart ──────────────────────────────────────────
        if (_audio.clip != null && !_audio.isPlaying)
            _audio.Play();
    }

    /// <summary>
    /// PlayerCar ki AudioSource se engine clip copy karne ki koshish.
    /// </summary>
    void TryCopyEngineClipFromPlayer()
    {
        var playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        // Look in player and its children for an AudioSource with a clip
        foreach (var src in playerObj.GetComponentsInChildren<AudioSource>())
        {
            if (src.clip != null && src.loop)
            {
                engineClip      = src.clip;
                _audio.clip     = engineClip;
                _audio.volume   = 0f;
                _audio.Play();
                Debug.Log($"[AICarAudio] {gameObject.name}: Copied engine clip '{engineClip.name}' from PlayerCar.");
                return;
            }
        }
    }

    /// <summary>
    /// Call karo jab race start ho — enables audio playback.
    /// </summary>
    public void OnRaceStart()
    {
        if (_audio.clip != null && !_audio.isPlaying)
            _audio.Play();
    }
}
