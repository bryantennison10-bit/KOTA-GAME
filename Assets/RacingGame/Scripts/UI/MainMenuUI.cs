using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Main Menu UI — shows title and START button.
/// Attach to a Canvas GameObject in MainMenu scene.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Names")]
    [Tooltip("Exact name of your race scene (must be in Build Settings)")]
    [SerializeField] string raceSceneName = "RaceScene";

    [Header("UI References")]
    [SerializeField] Button startButton;
    [SerializeField] Button quitButton;
    [SerializeField] TextMeshProUGUI titleText;

    void Start()
    {
        if (titleText != null)
            titleText.text = "CAR RACING";

        if (startButton != null)
            startButton.onClick.AddListener(StartRace);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitGame);
    }

    public void StartRace()
    {
        SceneManager.LoadScene(raceSceneName);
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
