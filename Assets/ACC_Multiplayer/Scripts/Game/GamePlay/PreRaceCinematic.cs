using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Pre-race cinematic controller with 3 customizable camera shots
/// Uses a separate cinematic camera for pre-race sequence
/// </summary>
public class PreRaceCinematic : MonoBehaviour
{
    [Header("Camera Reference")]
    [Tooltip("Cinematic camera (will be auto-found if not set)")]
    [SerializeField] private Camera cinematicCamera;
    
    [Header("Audio Settings")]
    [Tooltip("Background audio source to play during cinematic (optional)")]
    [SerializeField] private AudioSource backgroundAudioSource;
    
    [Tooltip("Start background audio with cinematic")]
    [SerializeField] private bool playBackgroundAudio = true;
    
    [Header("UI Settings")]
    [Tooltip("Hide UI/Regime scene during cinematic")]
    [SerializeField] private bool hideUIDuringCinematic = false; // DISABLED - causes issues with powerups and minimap
    
    [Tooltip("Name of the regime scene to hide (leave empty to auto-detect)")]
    [SerializeField] private string regimeSceneName = "";
    
    [Header("Cinematic Settings")]
    [Tooltip("Enable auto-play on Start")]
    [SerializeField] private bool autoPlay = false;
    
    [Header("Shot 1 Settings")]
    [Tooltip("Enable Shot 1")]
    [SerializeField] private bool shot1Enabled = true;
    
    [Tooltip("Duration of Shot 1 in seconds")]
    [SerializeField] private float shot1Duration = 4f;
    
    [Tooltip("START Position for Shot 1")]
    [SerializeField] private Vector3 shot1StartPosition = new Vector3(0, 2, -5);
    
    [Tooltip("START Rotation for Shot 1 (Euler angles)")]
    [SerializeField] private Vector3 shot1StartRotation = Vector3.zero;
    
    [Tooltip("END Position for Shot 1")]
    [SerializeField] private Vector3 shot1EndPosition = new Vector3(0, 2, -3);
    
    [Tooltip("END Rotation for Shot 1 (Euler angles)")]
    [SerializeField] private Vector3 shot1EndRotation = Vector3.zero;
    
    [Header("Shot 2 Settings")]
    [Tooltip("Enable Shot 2")]
    [SerializeField] private bool shot2Enabled = true;
    
    [Tooltip("Duration of Shot 2 in seconds")]
    [SerializeField] private float shot2Duration = 4f;
    
    [Tooltip("START Position for Shot 2")]
    [SerializeField] private Vector3 shot2StartPosition = new Vector3(5, 1.5f, 0);
    
    [Tooltip("START Rotation for Shot 2 (Euler angles)")]
    [SerializeField] private Vector3 shot2StartRotation = new Vector3(0, -90, 0);
    
    [Tooltip("END Position for Shot 2")]
    [SerializeField] private Vector3 shot2EndPosition = new Vector3(3, 1.5f, 0);
    
    [Tooltip("END Rotation for Shot 2 (Euler angles)")]
    [SerializeField] private Vector3 shot2EndRotation = new Vector3(0, -90, 0);
    
    [Header("Shot 3 Settings")]
    [Tooltip("Enable Shot 3")]
    [SerializeField] private bool shot3Enabled = true;
    
    [Tooltip("Duration of Shot 3 in seconds")]
    [SerializeField] private float shot3Duration = 4f;
    
    [Tooltip("START Position for Shot 3")]
    [SerializeField] private Vector3 shot3StartPosition = new Vector3(-3, 3, 2);
    
    [Tooltip("START Rotation for Shot 3 (Euler angles)")]
    [SerializeField] private Vector3 shot3StartRotation = new Vector3(15, 45, 0);
    
    [Tooltip("END Position for Shot 3")]
    [SerializeField] private Vector3 shot3EndPosition = new Vector3(-5, 4, 5);
    
    [Tooltip("END Rotation for Shot 3 (Euler angles)")]
    [SerializeField] private Vector3 shot3EndRotation = new Vector3(20, 45, 0);
    
