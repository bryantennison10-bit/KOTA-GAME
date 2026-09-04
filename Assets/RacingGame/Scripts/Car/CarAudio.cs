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

    private CarController car;
    private AudioSource engineSource;
    private AudioSource skidSource;
    private AudioSource effectsSource;

    private void Awake()
    {
        car = GetComponent<CarController>();

        // 1. Engine AudioSource
        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.loop = true;
        engineSource.playOnAwake = true;
        engineSource.spatialBlend = 0.5f;
        engineSource.volume = minVolume;
        engineSource.pitch = minPitch;

        // 2. Skid AudioSource
        skidSource = gameObject.AddComponent<AudioSource>();
        skidSource.loop = true;
        skidSource.playOnAwake = false;
        skidSource.spatialBlend = 0.5f;
        skidSource.volume = 0f;

        // 3. One-shot effects source
        effectsSource = gameObject.AddComponent<AudioSource>();
        effectsSource.loop = false;
        effectsSource.playOnAwake = false;
        effectsSource.spatialBlend = 0.5f;

        LoadDefaultClipsIfEmpty();
    }

    private void Start()
    {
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

    private void Update()
    {
        if (car == null) return;

        // ── 1. Engine Sound Pitch & Volume ──
        float rpmRatio = Mathf.Clamp01((car.EngineRPM - 700f) / (7000f - 700f));
        float targetPitch = Mathf.Lerp(minPitch, maxPitch, rpmRatio);
        float targetVolume = Mathf.Lerp(minVolume, maxVolume, rpmRatio * 0.7f + (car.CurrentSpeed > 1f ? 0.3f : 0f));

        if (engineSource != null)
        {
            engineSource.pitch = Mathf.Lerp(engineSource.pitch, targetPitch, Time.deltaTime * 8f);
            engineSource.volume = Mathf.Lerp(engineSource.volume, targetVolume, Time.deltaTime * 6f);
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
            effectsSource.pitch = Random.Range(0.9f, 1.15f);
            effectsSource.PlayOneShot(backfireClip, 0.8f);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 4f && effectsSource != null && crashClip != null)
        {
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
