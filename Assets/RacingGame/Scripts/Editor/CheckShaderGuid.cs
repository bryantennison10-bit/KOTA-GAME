#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class CheckShaderGuid
{
    [MenuItem("RacingGame/Debug Shader Info")]
    public static void DebugShader()
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null)
        {
            Debug.LogError("URP Lit not found!");
            return;
        }
        string path = AssetDatabase.GetAssetPath(s);
        string guid = AssetDatabase.AssetPathToGUID(path);
        Debug.Log($"Shader name: {s.name}, Path: {path}, GUID: {guid}");

        // Now test setting this shader on 7 wonder boarders.mat
        string matPath = "Assets/ACC_Multiplayer/Tracks FBX/Kota/Material/7 wonder boarders.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m != null)
        {
            m.shader = s;
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            Debug.Log("Set shader on 7 wonder boarders successfully!");
        }
    }
}
#endif