    [Header("Transition Settings")]
    [Tooltip("Smooth transition between shots (false = instant cut)")]
    [SerializeField] private bool smoothTransition = false;
    
    [Tooltip("Transition time between shots")]
    [SerializeField] private float transitionTime = 0.2f;
    
    [Header("Camera Settings")]
    [Tooltip("Field of view for cinematic camera")]
    [SerializeField] private float fieldOfView = 60f;
    
    [Header("Cinematic Camera Effects")]
    [Tooltip("Enable depth of field effect (requires Post Processing)")]
    [SerializeField] private bool useDepthOfField = false;
    
    [Tooltip("Enable motion blur effect (requires Post Processing)")]
    [SerializeField] private bool useMotionBlur = false;
    
    [Tooltip("Smooth camera movement (ease in/out)")]
    [SerializeField] private bool useSmoothMovement = true;
    
    [Tooltip("Animation curve for smooth camera movement")]
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    // Private state
    private bool isCinematicPlaying = false;
    private int currentShotIndex = 0;
    private float currentShotTimer = 0f;
    private Vector3 transitionStartPosition;
    private Quaternion transitionStartRotation;
    private Camera mainGameCamera;
    private CameraController cameraController;
    private GameObject uiGameObject;
    
    // Public property to check if cinematic is playing
    public bool IsCinematicPlaying => isCinematicPlaying;
    
    private void Start()
    {
        // Find or setup cinematic camera
        if (cinematicCamera == null)
        {
            cinematicCamera = GetComponent<Camera>();
        }
        
        if (cinematicCamera == null)
        {
            cinematicCamera = GetComponentInChildren<Camera>();
        }
        
        if (cinematicCamera != null)
        {
            cinematicCamera.fieldOfView = fieldOfView;
            cinematicCamera.enabled = false; // Disabled by default
            
            // Remove AudioListener from cinematic camera if present
            AudioListener cinematicListener = cinematicCamera.GetComponent<AudioListener>();
            if (cinematicListener != null)
            {
                Destroy(cinematicListener);
                Debug.Log("[PreRaceCinematic] Removed AudioListener from cinematic camera to avoid conflicts");
            }
        }
        else
        {
            Debug.LogWarning("[PreRaceCinematic] No camera found! Please assign or add a Camera component.");
        }
        
        // Auto-play if enabled (typically should be false for race start)
        if (autoPlay)
        {
            StartCinematic();
        }
    }
    
    /// <summary>
    /// Start the cinematic sequence
    /// </summary>
    public void StartCinematic()
    {
        if (isCinematicPlaying)
        {
            Debug.LogWarning("[PreRaceCinematic] Cinematic is already playing!");
            return;
        }
        
        // Find cinematic camera if not set
        if (cinematicCamera == null)
        {
            cinematicCamera = GetComponent<Camera>();
            if (cinematicCamera == null)
            {
                cinematicCamera = GetComponentInChildren<Camera>();
            }
        }
        
        if (cinematicCamera == null)
        {
            Debug.LogError("[PreRaceCinematic] Cinematic camera not found!");
            isCinematicPlaying = false; // Ensure it's false if camera not found
            return;
        }
        
        // Set playing flag FIRST before any async operations
        isCinematicPlaying = true;
        
        // Find and disable main game camera
        if (CameraController.Instance != null)
        {
            cameraController = CameraController.Instance;
            mainGameCamera = cameraController.GetComponentInChildren<Camera>(true);
            
            if (mainGameCamera != null)
            {
                mainGameCamera.enabled = false;
                Debug.Log("[PreRaceCinematic] Main game camera disabled");
            }
        }
        
        // Enable cinematic camera
        cinematicCamera.enabled = true;
        cinematicCamera.fieldOfView = fieldOfView;
        
        // Start background audio if configured
        if (playBackgroundAudio && backgroundAudioSource != null && !backgroundAudioSource.isPlaying)
        {
            backgroundAudioSource.Play();
            Debug.Log("[PreRaceCinematic] Background audio started");
        }
        
        // UI hiding disabled - causes issues with powerups and other UI elements
        // if (hideUIDuringCinematic)
        // {
        //     HideRegimeScene();
        // }
        
        // Start from first enabled shot
        currentShotIndex = GetFirstEnabledShotIndex();
        currentShotTimer = 0f;
        
        // Initialize first shot
        SetupShot(currentShotIndex);
        
        Debug.Log($"[PreRaceCinematic] Cinematic started! Playing shot {currentShotIndex + 1}. IsCinematicPlaying = {isCinematicPlaying}");
    }
    
