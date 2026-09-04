using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// In-race HUD: shows car speed in KPH.
/// Assign this to a Canvas GameObject in the Race scene.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] TextMeshProUGUI speedText;
    [SerializeField] TextMeshProUGUI gearText;

    [Header("Auto-Find")]
    [SerializeField] bool autoFindCar = true;

    CarController car;

    void Start()
    {
        if (autoFindCar)
            car = FindFirstObjectByType<CarController>();
    }

    void Update()
    {
        if (car == null) return;

        if (speedText != null)
            speedText.text = Mathf.RoundToInt(car.SpeedInKPH) + " KPH";

        if (gearText != null)
        {
            int gear = car.CurrentGear;
            gearText.text = gear == -1 ? "R" : gear == 0 ? "N" : gear.ToString();
        }
    }

    /// <summary>Call this if car is spawned at runtime.</summary>
    public void SetCar(CarController c) => car = c;
}
