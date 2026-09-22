using UnityEngine;

/// <summary>
/// Dynamic procedural car audio — engine sound, pitch modulation based on RPM,
/// tyre skid sounds during drift/braking, and exhaust backfire.
/// </summary>
[RequireComponent(typeof(CarController))]
public class CarAudio : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] private AudioClip engineIdleClip;
    [SerializeField] private AudioClip skidClip;
    [SerializeField] private AudioClip backfireClip;
    [SerializeField] private AudioClip crashClip;

    [Header("Engine Pitch Settings")]
    [SerializeField] private float minPitch = 0.75f;
    [SerializeField] private float maxPitch = 2.4f;
    [SerializeField] private float minVolume = 0.35f;
    [SerializeField] private float maxVolume = 0.95f;

    [Header("Skid Settings")]
    [SerializeField] private float skidThreshold = 0.35f;

    [Header("AI 3D Audio Settings")]
    [Tooltip("AI cars start fading out past this distance (meters)")]
    [SerializeField] private float aiMinDistance = 4f;
    [Tooltip("AI cars become completely silent past this distance (meters)")]
    [SerializeField] private float aiMaxDistance = 45f;
    [Tooltip("Max distance from player at which AI collision sounds can be heard")]
    [SerializeField] private float aiCrashMaxDistance = 30f;

    private CarController car;
    private AudioSource engineSource;
    private AudioSource skidSource;
    private AudioSource effectsSource;

    private bool isPlayerCar = false;
    private Transform listenerTransform;

    private void Awake()
    {
        car = GetComponent<CarController>();
        CheckIfPlayer();

        // 1. Engine AudioSource
        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.loop = true;
        engineSource.playOnAwake = false;
        ConfigureSource(engineSource, minVolume);
        engineSource.pitch = minPitch;

        // 2. Skid AudioSource
        skidSource = gameObject.AddComponent<AudioSource>();
        skidSource.loop = true;
        skidSource.playOnAwake = false;
        ConfigureSource(skidSource, 0f);

        // 3. One-shot effects source (Crash / Backfire)
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.loop = false;
        effectsSource.playOnAwake = false;
        ConfigureSource(effectsSource, 1f);

        // 4. Disable legacy/unmanaged AudioSources from car prefab to prevent phantom background noise
        foreach (var stray in GetComponentsInChildren<AudioSource>(true))
        {
            if (stray != engineSource && stray != skidSource && stray != effectsSource)
            {
                stray.enabled = false;
                stray.Stop();
            }
        }

        LoadDefaultClipsIfEmpty();
    }

    private void CheckIfPlayer()
    {
        isPlayerCar = CompareTag("Player") ||
                      GetComponent<UserControl>() != null ||
                      gameObject.name.ToLower().Contains("player");
    }

    private void ConfigureSource(AudioSource src, float initialVolume)
    {
        if (isPlayerCar)
        {
            // Player car: crisp, rich stereo with slight 3D blend
            src.spatialBlend = 0.25f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 5f;
            src.maxDistance = 100f;
            src.dopplerLevel = 0f;
        }
        else
        {
            // AI car: 100% 3D SPATIAL AUDIO — zero 2D bleed into player's ears!
            src.spatialBlend = 1.0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = aiMinDistance;
            src.maxDistance = aiMaxDistance;
            src.dopplerLevel = 0.5f;
        }
        src.volume = initialVolume;
    }

    private void Start()
    {
        FindListener();

        if (engineSource != null && engineIdleClip != null)
        {
            engineSource.clip = engineIdleClip;
            engineSource.Play();
        }

        if (skidSource != null && skidClip != null)
        {
            skidSource.clip = skidClip;
            skidSource.Play();
        }
    }

    private void FindListener()
    {
        var listener = Object.FindAnyObjectByType<AudioListener>();
        if (listener != null)
        {
            listenerTransform = listener.transform;
        }
        else
        {
            var cam = Camera.main;
            if (cam != null) listenerTransform = cam.transform;
        }
    }

    private void Update()
    {
        if (car == null) return;

        // If this is an AI car, check distance to player/listener
        if (!isPlayerCar)
        {
            if (listenerTransform == null) FindListener();

            if (listenerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, listenerTransform.position);

                // Beyond max distance, completely silence AI car to eliminate ALL background noise
                if (dist > aiMaxDistance)
                {
                    if (engineSource != null && engineSource.volume > 0f) engineSource.volume = 0f;
                    if (skidSource != null && skidSource.volume > 0f) skidSource.volume = 0f;
                    return;
                }
            }
        }

        // ── 1. Engine Sound Pitch & Volume ──
        float rpmRatio = Mathf.Clamp01((car.EngineRPM - 700f) / (7000f - 700f));
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, rpmRatio);
        float baseVolume = Mathf.Lerp(minVolume, maxVolume, rpmRatio * 0.7f + (car.CurrentSpeed > 1f ? 0.3f : 0f));

        if (!isPlayerCar && listenerTransform != null)
        {
            float dist = Vector3.Distance(transform.position, listenerTransform.position);
            // Linear distance attenuation for AI engine
            float distFactor = 1f - Mathf.Clamp01((dist - aiMinDistance) / (aiMaxDistance - aiMinDistance));
            baseVolume *= distFactor;
        }

        if (engineSource != null)
        {
            engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 8f);
            engineSource.volume = Mathf.Lerp(engineSource.volume, baseVolume, Time.deltaTime * 6f);
        }

        // ── 2. Tire Skid / Drift Sound ──
        float maxSlip = 0f;
        if (car.Wheels != null)
        {
            foreach (var w in car.Wheels)
            {
                if (w.CurrentMaxSlip > maxSlip) maxSlip = w.CurrentMaxSlip;
            }
        }

        float targetSkidVol = 0f;
        if (maxSlip > skidThreshold && car.CurrentSpeed > 3f)
        {
            targetSkidVol = Mathf.Clamp01((maxSlip - skidThreshold) * 1.5f);

            if (!isPlayerCar && listenerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, listenerTransform.position);
                float distFactor = 1f - Mathf.Clamp01((dist - aiMinDistance) / (aiMaxDistance - aiMinDistance));
                targetSkidVol *= distFactor;
            }
        }

        if (skidSource != null)
        {
            skidSource.volume = Mathf.Lerp(skidSource.volume, targetSkidVol, Time.deltaTime * 10f);
            skidSource.pitch = Mathf.Lerp(0.85f, 1.25f, targetSkidVol);
        }
    }

    public void PlayBackfire()
    {
        if (effectsSource != null && backfireClip != null)
        {
            // Do not play backfire if AI car is far away
            if (!isPlayerCar && listenerTransform != null)
            {
                float dist = Vector3.Distance(transform.position, listenerTransform.position);
                if (dist > aiCrashMaxDistance) return;
            }

            effectsSource.pitch = Random.Range(0.9f, 1.15f);
            effectsSource.PlayOneShot(backfireClip, 0.8f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 4f && effectsSource != null && crashClip != null)
        {
            // For AI cars: DO NOT PLAY CRASH SOUND if the car is far away from the player!
            // This eliminates the annoying "thokne ki awaj" in the background.
            if (!isPlayerCar)
            {
                if (listenerTransform == null) FindListener();
                if (listenerTransform != null)
                {
                    float dist = Vector3.Distance(transform.position, listenerTransform.position);
                    if (dist > aiCrashMaxDistance)
                    {
                        return; // Far away AI collision ignored!
                    }
                }
            }

            effectsSource.pitch = Random.Range(0.9f, 1.1f);
            float vol = Mathf.Clamp01(collision.relativeVelocity.magnitude / 20f);
            effectsSource.PlayOneShot(crashClip, vol);
        }
    }

    private void LoadDefaultClipsIfEmpty()
    {
#if UNITY_EDITOR
        if (engineIdleClip == null)
            engineIdleClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/Engine2_Idle.ogg");
        if (skidClip == null)
            skidClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/SlipAsphalt.ogg");
        if (backfireClip == null)
            backfireClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/Engine1_Backfire.ogg");
        if (crashClip == null)
            crashClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/MetalCollision.ogg");
#endif
    }
}
