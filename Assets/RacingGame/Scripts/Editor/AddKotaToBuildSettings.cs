using UnityEditor;

[InitializeOnLoad]
public static class AddKotaToBuildSettings
{
    static AddKotaToBuildSettings()
    {
        string scenePath = "Assets/ACC_Multiplayer/Scenes/Kota Track.unity";
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool exists = false;
        foreach (var s in scenes)
        {
            if (s.path == scenePath) { exists = true; break; }
        }
        if (!exists)
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
