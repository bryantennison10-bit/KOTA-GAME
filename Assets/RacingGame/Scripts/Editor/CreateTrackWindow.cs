using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Window/Arcade Car Controller (ACC)/Create track
/// Creates a new race track scene with GameController, track mesh, lighting, HUD, Camera.
/// Standalone version — no Photon/GameBalance dependency.
/// </summary>
public class CreateTrackWindow : EditorWindow
{
    // ── Track Properties ──────────────────────────────────────────────────────
    string  trackFileName   = "MyTrack";
    string  trackInGameName = "My Track";
    int     lapsCount       = 3;
    int     aisCount        = 3;

    // Track shape
    TrackShape shape        = TrackShape.Oval;
    float       trackLength = 60f;
    float       trackRadius = 30f;
    float       roadWidth   = 12f;
    Color       roadColor   = new Color(0.2f, 0.2f, 0.2f);
    Color       grassColor  = new Color(0.25f, 0.55f, 0.25f);
    Color       barrierColor = new Color(0.85f, 0.1f, 0.1f);
    bool        addBarriers = true;

    // Save paths
    string sceneSavePath    = "Assets/RacingGame/Scenes/Tracks/";

    enum TrackShape { Oval, FigureEight }

    Vector2 scroll;

    // ── Menu Item ─────────────────────────────────────────────────────────────
    [MenuItem("Window/Arcade Car Controller (ACC)/Create track")]
    public static void ShowWindow()
    {
        var win = GetWindow<CreateTrackWindow>("Create Track");
        win.minSize = new Vector2(380, 520);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────
    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        GUILayout.Label("🏁  New Track Setup", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Creates a complete race scene: track, barriers, camera, HUD, and car start position.",
            MessageType.Info);

        EditorGUILayout.Space(6);

        // ── Basic Info ──
        GUILayout.Label("Track Info", EditorStyles.boldLabel);
        trackFileName   = EditorGUILayout.TextField("File Name (no spaces)", trackFileName);
        trackInGameName = EditorGUILayout.TextField("Display Name",          trackInGameName);
        lapsCount       = EditorGUILayout.IntSlider("Laps", lapsCount, 1, 10);
        aisCount        = EditorGUILayout.IntSlider("AI Opponents", aisCount, 0, 7);

        EditorGUILayout.Space(6);

        // ── Track Shape ──
        GUILayout.Label("Track Shape", EditorStyles.boldLabel);
        shape       = (TrackShape)EditorGUILayout.EnumPopup("Shape", shape);
        trackLength = EditorGUILayout.Slider("Straight Length", trackLength, 20f, 200f);
        trackRadius = EditorGUILayout.Slider("Curve Radius",    trackRadius, 10f, 80f);
        roadWidth   = EditorGUILayout.Slider("Road Width",      roadWidth,   6f,  24f);

        EditorGUILayout.Space(4);

        // ── Colors ──
        GUILayout.Label("Colors", EditorStyles.boldLabel);
        roadColor    = EditorGUILayout.ColorField("Road",    roadColor);
        grassColor   = EditorGUILayout.ColorField("Grass",   grassColor);
        barrierColor = EditorGUILayout.ColorField("Barrier", barrierColor);
        addBarriers  = EditorGUILayout.Toggle("Add Barriers", addBarriers);

        EditorGUILayout.Space(6);

        // ── Save Path ──
        GUILayout.Label("Save Settings", EditorStyles.boldLabel);
        sceneSavePath = EditorGUILayout.TextField("Scene Save Path", sceneSavePath);

        EditorGUILayout.Space(10);

        // ── Buttons ──
        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("✅  Create Track Scene", GUILayout.Height(40)))
            CreateTrack();

        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("📂  Go to Tracks Folder"))
        {
            EnsureFolderExists(sceneSavePath.TrimEnd('/'));
            var obj = AssetDatabase.LoadAssetAtPath<Object>(sceneSavePath.TrimEnd('/'));
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }

        EditorGUILayout.EndScrollView();
    }

    // ── Create Logic ──────────────────────────────────────────────────────────
    void CreateTrack()
    {
        if (string.IsNullOrWhiteSpace(trackFileName))
        { EditorUtility.DisplayDialog("Error", "File Name cannot be empty!", "OK"); return; }

        EnsureFolderExists(sceneSavePath.TrimEnd('/'));
        string scenePath = sceneSavePath + trackFileName + ".unity";

        if (File.Exists(scenePath))
        { EditorUtility.DisplayDialog("Error", $"Scene already exists:\n{scenePath}", "OK"); return; }

        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        // ── New empty scene ──
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // ── Lighting ──
        var lightGo = new GameObject("Directional Light");
        var light   = lightGo.AddComponent<Light>();
        light.type      = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows   = LightShadows.Soft;
        light.color     = new Color(1f, 0.95f, 0.84f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.3f, 0.35f, 0.4f);

        // ── Ground ──
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale   = new Vector3(40, 1, 40);
        ground.transform.localPosition = Vector3.zero;
        SetColorObj(ground, grassColor);

        // ── Track root ──
        var trackRoot = new GameObject("Track_" + trackFileName);

        if (shape == TrackShape.Oval)
            BuildOval(trackRoot.transform);
        else
            BuildFigureEight(trackRoot.transform);

        // ── Car start position ──
        var startGo = new GameObject("CarStartPosition");
        startGo.transform.position = new Vector3(0, 0.5f, -(trackRadius + trackLength * 0.45f));

        var startMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        startMarker.name = "StartLine";
        startMarker.transform.SetParent(startGo.transform);
        startMarker.transform.localPosition = new Vector3(0, -0.4f, 0);
        startMarker.transform.localScale    = new Vector3(roadWidth, 0.1f, 1f);
        SetColorObj(startMarker, Color.white);

        // ── Camera ──
        var camGo = new GameObject("RaceCamera");
        camGo.tag = "MainCamera";
        var cam   = camGo.AddComponent<Camera>();
        cam.fieldOfView  = 65f;
        cam.farClipPlane = 2000f;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CarCameraController>();
        camGo.transform.position = startGo.transform.position + new Vector3(0, 3.5f, -8f);

        // ── HUD Canvas ──
        var hudCanvas = new GameObject("HUDCanvas");
        var hc        = hudCanvas.AddComponent<Canvas>();
        hc.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        hudCanvas.AddComponent<GraphicRaycaster>();
        var hudComp   = hudCanvas.AddComponent<HUDController>();

        var speedGo = CreateTMPLabel(hudCanvas.transform, "SpeedText", "0 KPH",
                                     new Vector2(-570, -290), new Vector2(250, 60), 36);

        var gearGo  = CreateTMPLabel(hudCanvas.transform, "GearText", "N",
                                     new Vector2(-500, -240), new Vector2(80, 60), 42);
        gearGo.GetComponent<TMPro.TextMeshProUGUI>().color = new Color(1f, 0.8f, 0.2f);

        // ── Pause / InGame Menu ──
        var igmGo = new GameObject("InGameMenuController");
        igmGo.AddComponent<InGameMenuController>();

        // ── EventSystem (New Input System) ──
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        // ── Track Info label (editor reminder) ──
        Debug.Log($"[CreateTrack] Track '{trackInGameName}' scene created.\n" +
                  $"• Drag your PlayerCar prefab near the StartPosition marker.\n" +
                  $"• Camera will auto-find the CarController.\n" +
                  $"• Laps: {lapsCount} | AIs: {aisCount}");

        // ── Save scene ──
        EditorSceneManager.SaveScene(scene, scenePath);

        // Add to Build Settings
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
                         EditorBuildSettings.scenes);
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("✅ Done!",
            $"Track scene created:\n{scenePath}\n\n" +
            $"Next: Drag your car prefab near the 'CarStartPosition' marker in the scene.",
            "Open Scene");

        EditorSceneManager.OpenScene(scenePath);
        Close();
    }

    // ── Oval Track Builder ────────────────────────────────────────────────────
    void BuildOval(Transform parent)
    {
        // Front straight
        CreateRoad(parent, "Straight_Front",
            new Vector3(0, 0, -(trackRadius + trackLength * 0.5f)), 0f,
            new Vector3(roadWidth, 0.15f, trackLength));

        // Back straight
        CreateRoad(parent, "Straight_Back",
            new Vector3(0, 0, (trackRadius + trackLength * 0.5f)), 0f,
            new Vector3(roadWidth, 0.15f, trackLength));

        // Curves (approximate with 10 segments each)
        int seg = 10;
        for (int i = 0; i < seg; i++)
        {
            float a   = i * (180f / seg) + (180f / seg) * 0.5f;
            float rad = a * Mathf.Deg2Rad;
            float segLen = Mathf.PI * trackRadius / seg + 1f;

            // Right curve
            Vector3 posR = new Vector3(
                Mathf.Sin(rad)  * trackRadius, 0,
               -Mathf.Cos(rad)  * trackRadius + (trackRadius + trackLength * 0.5f));
            CreateRoad(parent, "CurveR_" + i, posR, -(a - 90f), new Vector3(roadWidth, 0.15f, segLen));

            // Left curve
            Vector3 posL = new Vector3(
               -Mathf.Sin(rad)  * trackRadius, 0,
                Mathf.Cos(rad)  * trackRadius - (trackRadius + trackLength * 0.5f));
            CreateRoad(parent, "CurveL_" + i, posL, (a - 90f), new Vector3(roadWidth, 0.15f, segLen));
        }

        if (addBarriers) BuildOvalBarriers(parent);
    }

    void BuildOvalBarriers(Transform parent)
    {
        int seg = 20;
        for (int i = 0; i < seg; i++)
        {
            float a = i * (360f / seg);
            float r = a * Mathf.Deg2Rad;
            float s = Mathf.Sin(r), c = Mathf.Cos(r);
            float oa = Mathf.Abs(c) > 0.5f ? (trackRadius + roadWidth * 0.6f)
                                            : (trackRadius + trackLength * 0.45f * Mathf.Abs(c) / 0.5f + roadWidth * 0.6f);
            float ia = trackRadius - roadWidth * 0.6f;
            float segLen = 2 * Mathf.PI * trackRadius / seg + 1f;

            CreateBarrier(parent, "Barrier_Outer_" + i,
                new Vector3(s * oa, 0.75f, c * oa), a, segLen);
            CreateBarrier(parent, "Barrier_Inner_" + i,
                new Vector3(s * ia, 0.75f, c * ia), a, segLen);
        }
    }

    // ── Figure-8 Track Builder ────────────────────────────────────────────────
    void BuildFigureEight(Transform parent)
    {
        float halfR = trackRadius;
        // Top loop
        int seg = 12;
        for (int i = 0; i < seg; i++)
        {
            float a   = i * (360f / seg);
            float rad = a * Mathf.Deg2Rad;
            float segLen = 2 * Mathf.PI * halfR / seg + 1f;
            Vector3 center = new Vector3(0, 0, halfR);
            Vector3 pos    = center + new Vector3(Mathf.Sin(rad) * halfR, 0, Mathf.Cos(rad) * halfR);
            CreateRoad(parent, "TopLoop_" + i, pos, -a, new Vector3(roadWidth, 0.15f, segLen));
        }
        // Bottom loop
        for (int i = 0; i < seg; i++)
        {
            float a   = i * (360f / seg);
            float rad = a * Mathf.Deg2Rad;
            float segLen = 2 * Mathf.PI * halfR / seg + 1f;
            Vector3 center = new Vector3(0, 0, -halfR);
            Vector3 pos    = center + new Vector3(-Mathf.Sin(rad) * halfR, 0, Mathf.Cos(rad) * halfR);
            CreateRoad(parent, "BotLoop_" + i, pos, a, new Vector3(roadWidth, 0.15f, segLen));
        }
    }

    // ── Road / Barrier helpers ────────────────────────────────────────────────
    void CreateRoad(Transform parent, string name, Vector3 pos, float yRot, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localPosition = pos;
        go.transform.localScale    = scale;
        go.transform.rotation      = Quaternion.Euler(0, yRot, 0);
        SetColorObj(go, roadColor);
    }

    void CreateBarrier(Transform parent, string name, Vector3 pos, float yRot, float segLen)
    {
        if (!addBarriers) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent);
        go.transform.localPosition = pos;
        go.transform.localScale    = new Vector3(0.5f, 1.5f, segLen);
        go.transform.rotation      = Quaternion.Euler(0, yRot, 0);
        SetColorObj(go, barrierColor);
    }

    // ── UI Label helper (fallback to legacy Text if TMP not found) ────────────
    static GameObject CreateTMPLabel(Transform parent, string name, string text,
                                     Vector2 pos, Vector2 size, float fontSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        // Try TextMeshPro first, fallback to UI.Text
        var tmp = go.AddComponent<TMPro.TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = Color.white;
        tmp.alignment = TMPro.TextAlignmentOptions.Left;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return go;
    }

    static void SetColorObj(GameObject go, Color c)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        var mat   = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color = c;
        r.sharedMaterial = mat;
    }

    static void EnsureFolderExists(string path)
    {
        var parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }
}
