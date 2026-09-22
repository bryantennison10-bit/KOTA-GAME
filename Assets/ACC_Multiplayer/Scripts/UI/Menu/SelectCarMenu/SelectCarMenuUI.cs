using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using GameBalance;
using TMPro;

/// <summary>
/// Select car menu.
/// </summary>
public class SelectCarMenuUI :WindowWithShopLogic
{
	[SerializeField] Button SetNextCarButton;
	[SerializeField] Button SetPrevCarButton;
	[SerializeField] TextMeshProUGUI CarCaptionText;
	[SerializeField] Transform CarPosition;
	[SerializeField] CarParamsUI CarParammsPanel;
	[SerializeField] CarSetColorUI CarSetColorPanel;
	[SerializeField] Button SelectParamsPanelButton;
	[SerializeField] Button SelectColorPanelButton;

	[SerializeField] Transform SelectedButtonBackground;
	[SerializeField] RectTransform ShownPanelPos;
	[SerializeField] RectTransform HiddenPanelPos;
	[SerializeField] float MovePanelsSpeed;

	bool IsMultiplayer;
	int CurrentCarIndex;
	CarPreset SelectedCar;
	GameObject CarInScene;
	Coroutine MovePanelsCoroutine;
	bool SubmitIsPressed = true;
	bool HorizontalIsPressed = true;

	List<CarPreset> Cars { get { return WorldLoading.IsMultiplayer? B.MultiplayerSettings.AvailableCarsForMultiplayer: WorldLoading.AvailableCars; } }
	public Action<CarPreset> OnSelectCarAction { get; set; }

	protected override void Awake ()
	{

		SetNextCarButton.onClick.AddListener (NextCar);
		SetPrevCarButton.onClick.AddListener (PrevCar);

		SelectParamsPanelButton.onClick.AddListener (OnSelectParamsPanel);
		SelectColorPanelButton.onClick.AddListener (OnSelectColorPanel);
	}

	private void OnEnable()
	{
		if (IsMultiplayer != WorldLoading.IsMultiplayer)
		{
			IsMultiplayer = WorldLoading.IsMultiplayer;
			CurrentCarIndex = 0;
		}
		SelectCar (Cars[CurrentCarIndex]);
	}

	private IEnumerator Start ()
	{
		yield return null;
		OnSelectParamsPanel ();
	}

	void Update ()
	{
		if (WindowsController.Instance.CurrentWindow != this)
		{
			return;
		}

		float horizontal = Input.GetAxis("Horizontal");

		if (!Mathf.Approximately(horizontal, 0))
		{
			if (!HorizontalIsPressed)
			{
				if (horizontal > 0)
				{
					NextCar ();
				}
				else
				{
					PrevCar ();
				}
			}
			HorizontalIsPressed = true;
		}
		else
		{
			HorizontalIsPressed = false;
		}

		if (!Mathf.Approximately (Input.GetAxis ("Submit"), 0))
		{
			if (!SubmitIsPressed && SelectButton.interactable)
			{
				SelectButton.onClick.Invoke ();
			}
			SubmitIsPressed = true;
		}
		else
		{
			SubmitIsPressed = false;
		}
	}

