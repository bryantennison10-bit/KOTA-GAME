using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class RaceEndGameStatisticsUI :MonoBehaviour
{
	[SerializeField] string MainMenuSceneName = "MainMenuScene";
	[SerializeField] Animator EndGameStatisticHolder;
	[SerializeField] Button RestartGameButton;
	[SerializeField] Button ExitToMainMenuButton;
	
	[Header("Full Result Panel")]
	[SerializeField] Button FullResultButton;
	[SerializeField] Button HideDetailsButton;
	[SerializeField] GameObject DetailedStatsPanel; // The panel containing Scroll View / Player stats

	[SerializeField] TextMeshProUGUI PositionText;

	[SerializeField] TextMeshProUGUI RaceTimeText;
	[SerializeField] TextMeshProUGUI PrevRaceTimeText;

	[SerializeField] TextMeshProUGUI BestLapText;
	[SerializeField] TextMeshProUGUI PrevBestLapText;

	[SerializeField] TextMeshProUGUI MoneyCaptionText;

	[SerializeField] Color ResultWorseColor;
	[SerializeField] Color ResultBetterColor;

	[SerializeField] List<RaceRatingPlayerUI> Players = new List<RaceRatingPlayerUI>();
	
	[Header("Player Background Styling")]
	[Tooltip("Background image/sprite for human player UI")]
	[SerializeField] Sprite HumanPlayerBackgroundSprite;
	
	[Tooltip("Text color for human player")]
	[SerializeField] Color HumanPlayerTextColor = Color.black;
	
	[Header("GameObjects to Disable on Race End")]
	[Tooltip("These GameObjects will be disabled when race ends")]
	[SerializeField] GameObject[] ObjectsToDisableOnRaceEnd;
	
	private bool isRaceEnded = false;

	GameController GameController { get { return GameController.Instance; } }
	RaceEntity RaceEntity { get { return GameController.RaceEntity as RaceEntity; } }
	CarStatistic PlayerStatistics { get { return RaceEntity.PlayerStatistics; } }

	public void Init ()
	{
		Debug.Log("[RaceEndGame] Init called!");
		
		if (ExitToMainMenuButton != null)
		{
			ExitToMainMenuButton.onClick.AddListener (Exit);
			Debug.Log("[RaceEndGame] Exit button listener added");
		}
		else
		{
			Debug.LogError("[RaceEndGame] ExitToMainMenuButton is NULL!");
		}
		
		GameController.OnEndGameAction += OnEndGame;

		if (WorldLoading.IsMultiplayer)
		{
			RestartGameButton.interactable = false;
			Debug.Log("[RaceEndGame] Restart button disabled (Multiplayer)");
		}
		else
		{
			if (RestartGameButton != null)
			{
				RestartGameButton.onClick.AddListener (RestartGame);
				Debug.Log("[RaceEndGame] Restart button listener added");
			}
			else
			{
				Debug.LogError("[RaceEndGame] RestartGameButton is NULL!");
			}
		}
		
		// Setup Full Result button
		if (FullResultButton != null)
		{
			FullResultButton.onClick.AddListener (ShowDetailedStats);
		}
		
		// Setup Hide button
		if (HideDetailsButton != null)
		{
			HideDetailsButton.onClick.AddListener (HideDetailedStats);
		}
		
		// Initially hide detailed stats panel
		if (DetailedStatsPanel != null)
		{
			DetailedStatsPanel.SetActive(false);
		}

		gameObject.SetActive (false);
	}

	string GetOrdinalSuffix(int position)
	{
		if (position <= 0) return position.ToString();
		
		string suffix;
		switch (position % 100)
		{
			case 11:
			case 12:
			case 13:
				suffix = "th";
				break;
			default:
				switch (position % 10)
				{
					case 1:
						suffix = "st";
						break;
					case 2:
						suffix = "nd";
						break;
					case 3:
						suffix = "rd";
						break;
					default:
						suffix = "th";
						break;
				}
				break;
		}
		
		return position + "<sup><size=50%>" + suffix + "</size></sup>";
	}
	
	void SetPlayerUITextColor(RaceRatingPlayerUI playerUI, Color textColor)
	{
		if (playerUI == null) return;
		
		// Get all TextMeshProUGUI components in the player UI
		var textComponents = playerUI.GetComponentsInChildren<TextMeshProUGUI>(true);
		foreach (var textComp in textComponents)
		{
			if (textComp != null)
			{
				textComp.color = textColor;
			}
		}
		
		// Also check for regular Text components
		var legacyTextComponents = playerUI.GetComponentsInChildren<Text>(true);
		foreach (var textComp in legacyTextComponents)
		{
			if (textComp != null)
			{
				textComp.color = textColor;
			}
		}
	}

	IEnumerator ShowEndGameCoroutine ()
	{
		if (!WorldLoading.HasLoadingParams)
		{
			yield break;
		}

		while (GameController.AllCars.Any(c => c != null && !c.PositioningCar.IsFinished))
		{
			yield return null;
		}

		RaceEntity.CheckRatingOfPlayers ();

		var orderedCarsStatistics = RaceEntity.CarsStatistics.OrderBy(c => c.TotalRaceTime).ToList();
		float firstPlayerTime = orderedCarsStatistics[0].TotalRaceTime;

		// Hide all player UIs first
		foreach (var p in Players)
		{
			if (p != null)
			{
				p.SetActive(false);
			}
		}

		// Assign UI to each player based on race position
		for (int i = 0; i < orderedCarsStatistics.Count; i++)
		{
			var carStat = orderedCarsStatistics[i];
			bool isHumanPlayer = carStat == RaceEntity.PlayerStatistics;
			
			// Check if we have enough player UIs
			if (i >= Players.Count)
			{
				Debug.LogWarning($"[RaceEndGame] Not enough player UI slots! Need {orderedCarsStatistics.Count}, have {Players.Count}");
				break;
			}
			
			RaceRatingPlayerUI playerUI = Players[i];
			
			if (playerUI == null)
			{
				continue;
			}

			// Activate the UI
			playerUI.SetActive(true);

			// Set background for human player only
			if (isHumanPlayer && HumanPlayerBackgroundSprite != null)
			{
				var bgImage = playerUI.GetComponent<Image>();
				if (bgImage == null)
				{
					// Try to find background image in first child
					if (playerUI.transform.childCount > 0)
					{
						bgImage = playerUI.transform.GetChild(0).GetComponent<Image>();
					}
				}
				
				if (bgImage != null)
				{
					// Human player - set special background sprite
					bgImage.sprite = HumanPlayerBackgroundSprite;
					bgImage.color = Color.white;
				}
			}
			
			// Set text color for human player only
			if (isHumanPlayer)
			{
				SetPlayerUITextColor(playerUI, HumanPlayerTextColor);
			}

			string raceTime = (i == 0) ? carStat.TotalRaceTime.ToStringTime() : 
			                  string.Format("+{0}", (carStat.TotalRaceTime - firstPlayerTime).ToStringTime());
			
			playerUI.UpdateData(carStat.PlayerName, i + 1, raceTime, carStat.CarName);
		}

		int money = 0;

		if (WorldLoading.HasLoadingParams) {
			var playerStatistics = RaceEntity.PlayerStatistics;
			var playerPosition = orderedCarsStatistics.IndexOf(RaceEntity.PlayerStatistics);
			var positionsCount = orderedCarsStatistics.Count;
			
			// Set player position text
			if (PositionText != null)
			{
				PositionText.text = GetOrdinalSuffix(playerPosition + 1);
			}
			
			money = (((float)(positionsCount - playerPosition) / (float)positionsCount) * WorldLoading.LoadingTrack.MoneyForFirstPlace).ToInt ();

			money = Mathf.RoundToInt(money * 0.01f) * 100; //* 0.01f and * 100, Rounding money to hundreds

			//If the first place is taken, then mark the track as completed
			if (playerPosition == 0)
			{
				PlayerProfile.SetTrackAsComplited (WorldLoading.LoadingTrack);
			}
		}

		//Inc money
		PlayerProfile.Money += money;

		var carCaption = WorldLoading.PlayerCar ? WorldLoading.PlayerCar.CarCaption : GameController.PlayerCar.gameObject.name;

		var prevBestRaceTime = PlayerProfile.GetRaceTimeForTrack(WorldLoading.LoadingTrack);
		var prevBestLapTime = PlayerProfile.GetBestLapForTrack(WorldLoading.LoadingTrack);

		float bestRaceTimeDiff = PlayerStatistics.TotalRaceTime - prevBestRaceTime;
		float bestLapTimeDiff = PlayerStatistics.BestLapTime - prevBestLapTime;

		bool prevRaceTimeIsZero = Mathf.Approximately(prevBestRaceTime, 0);
		bool prevLapTimeIsZero = Mathf.Approximately(prevBestLapTime, 0);

		//Get prev best of the race time result and save current if better.
		PrevRaceTimeText.text = string.Format ("{0}\n{1}{2}",
													prevBestRaceTime.ToStringTime (),
													bestRaceTimeDiff > 0 && !prevRaceTimeIsZero ? "+" : "-",
													bestRaceTimeDiff.ToStringTime ()
		);

		if (bestRaceTimeDiff < 0 || prevRaceTimeIsZero)
		{
			PlayerProfile.SetRaceTimeForTrack (WorldLoading.LoadingTrack, PlayerStatistics.TotalRaceTime);
			PrevRaceTimeText.color = ResultBetterColor;
		}
		else
		{
			PrevRaceTimeText.color = ResultWorseColor;
		}

		//Get prev best of the lap time result and save current if better.
		PrevBestLapText.text = string.Format ("{0}\n{1}{2}",
													prevBestLapTime.ToStringTime (),
													bestLapTimeDiff > 0 && !prevLapTimeIsZero ? "+" : "-",
													bestLapTimeDiff.ToStringTime ()
		);

		//Check race time
		if (bestLapTimeDiff < 0 || prevLapTimeIsZero)
		{
			PlayerProfile.SetBestLapForTrack (WorldLoading.LoadingTrack, PlayerStatistics.BestLapTime);
			PrevBestLapText.color = ResultBetterColor;
		}
		else
		{
			PrevBestLapText.color = ResultWorseColor;
		}


		PlayerProfile.RaceTime += Mathf.RoundToInt (PlayerStatistics.TotalRaceTime);

		//Get prev total score best result and save current if better.
		var distance = (int)PositioningSystem.PositioningAndAiPath.Length * WorldLoading.LapsCount;
		PlayerProfile.TotalDistance += distance;

		//Show on screen current statistics
		MoneyCaptionText.text = string.Format("+${0}", money);
		RaceTimeText.text = PlayerStatistics.TotalRaceTime.ToStringTime ();
		BestLapText.text = PlayerStatistics.BestLapTime.ToStringTime ();
	}

	void OnEndGame ()
	{
		isRaceEnded = true;
		gameObject.SetActive (true);
		
		ExitToMainMenuButton.Select ();
		EndGameStatisticHolder.SetTrigger (C.ShowTrigger);
		StartCoroutine (ShowEndGameCoroutine ());
		
		// Immediately and aggressively disable specified GameObjects
		DisableSpecifiedGameObjects();
	}
	
	void LateUpdate()
	{
		// Keep objects disabled every frame while race is ended
		if (isRaceEnded)
		{
			DisableSpecifiedGameObjects();
		}
	}
	
	void DisableSpecifiedGameObjects()
	{
		if (ObjectsToDisableOnRaceEnd != null && ObjectsToDisableOnRaceEnd.Length > 0)
		{
			foreach (var obj in ObjectsToDisableOnRaceEnd)
			{
				if (obj != null)
				{
					// Force disable - don't check if already disabled to avoid flicker
					if (obj.activeSelf)
					{
						obj.SetActive(false);
					}
					
					// Disable all components that might show UI
					var animators = obj.GetComponentsInChildren<Animator>(true);
					foreach (var anim in animators)
					{
						if (anim != null && anim.enabled)
						{
							anim.enabled = false;
						}
					}
					
					var canvasGroups = obj.GetComponentsInChildren<CanvasGroup>(true);
					foreach (var cg in canvasGroups)
					{
						if (cg != null)
						{
							cg.alpha = 0;
							cg.interactable = false;
							cg.blocksRaycasts = false;
						}
					}
				}
			}
		}
	}
	
	IEnumerator KeepDisabledCoroutine()
	{
		// Not needed anymore - using LateUpdate instead
		yield break;
	}
	
	IEnumerator DisableGameObjectsCoroutine()
	{
		// This method is now replaced by DisableSpecifiedGameObjects() in LateUpdate
		yield break;
	}

	void RestartGame ()
	{
		Debug.Log("[RaceEndGame] Restart button clicked!");
		isRaceEnded = false; // Stop LateUpdate from disabling
		LoadingScreenUI.ReloadCurrentScene ();
	}

	void Exit ()
	{
		Debug.Log("[RaceEndGame] Exit button clicked!");
		isRaceEnded = false; // Stop LateUpdate from disabling
		LoadingScreenUI.LoadScene (MainMenuSceneName);
	}
	
	void ShowDetailedStats ()
	{
		if (DetailedStatsPanel != null)
		{
			DetailedStatsPanel.SetActive(true);
			Debug.Log("[RaceEndGame] Showing detailed statistics panel");
		}
		
		// Optionally hide the Full Result button itself
		if (FullResultButton != null)
		{
			FullResultButton.gameObject.SetActive(false);
		}
	}
	
	void HideDetailedStats ()
	{
		if (DetailedStatsPanel != null)
		{
			DetailedStatsPanel.SetActive(false);
			Debug.Log("[RaceEndGame] Hiding detailed statistics panel");
		}
		
		// Show Full Result button again
		if (FullResultButton != null)
		{
			FullResultButton.gameObject.SetActive(true);
		}
	}

	void OnDestroy ()
	{
		if (GameController.Instance != null)
		{
			GameController.OnEndGameAction -= OnEndGame;
		}
	}
}
