using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages footer tabs and their associated panels
/// Handles tab selection, panel visibility, and hover effects
/// </summary>
public class FooterTabManager : MonoBehaviour
{
    [System.Serializable]
    public class TabData
    {
        [Tooltip("The tab button (should have FooterTab component)")]
        public FooterTab tab;
        
        [Tooltip("The panel to show when this tab is selected")]
        public GameObject panel;
        
        [Tooltip("Tab name for debugging")]
        public string tabName;
        
        [Tooltip("If true, this panel won't be hidden when switching tabs (always visible)")]
        public bool keepPanelAlwaysActive = false;
        
        [Header("Lock Settings")]
        [Tooltip("If true, this tab will be locked and cannot be selected")]
        public bool isLocked = false;
        
        [Tooltip("Image component to show lock icon (will be enabled/disabled)")]
        public UnityEngine.UI.Image lockIconImage;
        
        [Tooltip("Sprite to display as lock icon")]
        public Sprite lockSprite;
    }

    [Header("Tab Configuration")]
    [SerializeField] private List<TabData> tabs = new List<TabData>();
    
    [Header("Default Tab")]
    [Tooltip("Index of the tab to be selected at start (0-based)")]
    [SerializeField] private int defaultTabIndex = 4; // Career tab (5th tab)

    [Header("Footer Visibility")]
    [Tooltip("Windows where the footer should be hidden (e.g., SelectTrack, SelectCar)")]
    [SerializeField] private List<string> hideFooterForWindowTypes = new List<string> { "SelectTrackUI", "SelectCarMenuUI" };

    private FooterTab currentSelectedTab;
    private GameObject footerRoot;

    private void Awake()
    {
        // Get reference to the footer GameObject (this component's GameObject)
        footerRoot = gameObject;

        // Subscribe to window events
        WindowsController.OnWindowOpened += OnWindowOpened;
        WindowsController.OnWindowClosed += OnWindowClosed;

        // Initialize all tabs
        for (int i = 0; i < tabs.Count; i++)
        {
            if (tabs[i].tab != null)
            {
                // Set the tab manager reference and lock state
                tabs[i].tab.Initialize(this, i);
                tabs[i].tab.SetLocked(tabs[i].isLocked);
                
                // Show/hide lock icon and set sprite
                if (tabs[i].lockIconImage != null)
                {
                    tabs[i].lockIconImage.enabled = tabs[i].isLocked;
                    if (tabs[i].lockSprite != null)
                    {
                        tabs[i].lockIconImage.sprite = tabs[i].lockSprite;
                    }
                }
                
                // Hide all panels initially (except those marked as always active)
                if (tabs[i].panel != null)
                {
                    if (tabs[i].keepPanelAlwaysActive)
                    {
                        tabs[i].panel.SetActive(true); // Keep always-active panels visible
                    }
                    else
                    {
                        tabs[i].panel.SetActive(false);
                    }
                }
            }
        }

        // Select the default tab after initialization
        if (defaultTabIndex >= 0 && defaultTabIndex < tabs.Count)
        {
            SelectTab(defaultTabIndex);
        }
        else
        {
            Debug.LogWarning($"Invalid default tab index: {defaultTabIndex}. Total tabs: {tabs.Count}");
        }
    }

    /// <summary>
    /// Selects a tab by index
    /// </summary>
    public void SelectTab(int index)
    {
        if (index < 0 || index >= tabs.Count)
        {
            Debug.LogWarning($"Invalid tab index: {index}");
            return;
        }
        
        // Check if tab is locked
        if (tabs[index].isLocked)
        {
            Debug.Log($"Tab '{tabs[index].tabName}' is locked and cannot be selected.");
            return;
        }

        // Close any open WindowsController windows (like Settings) when switching tabs
        if (WindowsController.Instance != null && WindowsController.Instance.HasWindowsHistory)
        {
            WindowsController.Instance.OnBack();
        }

        // Deselect current tab
        if (currentSelectedTab != null)
        {
            currentSelectedTab.Deselect();
        }

        // Hide all panels (except those marked as always active)
        foreach (var tabData in tabs)
        {
            if (tabData.panel != null && !tabData.keepPanelAlwaysActive)
            {
                tabData.panel.SetActive(false);
            }
        }

        // Select new tab
        TabData selectedTabData = tabs[index];
        if (selectedTabData.tab != null)
        {
            selectedTabData.tab.Select();
            currentSelectedTab = selectedTabData.tab;
        }

        // Show selected panel
        if (selectedTabData.panel != null)
        {
            selectedTabData.panel.SetActive(true);
        }

        Debug.Log($"Tab selected: {selectedTabData.tabName}");
    }

