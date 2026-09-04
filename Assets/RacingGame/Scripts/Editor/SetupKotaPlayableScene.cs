#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem.UI;

public static class SetupKotaPlayableScene
{
    [MenuItem("RacingGame/Setup Kota Track Playable Scene")]
    public static void CreatePlayableKotaScene()
    {
        string scenePath = "Assets/RacingGame/Scenes/Kota_Race.unity";
        string fbxPath = "Assets/ACC_Multiplayer/Tracks FBX/Kota/6.5 test .fbx";

        GameObject trackModel = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (trackModel == null)
        {
            EditorUtility.DisplayDialog("Error", "Kota Track FBX not found at " + fbxPath, "OK");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "Kota_Race";

        // 1. Lighting
        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.3f;
        light.shadows = LightShadows.Soft;
        light.color = new Color(1f, 0.96f, 0.88f);
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.45f);

        // 2. Track Instance
        GameObject trackInstance = (GameObject)PrefabUtility.InstantiatePrefab(trackModel);
        trackInstance.name = "Kota_Track_Environment";
        trackInstance.transform.position = Vector3.zero;
        trackInstance.transform.rotation = Quaternion.identity;

        // Ensure all meshes have MeshColliders
        int colliderCount = 0;
        foreach (var mf in trackInstance.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
            {
                var mc = mf.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                colliderCount++;
            }
        }
        Debug.Log($"Added {colliderCount} MeshColliders to Kota track.");

        // 3. Skybox (if available)
        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets MOOD WARE/_MW Skybox/MAT/Skybox 17.mat");
        if (skyMat != null)
        {
            RenderSettings.skybox = skyMat;
        }

        // 4. Exact Kota track road coordinates provided by user
        Vector3 spawnPos = new Vector3(253.2f, -2.48f, 0f);

        // 5. Spawn Thar or Acura Car
        GameObject car = BuildPlayableCar(spawnPos);

        // 6. Camera
        var camGo = new GameObject("RaceCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 65f;
        cam.farClipPlane = 2000f;
        camGo.AddComponent<AudioListener>();
        var followCam = camGo.AddComponent<CarCameraController>();
        camGo.transform.position = spawnPos + new Vector3(0, 3.5f, -8f);

        // 7. HUD Canvas
        var hudCanvas = new GameObject("HUDCanvas");
        var hc = hudCanvas.AddComponent<Canvas>();
        hc.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        hudCanvas.AddComponent<GraphicRaycaster>();
        var hudComp = hudCanvas.AddComponent<HUDController>();

        // Speed Text
        var speedGo = new GameObject("SpeedText");
        speedGo.transform.SetParent(hudCanvas.transform, false);
        var tmp = speedGo.AddComponent<TextMeshProUGUI>();
        tmp.text = "0 KPH";
        tmp.fontSize = 40;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Left;
        var rt = speedGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(250, 60);
        rt.anchoredPosition = new Vector2(-570, -290);

        // Gear Text
        var gearGo = new GameObject("GearText");
        gearGo.transform.SetParent(hudCanvas.transform, false);
        var gTmp = gearGo.AddComponent<TextMeshProUGUI>();
        gTmp.text = "N";
        gTmp.fontSize = 46;
        gTmp.color = new Color(1f, 0.8f, 0.2f);
        var gRt = gearGo.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0.5f, 0.5f);
        gRt.anchorMax = new Vector2(0.5f, 0.5f);
        gRt.sizeDelta = new Vector2(80, 60);
        gRt.anchoredPosition = new Vector2(-500, -240);

        var hudSO = new SerializedObject(hudComp);
        hudSO.FindProperty("speedText").objectReferenceValue = tmp;
        hudSO.FindProperty("gearText").objectReferenceValue = gTmp;
        hudSO.ApplyModifiedProperties();

        // 8. EventSystem
        var es = new GameObject("EventSystem");
        es.AddComponent<UnityEngine.EventSystems.EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        // 9. InGameMenu
        var igmGo = new GameObject("InGameMenuController");
        igmGo.AddComponent<InGameMenuController>();

        // Save Scene
        EditorSceneManager.SaveScene(scene, scenePath);

        // Add to build settings
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool exists = false;
        foreach (var s in scenes) { if (s.path == scenePath) { exists = true; break; } }
        if (!exists)
        {
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Kota Track Ready!",
            $"Scene created successfully:\n{scenePath}\n\nPress PLAY to drive right now!", "Open Scene");

        EditorSceneManager.OpenScene(scenePath);
    }

    static GameObject BuildPlayableCar(Vector3 position)
    {
        // Check if Thar or Acura FBX exists
        string tharFbx = "Assets/Cars/Thar/THAR.fbx";
        string acuraFbx = "Assets/ACC_Multiplayer/Car FBX/acura/acura-nsx.fbx";

        GameObject carModel = AssetDatabase.LoadAssetAtPath<GameObject>(tharFbx);
        if (carModel == null)
            carModel = AssetDatabase.LoadAssetAtPath<GameObject>(acuraFbx);

        GameObject carRoot = new GameObject("PlayerCar");
        carRoot.tag = "Player";
        carRoot.transform.position = position;

        Rigidbody rb = carRoot.AddComponent<Rigidbody>();
        rb.mass = 1500f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.5f;

        if (carModel != null)
        {
            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(carModel, carRoot.transform);
            body.name = "CarMesh";
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;

            foreach (var c in body.GetComponentsInChildren<Collider>())
            {
                Object.DestroyImmediate(c);
            }
        }
        else
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Body";
            cube.transform.SetParent(carRoot.transform);
            cube.transform.localPosition = new Vector3(0, 0.4f, 0);
            cube.transform.localScale = new Vector3(2f, 0.8f, 4f);
            Object.DestroyImmediate(cube.GetComponent<BoxCollider>());
        }

