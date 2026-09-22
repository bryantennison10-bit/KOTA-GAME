using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Hover effect that changes two components: one to white, one to black
/// </summary>
public class DualColorHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Component References")]
    [Tooltip("First component - will turn white on hover")]
    [SerializeField] private Graphic componentToWhite; // Can be Image, Text, RawImage, etc.
    
    [Tooltip("Second component - will turn black on hover")]
    [SerializeField] private Graphic componentToBlack; // Can be Image, Text, RawImage, etc.

    [Header("Color Settings")]
    [SerializeField] private Color whiteColor = Color.white;
    [SerializeField] private Color blackColor = Color.black;
    [SerializeField] private bool smoothTransition = true;
    [SerializeField] private float transitionSpeed = 10f;

    private Color originalColorComponent1;
    private Color originalColorComponent2;
    private Color targetColorComponent1;
    private Color targetColorComponent2;
    private bool isHovering = false;
    private bool isInitialized = false;
    private bool isLocked = false; // When locked, pointer events are ignored
    private Selectable selectableComponent; // Reference to Button/Toggle/etc

    private void Awake()
    {
        InitializeColors();
        
        // Try to get Selectable component (Button, Toggle, etc.)
        selectableComponent = GetComponent<Selectable>();
    }

    private void InitializeColors()
    {
        if (isInitialized) return;

        // Store original colors
        if (componentToWhite != null)
        {
            originalColorComponent1 = componentToWhite.color;
            targetColorComponent1 = originalColorComponent1;
        }

        if (componentToBlack != null)
        {
            originalColorComponent2 = componentToBlack.color;
            targetColorComponent2 = originalColorComponent2;
        }

        isInitialized = true;
    }

    private void Update()
    {
        if (smoothTransition)
        {
            // Smoothly lerp to target colors
            if (componentToWhite != null)
            {
                componentToWhite.color = Color.Lerp(
                    componentToWhite.color,
                    targetColorComponent1,
                    Time.deltaTime * transitionSpeed
                );
            }

            if (componentToBlack != null)
            {
                componentToBlack.color = Color.Lerp(
                    componentToBlack.color,
                    targetColorComponent2,
                    Time.deltaTime * transitionSpeed
                );
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Check if locked or if button is not interactable
        if (isLocked || (selectableComponent != null && !selectableComponent.interactable))
        {
            return; // Ignore pointer events when locked or disabled
        }
        
        isHovering = true;

        if (smoothTransition)
        {
            // Set target colors for smooth transition
            targetColorComponent1 = whiteColor;
            targetColorComponent2 = blackColor;
        }
        else
        {
            // Instant color change
            if (componentToWhite != null)
            {
                componentToWhite.color = whiteColor;
            }

            if (componentToBlack != null)
            {
                componentToBlack.color = blackColor;
            }
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Check if locked or if button is not interactable
        if (isLocked || (selectableComponent != null && !selectableComponent.interactable))
        {
            return; // Ignore pointer events when locked or disabled
        }
        
        isHovering = false;

        if (smoothTransition)
        {
            // Set target colors back to original
            targetColorComponent1 = originalColorComponent1;
            targetColorComponent2 = originalColorComponent2;
        }
        else
        {
            // Instant color change back
            if (componentToWhite != null)
            {
                componentToWhite.color = originalColorComponent1;
            }

            if (componentToBlack != null)
            {
                componentToBlack.color = originalColorComponent2;
            }
        }
    }

    // Public methods to manually trigger hover effects
    public void ForceHover()
    {
        InitializeColors();
        isLocked = false; // Temporarily unlock to apply
        OnPointerEnter(null);
    }

    public void ForceUnhover()
    {
        InitializeColors();
        isLocked = false; // Temporarily unlock to apply
        OnPointerExit(null);
    }

    /// <summary>
    /// Lock the hover effect in its current state (pointer events ignored)
    /// </summary>
    public void LockState()
    {
        isLocked = true;
    }

    /// <summary>
    /// Unlock the hover effect to respond to pointer events
    /// </summary>
    public void UnlockState()
    {
        isLocked = false;
    }

    // Get hover state
    public bool IsHovering()
    {
        return isHovering;
    }
}
