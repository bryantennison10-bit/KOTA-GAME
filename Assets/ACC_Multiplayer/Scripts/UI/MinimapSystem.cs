using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Minimap system that shows waypoints, player, and AI cars
/// Place this script on a GameObject with the minimap UI
/// </summary>
public class MinimapSystem : MonoBehaviour
{
    [Header("Minimap Camera Settings")]
    [SerializeField] private Camera minimapCamera;
    [SerializeField] private float cameraHeight = 100f;
    [SerializeField] private float cameraZoom = 50f;
    [SerializeField] private bool followPlayer = true;
    
    [Header("UI References")]
    [SerializeField] private RawImage minimapDisplay;
    [SerializeField] private RenderTexture minimapRenderTexture;
    [SerializeField] private bool useCircularMask = false; // Make minimap circular instead of square
    
    [Header("Circular Border Settings")]
    [SerializeField] private bool showBorder = true;
    [SerializeField] private Color borderColor = Color.white;
    [SerializeField] private float borderThickness = 5f;
    
    [Header("Waypoint Rendering")]
    [SerializeField] private WaypointCircuit waypointCircuit;
    [SerializeField] private Material waypointLineMaterial;
    [SerializeField] private Color waypointLineColor = Color.cyan;
    [SerializeField] private float waypointLineWidth = 2f;
    [SerializeField] private int waypointLineSegments = 200;
    
    [Header("Road Rendering")]
    [SerializeField] private bool showRoad = true;
    [SerializeField] private Color roadColor = new Color(0.3f, 0.3f, 0.3f, 1f); // Dark grey
    [SerializeField] private float roadWidth = 8f; // Wider than waypoint line
    
    [Header("Car Icons")]
    [SerializeField] private Sprite playerIconSprite; // Arrow sprite for player
    [SerializeField] private Sprite aiIconSprite; // Arrow sprite for AI cars
    [SerializeField] private float iconSize = 30f; // Size of icon in pixels
    [SerializeField] private float playerIconRotationOffset = 0f; // Adjust if icon doesn't point forward
    [SerializeField] private float aiIconRotationOffset = 0f; // Adjust if AI icons don't point forward
    [SerializeField] private LayerMask minimapLayer;
    
    [Header("Auto-Detection")]
    [SerializeField] private bool autoDetectCars = true;
    [SerializeField] private float carDetectionDelay = 3f;
    [SerializeField] private bool continuousCameraCheck = true;
    [SerializeField] private bool continuousCarCheck = true;
    
    private Transform playerCar;
    private List<MinimapUIIcon> carIcons = new List<MinimapUIIcon>();
    private LineRenderer waypointLineRenderer;
    private LineRenderer roadLineRenderer;
    private GameObject minimapRoot3D;
    private List<Camera> excludedCameras = new List<Camera>();
    private float lastCameraCheckTime = 0f;
    private float lastCarCheckTime = 0f;
    private bool initialSetupDone = false;
    
    private void Start()
    {
        Debug.Log("MinimapSystem: Start called - Initializing minimap system");
        
        SetupMinimapCamera();
        SetupWaypointRenderer();
        
        // Remove black backgrounds from parent UI elements
        RemoveParentBackgrounds();
        
        // Make minimap circular
        if (useCircularMask)
        {
            ApplyCircularMask();
            
            // Add border around circular minimap
            if (showBorder)
            {
                CreateCircularBorder();
            }
        }
        
        if (autoDetectCars)
        {
            StartCoroutine(DetectAndSetupCars());
        }
        
        StartCoroutine(ExcludeMinimapFromAllCameras());
        
        if (minimapDisplay != null && minimapRenderTexture != null)
        {
            Debug.Log("MinimapSystem: Minimap display and render texture are assigned");
        }
        else
        {
            Debug.LogError("MinimapSystem: Minimap display or render texture is NULL!");
        }
    }
    
    private System.Collections.IEnumerator ExcludeMinimapFromAllCameras()
    {
        ExcludeMinimapFromCameras();
        yield return new WaitForSeconds(0.5f);
        ExcludeMinimapFromCameras();
        yield return new WaitForSeconds(1.5f);
        ExcludeMinimapFromCameras();
    }
    
