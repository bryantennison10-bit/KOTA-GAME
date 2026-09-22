using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reads keyboard / gamepad input and feeds it to CarController.
/// Uses NEW Input System (com.unity.inputsystem).
///
/// WASD or Arrow Keys = steer + accelerate
/// Space = handbrake (drift)
/// R = reset car position
/// ESC = pause (handled by InGameMenuController)
/// </summary>
[RequireComponent(typeof(CarController))]
public class UserControl : MonoBehaviour
{
    CarController car;

    float rawHorizontal = 0f;
    float rawVertical = 0f;
    float currentHorizontal = 0f;
    float currentVertical = 0f;

    public float Horizontal => currentHorizontal;
    public float Vertical => currentVertical;
    public bool Brake => (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) || (car != null && car.IsHandBrake);

    [Header("Input Smoothing")]
    [SerializeField] float steerSensitivity = 6.0f;
    [SerializeField] float accelSensitivity = 2.2f; // Smooth gentle progressive throttle

    void Awake()
    {
        car = GetComponent<CarController>();
    }

    void Update()
    {
        if (car == null) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        // ── Target Horizontal ──
        float targetH = 0f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed)  targetH -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) targetH += 1f;

        // ── Target Vertical ──
        float targetV = 0f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed)   targetV += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) targetV -= 1f;

        // Fast return-to-center: when key is released, center 3x faster!
        float returnSpeed = targetH == 0f ? steerSensitivity * 3f : steerSensitivity;
        currentHorizontal = Mathf.MoveTowards(currentHorizontal, targetH, Time.deltaTime * returnSpeed);

        // Progressive gentle throttle application, quick release when letting go of W
        float throttleRate = targetV == 0f ? 5.0f : accelSensitivity;
        currentVertical   = Mathf.MoveTowards(currentVertical,   targetV, Time.deltaTime * throttleRate);

        // ── Handbrake (Space) ──
        bool brake = kb.spaceKey.isPressed;

        // ── Reset Car (R key) ──
        if (kb.rKey.wasPressedThisFrame)
            car.ResetPosition();

        // Gamepad support
        var gp = Gamepad.current;
        if (gp != null)
        {
            var stick = gp.leftStick.ReadValue();
            if (Mathf.Abs(stick.x) > 0.05f) currentHorizontal = stick.x;
            if (Mathf.Abs(stick.y) > 0.05f) currentVertical   = stick.y;
            if (gp.buttonSouth.isPressed)   brake             = true;
        }

        car.UpdateControls(currentHorizontal, currentVertical, brake);
    }

}
