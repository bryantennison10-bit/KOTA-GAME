using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// In-Game pause/back-to-menu controller.
/// Attach to InGame UI Canvas.
/// </summary>
public class InGameMenuController : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] string mainMenuSceneName = "MainMenu";

    [Header("UI")]
    [SerializeField] GameObject pausePanel;
    [SerializeField] Button     resumeButton;
    [SerializeField] Button     mainMenuButton;

    bool isPaused = false;

    void Start()
    {
        if (pausePanel  != null) pausePanel.SetActive(false);
        if (resumeButton   != null) resumeButton.onClick.AddListener(Resume);
        if (mainMenuButton != null) mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    void Update()
    {
        // ESC key — new Input System
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    public void TogglePause()
    {
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(isPaused);
    }

    public void Resume()
    {
        isPaused       = false;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