    /// <summary>
    /// Gets the currently selected tab
    /// </summary>
    public FooterTab GetCurrentTab()
    {
        return currentSelectedTab;
    }

    /// <summary>
    /// Called when a window is opened
    /// </summary>
    private void OnWindowOpened(Window window)
    {
        if (window == null) return;

        string windowType = window.GetType().Name;
        
        // Check if this window type should hide the footer
        if (hideFooterForWindowTypes.Contains(windowType))
        {
            footerRoot.SetActive(false);
            
            // Also hide all tab panels (except those marked as always active)
            foreach (var tabData in tabs)
            {
                if (tabData.panel != null && !tabData.keepPanelAlwaysActive)
                {
                    tabData.panel.SetActive(false);
                }
            }
            
            Debug.Log($"Footer and tab panels hidden for window: {windowType}");
        }

        // Disable GarageCarSpawner when SelectCar window opens
        if (windowType == "SelectCarMenuUI")
        {
            var garageSpawner = FindObjectOfType<GarageCarSpawner>();
            if (garageSpawner != null)
            {
                garageSpawner.enabled = false;
                
                // Hide the spawned garage car
                var spawnedCar = garageSpawner.GetSpawnedCar();
                if (spawnedCar != null)
                {
                    spawnedCar.SetActive(false);
                    Debug.Log("Garage car hidden for SelectCar window");
                }
            }
        }
    }

    /// <summary>
    /// Called when a window is closed
    /// </summary>
    private void OnWindowClosed(Window window)
    {
        if (window == null) return;

        string closedWindowType = window.GetType().Name;
        
        // Check what window we're going back to
        Window currentWindow = WindowsController.Instance != null ? WindowsController.Instance.CurrentWindow : null;
        string currentWindowType = currentWindow != null ? currentWindow.GetType().Name : "";
        
        Debug.Log($"[FooterTabManager] Window closed: {closedWindowType}, returning to: {currentWindowType}");
        
        // Only show footer if the window we're returning to doesn't hide footer
        if (hideFooterForWindowTypes.Contains(closedWindowType))
        {
            // Check if current window (the one we're going back to) should also hide footer
            if (!hideFooterForWindowTypes.Contains(currentWindowType) && !string.IsNullOrEmpty(currentWindowType))
            {
                footerRoot.SetActive(true);
                
                // Restore the selected tab's panel
                if (currentSelectedTab != null)
                {
                    for (int i = 0; i < tabs.Count; i++)
                    {
                        if (tabs[i].tab == currentSelectedTab && tabs[i].panel != null)
                        {
                            tabs[i].panel.SetActive(true);
                            Debug.Log($"[FooterTabManager] Restored panel for tab: {tabs[i].tabName}");
                            break;
                        }
                    }
                }
                
                Debug.Log($"[FooterTabManager] Footer shown, returning to: {currentWindowType}");
                
                // Reset camera blur when returning to main menu
                if (CameraInMainMenu.Instance != null)
                {
                    CameraInMainMenu.Instance.SetCarSelectMenu(false);
                }
            }
            else
            {
                Debug.Log($"[FooterTabManager] Footer stays hidden for window: {currentWindowType}");
            }
        }

        // Re-enable GarageCarSpawner only when going back to main menu (not SelectTrack or multiplayer)
        if (closedWindowType == "SelectCarMenuUI")
        {
            // Only show garage car if we're going back to MainMenuUI (NOT SelectTrack, NOT multiplayer lobby)
            bool shouldShowGarageCar = currentWindowType == "MainMenuUI";
            
            if (shouldShowGarageCar)
            {
                var garageSpawner = FindObjectOfType<GarageCarSpawner>();
                if (garageSpawner != null)
                {
                    garageSpawner.enabled = true;
                    
                    // Show the spawned garage car again
                    var spawnedCar = garageSpawner.GetSpawnedCar();
                    if (spawnedCar != null)
                    {
                        spawnedCar.SetActive(true);
                        Debug.Log("[FooterTabManager] Garage car shown after SelectCar window closed - going to MainMenu");
                    }
                }
            }
            else
            {
                Debug.Log($"[FooterTabManager] Keeping garage car hidden, going to: {currentWindowType}");
            }
        }
    }

    private void OnDestroy()
    {
        // Unsubscribe from events to prevent memory leaks
        WindowsController.OnWindowOpened -= OnWindowOpened;
        WindowsController.OnWindowClosed -= OnWindowClosed;
    }
}
