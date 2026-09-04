using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// EDITOR TOOL — Run this from the menu: RacingGame > Setup Scenes
/// It creates the MainMenu and RaceScene completely from scratch
/// with all required GameObjects, components, and wiring.
/// </summary>
public static class RacingGameSceneSetup
{
#if UNITY_EDITOR
    // ─────────────────────────────────────────────────────────────────────────
    //  MENU ITEMS
    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("RacingGame/1. Setup MainMenu Scene")]
    public static void SetupMainMenuScene()
    {
        string scenePath = "Assets/RacingGame/Scenes/MainMenu.unity";
        EnsureFolderExists("Assets/RacingGame/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "MainMenu";

        // ── Directional Light ──
        var lightGo = new GameObject("Directional Light");
        var light   = lightGo.AddComponent<Light>();
        light.type       = LightType.Directional;
        light.intensity  = 1f;
        light.color      = new Color(1f, 0.95f, 0.84f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // ── Camera ──
        var camGo  = new GameObject("Main Camera");
        camGo.tag  = "MainCamera";
        var cam    = camGo.AddComponent<Camera>();
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = new Color(0.08f, 0.08f, 0.14f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0, 2, -10);

        // ── Canvas ──
        var canvasGo = new GameObject("MenuCanvas");
        var canvas   = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.AddComponent<GraphicRaycaster>();

        var menuUI = canvasGo.AddComponent<MainMenuUI>();

        // Background panel
        var bg    = CreateUIImage(canvasGo.transform, "Background",
                                  new Color(0.05f, 0.05f, 0.1f, 1f));
        var bgRT  = bg.GetComponent<RectTransform>();
        bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
        bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;

        // Title
        var titleGo  = CreateTMPText(canvasGo.transform, "TitleText", "CAR RACING",
                                     new Vector2(0, 120), new Vector2(600, 100), 64);
        titleGo.GetComponent<TextMeshProUGUI>().color = Color.white;
        titleGo.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

        // Subtitle
        CreateTMPText(canvasGo.transform, "SubtitleText", "PRESS START TO RACE",
                      new Vector2(0, 40), new Vector2(500, 50), 22).
            GetComponent<TextMeshProUGUI>().color = new Color(0.7f, 0.7f, 0.7f);

        // START button
        var startBtn = CreateButton(canvasGo.transform, "StartButton", "START RACE",
                                    new Vector2(0, -60), new Vector2(300, 70),
                                    new Color(0.1f, 0.6f, 0.1f));

        // QUIT button
        var quitBtn = CreateButton(canvasGo.transform, "QuitButton", "QUIT",
                                   new Vector2(0, -150), new Vector2(200, 55),
                                   new Color(0.5f, 0.1f, 0.1f));

        // Controls hint
        var hint = CreateTMPText(canvasGo.transform, "ControlsHint",
                                 "WASD / Arrows = Drive   |   Space = Handbrake   |   R = Reset   |   ESC = Pause",
                                 new Vector2(0, -270), new Vector2(800, 40), 16);
        hint.GetComponent<TextMeshProUGUI>().color = new Color(0.6f, 0.6f, 0.6f);

        // Wire up MainMenuUI via SerializedObject
        var so = new SerializedObject(menuUI);
        so.FindProperty("raceSceneName").stringValue  = "RaceScene";
        so.FindProperty("startButton").objectReferenceValue = startBtn.GetComponent<Button>();
        so.FindProperty("quitButton").objectReferenceValue  = quitBtn.GetComponent<Button>();
        so.FindProperty("titleText").objectReferenceValue   = titleGo.GetComponent<TextMeshProUGUI>();
        so.ApplyModifiedProperties();

        // EventSystem
        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("[RacingGame] MainMenu scene created at: " + scenePath);

        AddSceneToBuildSettings(scenePath);
    }

    // ─────────────────────────────────────────────────────────────────────────
    [MenuItem("RacingGame/2. Setup RaceScene")]
    public static void SetupRaceScene()
    {
        string scenePath = "Assets/RacingGame/Scenes/RaceScene.unity";
        EnsureFolderExists("Assets/RacingGame/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "RaceScene";

        // ── Lighting ──
        var lightGo = new GameObject("Directional Light");
        var light   = lightGo.AddComponent<Light>();
        light.type      = LightType.Directional;
        light.intensity = 1.2f;
        light.shadows   = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.3f, 0.35f, 0.4f);

        // ── Ground / Track ──
        BuildOvalTrack();

        // ── Car ──
        var car = BuildCarPrefab();
        car.transform.position = new Vector3(0, 0.5f, -20f);

        // ── Camera ──
        var camGo = new GameObject("RaceCamera");
        camGo.tag = "MainCamera";
        var cam   = camGo.AddComponent<Camera>();
        cam.fieldOfView      = 65f;
        cam.farClipPlane     = 2000f;
        cam.clearFlags       = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();
        var followCam = camGo.AddComponent<CarCameraController>();
        camGo.transform.position = car.transform.position + new Vector3(0, 3.5f, -8f);

        // ── HUD Canvas ──
        var hudCanvas = new GameObject("HUDCanvas");
        var hc        = hudCanvas.AddComponent<Canvas>();
        hc.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        hudCanvas.AddComponent<GraphicRaycaster>();

        var hudComp = hudCanvas.AddComponent<HUDController>();

        // Speed display (bottom left)
        var speedGo  = CreateTMPText(hudCanvas.transform, "SpeedText", "0 KPH",
                                     new Vector2(-570, -290), new Vector2(250, 60), 36);
        speedGo.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        speedGo.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        speedGo.GetComponent<TextMeshProUGUI>().color = Color.white;
        speedGo.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;

        // Gear display
        var gearGo   = CreateTMPText(hudCanvas.transform, "GearText", "N",
                                     new Vector2(-500, -240), new Vector2(80, 60), 42);
        gearGo.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        gearGo.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        gearGo.GetComponent<TextMeshProUGUI>().color = new Color(1f, 0.8f, 0.2f);
        gearGo.GetComponent<TextMeshProUGUI>().fontStyle = FontStyles.Bold;

        // Controls hint (top right)
        var ctrlHint = CreateTMPText(hudCanvas.transform, "ControlsHint",
                                     "WASD/Arrows = Drive   Space = Handbrake   R = Reset   ESC = Pause",
                                     new Vector2(0, 330), new Vector2(900, 40), 14);
        ctrlHint.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        ctrlHint.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        ctrlHint.GetComponent<TextMeshProUGUI>().color = new Color(0.7f, 0.7f, 0.7f);
        ctrlHint.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Center;

        // Pause Panel
        var inGameMenuGo = new GameObject("InGameMenuController");
        var igm = inGameMenuGo.AddComponent<InGameMenuController>();
        var pausePanel = CreateUIImage(hudCanvas.transform, "PausePanel",
                                       new Color(0, 0, 0, 0.7f));
        var ppRT = pausePanel.GetComponent<RectTransform>();
        ppRT.anchorMin = Vector2.zero; ppRT.anchorMax = Vector2.one;
        ppRT.offsetMin = Vector2.zero; ppRT.offsetMax = Vector2.zero;
        pausePanel.SetActive(false);

        var pauseTitle = CreateTMPText(pausePanel.transform, "PauseTitle", "PAUSED",
                                       new Vector2(0, 80), new Vector2(400, 80), 52);
        pauseTitle.GetComponent<TextMeshProUGUI>().color = Color.white;

        var resumeBtn  = CreateButton(pausePanel.transform, "ResumeButton", "RESUME",
                                      new Vector2(0, -20), new Vector2(250, 60),
                                      new Color(0.1f, 0.6f, 0.1f));
        var menuBtn    = CreateButton(pausePanel.transform, "MainMenuButton", "MAIN MENU",
                                      new Vector2(0, -100), new Vector2(250, 60),
                                      new Color(0.5f, 0.1f, 0.1f));

        // Wire HUD
        var hudSO = new SerializedObject(hudComp);
        hudSO.FindProperty("speedText").objectReferenceValue = speedGo.GetComponent<TextMeshProUGUI>();
        hudSO.FindProperty("gearText").objectReferenceValue  = gearGo.GetComponent<TextMeshProUGUI>();
        hudSO.ApplyModifiedProperties();

        // Wire InGameMenu
        var igmSO = new SerializedObject(igm);
        igmSO.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
        igmSO.FindProperty("pausePanel").objectReferenceValue   = pausePanel;
        igmSO.FindProperty("resumeButton").objectReferenceValue = resumeBtn.GetComponent<Button>();
        igmSO.FindProperty("mainMenuButton").objectReferenceValue = menuBtn.GetComponent<Button>();
        igmSO.ApplyModifiedProperties();

        // EventSystem
        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("[RacingGame] RaceScene created at: " + scenePath);

        AddSceneToBuildSettings(scenePath);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  OVAL TRACK BUILDER
    // ─────────────────────────────────────────────────────────────────────────
    static void BuildOvalTrack()
    {
        var trackRoot = new GameObject("Track");

        // Ground plane
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(trackRoot.transform);
        ground.transform.localScale   = new Vector3(30, 1, 30);
        ground.transform.localPosition = Vector3.zero;
        SetColor(ground, new Color(0.25f, 0.55f, 0.25f)); // Grass green

        // Track surface (oval road approximated with a stretched cube)
        BuildOvalRoadSegments(trackRoot.transform);

        // Barriers
        BuildBarriers(trackRoot.transform);
    }

    static void BuildOvalRoadSegments(Transform parent)
    {
        // Simple oval: 2 straight segments + 2 curved (approximated with 8 pieces each)
        float roadW = 12f, roadH = 0.15f;
        float straight = 60f;
        float radius   = 30f;
        int   curveSeg = 8;

        // Front straight
        CreateRoadSegment(parent, "Straight_Front",
            new Vector3(0, 0, -(radius + straight * 0.5f)),
            new Vector3(roadW, roadH, straight));

        // Back straight
        CreateRoadSegment(parent, "Straight_Back",
            new Vector3(0, 0, (radius + straight * 0.5f)),
            new Vector3(roadW, roadH, straight));

        // Curved sections (approximate with boxes)
        float segAngle = 180f / curveSeg;
        for (int i = 0; i < curveSeg; i++)
        {
            float angle = i * segAngle + segAngle * 0.5f;
            float rad   = angle * Mathf.Deg2Rad;

            // Right curve
            Vector3 posR  = new Vector3(Mathf.Sin(rad) * radius, 0, -Mathf.Cos(rad) * radius + (radius + straight * 0.5f));
            var segR      = CreateRoadSegment(parent, "CurveR_" + i, posR,
                                              new Vector3(roadW, roadH, Mathf.PI * radius / curveSeg + 1f));
            segR.transform.rotation = Quaternion.Euler(0, -angle + 90, 0);

            // Left curve
            Vector3 posL  = new Vector3(-Mathf.Sin(rad) * radius, 0, Mathf.Cos(rad) * radius - (radius + straight * 0.5f));
            var segL      = CreateRoadSegment(parent, "CurveL_" + i, posL,
                                              new Vector3(roadW, roadH, Mathf.PI * radius / curveSeg + 1f));
            segL.transform.rotation = Quaternion.Euler(0, angle + 90, 0);
        }
    }

    static GameObject CreateRoadSegment(Transform parent, string name, Vector3 pos, Vector3 scale)
    {
        var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
        seg.name = name;
        seg.transform.SetParent(parent);
        seg.transform.localPosition = pos;
        seg.transform.localScale    = scale;
        SetColor(seg, new Color(0.2f, 0.2f, 0.2f)); // Dark asphalt
        return seg;
    }

    static void BuildBarriers(Transform parent)
    {
        float radius = 30f, straight = 60f, barrierH = 1.5f, barrierW = 0.5f;
        int   seg    = 20;

        for (int i = 0; i < seg; i++)
        {
            float angle = i * (360f / seg);
            float rad   = angle * Mathf.Deg2Rad;

            // Outer barrier (ellipse)
            float outerR = radius + 7.5f;
            float x = Mathf.Sin(rad);
            float z = Mathf.Cos(rad);
            float adjR = Mathf.Abs(z) > 0.5f ? outerR : (outerR + straight * 0.5f * Mathf.Abs(z) / 0.5f);

            var outerB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outerB.name = "Barrier_Outer_" + i;
            outerB.transform.SetParent(parent);
            outerB.transform.position = new Vector3(x * adjR, barrierH * 0.5f, z * adjR);
            outerB.transform.rotation = Quaternion.Euler(0, angle, 0);
            outerB.transform.localScale = new Vector3(barrierW, barrierH, (2 * Mathf.PI * adjR / seg) + 0.5f);
            SetColor(outerB, new Color(0.8f, 0.1f, 0.1f));

            // Inner barrier
            float innerR = radius - 7.5f;
            var innerB = GameObject.CreatePrimitive(PrimitiveType.Cube);
            innerB.name = "Barrier_Inner_" + i;
            innerB.transform.SetParent(parent);
            innerB.transform.position = new Vector3(x * innerR, barrierH * 0.5f, z * innerR);
            innerB.transform.rotation = Quaternion.Euler(0, angle, 0);
            innerB.transform.localScale = new Vector3(barrierW, barrierH, (2 * Mathf.PI * innerR / seg) + 0.5f);
            SetColor(innerB, new Color(0.8f, 0.1f, 0.1f));
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  CAR BUILDER
    // ─────────────────────────────────────────────────────────────────────────
    static GameObject BuildCarPrefab()
    {
        var carRoot = new GameObject("PlayerCar");
        carRoot.tag = "Player";

        // Rigidbody
        var rb         = carRoot.AddComponent<Rigidbody>();
        rb.mass        = 1400f;
        rb.linearDamping        = 0.05f;
        rb.angularDamping = 0.5f;
        rb.centerOfMass = new Vector3(0, -0.3f, 0);

        // Car body visual
        var body   = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name  = "CarBody";
        body.transform.SetParent(carRoot.transform);
        body.transform.localPosition = new Vector3(0, 0.35f, 0);
        body.transform.localScale    = new Vector3(2f, 0.7f, 4.2f);
        Destroy(body.GetComponent<BoxCollider>());
        SetColor(body, new Color(0.1f, 0.3f, 0.9f)); // Blue car

        // Roof
        var roof  = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "CarRoof";
        roof.transform.SetParent(carRoot.transform);
        roof.transform.localPosition = new Vector3(0, 0.85f, -0.2f);
        roof.transform.localScale    = new Vector3(1.8f, 0.5f, 2.4f);
        Destroy(roof.GetComponent<BoxCollider>());
        SetColor(roof, new Color(0.08f, 0.25f, 0.75f));

        // Collider
        var col         = carRoot.AddComponent<BoxCollider>();
        col.center      = new Vector3(0, 0.4f, 0);
        col.size        = new Vector3(2f, 0.9f, 4.2f);

        // Wheel positions: FL, FR, RL, RR
        float wheelY   = -0.05f;
        float wheelFZ  =  1.4f;
        float wheelRZ  = -1.4f;
        float wheelX   =  1.0f;
        float wheelR   =  0.34f;

        var wheelData = new (string name, Vector3 pos, bool isFront)[]
        {
            ("WheelFL", new Vector3(-wheelX, wheelY, wheelFZ), true),
            ("WheelFR", new Vector3( wheelX, wheelY, wheelFZ), true),
            ("WheelRL", new Vector3(-wheelX, wheelY, wheelRZ), false),
            ("WheelRR", new Vector3( wheelX, wheelY, wheelRZ), false),
        };

        var wheels = new Wheel[4];
        for (int i = 0; i < 4; i++)
        {
            var (wName, wPos, isFront) = wheelData[i];

            // WheelCollider holder
            var wcGo  = new GameObject(wName + "_Collider");
            wcGo.transform.SetParent(carRoot.transform);
            wcGo.transform.localPosition = wPos;

            var wc   = wcGo.AddComponent<WheelCollider>();
            wc.radius              = wheelR;
            wc.mass                = 25f;
            wc.suspensionDistance  = 0.2f;
            wc.forceAppPointDistance = 0f;

            var spring          = wc.suspensionSpring;
            spring.spring       = 35000f;
            spring.damper       = 4500f;
            spring.targetPosition = 0.5f;
            wc.suspensionSpring = spring;

            var fwdFric        = wc.forwardFriction;
            fwdFric.extremumSlip   = 0.4f;
            fwdFric.extremumValue  = 1f;
            fwdFric.asymptoteSlip  = 0.8f;
            fwdFric.asymptoteValue = 0.5f;
            fwdFric.stiffness      = 1f;
            wc.forwardFriction = fwdFric;

            var sideFric        = wc.sidewaysFriction;
            sideFric.extremumSlip   = 0.2f;
            sideFric.extremumValue  = 1f;
            sideFric.asymptoteSlip  = 0.5f;
            sideFric.asymptoteValue = 0.75f;
            sideFric.stiffness      = 1f;
            wc.sidewaysFriction = sideFric;

            // Wheel visual (cylinder mesh)
            var wView  = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wView.name = wName + "_View";
            wView.transform.SetParent(carRoot.transform);
            wView.transform.localScale = new Vector3(wheelR * 2f, wheelR * 0.6f, wheelR * 2f);
            Destroy(wView.GetComponent<CapsuleCollider>());
            wView.transform.rotation = Quaternion.Euler(0, 0, 90f); // Rotate so cylinder = wheel shape
            SetColor(wView, Color.black);

            wheels[i] = new Wheel
            {
                WheelCollider = wc,
                WheelView     = wView.transform,
                SlipForSkid   = 0.3f
            };
        }

        // Center of Mass helper
        var comGo = new GameObject("COM");
        comGo.transform.SetParent(carRoot.transform);
        comGo.transform.localPosition = new Vector3(0, -0.3f, 0);

        // CarController
        var cc = carRoot.AddComponent<CarController>();

        // Assign wheels via SerializedObject
        var so = new SerializedObject(cc);
        AssignWheel(so, "FrontLeftWheel",  wheels[0]);
        AssignWheel(so, "FrontRightWheel", wheels[1]);
        AssignWheel(so, "RearLeftWheel",   wheels[2]);
        AssignWheel(so, "RearRightWheel",  wheels[3]);
        so.FindProperty("COM").objectReferenceValue = comGo.transform;

        // Set car config defaults
        var configProp = so.FindProperty("CarConfig");
        configProp.FindPropertyRelative("MaxSteerAngle").floatValue  = 30f;
        configProp.FindPropertyRelative("MaxMotorTorque").floatValue = 200f;
        configProp.FindPropertyRelative("MaxBrakeTorque").floatValue = 2000f;
        configProp.FindPropertyRelative("MaxRPM").floatValue         = 7000f;
        configProp.FindPropertyRelative("MinRPM").floatValue         = 700f;
        configProp.FindPropertyRelative("CutOffRPM").floatValue      = 6800f;
        configProp.FindPropertyRelative("CutOffOffsetRPM").floatValue= 500f;
        configProp.FindPropertyRelative("CutOffTime").floatValue     = 0.1f;
        configProp.FindPropertyRelative("RpmToNextGear").floatValue  = 6500f;
        configProp.FindPropertyRelative("RpmToPrevGear").floatValue  = 4500f;
        configProp.FindPropertyRelative("MainRatio").floatValue      = 3.7f;
        configProp.FindPropertyRelative("ReversGearRatio").floatValue= 3.36f;
        configProp.FindPropertyRelative("RpmEngineToRpmWheelsLerpSpeed").floatValue = 15f;
        configProp.FindPropertyRelative("AutomaticGearBox").boolValue = true;

        var gearsArray = configProp.FindPropertyRelative("GearsRatio");
        gearsArray.arraySize = 5;
        float[] gears = { 3.36f, 2.10f, 1.48f, 1.16f, 0.94f };
        for (int i = 0; i < 5; i++)
            gearsArray.GetArrayElementAtIndex(i).floatValue = gears[i];

        // Torque curve
        var curve  = new AnimationCurve();
        curve.AddKey(0f, 0.6f);
        curve.AddKey(1f, 1f);
        curve.AddKey(4f, 1f);
        curve.AddKey(6f, 0.8f);
        curve.AddKey(7f, 0.1f);
        configProp.FindPropertyRelative("MotorTorqueFromRpmCurve").animationCurveValue = curve;

        var driftProp = so.FindProperty("DriftConfig");
        driftProp.FindPropertyRelative("SteerAngleChangeSpeed").floatValue = 120f;
        driftProp.FindPropertyRelative("MinSpeedForSteerHelp").floatValue  = 20f;
        driftProp.FindPropertyRelative("HelpSteerPower").floatValue        = 0.1f;

        so.ApplyModifiedProperties();

        // UserControl
        carRoot.AddComponent<UserControl>();

        return carRoot;
    }

    static void AssignWheel(SerializedObject so, string propName, Wheel w)
    {
        var prop = so.FindProperty(propName);
        prop.FindPropertyRelative("WheelCollider").objectReferenceValue = w.WheelCollider;
        prop.FindPropertyRelative("WheelView").objectReferenceValue     = w.WheelView;
        prop.FindPropertyRelative("SlipForSkid").floatValue             = w.SlipForSkid;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  UI HELPERS
    // ─────────────────────────────────────────────────────────────────────────
    static GameObject CreateUIImage(Transform parent, string name, Color color)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    static GameObject CreateTMPText(Transform parent, string name, string text,
                                    Vector2 anchoredPos, Vector2 size, float fontSize)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color     = Color.white;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = anchoredPos;
        return go;
    }

    static GameObject CreateButton(Transform parent, string name, string label,
                                   Vector2 pos, Vector2 size, Color bgColor)
    {
        var go  = CreateUIImage(parent, name, bgColor);
        var rt  = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot     = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = bgColor * 1.3f;
        colors.pressedColor     = bgColor * 0.7f;
        btn.colors = colors;

        CreateTMPText(go.transform, "Label", label, Vector2.zero, size, Mathf.Min(size.y * 0.45f, 28f));
        return go;
    }

    static void CreateEventSystem()
    {
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        // Use new Input System UI module — avoids "switched to Input System" errors
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
    }

    static void SetColor(GameObject go, Color color)
    {
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        var mat    = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        mat.color  = color;
        r.sharedMaterial = mat;
    }

    static void EnsureFolderExists(string path)
    {
        var parts  = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
                         EditorBuildSettings.scenes);

        bool exists = false;
        foreach (var s in scenes)
            if (s.path == scenePath) { exists = true; break; }

        if (!exists)
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    static void Destroy(Object obj)
    {
        Object.DestroyImmediate(obj);
    }
#endif
}
