using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CarStateUI for Speedometer, Tachometer RPM gauge, and Current Gear display.
/// Preserves exact variable names from old project for 100% prefab serialization compatibility.
/// </summary>
public class CarStateUI : MonoBehaviour
{
    [SerializeField] int UpdateFrameCount = 2;
    [SerializeField] TextMeshProUGUI SpeedText;
    [SerializeField] TextMeshProUGUI CurrentGearText;

    [SerializeField] RectTransform TahometerArrow;
    [SerializeField] float MinArrowAngle = 0f;
    [SerializeField] float MaxArrowAngle = -315f;

    [Header("Smoothing")]
    [SerializeField] float ArrowSmoothSpeed = 22f;

    int CurrentFrame;
    CarController targetCar;
    float currentArrowAngle = 0f;

    private void Start()
    {
        FindCar();
        AutoFindReferences();
    }

    private void AutoFindReferences()
    {
        if (SpeedText == null)
        {
            var st = transform.Find("Tahometer/TahometerInside/SpeedText");
            if (st == null) st = transform.Find("SpeedText");
            if (st != null) SpeedText = st.GetComponent<TextMeshProUGUI>();
        }

        if (CurrentGearText == null)
        {
            var gt = transform.Find("Tahometer/TahometerInside/GearText");
            if (gt == null) gt = transform.Find("GearText");
            if (gt != null) CurrentGearText = gt.GetComponent<TextMeshProUGUI>();
        }

        if (TahometerArrow == null)
        {
            var ta = transform.Find("Tahometer/TahometerArrow");
            if (ta == null) ta = transform.Find("TahometerArrow");
            if (ta != null) TahometerArrow = ta.GetComponent<RectTransform>();
        }
    }

    private void FindCar()
    {
        if (targetCar == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                targetCar = player.GetComponent<CarController>();
            }
            if (targetCar == null)
            {
                targetCar = Object.FindFirstObjectByType<CarController>();
            }
        }
    }

    private void Update()
    {
        if (targetCar == null)
        {
            FindCar();
            if (targetCar == null) return;
        }

        if (CurrentFrame >= UpdateFrameCount)
        {
            UpdateGamePanel();
            CurrentFrame = 0;
        }
        else
        {
            CurrentFrame++;
        }

        UpdateArrow();
    }

    private void UpdateArrow()
    {
        if (TahometerArrow == null || targetCar == null) return;

        float maxRpm = targetCar.GetMaxRPM > 0 ? targetCar.GetMaxRPM : 7000f;
        float percent = Mathf.Clamp01(targetCar.EngineRPM / maxRpm);
        float targetAngle = (MaxArrowAngle - MinArrowAngle) * percent + MinArrowAngle;

        currentArrowAngle = Mathf.Lerp(currentArrowAngle, targetAngle, Time.deltaTime * ArrowSmoothSpeed);
        TahometerArrow.localRotation = Quaternion.Euler(0f, 0f, currentArrowAngle);
    }

    private void UpdateGamePanel()
    {
        if (targetCar == null) return;

        if (SpeedText != null)
        {
            int speed = Mathf.RoundToInt(targetCar.SpeedInKPH);
            SpeedText.text = speed.ToString("000");
        }

        if (CurrentGearText != null)
        {
            string gearStr = targetCar.CurrentGear == -1 ? "R" 
                           : targetCar.CurrentGear == 0 ? "N" 
                           : targetCar.CurrentGear.ToString();
            CurrentGearText.text = gearStr;
        }
    }

    public void SetTargetCar(CarController car)
    {
        targetCar = car;
    }
}