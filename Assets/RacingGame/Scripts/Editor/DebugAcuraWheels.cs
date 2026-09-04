#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class DebugAcuraWheels
{
    [MenuItem("RacingGame/Debug Acura Wheel Hierarchy")]
    public static void DebugWheels()
    {
        string p = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/Acura.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
        if (prefab == null)
        {
            Debug.LogError("Acura.prefab not found!");
            return;
        }

        Debug.Log("=== ACURA WHEEL DEBUG ===");
        foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLower().Contains("wheel") || t.name.ToLower().Contains("view"))
            {
                var mr = t.GetComponent<MeshRenderer>();
                var mf = t.GetComponent<MeshFilter>();
                var wc = t.GetComponent<WheelCollider>();
                Debug.Log($"Object: '{t.name}' | Parent: '{(t.parent != null ? t.parent.name : "root")}' | Active: {t.gameObject.activeSelf} | HasMesh: {(mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "none")} | HasRenderer: {(mr != null)} | HasWC: {(wc != null)}");
            }
        }
    }
}
#endif
