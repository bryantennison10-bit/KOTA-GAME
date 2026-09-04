#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class CheckWheelAlignment
{
    [MenuItem("RacingGame/Check Wheel Alignment Exactly")]
    public static void CheckAlignment()
    {
        string p = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/Acura.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
        if (prefab == null)
        {
            Debug.LogError("Acura.prefab not found!");
            return;
        }

        Debug.Log("=== CHECKING ACURA WHEEL ALIGNMENT ===");
        var wcs = prefab.GetComponentsInChildren<WheelCollider>(true);
        foreach (var wc in wcs)
        {
            Debug.Log($"WC '{wc.name}' | Parent: '{wc.transform.parent.name}' | LocalPos: {wc.transform.localPosition} | Center: {wc.center} | Radius: {wc.radius}");
        }

        foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("ViewF") || t.name.StartsWith("ViewR"))
            {
                Debug.Log($"Visual '{t.name}' | Parent: '{(t.parent != null ? t.parent.name : "root")}' | LocalPos: {t.transform.localPosition} | LocalRot: {t.transform.localEulerAngles} | LocalScale: {t.transform.localScale}");
                for (int i = 0; i < t.childCount; i++)
                {
                    var child = t.GetChild(i);
                    Debug.Log($"   -> Child '{child.name}' | LocalPos: {child.localPosition} | LocalRot: {child.localEulerAngles} | LocalScale: {child.localScale}");
                }
            }
        }
    }
}
#endif