        BoxCollider col = carRoot.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.6f, 0);
        col.size = new Vector3(2f, 1.2f, 4.4f);

        GameObject com = new GameObject("COM");
        com.transform.SetParent(carRoot.transform);
        com.transform.localPosition = new Vector3(0, -0.2f, 0);
        rb.centerOfMass = com.transform.localPosition;

        float wheelR = 0.38f;
        float wheelY = 0.1f;
        float wheelFZ = 1.35f;
        float wheelRZ = -1.35f;
        float wheelX = 0.95f;

        var wheelConfigs = new (string n, Vector3 pos)[]
        {
            ("WheelFL", new Vector3(-wheelX, wheelY, wheelFZ)),
            ("WheelFR", new Vector3( wheelX, wheelY, wheelFZ)),
            ("WheelRL", new Vector3(-wheelX, wheelY, wheelRZ)),
            ("WheelRR", new Vector3( wheelX, wheelY, wheelRZ)),
        };

        Wheel[] wheels = new Wheel[4];
        for (int i = 0; i < 4; i++)
        {
            var (wn, wp) = wheelConfigs[i];
            GameObject wcGo = new GameObject(wn + "_Collider");
            wcGo.transform.SetParent(carRoot.transform);
            wcGo.transform.localPosition = wp;

            WheelCollider wc = wcGo.AddComponent<WheelCollider>();
            wc.radius = wheelR;
            wc.mass = 25f;
            wc.suspensionDistance = 0.22f;

            wc.suspensionSpring = new JointSpring { spring = 42000f, damper = 4500f, targetPosition = 0.5f };
            wc.forwardFriction = new WheelFrictionCurve { extremumSlip = 0.4f, extremumValue = 1f, asymptoteSlip = 0.8f, asymptoteValue = 0.5f, stiffness = 1f };
            wc.sidewaysFriction = new WheelFrictionCurve { extremumSlip = 0.2f, extremumValue = 1f, asymptoteSlip = 0.5f, asymptoteValue = 0.75f, stiffness = 1f };

            GameObject wv = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wv.name = wn + "_View";
            wv.transform.SetParent(carRoot.transform);
            wv.transform.localScale = new Vector3(wheelR * 2f, 0.25f, wheelR * 2f);
            wv.transform.rotation = Quaternion.Euler(0, 0, 90f);
            Object.DestroyImmediate(wv.GetComponent<CapsuleCollider>());

            var rend = wv.GetComponent<Renderer>();
            if (rend != null)
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = Color.black;
                rend.sharedMaterial = mat;
            }

            wheels[i] = new Wheel { WheelCollider = wc, WheelView = wv.transform, SlipForSkid = 0.3f };
        }

        CarController cc = carRoot.AddComponent<CarController>();
        SerializedObject so = new SerializedObject(cc);

        void Assign(string prop, Wheel w)
        {
            var p = so.FindProperty(prop);
            p.FindPropertyRelative("WheelCollider").objectReferenceValue = w.WheelCollider;
            p.FindPropertyRelative("WheelView").objectReferenceValue = w.WheelView;
            p.FindPropertyRelative("SlipForSkid").floatValue = w.SlipForSkid;
        }

        Assign("FrontLeftWheel", wheels[0]);
        Assign("FrontRightWheel", wheels[1]);
        Assign("RearLeftWheel", wheels[2]);
        Assign("RearRightWheel", wheels[3]);
        so.FindProperty("COM").objectReferenceValue = com.transform;

        var cfg = so.FindProperty("CarConfig");
        cfg.FindPropertyRelative("MaxSteerAngle").floatValue = 32f;
        cfg.FindPropertyRelative("MaxMotorTorque").floatValue = 280f;
        cfg.FindPropertyRelative("MaxBrakeTorque").floatValue = 2500f;
        cfg.FindPropertyRelative("AutomaticGearBox").boolValue = true;
        cfg.FindPropertyRelative("GearsRatio").arraySize = 5;
        float[] grs = { 3.36f, 2.10f, 1.48f, 1.16f, 0.94f };
        for (int k = 0; k < 5; k++)
            cfg.FindPropertyRelative("GearsRatio").GetArrayElementAtIndex(k).floatValue = grs[k];

        var curve = new AnimationCurve();
        curve.AddKey(0f, 0.6f); curve.AddKey(1f, 1f);
        curve.AddKey(4f, 1f); curve.AddKey(6f, 0.8f); curve.AddKey(7f, 0.1f);
        cfg.FindPropertyRelative("MotorTorqueFromRpmCurve").animationCurveValue = curve;

        so.ApplyModifiedProperties();

        carRoot.AddComponent<UserControl>();
        return carRoot;
    }
}
#endif