	void SelectCar (CarPreset newCar)
	{
		if (CarInScene)
		{
			Destroy (CarInScene.gameObject);
		}

		CarCaptionText.text = newCar.CarCaption;
		SelectedCar = newCar;
		RefreshButtonState (newCar);

		var prefabRef = newCar.CarPrefabForSelectMenu;

		if (prefabRef == null)
		{
			prefabRef = newCar.CarPrefab.gameObject;
		}

		CarInScene = GameObject.Instantiate (prefabRef, CarPosition.position, CarPosition.rotation);
		CarInScene.transform.SetParent(CarPosition, true); // Parent to CarPosition
		
		Debug.Log($"[SelectCarMenu] Spawned car: {newCar.CarCaption} at position: {CarInScene.transform.position}");

		// Disable physics on preview car so it doesn't sink
		var carController = CarInScene.GetComponent<CarController>();
		if (carController != null)
		{
			carController.enabled = false;
		}

		var rigidbody = CarInScene.GetComponent<Rigidbody>();
		if (rigidbody != null)
		{
			rigidbody.isKinematic = true;
		}

		// Ensure car is on visible layer
		SetLayerRecursively(CarInScene, 0); // Set to Default layer (0)

	// Notify static camera about the new car
	var staticCamera = FindObjectOfType<StaticCarShowcase>();
	if (staticCamera != null)
	{
		staticCamera.SetCarTarget(CarInScene.transform);
		Debug.Log($"[SelectCarMenu] Static camera updated with car: {newCar.CarCaption}");
	}
	else
	{
		Debug.LogWarning($"[SelectCarMenu] StaticCarShowcase not found in scene!");
	}

	CarParammsPanel.SelectCar (newCar);
	CarSetColorPanel.SelectCar (newCar, CarInScene.GetComponent<ISetColor> ());
}

protected override void OnSelect ()
{
	WorldLoading.PlayerCar = SelectedCar;

	if (OnSelectCarAction != null)
	{
		OnSelectCarAction.SafeInvoke (SelectedCar);
	}
	else
	{
		WorldLoading.IsMultiplayer = false;
		LoadingScreenUI.LoadScene (WorldLoading.LoadingTrack.SceneName, WorldLoading.RegimeSettings.RegimeSceneName);
	}
}

void NextCar ()
{
	CurrentCarIndex = MathExtentions.LoopClamp (CurrentCarIndex + 1, 0, (Cars.Count));
	SelectCar (Cars[CurrentCarIndex]);
}

void PrevCar ()
{
	CurrentCarIndex = MathExtentions.LoopClamp (CurrentCarIndex - 1, 0, (Cars.Count));
	SelectCar (Cars[CurrentCarIndex]);
}

public override void Open ()
{
	SubmitIsPressed = true;
	OnSelectCarAction = null;
	
	// Disable CameraInMainMenu rotation - use FreeLookCarShowcase instead
	// CameraInMainMenu.Instance.SetCarSelectMenu (true);
	
	// Hide the garage car when opening select car menu (both single player and multiplayer)
	var garageSpawner = FindObjectOfType<GarageCarSpawner>();
	if (garageSpawner != null)
	{
		var spawnedCar = garageSpawner.GetSpawnedCar();
		if (spawnedCar != null)
		{
			spawnedCar.SetActive(false);
		}
	}
	
	// Use static showcase for select car menu (fixed angle, no movement)
	var staticShowcase = FindObjectOfType<StaticCarShowcase>();
	var freeLookShowcase = FindObjectOfType<FreeLookCarShowcase>();
	var cinematicShowcase = FindObjectOfType<CinematicCarShowcase>();
	
	if (staticShowcase != null)
	{
		staticShowcase.enabled = true;
	}
	if (freeLookShowcase != null)
	{
		freeLookShowcase.enabled = false;
	}
	if (cinematicShowcase != null)
	{
		cinematicShowcase.enabled = false;
	}
	
	base.Open ();
	}

	public override void Close ()
	{
	Debug.Log("[SelectCarMenu] Close() method called");
	
	// FIRST: Destroy the car that was spawned in SelectCarMenu
	if (CarInScene != null)
	{
		Debug.Log($"[SelectCarMenu Close] Destroying CarInScene: {CarInScene.name}");
		Destroy(CarInScene);
		CarInScene = null;
	}
		
	// FORCE return to cinematic mode when closing select car menu
	// Disable static and free look showcases
	var staticShowcase = FindObjectOfType<StaticCarShowcase>();
	var freeLookShowcase = FindObjectOfType<FreeLookCarShowcase>();
	var cinematicShowcase = FindObjectOfType<CinematicCarShowcase>();
	var garageSpawner = FindObjectOfType<GarageCarSpawner>();
	
	Debug.Log($"[SelectCarMenu Close] StaticShowcase found: {staticShowcase != null}, FreeLook found: {freeLookShowcase != null}, Cinematic found: {cinematicShowcase != null}");
	
	if (staticShowcase != null)
	{
		Debug.Log($"[SelectCarMenu Close] Disabling StaticCarShowcase - currently enabled: {staticShowcase.enabled}");
		staticShowcase.enabled = false;
		Debug.Log($"[SelectCarMenu Close] StaticCarShowcase disabled - now enabled: {staticShowcase.enabled}");
	}
	else
	{
		Debug.LogWarning("[SelectCarMenu Close] StaticCarShowcase not found!");
	}
	
	if (freeLookShowcase != null)
	{
		freeLookShowcase.enabled = false;
	}
	
	// Use CarShowcaseManager to properly handle mode switching
	var showcaseManager = FindObjectOfType<CarShowcaseManager>();
	
	// Ensure cinematic showcase has proper car target before switching mode
	if (cinematicShowcase != null)
	{
		// For single player, wait for garage car refresh then update target
		if (!WorldLoading.IsMultiplayer && garageSpawner != null)
		{
			// First refresh the garage car
			garageSpawner.RefreshSpawnedCar();
			
			// Then set it as target for cinematic camera
			var spawnedCar = garageSpawner.GetSpawnedCar();
			if (spawnedCar != null)
			{
				cinematicShowcase.SetTarget(spawnedCar.transform);
			}
		}
	}
	
	// Now set cinematic mode via manager (this will enable cinematic showcase)
	if (showcaseManager != null)
	{
		showcaseManager.SetMode(CarShowcaseManager.ShowcaseMode.Cinematic);
		Debug.Log("[SelectCarMenu Close] CarShowcaseManager.SetMode(Cinematic) called");
	}
	else
	{
		// Fallback: manually enable cinematic if no manager found
		if (cinematicShowcase != null)
		{
			cinematicShowcase.enabled = true;
			Debug.Log($"[SelectCarMenu Close] CinematicCarShowcase manually enabled - now enabled: {cinematicShowcase.enabled}");
		}
		else
		{
			Debug.LogWarning("[SelectCarMenu Close] CinematicCarShowcase not found!");
		}
	}
	
	// Show/refresh the garage car based on mode
	if (!WorldLoading.IsMultiplayer)
	{
		// Single player: Already refreshed above before enabling cinematic
		// No need to refresh again
	}
	else
	{
		// Multiplayer: Keep the garage car (don't clear it)
		// The InRoomUI.OnSelectCar already refreshed it with the selected car
		Debug.Log("[SelectCarMenu Close] Multiplayer mode - keeping garage car visible");
	}
	
	base.Close ();
}

public void OnSelectParamsPanel ()
{
	SelectParamsPanelButton.interactable = false;
	SelectColorPanelButton.interactable = true;

	// Panel animation disabled for manual UI editing
	/*
		if (MovePanelsCoroutine != null)
		{
			StopCoroutine (MovePanelsCoroutine);
			MovePanelsCoroutine = null;
		}

		MovePanelsCoroutine = StartCoroutine (DoShowPanel (CarParammsPanel.transform, CarSetColorPanel.transform, SelectParamsPanelButton.transform.localPosition));
		*/
		
		// Simple show/hide instead
		if (CarParammsPanel != null) CarParammsPanel.gameObject.SetActive(true);
		if (CarSetColorPanel != null) CarSetColorPanel.gameObject.SetActive(false);
	}