    /// <summary>
    /// Stop the cinematic and return to game camera
    /// </summary>
    public void StopCinematic()
    {
        if (!isCinematicPlaying) return;
        
        isCinematicPlaying = false;
        
        // Disable cinematic camera
        if (cinematicCamera != null)
        {
            cinematicCamera.enabled = false;
        }
        
        // Re-enable main game camera
        if (mainGameCamera != null)
        {
            mainGameCamera.enabled = true;
            Debug.Log("[PreRaceCinematic] Main game camera re-enabled, car should follow automatically");
        }
        
        // UI hiding disabled - no need to show UI since it was never hidden
        // if (hideUIDuringCinematic)
        // {
        //     ShowRegimeScene();
        // }
        
        Debug.Log("[PreRaceCinematic] Cinematic stopped");
    }
    
    private void LateUpdate()
    {
        if (!isCinematicPlaying) return;
        
        // Update shot timer
        currentShotTimer += Time.deltaTime;
        
        // Get current shot duration
        float currentDuration = GetShotDuration(currentShotIndex);
        
        // Check if current shot is complete
        if (currentShotTimer >= currentDuration)
        {
            // Move to next shot
            int nextShotIndex = GetNextEnabledShotIndex(currentShotIndex);
            
            if (nextShotIndex == -1)
            {
                // No more shots, end cinematic
                StopCinematic();
                return;
            }
            
            currentShotIndex = nextShotIndex;
            currentShotTimer = 0f;
            SetupShot(currentShotIndex);
        }
        
        // Update camera for current shot
        UpdateCurrentShot();
    }
    
    private void SetupShot(int shotIndex)
    {
        if (cinematicCamera == null) return;
        
        Vector3 startPos = GetShotStartPosition(shotIndex);
        Quaternion startRot = Quaternion.Euler(GetShotStartRotation(shotIndex));
        
        if (smoothTransition)
        {
            // Store current position for smooth transition
            transitionStartPosition = cinematicCamera.transform.position;
            transitionStartRotation = cinematicCamera.transform.rotation;
        }
        else
        {
            // Instant cut to new position
            cinematicCamera.transform.position = startPos;
            cinematicCamera.transform.rotation = startRot;
        }
        
        Debug.Log($"[PreRaceCinematic] Setup shot {shotIndex + 1}");
    }
    
    private void UpdateCurrentShot()
    {
        if (cinematicCamera == null) return;
        
        Vector3 startPos = GetShotStartPosition(currentShotIndex);
        Quaternion startRot = Quaternion.Euler(GetShotStartRotation(currentShotIndex));
        Vector3 endPos = GetShotEndPosition(currentShotIndex);
        Quaternion endRot = Quaternion.Euler(GetShotEndRotation(currentShotIndex));
        float duration = GetShotDuration(currentShotIndex);
        
        float progress = Mathf.Clamp01(currentShotTimer / duration);
        
        // Apply smooth movement curve if enabled
        if (useSmoothMovement && movementCurve != null)
        {
            progress = movementCurve.Evaluate(progress);
        }
        
        // Handle smooth transition at the start of shot
        if (smoothTransition && currentShotTimer < transitionTime)
        {
            float transitionProgress = currentShotTimer / transitionTime;
            cinematicCamera.transform.position = Vector3.Lerp(transitionStartPosition, startPos, transitionProgress);
            cinematicCamera.transform.rotation = Quaternion.Slerp(transitionStartRotation, startRot, transitionProgress);
        }
        else
        {
            // Interpolate from start to end position/rotation within the shot
            cinematicCamera.transform.position = Vector3.Lerp(startPos, endPos, progress);
            cinematicCamera.transform.rotation = Quaternion.Slerp(startRot, endRot, progress);
        }
    }
    
