using UnityEngine;

public class CarLightController : MonoBehaviour
{
    [Header("Light GameObjects")]
    [SerializeField] private GameObject headLightObject;
    [SerializeField] private GameObject[] backLightObjects = new GameObject[2];
    [SerializeField] private GameObject[] reverseLightObjects = new GameObject[2];
    
    [Header("Light Intensities")]
    [SerializeField] private float headLightIntensity = 1.5f;
    [SerializeField] private float brakeLightIntensity = 1.2f;
    [SerializeField] private float reverseLightIntensity = 1.0f;
    
    [Header("Car Movement Detection")]
    [SerializeField] private float minVelocityForHeadlight = 0.5f;
    [SerializeField] private float minVelocityForBraking = 0.1f;
    
    private Light headLight;
    private Light[] backLights = new Light[2];
    private Light[] reverseLights = new Light[2];
    
    private Rigidbody carRigidbody;
    private UserControl userControl;
    private float currentSpeed = 0f;
    private bool isMovingForward = false;
    private bool isMovingBackward = false;
    private bool isBraking = false;

    private void Start()
    {
        carRigidbody = GetComponent<Rigidbody>();
        userControl = GetComponent<UserControl>();

        FindLightComponents();
        TurnOffAllLights();
    }

    private void FindLightComponents()
    {
        // Get headlight
        if (headLightObject != null)
        {
            headLight = headLightObject.GetComponent<Light>();
            if (headLight == null)
            {
                headLight = headLightObject.GetComponentInChildren<Light>();
            }
        }

        // Get back lights
        for (int i = 0; i < backLightObjects.Length; i++)
        {
            if (backLightObjects[i] != null)
            {
                backLights[i] = backLightObjects[i].GetComponent<Light>();
                if (backLights[i] == null)
                {
                    backLights[i] = backLightObjects[i].GetComponentInChildren<Light>();
                }
            }
        }

        // Get reverse lights
        for (int i = 0; i < reverseLightObjects.Length; i++)
        {
            if (reverseLightObjects[i] != null)
            {
                reverseLights[i] = reverseLightObjects[i].GetComponent<Light>();
                if (reverseLights[i] == null)
                {
                    reverseLights[i] = reverseLightObjects[i].GetComponentInChildren<Light>();
                }
            }
        }
    }

    private void Update()
    {
        if (carRigidbody == null) return;

        Vector3 velocity = carRigidbody.linearVelocity;
        currentSpeed = velocity.magnitude;

        float localZVelocity = Vector3.Dot(velocity, transform.forward);
        
        isMovingForward = localZVelocity > minVelocityForHeadlight;
        isMovingBackward = localZVelocity < -minVelocityForHeadlight;
        
        // Detect braking: ONLY for car with UserControl script (works for both mobile & keyboard)
        isBraking = false;
        if (userControl != null && userControl.enabled)
        {
            // UserControl.Vertical handles both keyboard and mobile input
            bool isBrakePressed = userControl.Vertical < -0.1f;
            // UserControl.Brake handles both keyboard (Jump button) and mobile handbrake
            bool isHandbrakePressed = userControl.Brake;
            
            isBraking = isBrakePressed || isHandbrakePressed;
        }

        UpdateLights();
    }

    private void UpdateLights()
    {
        if (isMovingForward && !isBraking)
        {
            TurnOnHeadLight();
        }
        else
        {
            TurnOffHeadLight();
        }

        // Brake lights: ON when pressing brake (S key) and NOT reversing
        if (isBraking && !isMovingBackward)
        {
            TurnOnBackLight();
        }
        else
        {
            TurnOffBackLight();
        }

        // Reverse lights: ON only when moving backward
        if (isMovingBackward)
        {
            TurnOnReverseLight();
        }
        else
        {
            TurnOffReverseLight();
        }
    }

    private void TurnOnHeadLight()
    {
        if (headLight != null && !headLight.enabled)
        {
            headLight.enabled = true;
            headLight.intensity = headLightIntensity;
        }
    }

    private void TurnOffHeadLight()
    {
        if (headLight != null && headLight.enabled)
        {
            headLight.enabled = false;
        }
    }

    private void TurnOnBackLight()
    {
        foreach (Light light in backLights)
        {
            if (light != null && !light.enabled)
            {
                light.enabled = true;
                light.intensity = brakeLightIntensity;
            }
        }
    }

    private void TurnOffBackLight()
    {
        foreach (Light light in backLights)
        {
            if (light != null && light.enabled)
            {
                light.enabled = false;
            }
        }
    }

    private void TurnOnReverseLight()
    {
        foreach (Light light in reverseLights)
        {
            if (light != null && !light.enabled)
            {
                light.enabled = true;
                light.intensity = reverseLightIntensity;
            }
        }
    }

    private void TurnOffReverseLight()
    {
        foreach (Light light in reverseLights)
        {
            if (light != null && light.enabled)
            {
                light.enabled = false;
            }
        }
    }

    private void TurnOffAllLights()
    {
        TurnOffHeadLight();
        TurnOffBackLight();
        TurnOffReverseLight();
    }

    public float GetCurrentSpeed()
    {
        return currentSpeed;
    }

    public bool IsMovingForward()
    {
        return isMovingForward;
    }

    public bool IsMovingBackward()
    {
        return isMovingBackward;
    }

    public bool IsBraking()
    {
        return isBraking;
    }
}