	public void OnSelectColorPanel ()
	{
		SelectParamsPanelButton.interactable = true;
		SelectColorPanelButton.interactable = false;

		// Panel animation disabled for manual UI editing
		/*
		if (MovePanelsCoroutine != null)
		{
			StopCoroutine (MovePanelsCoroutine);
			MovePanelsCoroutine = null;
		}

		MovePanelsCoroutine = StartCoroutine (DoShowPanel (CarSetColorPanel.transform, CarParammsPanel.transform, SelectColorPanelButton.transform.localPosition));
		*/
		
		// Simple show/hide instead
		if (CarSetColorPanel != null) CarSetColorPanel.gameObject.SetActive(true);
		if (CarParammsPanel != null) CarParammsPanel.gameObject.SetActive(false);
	}

	IEnumerator DoShowPanel (Transform showPanel, Transform hidePanel, Vector3 newSelectedBackgroundPos)
	{
		while (!Mathf.Approximately (showPanel.position.y, ShownPanelPos.position.y) ||
				!Mathf.Approximately (hidePanel.position.y, HiddenPanelPos.position.y) ||
				!Mathf.Approximately (SelectedButtonBackground.transform.position.x, newSelectedBackgroundPos.x)
		)
		{
			yield return null;
			showPanel.position = Vector3.Lerp (showPanel.position, ShownPanelPos.position, Time.deltaTime * MovePanelsSpeed);
			hidePanel.position = Vector3.Lerp (hidePanel.position, HiddenPanelPos.position, Time.deltaTime * MovePanelsSpeed);
			SelectedButtonBackground.localPosition = Vector3.Lerp (SelectedButtonBackground.localPosition, newSelectedBackgroundPos, Time.deltaTime * MovePanelsSpeed);
		}
	}

	private void OnDisable ()
	{
	Debug.Log("[SelectCarMenu] OnDisable() called");
	
	// Force disable StaticCarShowcase when this window is disabled
	var staticShowcase = FindObjectOfType<StaticCarShowcase>();
	if (staticShowcase != null && staticShowcase.enabled)
	{
		Debug.Log("[SelectCarMenu OnDisable] Force disabling StaticCarShowcase");
		staticShowcase.enabled = false;
	}
	
	StopAllCoroutines ();
}

// Helper method to set layer recursively
void SetLayerRecursively(GameObject obj, int layer)
{
	if (obj == null) return;
	
	obj.layer = layer;
	foreach (Transform child in obj.transform)
	{
		SetLayerRecursively(child.gameObject, layer);
	}
}
}
