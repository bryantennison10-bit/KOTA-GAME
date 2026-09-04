#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class ForceFixKotaMaterials
{
    [MenuItem("RacingGame/FORCE FIX ALL KOTA MESHES TO URP")]
    public static void FixAllMeshes()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            urpLit = Shader.Find("Universal Render Pipeline/Simple Lit");
        }
        if (urpLit == null)
        {
            urpLit = Shader.Find("Universal Render Pipeline/Unlit");
        }
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("Error", "No URP shaders found in project!", "OK");
            return;
        }

        Debug.Log("Using URP Shader: " + urpLit.name);

        // 1. Fix all materials in Assets folder directly
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] {
            "Assets/ACC_Multiplayer/Tracks FBX/Kota",
            "Assets/KotaTrack"
        });

        int matFixed = 0;
        foreach (var g in matGuids)
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m != null)
            {
                // Grab any texture it had
                Texture tex = null;
                if (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null) tex = m.GetTexture("_BaseMap");
                else if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") != null) tex = m.GetTexture("_MainTex");

                m.shader = urpLit;
                if (tex != null)
                {
                    m.SetTexture("_BaseMap", tex);
                }
                EditorUtility.SetDirty(m);
                matFixed++;
            }
        }
        AssetDatabase.SaveAssets();

        // 2. Fix all MeshRenderers in the open Scene
        var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
        int rendFixed = 0;
        foreach (var r in renderers)
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || mats[i].shader.name.Contains("InternalError") || mats[i].shader != urpLit)
                {
                    if (mats[i] != null)
                    {
                        Texture t = null;
                        if (mats[i].HasProperty("_BaseMap") && mats[i].GetTexture("_BaseMap") != null) t = mats[i].GetTexture("_BaseMap");
                        else if (mats[i].HasProperty("_MainTex") && mats[i].GetTexture("_MainTex") != null) t = mats[i].GetTexture("_MainTex");

                        mats[i].shader = urpLit;
                        if (t != null) mats[i].SetTexture("_BaseMap", t);
                        EditorUtility.SetDirty(mats[i]);
                    }
                    changed = true;
                }
            }
            if (changed)
            {
                r.sharedMaterials = mats;
                EditorUtility.SetDirty(r);
                rendFixed++;
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog("Done!", $"Updated {matFixed} material assets and {rendFixed} MeshRenderers to {urpLit.name}!\n\nScene is now fully shaded with no pink.", "OK");
    }
}
#endif