    private void ExcludeMinimapFromCameras()
    {
        Camera[] allCameras = FindObjectsOfType<Camera>(true);
        int excludedCount = 0;
        
        foreach (Camera cam in allCameras)
        {
            if (cam != minimapCamera && cam != null)
            {
                if ((cam.cullingMask & minimapLayer) != 0)
                {
                    if (!excludedCameras.Contains(cam))
                    {
                        cam.cullingMask &= ~minimapLayer;
                        excludedCameras.Add(cam);
                        excludedCount++;
                        Debug.Log($"MinimapSystem: Excluded minimap layer from {cam.name}");
                    }
                }
            }
        }
        
        if (excludedCount > 0)
        {
            Debug.Log($"MinimapSystem: Total {excludedCount} NEW cameras excluded from minimap layer");
        }
    }
    
    private void SetupMinimapCamera()
    {
        if (minimapCamera == null)
        {
            GameObject camObj = new GameObject("MinimapCamera");
            minimapCamera = camObj.AddComponent<Camera>();
        }
        
        minimapCamera.orthographic = true;
        minimapCamera.orthographicSize = cameraZoom;
        minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        minimapCamera.cullingMask = minimapLayer;
        
        // Mobile-compatible: Skybox with solid color cleared to transparent
        minimapCamera.clearFlags = CameraClearFlags.SolidColor;
        minimapCamera.backgroundColor = new Color(0, 0, 0, 0f); // Transparent
        minimapCamera.depth = 10;
        minimapCamera.allowHDR = false;
        minimapCamera.allowMSAA = false;
        
        if (minimapRenderTexture == null)
        {
            // Create RenderTexture with proper format for transparency on mobile
            minimapRenderTexture = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGB32);
            minimapRenderTexture.name = "MinimapRT";
            minimapRenderTexture.antiAliasing = 1;
            minimapRenderTexture.useMipMap = false;
            minimapRenderTexture.autoGenerateMips = false;
        }
        
        minimapCamera.targetTexture = minimapRenderTexture;
        
