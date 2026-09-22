using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Settings UI Manager - Handles tab switching and panel management for Settings UI
/// </summary>
public class SettingsUIManager : MonoBehaviour
{
    [System.Serializable]
    public class TabPanelPair
    {
        public Button tabButton;
        public GameObject panel;
        [Tooltip("Background image of the tab that changes on selection")]
        public Image tabBackground;
        [Tooltip("Text component of the tab (TextMeshProUGUI or Text)")]
        public TextMeshProUGUI tabText;
    }

    [Header("Tab Settings")]
    [SerializeField] List<TabPanelPair> tabPanels = new List<TabPanelPair>();
    
    [Header("Background Sprites")]
    [Tooltip("Sprite for selected tab background")]
    [SerializeField] Sprite selectedTabSprite;
    
    [Tooltip("Sprite for unselected tab background (white)")]
    [SerializeField] Sprite unselectedTabSprite;

    [Header("Background Colors (Optional - if not using sprites)")]
    [SerializeField] Color selectedTabColor = Color.yellow;
    [SerializeField] Color unselectedTabColor = Color.white;

    [Header("Text Colors")]
    [Tooltip("Text color for selected tab")]
    [SerializeField] Color selectedTextColor = Color.black;
    [Tooltip("Text color for unselected tab")]
    [SerializeField] Color unselectedTextColor = Color.white;

    [Header("Options")]
    [SerializeField] bool useSprites = true;
    [SerializeField] int defaultTabIndex = 0;

    private int currentTabIndex = -1;

    void Start()
    {
        // Setup button listeners
        for (int i = 0; i < tabPanels.Count; i++)
        {
            int index = i; // Capture index for closure
            if (tabPanels[i].tabButton != null)
            {
                // Remove all existing listeners first
                tabPanels[i].tabButton.onClick.RemoveAllListeners();
                tabPanels[i].tabButton.onClick.AddListener(() => SelectTab(index));
                Debug.Log($"Button listener added for tab {index}: {tabPanels[i].tabButton.name}");
            }
            else
            {
                Debug.LogWarning($"Tab button at index {i} is null!");
            }
        }

        // Select default tab
        SelectTab(defaultTabIndex);
    }

    /// <summary>
    /// Selects a tab by index and shows its corresponding panel
    /// </summary>
    /// <param name="tabIndex">Index of the tab to select</param>
    public void SelectTab(int tabIndex)
    {
        if (tabIndex < 0 || tabIndex >= tabPanels.Count)
        {
            Debug.LogWarning($"Tab index {tabIndex} is out of range!");
            return;
        }

        currentTabIndex = tabIndex;
        
        Debug.Log($"[SettingsUIManager] Selecting tab index: {tabIndex}");

        // Update all tabs and panels
        for (int i = 0; i < tabPanels.Count; i++)
        {
            bool isSelected = i == tabIndex;
            
            // Show/hide panels
            if (tabPanels[i].panel != null)
            {
                tabPanels[i].panel.SetActive(isSelected);
            }

            // Update tab backgrounds
            if (tabPanels[i].tabBackground != null)
            {
                if (useSprites)
                {
                    // Use sprite mode
                    tabPanels[i].tabBackground.sprite = isSelected ? selectedTabSprite : unselectedTabSprite;
                }
                else
                {
                    // Use color mode
                    tabPanels[i].tabBackground.color = isSelected ? selectedTabColor : unselectedTabColor;
                }
            }

            // Update tab text colors
            if (tabPanels[i].tabText != null)
            {
                tabPanels[i].tabText.color = isSelected ? selectedTextColor : unselectedTextColor;
            }

            // Optionally disable the selected button (like in SelectCarMenuUI pattern)
            if (tabPanels[i].tabButton != null)
            {
                tabPanels[i].tabButton.interactable = !isSelected;
            }
        }

        Debug.Log($"Tab {tabIndex} selected: {tabPanels[tabIndex].tabButton.name}");
    }

    /// <summary>
    /// Public method to select tab by button reference
    /// Can be used directly from Inspector or other scripts
    /// </summary>
    /// <param name="tabButton">The button that was clicked</param>
    public void SelectTabByButton(Button tabButton)
    {
        for (int i = 0; i < tabPanels.Count; i++)
        {
            if (tabPanels[i].tabButton == tabButton)
            {
                SelectTab(i);
                return;
            }
        }
        
        Debug.LogWarning("Tab button not found in tab panels list!");
    }

    /// <summary>
    /// Get the currently selected tab index
    /// </summary>
    public int GetCurrentTabIndex()
    {
        return currentTabIndex;
    }

    /// <summary>
    /// Select next tab (cycles to first when at end)
    /// </summary>
    public void SelectNextTab()
    {
        int nextIndex = (currentTabIndex + 1) % tabPanels.Count;
        SelectTab(nextIndex);
    }

    /// <summary>
    /// Select previous tab (cycles to last when at start)
    /// </summary>
    public void SelectPreviousTab()
    {
        int prevIndex = currentTabIndex - 1;
        if (prevIndex < 0) prevIndex = tabPanels.Count - 1;
        SelectTab(prevIndex);
    }
}
