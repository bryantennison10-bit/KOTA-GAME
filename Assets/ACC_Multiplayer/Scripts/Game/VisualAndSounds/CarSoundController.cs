using Photon.Pun;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Professional AAA-quality car sound controller with layered engine sounds and smooth transitions
/// </summary>

[RequireComponent (typeof (CarController))]
public class CarSoundController :MonoBehaviour
{
	[System.Serializable]
	public class EngineLayer
	{
		public AudioClip OnClip;
		public AudioClip OffClip;
		[HideInInspector] public AudioSource OnSource;
		[HideInInspector] public AudioSource OffSource;
		public float MinRPM;
		public float MaxRPM;
		[Range(0f, 1f)] public float BaseVolume = 1f;
	}

	[Header("Engine Sound Layers")]
	[SerializeField] AudioClip StartupClip;
	[SerializeField] [Range(0f, 1f)] float StartupVolume = 1f;
	[SerializeField] EngineLayer IdleLayer;
	[SerializeField] EngineLayer LowLayer;
	[SerializeField] EngineLayer MedLayer;
	[SerializeField] EngineLayer HighLayer;
	[SerializeField] EngineLayer MaxRPMLayer;
	
	[Header("Engine Settings")]
	[SerializeField] AudioClip EngineBackFireClip;
	[SerializeField] float CrossfadeSpeed = 3f;
	[SerializeField] float ThrottleResponseSpeed = 5f;
	[SerializeField] float PitchVariation = 0.2f;
	[SerializeField] float MinPitch = 0.8f;
	[SerializeField] float MaxPitch = 1.3f;

	[Header("Slip sounds")]
	[SerializeField] AudioSource SlipSource;
	[SerializeField] float MinSlipSound = 0.15f;
	[SerializeField] float MaxSlipForSound = 1f;

	CarController CarController;
	List<EngineLayer> AllLayers;
	AudioSource StartupSource;
	AudioSource BackfireSource;
	
	float CurrentThrottleInput;
	bool HasPlayedStartup;
	bool IsLocalPlayer;
	float VolumeMultiplier = 1f;

	float MaxRPM { get { return CarController.GetMaxRPM; } }
	float EngineRPM { get { return CarController.EngineRPM; } }

	private void Awake ()
	{
		//For load the prefab in the select car menu.
		if (GameController.InMainMenuScene)
		{
			// Stop all audio sources on this object
			AudioSource[] allSources = GetComponentsInChildren<AudioSource>();
			foreach (var source in allSources)
			{
				source.Stop();
				source.enabled = false;
			}
			this.enabled = false;
			return;
		}

		CarController = GetComponent<CarController> ();
		CarController.BackFireAction += PlayBackfire;
		
		// Check if this is the local player
		PhotonView photonView = GetComponent<PhotonView>();
		IsLocalPlayer = photonView == null || photonView.IsMine;
		
		// Reduce volume for remote players
		VolumeMultiplier = IsLocalPlayer ? 1f : 0.4f;
		
		// Initialize engine layers
		InitializeEngineLayers();
	}
	
	void Start()
	{
		// Only play sounds during actual gameplay, not in menus
		if (GameController.InMainMenuScene)
		{
			return;
		}
		
		// Play startup sound after initialization
		if (!HasPlayedStartup && StartupClip != null)
		{
			StartCoroutine(PlayStartupSound());
		}
	}

	void InitializeEngineLayers()
	{
		AllLayers = new List<EngineLayer>();
		
		// Set default RPM ranges if not set
		SetupLayer(IdleLayer, 0f, MaxRPM * 0.3f);
		SetupLayer(LowLayer, MaxRPM * 0.2f, MaxRPM * 0.5f);
		SetupLayer(MedLayer, MaxRPM * 0.4f, MaxRPM * 0.7f);
		SetupLayer(HighLayer, MaxRPM * 0.6f, MaxRPM * 0.9f);
		SetupLayer(MaxRPMLayer, MaxRPM * 0.85f, MaxRPM * 1.2f);
		
		// Create startup and backfire sources
		if (StartupClip != null)
		{
			StartupSource = CreateAudioSource("Startup", false);
			StartupSource.clip = StartupClip;
		}
		
		if (EngineBackFireClip != null)
		{
			BackfireSource = CreateAudioSource("Backfire", false);
		}
	}

	void SetupLayer(EngineLayer layer, float minRPM, float maxRPM)
	{
		if (layer == null) return;
		
		// Set RPM ranges if not manually configured
		if (layer.MinRPM == 0 && layer.MaxRPM == 0)
		{
			layer.MinRPM = minRPM;
			layer.MaxRPM = maxRPM;
		}
		
		// Create audio sources for on and off clips
		if (layer.OnClip != null)
		{
			layer.OnSource = CreateAudioSource("On", true);
			layer.OnSource.clip = layer.OnClip;
			layer.OnSource.Play();
			layer.OnSource.volume = 0;
		}
		
		if (layer.OffClip != null)
		{
			layer.OffSource = CreateAudioSource("Off", true);
			layer.OffSource.clip = layer.OffClip;
			layer.OffSource.Play();
			layer.OffSource.volume = 0;
		}
		
		AllLayers.Add(layer);
	}

