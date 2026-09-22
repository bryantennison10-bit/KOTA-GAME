using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Main Menu UI — shows title, PLAY button, and QUIT button.
/// START RACE button now opens the Track Selection Screen.
/// Attach to a Canvas GameObject in MainMenu scene.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Names")]
    [Tooltip("Scene name for Track Selection screen (must be in Build Settings)")]
    [SerializeField] string trackSelectSceneName = "TrackSelect";

    [Tooltip("Fallback: direct race scene if no track select screen exists")]
    [SerializeField] string raceSceneName = "Kota_Race";

    [Header("UI References")]
    [SerializeField] Button startButton;
    [SerializeField] Button quitButton;
    [SerializeField] TextMeshProUGUI titleText;

    void Start()
    {
        if (titleText != null)
            titleText.text = "CAR RACING";

        if (startButton != null)
            startButton.onClick.AddListener(GoToTrackSelect);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
    }

    /// <summary>
    /// Opens the Track Selection Screen.
    /// If TrackSelect scene is not in Build Settings, falls back to Kota_Race.
    /// </summary>
    public void GoToTrackSelect()
    {
        // Try loading track select scene first
        try
        {
            SceneManager.LoadScene(trackSelectSceneName);
        }
        catch
        {
            // Fallback to direct race scene
            SceneManager.LoadScene(raceSceneName);
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