    private int GetFirstEnabledShotIndex()
    {
        if (shot1Enabled) return 0;
        if (shot2Enabled) return 1;
        if (shot3Enabled) return 2;
        return 0; // Default to first shot
    }
    
    private int GetNextEnabledShotIndex(int currentIndex)
    {
        for (int i = currentIndex + 1; i < 3; i++)
        {
            if (IsShotEnabled(i))
            {
                return i;
            }
        }
        return -1; // No more enabled shots
    }
    
    private bool IsShotEnabled(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1Enabled;
            case 1: return shot2Enabled;
            case 2: return shot3Enabled;
            default: return false;
        }
    }
    
    private float GetShotDuration(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1Duration;
            case 1: return shot2Duration;
            case 2: return shot3Duration;
            default: return 4f;
        }
    }
    
    private Vector3 GetShotStartPosition(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1StartPosition;
            case 1: return shot2StartPosition;
            case 2: return shot3StartPosition;
            default: return Vector3.zero;
        }
    }
    
    private Vector3 GetShotStartRotation(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1StartRotation;
            case 1: return shot2StartRotation;
            case 2: return shot3StartRotation;
            default: return Vector3.zero;
        }
    }
    
    private Vector3 GetShotEndPosition(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1EndPosition;
            case 1: return shot2EndPosition;
            case 2: return shot3EndPosition;
            default: return Vector3.zero;
        }
    }
    
    private Vector3 GetShotEndRotation(int shotIndex)
    {
        switch (shotIndex)
        {
            case 0: return shot1EndRotation;
            case 1: return shot2EndRotation;
            case 2: return shot3EndRotation;
            default: return Vector3.zero;
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        // Draw shot camera positions and paths
        if (shot1Enabled)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(shot1StartPosition, 0.3f);
            Gizmos.DrawWireSphere(shot1EndPosition, 0.2f);
            Gizmos.DrawLine(shot1StartPosition, shot1EndPosition);
            
            // Draw view direction
            Quaternion startRot = Quaternion.Euler(shot1StartRotation);
            Gizmos.DrawRay(shot1StartPosition, startRot * Vector3.forward * 2f);
        }
        
        if (shot2Enabled)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(shot2StartPosition, 0.3f);
            Gizmos.DrawWireSphere(shot2EndPosition, 0.2f);
            Gizmos.DrawLine(shot2StartPosition, shot2EndPosition);
            
            // Draw view direction
            Quaternion startRot = Quaternion.Euler(shot2StartRotation);
            Gizmos.DrawRay(shot2StartPosition, startRot * Vector3.forward * 2f);
        }
        
        if (shot3Enabled)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(shot3StartPosition, 0.3f);
            Gizmos.DrawWireSphere(shot3EndPosition, 0.2f);
            Gizmos.DrawLine(shot3StartPosition, shot3EndPosition);
            
            // Draw view direction
            Quaternion startRot = Quaternion.Euler(shot3StartRotation);
            Gizmos.DrawRay(shot3StartPosition, startRot * Vector3.forward * 2f);
        }
    }
    
    /// <summary>
    /// Hide all GameObjects in the regime scene during cinematic
    /// </summary>
    private void HideRegimeScene()
    {
        StartCoroutine(HideRegimeSceneCoroutine());
    }
    
    /// <summary>
    /// Coroutine to wait for regime scene to load and then hide UI
    /// </summary>
    private IEnumerator HideRegimeSceneCoroutine()
    {
        // Default scene name
        if (string.IsNullOrEmpty(regimeSceneName))
        {
            regimeSceneName = "RaceRegimeScene";
        }
        
        // Wait for regime scene to be loaded
        Scene regimeScene = default;
        int maxAttempts = 60; // Wait up to 3 seconds (60 frames)
        int attempts = 0;
        
        while (attempts < maxAttempts)
        {
            regimeScene = SceneManager.GetSceneByName(regimeSceneName);
            if (regimeScene.IsValid() && regimeScene.isLoaded)
            {
                break;
            }
            attempts++;
            yield return null; // Wait one frame
        }
        
        if (!regimeScene.IsValid() || !regimeScene.isLoaded)
        {
            Debug.LogWarning($"[PreRaceCinematic] Regime scene '{regimeSceneName}' not found after waiting");
            yield break;
        }
        
        // Wait one more frame for all GameObjects to be instantiated
        yield return null;
        
        // Find UI GameObject in the scene
        GameObject[] rootObjects = regimeScene.GetRootGameObjects();
        foreach (GameObject obj in rootObjects)
        {
            if (obj.name == "UI")
            {
                uiGameObject = obj;
                uiGameObject.SetActive(false);
                Debug.Log($"[PreRaceCinematic] UI GameObject hidden from '{regimeSceneName}'");
                yield break;
            }
        }
        
        Debug.LogWarning($"[PreRaceCinematic] Could not find 'UI' GameObject in '{regimeSceneName}'. Root objects: {string.Join(", ", System.Array.ConvertAll(rootObjects, x => x.name))}");
    }
    
    /// <summary>
    /// Show all GameObjects in the regime scene after cinematic
    /// </summary>
    private void ShowRegimeScene()
    {
        if (uiGameObject != null)
        {
            uiGameObject.SetActive(true);
            Debug.Log("[PreRaceCinematic] UI GameObject shown");
            
            // Force enable minimap and its components after a frame
            StartCoroutine(EnsureMinimapEnabled());
        }
    }
    
    /// <summary>
    /// Ensure minimap is properly enabled after UI is shown
    /// </summary>
    private System.Collections.IEnumerator EnsureMinimapEnabled()
    {
        // Wait for UI to be fully active
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame(); // Extra frame for safety
        
        if (uiGameObject != null)
        {
            // Re-enable MinimapSystem
            MinimapSystem minimapSystem = uiGameObject.GetComponentInChildren<MinimapSystem>(true);
            if (minimapSystem != null)
            {
                // Enable the entire minimap GameObject hierarchy
                Transform current = minimapSystem.transform;
                while (current != null && current != uiGameObject.transform)
                {
                    current.gameObject.SetActive(true);
                    current = current.parent;
                }
                
                minimapSystem.gameObject.SetActive(true);
                minimapSystem.enabled = true;
                
                // Wait another frame for components to activate
                yield return null;
                
                // Call the public reinitialize method on MinimapSystem
                minimapSystem.ReinitializeMinimapDisplay();
                
                Debug.Log("[PreRaceCinematic] Minimap fully re-enabled via ReinitializeMinimapDisplay()");
            }
            else
            {
                Debug.LogWarning("[PreRaceCinematic] MinimapSystem not found in UI");
            }
            
            // Re-enable PowerUpUIController
            PowerUpUIController[] powerupControllers = uiGameObject.GetComponentsInChildren<PowerUpUIController>(true);
            foreach (var controller in powerupControllers)
            {
                // Enable the entire powerup GameObject hierarchy
                Transform current = controller.transform;
                while (current != null && current != uiGameObject.transform)
                {
                    current.gameObject.SetActive(true);
                    current = current.parent;
                }
                
                controller.gameObject.SetActive(true);
                controller.enabled = true;
                
                Debug.Log($"[PreRaceCinematic] PowerUpUIController re-enabled: {controller.gameObject.name}");
            }
            
            if (powerupControllers.Length > 0)
            {
                Debug.Log($"[PreRaceCinematic] {powerupControllers.Length} PowerUpUIController(s) re-enabled");
            }
        }
    }
}