	AudioSource CreateAudioSource(string name, bool loop)
	{
		GameObject go = new GameObject("Engine_" + name);
		go.transform.SetParent(transform);
		go.transform.localPosition = Vector3.zero;
		
		AudioSource source = go.AddComponent<AudioSource>();
		source.loop = loop;
		source.playOnAwake = false;
		source.spatialBlend = 1f; // Full 3D sound for realistic distance effect
		source.minDistance = IsLocalPlayer ? 1f : 2.5f;
		source.maxDistance = IsLocalPlayer ? 50f : 18f; // Very short range for remote players
		source.rolloffMode = AudioRolloffMode.Logarithmic; // More realistic falloff
		source.dopplerLevel = 0.3f;
		source.spread = 45f; // Add some spread for realism
		
		return source;
	}

	IEnumerator PlayStartupSound()
	{
		HasPlayedStartup = true;
		
		if (StartupSource != null)
		{
			StartupSource.volume = StartupVolume;
			StartupSource.Play();
			yield return new WaitForSeconds(StartupClip.length);
		}
		
		// Start engine layers after startup
		foreach (var layer in AllLayers)
		{
			if (layer.OnSource != null && !layer.OnSource.isPlaying) layer.OnSource.Play();
			if (layer.OffSource != null && !layer.OffSource.isPlaying) layer.OffSource.Play();
		}
	}

	void Update ()
	{
		if (!HasPlayedStartup) return;
		
		// Get throttle input (CurrentAcceleration from CarController)
		float targetThrottle = Mathf.Abs(CarController.GetCurrentAcceleration);
		CurrentThrottleInput = Mathf.Lerp(CurrentThrottleInput, targetThrottle, ThrottleResponseSpeed * Time.deltaTime);
		
		// Update engine layers
		UpdateEngineLayers();
		
		// Update slip sounds
		UpdateSlipSounds();
	}

	void UpdateEngineLayers()
	{
		float rpmPercent = EngineRPM / MaxRPM;
		
		foreach (var layer in AllLayers)
		{
			if (layer == null) continue;
			
			// Calculate layer blend based on RPM
			float layerBlend = CalculateLayerBlend(EngineRPM, layer.MinRPM, layer.MaxRPM);
			
			// Update ON source (throttle applied)
			if (layer.OnSource != null)
			{
				float onVolume = layerBlend * CurrentThrottleInput * layer.BaseVolume * VolumeMultiplier;
				layer.OnSource.volume = Mathf.Lerp(layer.OnSource.volume, onVolume, CrossfadeSpeed * Time.deltaTime);
				layer.OnSource.pitch = CalculatePitch(rpmPercent, layer);
			}
			
			// Update OFF source (no throttle/coasting)
			if (layer.OffSource != null)
			{
				float offVolume = layerBlend * (1f - CurrentThrottleInput) * layer.BaseVolume * VolumeMultiplier;
				layer.OffSource.volume = Mathf.Lerp(layer.OffSource.volume, offVolume, CrossfadeSpeed * Time.deltaTime);
				layer.OffSource.pitch = CalculatePitch(rpmPercent, layer);
			}
		}
	}

	float CalculateLayerBlend(float currentRPM, float minRPM, float maxRPM)
	{
		// Smooth blend with fade in/out zones
		float fadeZone = (maxRPM - minRPM) * 0.2f; // 20% fade zone
		
		if (currentRPM < minRPM)
		{
			return 0f;
		}
		else if (currentRPM < minRPM + fadeZone)
		{
			// Fade in
			return (currentRPM - minRPM) / fadeZone;
		}
		else if (currentRPM < maxRPM - fadeZone)
		{
			// Full volume
			return 1f;
		}
		else if (currentRPM < maxRPM)
		{
			// Fade out
			return (maxRPM - currentRPM) / fadeZone;
		}
		else
		{
			return 0f;
		}
	}

	float CalculatePitch(float rpmPercent, EngineLayer layer)
	{
		// Calculate pitch variation based on RPM
		float basePitch = Mathf.Lerp(MinPitch, MaxPitch, rpmPercent);
		
		// Add slight variation per layer for more realistic sound
		float layerVariation = 1f;
		if (layer == LowLayer) layerVariation = 0.95f;
		else if (layer == MedLayer) layerVariation = 1.0f;
		else if (layer == HighLayer) layerVariation = 1.05f;
		else if (layer == MaxRPMLayer) layerVariation = 1.1f;
		
		return basePitch * layerVariation;
	}

	void UpdateSlipSounds()
	{
		//Slip sound logic
		if (CarController.CurrentMaxSlip > MinSlipSound)
		{
			if (B.LayerSettings.BrakingGroundMask.LayerInMask (CarController.Wheels[CarController.CurrentMaxSlipWheelIndex].GetHit.collider.gameObject.layer))
			{
				SlipSource.clip = B.SoundSettings.GroundSlip;
			}
			else
			{
				SlipSource.clip = B.SoundSettings.AsphaltSlip;
			}

			if (!SlipSource.isPlaying)
			{
				SlipSource.Play ();
			}
			var slipVolumeProcent = CarController.CurrentMaxSlip / MaxSlipForSound;
			SlipSource.volume = Mathf.Lerp(SlipSource.volume, slipVolumeProcent * 0.5f, Time.deltaTime * 5f);
			SlipSource.pitch = Mathf.Clamp (slipVolumeProcent, 0.75f, 1);
		}
		else
		{
			if (SlipSource.isPlaying)
			{
				SlipSource.volume = Mathf.Lerp(SlipSource.volume, 0f, Time.deltaTime * 8f);
				if (SlipSource.volume < 0.01f)
				{
					SlipSource.Stop();
				}
			}
		}
	}

	void PlayBackfire ()
	{
		if (BackfireSource != null && EngineBackFireClip != null)
		{
			BackfireSource.PlayOneShot(EngineBackFireClip, 0.7f);
		}
	}
}
