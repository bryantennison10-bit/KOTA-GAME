#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class InspectCurrentCarWheels
{
    [MenuItem("RacingGame/Inspect PlayerCar WheelColliders")]
    public static void InspectWheels()
    {
        var car = GameObject.Find("PlayerCar");
        if (car == null)
        {
            Debug.LogError("No PlayerCar found in scene!");
            return;
        }

        var wcs = car.GetComponentsInChildren<WheelCollider>();
        Debug.Log($"=== Total WheelColliders on PlayerCar: {wcs.Length} ===");
        foreach (var wc in wcs)
        {
            Debug.Log($"WC '{wc.name}' | LocalPos: {wc.transform.localPosition} | Center: {wc.center} | Radius: {wc.radius} | SuspDist: {wc.suspensionDistance} | Spring: {wc.suspensionSpring.spring}, Damper: {wc.suspensionSpring.damper} | FwdStiff: {wc.forwardFriction.stiffness} | SideStiff: {wc.sidewaysFriction.stiffness} | SideExtremumVal: {wc.sidewaysFriction.extremumValue}");
        }
    }
}
#endif
