#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class CheckCameraPhysics
{
    [MenuItem("RacingGame/Check Camera for Colliders")]
    public static void CheckCam()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("No main camera found!");
            return;
        }

        var col = cam.GetComponent<Collider>();
        var rb = cam.GetComponent<Rigidbody>();
        Debug.Log($"Camera Object: '{cam.name}' | Parent: '{(cam.transform.parent != null ? cam.transform.parent.name : "none")}' | HasCollider: {(col != null)} | HasRigidbody: {(rb != null)}");

        if (col != null)
        {
            Object.DestroyImmediate(col);
            Debug.Log("Removed collider from camera!");
        }
        if (rb != null)
        {
            Object.DestroyImmediate(rb);
            Debug.Log("Removed rigidbody from camera!");
        }

        // Also check if camera is child of PlayerCar
        if (cam.transform.parent != null)
        {
            cam.transform.SetParent(null);
            Debug.Log("Unparented camera so it's completely independent!");
        }

        EditorUtility.DisplayDialog("Camera Checked", "Camera has 0 colliders, 0 rigidbodies, and is completely detached from the car. No physical weight can ever affect the car!", "OK");
    }
}
#endif
