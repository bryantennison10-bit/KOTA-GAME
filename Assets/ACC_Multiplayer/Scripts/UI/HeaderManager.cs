using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Photon.Pun;

/// <summary>
/// Manages the header UI with settings and home buttons
/// Settings button shows only on main menu
/// Home button shows on other windows (SelectTrack, SelectCar, etc.) and returns to main menu
/// </summary>
public class HeaderManager : MonoBehaviour
{
    [Header("Header Buttons")]
    [Tooltip("Settings button - visible only on main menu")]
    [SerializeField] private Button settingsButton;
    
    [Tooltip("Home button - visible on sub-windows to return to main menu")]
    [SerializeField] private Button homeButton;
    
    [Header("Windows Configuration")]
    [Tooltip("The main menu window reference")]
    [SerializeField] private Window mainMenuWindow;
    
    [Tooltip("Career panel GameObject - home button will show this")]
    [SerializeField] private GameObject careerPanelGameObject;
    
    [Tooltip("Footer tab manager to update selected tab")]
    [SerializeField] private FooterTabManager footerTabManager;
    
    [Tooltip("Career tab index in footer (default: 4)")]
    [SerializeField] private int careerTabIndex = 4;
    
    [Tooltip("Settings window to open when settings button is clicked")]
    [SerializeField] private Window settingsWindow;
    
    [Header("Window Types")]
    [Tooltip("Window types where home button should be shown (e.g., SelectTrackUI, SelectCarMenuUI)")]
    [SerializeField] private List<string> showHomeButtonForWindowTypes = new List<string> 
    { 
        "SelectTrackUI", 
        "SelectCarMenuUI",
        "LobbyManager",
        "SettingsUI",
        "BestResultsUI"
    };

    private void Awake()
    {
        // Subscribe to window events
        WindowsController.OnWindowOpened += OnWindowOpened;
        WindowsController.OnWindowClosed += OnWindowClosed;
        
        // Setup button listeners
        if (settingsButton != null)
        {
            settingsButton.onClick.AddListener(OnSettingsButtonClicked);
        }
        
        if (homeButton != null)
        {
            homeButton.onClick.AddListener(OnHomeButtonClicked);
        }
        
        // Initial state - show settings, hide home (main menu is default)
        UpdateHeaderButtons(null);
    }

    private void OnDestroy()
    {
        // Unsubscribe from events
        WindowsController.OnWindowOpened -= OnWindowOpened;
        WindowsController.OnWindowClosed -= OnWindowClosed;
        
        // Remove button listeners
        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveListener(OnSettingsButtonClicked);
        }
        
        if (homeButton != null)
        {
            homeButton.onClick.RemoveListener(OnHomeButtonClicked);
        }
    }

    /// <summary>
    /// Called when a window is opened
    /// </summary>
    private void OnWindowOpened(Window window)
    {
        UpdateHeaderButtons(window);
    }

    /// <summary>
    /// Called when a window is closed
    /// </summary>
    private void OnWindowClosed(Window window)
    {
        // Get the current window from WindowsController
        Window currentWindow = WindowsController.Instance != null ? WindowsController.Instance.CurrentWindow : null;
        UpdateHeaderButtons(currentWindow);
    }

    /// <summary>
    /// Updates the visibility of header buttons based on current window
    /// </summary>
    private void UpdateHeaderButtons(Window currentWindow)
    {
        bool isOnMainMenu = IsMainMenu(currentWindow);
        
        // Show settings button only on main menu
        if (settingsButton != null)
        {
            settingsButton.gameObject.SetActive(isOnMainMenu);
        }
        
        // Show home button on sub-windows where it should be visible
        if (homeButton != null)
        {
            bool shouldShowHomeButton = !isOnMainMenu && ShouldShowHomeButton(currentWindow);
            homeButton.gameObject.SetActive(shouldShowHomeButton);
        }
    }

    /// <summary>
    /// Checks if the current window is the main menu
    /// </summary>
    private bool IsMainMenu(Window window)
    {
        if (window == null)
        {
            return true; // Consider null as main menu (initial state)
        }
        
        // Check if it's the main menu window
        if (mainMenuWindow != null && window == mainMenuWindow)
        {
            return true;
        }
        
        // Check by type name
        string windowType = window.GetType().Name;
        return windowType == "MainMenuUI";
    }

    /// <summary>
    /// Checks if home button should be shown for the given window
    /// </summary>
    private bool ShouldShowHomeButton(Window window)
    {
        if (window == null)
        {
            return false;
        }
        
        string windowType = window.GetType().Name;
        return showHomeButtonForWindowTypes.Contains(windowType);
    }

    /// <summary>
    /// Called when settings button is clicked
    /// </summary>
    private void OnSettingsButtonClicked()
    {
        if (settingsWindow != null && WindowsController.Instance != null)
        {
            WindowsController.Instance.OpenWindow(settingsWindow);
        }
        else
        {
            Debug.LogWarning("HeaderManager: Settings window is not assigned or WindowsController is null");
        }
    }

    /// <summary>
    /// Called when home button is clicked - shows career panel
    /// </summary>
    private void OnHomeButtonClicked()
    {
        Debug.Log("[HeaderManager] Home button clicked - showing Career panel");
        
        // If in multiplayer lobby and in a room, leave the room first
        if (PhotonNetwork.IsConnected && PhotonNetwork.InRoom)
        {
            Debug.Log("[HeaderManager] Leaving Photon room before showing Career panel");
            PhotonNetwork.LeaveRoom();
        }
        
        if (WindowsController.Instance != null)
        {
            // First close all windows and return to main menu
            WindowsController.Instance.BackToMainMenu();
            
            // Switch to career tab
            if (footerTabManager != null)
            {
                footerTabManager.SelectTab(careerTabIndex);
                Debug.Log($"[HeaderManager] Career tab selected (index: {careerTabIndex})");
            }
            else
            {
                Debug.LogWarning("[HeaderManager] FooterTabManager is not assigned");
                
                // Fallback: manually activate career panel if footer manager is not assigned
                if (careerPanelGameObject != null)
                {
                    careerPanelGameObject.SetActive(true);
                    Debug.Log("[HeaderManager] Career panel activated (fallback)");
                }
            }
        }
        else
        {
            Debug.LogWarning("HeaderManager: WindowsController is null");
        }
    }

    /// <summary>
    /// Public method to manually update header state (can be called from other scripts if needed)
    /// </summary>
    public void RefreshHeaderState()
    {
        Window currentWindow = WindowsController.Instance != null ? WindowsController.Instance.CurrentWindow : null;
        UpdateHeaderButtons(currentWindow);
    }
}