        if (minimapDisplay != null)
        {
            minimapDisplay.texture = minimapRenderTexture;
            minimapDisplay.color = Color.white;
            
            // Remove any material - use default UI rendering (mobile compatible)
            minimapDisplay.material = null;
            
            Debug.Log($"✓ Mobile-compatible minimap camera setup complete");
        }
    }
    /// <summary>
    /// Removes black backgrounds from parent UI elements (MinimapPanel, MinimapMask, etc.)
    /// </summary>
    private void RemoveParentBackgrounds()
    {
        if (minimapDisplay == null) return;
        
        int removedCount = 0;
        Transform current = minimapDisplay.transform;
        
        // Check this object and all parents up to Canvas
        while (current != null)
        {
            // Skip the RawImage itself (MinimapDisplay)
            if (current != minimapDisplay.transform)
            {
                UnityEngine.UI.Mask mask = current.GetComponent<UnityEngine.UI.Mask>();
                Image img = current.GetComponent<Image>();
                
                if (mask != null && img != null)
                {
                    // For Mask objects: Keep alpha=1 for masking, but hide graphic
                    mask.showMaskGraphic = false;
                    
                    // Also make the sprite white (not black) so it doesn't show
                    img.color = Color.white;
                    
                    Debug.Log($"✓ Fixed Mask on: {current.name} (showMaskGraphic=false)");
                    removedCount++;
                }
                else if (img != null)
                {
                    // For non-Mask Images: Make fully transparent
                    img.sprite = null;
                    Color col = img.color;
                    col.a = 0f;
                    img.color = col;
                    removedCount++;
                    Debug.Log($"✓ Removed background from: {current.name}");
                }
            }
            
            // Stop at Canvas
            if (current.GetComponent<Canvas>() != null)
                break;
                
            current = current.parent;
        }
        
        if (removedCount > 0)
        {
            Debug.Log($"✓ MinimapSystem: Fixed {removedCount} backgrounds");
        }
    }
    
    private void SetupWaypointRenderer()
    {
        if (waypointCircuit == null)
        {
            waypointCircuit = FindObjectOfType<WaypointCircuit>();
        }
        
        if (waypointCircuit == null)
        {
            Debug.LogError("MinimapSystem: No WaypointCircuit found in scene! Waypoints will not be displayed.");
            return;
        }
        
        Debug.Log($"MinimapSystem: WaypointCircuit found - {waypointCircuit.name} with {waypointCircuit.Waypoints.Count} waypoints");
        
        minimapRoot3D = new GameObject("MinimapRoot3D");
        minimapRoot3D.layer = LayerFromMask(minimapLayer);
        
        // Create ROAD line first (rendered below waypoint line)
        if (showRoad)
        {
            GameObject roadObj = new GameObject("RoadLine");
            roadObj.transform.SetParent(minimapRoot3D.transform);
            roadObj.layer = LayerFromMask(minimapLayer);
            
            roadLineRenderer = roadObj.AddComponent<LineRenderer>();
            
            Material roadMaterial = new Material(Shader.Find("Unlit/Color"));
            roadMaterial.color = roadColor;
            
            roadLineRenderer.material = roadMaterial;
            roadLineRenderer.startColor = roadColor;
            roadLineRenderer.endColor = roadColor;
            roadLineRenderer.startWidth = roadWidth;
            roadLineRenderer.endWidth = roadWidth;
            roadLineRenderer.positionCount = waypointLineSegments;
            roadLineRenderer.loop = true;
            roadLineRenderer.useWorldSpace = true;
            roadLineRenderer.sortingOrder = -1; // Behind waypoint line
            
            Debug.Log($"✓ Road line created - Width: {roadWidth}, Color: {roadColor}");
        }
        
        // Create WAYPOINT line on top
        GameObject lineObj = new GameObject("WaypointLine");
        lineObj.transform.SetParent(minimapRoot3D.transform);
        lineObj.layer = LayerFromMask(minimapLayer);
        
        waypointLineRenderer = lineObj.AddComponent<LineRenderer>();
        
        if (waypointLineMaterial == null)
        {
            waypointLineMaterial = new Material(Shader.Find("Unlit/Color"));
            waypointLineMaterial.color = waypointLineColor;
        }
        
        waypointLineRenderer.material = waypointLineMaterial;
        waypointLineRenderer.startColor = waypointLineColor;
        waypointLineRenderer.endColor = waypointLineColor;
        waypointLineRenderer.startWidth = waypointLineWidth;
        waypointLineRenderer.endWidth = waypointLineWidth;
        waypointLineRenderer.positionCount = waypointLineSegments;
        waypointLineRenderer.loop = true;
        waypointLineRenderer.useWorldSpace = true;
        waypointLineRenderer.sortingOrder = 0; // On top of road
        waypointLineRenderer.material.SetColor("_Color", waypointLineColor);
        
        DrawWaypointPath();
    }
    
    private void DrawWaypointPath()
    {
        if (waypointCircuit == null || waypointLineRenderer == null) return;
        
        List<Transform> waypoints = waypointCircuit.Waypoints;
        if (waypoints.Count < 2) return;
        
        for (int i = 0; i < waypointLineSegments; i++)
        {
            float t = (float)i / waypointLineSegments;
            WaypointCircuit.RoutePoint routePoint = waypointCircuit.GetRoutePoint(t * waypointCircuit.Length);
            Vector3 pos = routePoint.position;
            pos.y = 0.5f;
            
            // Set position for waypoint line
            waypointLineRenderer.SetPosition(i, pos);
            
            // Set position for road line (if enabled)
            if (showRoad && roadLineRenderer != null)
            {
                Vector3 roadPos = pos;
                roadPos.y = 0.3f; // Slightly below waypoint line
                roadLineRenderer.SetPosition(i, roadPos);
            }
        }
        
        Debug.Log($"✓ Waypoint path drawn with {waypointLineSegments} segments");
    }
    
    private System.Collections.IEnumerator DetectAndSetupCars()
    {
        yield return new WaitForSeconds(carDetectionDelay);
        
        CarController[] allCars = FindObjectsOfType<CarController>();
        int aiCount = 0;
        bool playerFound = false;
        
        Debug.Log($"MinimapSystem: Found {allCars.Length} cars in scene");
        
        foreach (CarController car in allCars)
        {
            MultiplayerCarController mpCar = car.GetComponent<MultiplayerCarController>();
            AIControlBase aiControl = car.GetComponent<AIControlBase>();
            
            if (mpCar != null)
            {
                if (mpCar.IsMine)
                {
                    playerCar = car.transform;
                    CreateMinimapIcon(playerCar, true);
                    playerFound = true;
                    Debug.Log($"MinimapSystem: Multiplayer player car detected - {car.name}");
                }
                else
                {
                    CreateMinimapIcon(car.transform, false);
                    aiCount++;
                    Debug.Log($"MinimapSystem: Multiplayer opponent car added - {car.name}");
                }
            }
            else if (GameController.Instance != null && car == GameController.PlayerCar)
            {
                playerCar = car.transform;
                CreateMinimapIcon(playerCar, true);
                playerFound = true;
                Debug.Log($"MinimapSystem: Single player car detected - {car.name}");
            }
            else if (aiControl != null)
            {
                CreateMinimapIcon(car.transform, false);
                aiCount++;
                Debug.Log($"MinimapSystem: AI car added - {car.name}");
            }
        }
        
        if (!playerFound)
        {
            Debug.LogWarning("MinimapSystem: Player car not found! Check PhotonView.IsMine or GameController.PlayerCar");
        }
        
        Debug.Log($"MinimapSystem: Setup complete - Player: {(playerFound ? "Yes" : "No")}, Opponents/AI: {aiCount}");
        initialSetupDone = true;
    }
    
    private void CheckForNewCars()
    {
        CarController[] allCars = FindObjectsOfType<CarController>();
        int newCarsAdded = 0;
        
        foreach (CarController car in allCars)
        {
            bool alreadyHasIcon = false;
            foreach (MinimapUIIcon icon in carIcons)
            {
                if (icon != null && icon.TargetCar == car.transform)
                {
                    alreadyHasIcon = true;
                    break;
                }
            }
            
            if (alreadyHasIcon) continue;
            
            MultiplayerCarController mpCar = car.GetComponent<MultiplayerCarController>();
            AIControlBase aiControl = car.GetComponent<AIControlBase>();
            
            if (mpCar != null)
            {
                if (mpCar.IsMine && playerCar == null)
                {
                    playerCar = car.transform;
                    CreateMinimapIcon(playerCar, true);
                    newCarsAdded++;
                    Debug.Log($"MinimapSystem: Late player car detected - {car.name}");
                }
                else if (!mpCar.IsMine)
                {
                    CreateMinimapIcon(car.transform, false);
                    newCarsAdded++;
                    Debug.Log($"MinimapSystem: Late opponent car added - {car.name}");
                }
            }
            else if (aiControl != null)
            {
                CreateMinimapIcon(car.transform, false);
                newCarsAdded++;
                Debug.Log($"MinimapSystem: Late AI car added - {car.name}");
            }
        }
        
        if (newCarsAdded > 0)
        {
            Debug.Log($"MinimapSystem: Added {newCarsAdded} new cars to minimap");
        }
    }
    
    private void CreateMinimapIcon(Transform carTransform, bool isPlayer)
    {
        if (minimapDisplay == null) return;
        
        Sprite iconSprite = isPlayer ? playerIconSprite : aiIconSprite;
        
        // Create UI Image for icon
        GameObject iconObj = new GameObject(isPlayer ? "PlayerIcon" : $"AIIcon_{carTransform.name}");
        iconObj.transform.SetParent(minimapDisplay.transform, false);
        
        UnityEngine.UI.Image iconImage = iconObj.AddComponent<UnityEngine.UI.Image>();
        
        // Set sprite or create default colored arrow
        if (iconSprite != null)
        {
            iconImage.sprite = iconSprite;
        }
        else
        {
            // Use default sprite or color
            iconImage.color = isPlayer ? Color.green : Color.red;
            Debug.LogWarning($"No sprite assigned for {(isPlayer ? "Player" : "AI")} icon, using solid color.");
        }
        
        // Configure RectTransform
        RectTransform rectTransform = iconObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = new Vector2(iconSize, iconSize);
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        
        // Add MinimapIcon component
        MinimapUIIcon minimapIcon = iconObj.AddComponent<MinimapUIIcon>();
        float rotationOffset = isPlayer ? playerIconRotationOffset : aiIconRotationOffset;
        minimapIcon.Setup(carTransform, isPlayer, rotationOffset, minimapCamera, minimapDisplay.GetComponent<RectTransform>());
        
        carIcons.Add(minimapIcon);
        
        Debug.Log($"Created UI icon for {(isPlayer ? "Player" : "AI")} car: {carTransform.name}");
    }
    
    private void LateUpdate()
    {
        if (followPlayer && playerCar != null && minimapCamera != null)
        {
            Vector3 newPos = playerCar.position;
            newPos.y = playerCar.position.y + cameraHeight;
            minimapCamera.transform.position = newPos;
            
            // Rotate camera with car's Y rotation so car always appears to move "forward/up"
            float carYRotation = playerCar.eulerAngles.y;
            minimapCamera.transform.rotation = Quaternion.Euler(90f, carYRotation, 0f);
        }
        
        if (continuousCameraCheck && Time.time - lastCameraCheckTime > 1f)
        {
            lastCameraCheckTime = Time.time;
            ExcludeMinimapFromCameras();
        }
        
        if (continuousCarCheck && initialSetupDone && Time.time - lastCarCheckTime > 2f)
        {
            lastCarCheckTime = Time.time;
            CheckForNewCars();
        }
    }
    
    /// <summary>
    /// Public method to reinitialize the minimap after being disabled
    /// Call this when re-enabling the minimap UI
    /// </summary>
    public void ReinitializeMinimapDisplay()
    {
        Debug.Log("[MinimapSystem] Reinitializing minimap display...");
        
        // Ensure camera is active and properly configured
        if (minimapCamera != null)
        {
            minimapCamera.enabled = true;
            minimapCamera.gameObject.SetActive(true);
            minimapCamera.targetTexture = minimapRenderTexture;
            Debug.Log($"[MinimapSystem] Minimap camera re-enabled: {minimapCamera.name}");
        }
        
        // Ensure display is showing the render texture
        if (minimapDisplay != null && minimapRenderTexture != null)
        {
            minimapDisplay.texture = minimapRenderTexture;
            minimapDisplay.enabled = true;
            minimapDisplay.gameObject.SetActive(true);
            minimapDisplay.color = Color.white;
            Debug.Log("[MinimapSystem] Minimap display texture reassigned");
        }
        
        // Re-run camera exclusion to ensure minimap layer is only visible to minimap camera
        ExcludeMinimapFromCameras();
        
        Debug.Log("[MinimapSystem] Minimap reinitialization complete!");
    }
    
    public void AddCarToMinimap(Transform carTransform, bool isPlayer)
    {
        CreateMinimapIcon(carTransform, isPlayer);
    }
    
    public void SetZoom(float zoom)
    {
        cameraZoom = zoom;
        if (minimapCamera != null)
        {
            minimapCamera.orthographicSize = cameraZoom;
        }
    }
    
    /// <summary>
    /// Apply circular mask to make minimap round instead of square
    /// </summary>
    private void ApplyCircularMask()
    {
        if (minimapDisplay == null)
        {
            Debug.LogWarning("MinimapSystem: Cannot apply circular mask - minimapDisplay is null");
            return;
        }
        
        // Create circular mask material with shader
        Material circleMaskMaterial = new Material(Shader.Find("UI/Default"));
        
        // Try to create custom shader for circular mask
        Shader circleShader = Shader.Find("UI/CircleMask");
        if (circleShader == null)
        {
            // Fallback: Use UnityEngine.UI.Mask component
            GameObject maskObj = minimapDisplay.transform.parent?.gameObject;
            if (maskObj != null)
            {
                // Add Mask component if not exists
                Mask mask = maskObj.GetComponent<Mask>();
                if (mask == null)
                {
                    mask = maskObj.AddComponent<Mask>();
                    mask.showMaskGraphic = false;
                }
                
                // Add circular image for mask
                UnityEngine.UI.Image maskImage = maskObj.GetComponent<UnityEngine.UI.Image>();
                if (maskImage != null)
                {
                    // Try to load circle sprite
                    Sprite circleSprite = Resources.Load<Sprite>("UI/Circle");
                    if (circleSprite == null)
                    {
                        // Create circle sprite programmatically
                        circleSprite = CreateCircleSprite();
                    }
                    
                    if (circleSprite != null)
                    {
                        maskImage.sprite = circleSprite;
                        maskImage.type = Image.Type.Simple;
                        Debug.Log("✓ Circular mask applied to minimap!");
                    }
                }
            }
        }
        else
        {
            minimapDisplay.material = new Material(circleShader);
            Debug.Log("✓ Circular shader applied to minimap!");
        }
    }
    
    /// <summary>
    /// Create a circular sprite programmatically
    /// </summary>
    private Sprite CreateCircleSprite()
    {
        int size = 256;
        Texture2D circleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;
        
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                Color color = distance <= radius ? Color.white : Color.clear;
                circleTexture.SetPixel(x, y, color);
            }
        }
        
        circleTexture.Apply();
        return Sprite.Create(circleTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
    
    /// <summary>
    /// Create circular border around minimap
    /// </summary>
    private void CreateCircularBorder()
    {
        if (minimapDisplay == null) return;
        
        // Create border GameObject
        GameObject borderObj = new GameObject("MinimapBorder");
        borderObj.transform.SetParent(minimapDisplay.transform.parent, false);
        
        // Add Image component
        UnityEngine.UI.Image borderImage = borderObj.AddComponent<UnityEngine.UI.Image>();
        
        // Create border sprite (ring shape)
        borderImage.sprite = CreateBorderSprite();
        borderImage.color = borderColor;
        borderImage.type = Image.Type.Simple;
        borderImage.raycastTarget = false;
        
        // Match size of minimap
        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        RectTransform displayRect = minimapDisplay.GetComponent<RectTransform>();
        
        borderRect.anchorMin = displayRect.anchorMin;
        borderRect.anchorMax = displayRect.anchorMax;
        borderRect.pivot = displayRect.pivot;
        borderRect.anchoredPosition = displayRect.anchoredPosition;
        borderRect.sizeDelta = displayRect.sizeDelta;
        
        // Move border on top of minimap
        borderObj.transform.SetAsLastSibling();
        
        Debug.Log($"✓ Circular border created! Color: {borderColor}, Thickness: {borderThickness}px");
    }
    
    /// <summary>
    /// Create circular border sprite (ring shape)
    /// </summary>
    private Sprite CreateBorderSprite()
    {
        int size = 256;
        Texture2D borderTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float outerRadius = size / 2f;
        float innerRadius = outerRadius - (borderThickness * (size / 200f)); // Scale thickness
        
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                
                // Create ring: visible between inner and outer radius
                if (distance <= outerRadius && distance >= innerRadius)
                {
                    // Smooth edges with anti-aliasing
                    float alpha = 1f;
                    if (distance > outerRadius - 1f)
                    {
                        alpha = outerRadius - distance;
                    }
                    else if (distance < innerRadius + 1f)
                    {
                        alpha = distance - innerRadius;
                    }
                    borderTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
                else
                {
                    borderTexture.SetPixel(x, y, Color.clear);
                }
            }
        }
        
        borderTexture.Apply();
        return Sprite.Create(borderTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
    
    private int LayerFromMask(LayerMask mask)
    {
        int layerNumber = 0;
        int layer = mask.value;
        while (layer > 1)
        {
            layer = layer >> 1;
            layerNumber++;
        }
        return layerNumber;
    }
    
    private void OnDestroy()
    {
        if (minimapRenderTexture != null)
        {
            minimapRenderTexture.Release();
        }
    }
}

/// <summary>
/// Helper class to make UI car icons follow their respective cars on the minimap
/// </summary>
public class MinimapUIIcon : MonoBehaviour
{
    private Transform targetCar;
    private bool isPlayer;
    private float rotationOffset = 0f;
    private Camera minimapCamera;
    private RectTransform minimapRect;
    private RectTransform iconRect;
    
    public Transform TargetCar => targetCar;
    
    public void Setup(Transform car, bool player, float rotOffset, Camera mapCamera, RectTransform mapRect)
    {
        targetCar = car;
        isPlayer = player;
        rotationOffset = rotOffset;
        minimapCamera = mapCamera;
        minimapRect = mapRect;
        iconRect = GetComponent<RectTransform>();
    }
    
    private void LateUpdate()
    {
        if (targetCar != null && minimapCamera != null && minimapRect != null)
        {
            // Convert world position to viewport position (0-1 range)
            Vector3 worldPos = targetCar.position;
            Vector3 viewportPos = minimapCamera.WorldToViewportPoint(worldPos);
            
            // Convert viewport to minimap rect position
            Vector2 minimapSize = minimapRect.rect.size;
            Vector2 iconPos = new Vector2(
                (viewportPos.x - 0.5f) * minimapSize.x,
                (viewportPos.y - 0.5f) * minimapSize.y
            );
            
            iconRect.anchoredPosition = iconPos;
            
            // Rotate icon based on car direction
            float carRotation = targetCar.eulerAngles.y;
            float cameraRotation = minimapCamera.transform.eulerAngles.y;
            float relativeRotation = carRotation - cameraRotation;
            
            iconRect.rotation = Quaternion.Euler(0, 0, -relativeRotation + rotationOffset);
        }
        else if (targetCar == null)
        {
            Destroy(gameObject);
        }
    }
}
