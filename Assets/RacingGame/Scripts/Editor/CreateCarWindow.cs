using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Window/Arcade Car Controller (ACC)/Create car
/// Creates a new car prefab in the scene with all required components wired up.
/// Standalone version — no Photon, no GameBalance dependency.
/// </summary>
public class CreateCarWindow : EditorWindow
{
    // ── Car Properties ────────────────────────────────────────────────────────
    string  carFileName    = "MyCar";
    string  carInGameName  = "My Car";
    Color   carColor       = Color.blue;

    // Physics
    float maxMotorTorque   = 200f;
    float maxBrakeTorque   = 2000f;
    float maxSteerAngle    = 30f;
    DriveTypeOption driveType = DriveTypeOption.RWD;

    // Wheel settings
    float wheelRadius      = 0.34f;
    float suspensionDist   = 0.20f;
    float suspensionSpring = 35000f;
    float suspensionDamper = 4500f;

    // Save path
    string savePath        = "Assets/RacingGame/Prefabs/Cars/";

    // Optional: drag a custom car mesh here
    GameObject customCarMesh;

    enum DriveTypeOption { RWD, FWD, AWD }

    Vector2 scroll;

    // ── Menu Item ─────────────────────────────────────────────────────────────
    [MenuItem("Window/Arcade Car Controller (ACC)/Create car")]
    public static void ShowWindow()
    {
        var win = GetWindow<CreateCarWindow>("Create Car");
        win.minSize = new Vector2(380, 500);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────
    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        GUILayout.Label("🚗  New Car Setup", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Creates a physics car prefab with WheelColliders, CarController & UserControl.\n" +
            "You can then assign a real 3D mesh in the Inspector.",
            MessageType.Info);

        EditorGUILayout.Space(6);

        // ── Basic Info ──
        GUILayout.Label("Basic Info", EditorStyles.boldLabel);
        carFileName   = EditorGUILayout.TextField("File Name (no spaces)", carFileName);
        carInGameName = EditorGUILayout.TextField("Display Name", carInGameName);
        carColor      = EditorGUILayout.ColorField("Car Color", carColor);

        EditorGUILayout.Space(6);

        // ── Custom Mesh ──
        GUILayout.Label("Custom Mesh (optional)", EditorStyles.boldLabel);
        customCarMesh = (GameObject)EditorGUILayout.ObjectField(
            "Car Mesh Prefab", customCarMesh, typeof(GameObject), false);
        EditorGUILayout.HelpBox("Leave empty for placeholder (blue cube car).", MessageType.None);

        EditorGUILayout.Space(6);

        // ── Physics ──
        GUILayout.Label("Car Physics", EditorStyles.boldLabel);
        driveType     = (DriveTypeOption)EditorGUILayout.EnumPopup("Drive Type", driveType);
        maxMotorTorque = EditorGUILayout.FloatField("Max Motor Torque", maxMotorTorque);
        maxBrakeTorque = EditorGUILayout.FloatField("Max Brake Torque", maxBrakeTorque);
        maxSteerAngle  = EditorGUILayout.Slider("Max Steer Angle", maxSteerAngle, 15f, 45f);

        EditorGUILayout.Space(4);

        // ── Wheels ──
        GUILayout.Label("Wheel Settings", EditorStyles.boldLabel);
        wheelRadius      = EditorGUILayout.Slider("Wheel Radius",       wheelRadius,      0.2f, 0.6f);
        suspensionDist   = EditorGUILayout.Slider("Suspension Distance", suspensionDist,  0.05f, 0.4f);
        suspensionSpring = EditorGUILayout.FloatField("Spring Force",   suspensionSpring);
        suspensionDamper = EditorGUILayout.FloatField("Damper Force",   suspensionDamper);

        EditorGUILayout.Space(6);

        // ── Save Path ──
        GUILayout.Label("Save Settings", EditorStyles.boldLabel);
        savePath = EditorGUILayout.TextField("Prefab Save Path", savePath);

        EditorGUILayout.Space(10);

        // ── Buttons ──
        GUI.backgroundColor = new Color(0.3f, 0.8f, 0.3f);
        if (GUILayout.Button("✅  Create Car Prefab", GUILayout.Height(40)))
            CreateCar();

        GUI.backgroundColor = Color.white;
        if (GUILayout.Button("📂  Go to Cars Folder"))
        {
            EnsureFolderExists(savePath.TrimEnd('/'));
            var obj = AssetDatabase.LoadAssetAtPath<Object>(savePath.TrimEnd('/'));
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }

        EditorGUILayout.EndScrollView();
    }

    // ── Create Logic ──────────────────────────────────────────────────────────
    void CreateCar()
    {
        if (string.IsNullOrWhiteSpace(carFileName))
        { EditorUtility.DisplayDialog("Error", "File Name cannot be empty!", "OK"); return; }

        EnsureFolderExists(savePath.TrimEnd('/'));
        string prefabPath = savePath + carFileName + ".prefab";

        if (File.Exists(prefabPath))
        { EditorUtility.DisplayDialog("Error", $"Prefab already exists:\n{prefabPath}", "OK"); return; }

        // ── Build car GameObject ──
        var carRoot = new GameObject(carFileName);

        // Rigidbody
        var rb         = carRoot.AddComponent<Rigidbody>();
        rb.mass        = 1400f;
        rb.linearDamping        = 0.05f;
        rb.angularDamping = 0.5f;

        // Car body visual / mesh
        GameObject body;
        if (customCarMesh != null)
        {
            body      = (GameObject)PrefabUtility.InstantiatePrefab(customCarMesh, carRoot.transform);
            body.name = "CarMesh";
        }
        else
        {
            body      = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "CarBody";
            body.transform.SetParent(carRoot.transform);
            body.transform.localPosition = new Vector3(0, 0.35f, 0);
            body.transform.localScale    = new Vector3(2f, 0.7f, 4.2f);
            Object.DestroyImmediate(body.GetComponent<BoxCollider>());
            SetColor(body, carColor);

            var roof      = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name     = "CarRoof";
            roof.transform.SetParent(carRoot.transform);
            roof.transform.localPosition = new Vector3(0, 0.85f, -0.2f);
            roof.transform.localScale    = new Vector3(1.8f, 0.5f, 2.4f);
            Object.DestroyImmediate(roof.GetComponent<BoxCollider>());
            SetColor(roof, carColor * 0.85f);
        }

        // Box Collider on root
        var col    = carRoot.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.4f, 0);
        col.size   = new Vector3(2f, 0.9f, 4.2f);

        // COM
        var comGo  = new GameObject("COM");
        comGo.transform.SetParent(carRoot.transform);
        comGo.transform.localPosition = new Vector3(0, -0.3f, 0);
        rb.centerOfMass = comGo.transform.localPosition;

        // Wheel positions
        float wY  = -0.05f, wFZ = 1.4f, wRZ = -1.4f, wX = 1.0f;
        var wheelData = new (string n, Vector3 pos)[]
        {
            ("WheelFL", new Vector3(-wX, wY, wFZ)),
            ("WheelFR", new Vector3( wX, wY, wFZ)),
            ("WheelRL", new Vector3(-wX, wY, wRZ)),
            ("WheelRR", new Vector3( wX, wY, wRZ)),
        };

        var wheels = new Wheel[4];
        for (int i = 0; i < 4; i++)
        {
            var (wn, wp) = wheelData[i];

            var wcGo = new GameObject(wn + "_Collider");
            wcGo.transform.SetParent(carRoot.transform);
            wcGo.transform.localPosition = wp;

            var wc              = wcGo.AddComponent<WheelCollider>();
            wc.radius           = wheelRadius;
            wc.mass             = 25f;
            wc.suspensionDistance = suspensionDist;

            wc.suspensionSpring = new JointSpring
            { spring = suspensionSpring, damper = suspensionDamper, targetPosition = 0.5f };

            wc.forwardFriction = new WheelFrictionCurve
            { extremumSlip = 0.4f, extremumValue = 1f, asymptoteSlip = 0.8f, asymptoteValue = 0.5f, stiffness = 1f };
            wc.sidewaysFriction = new WheelFrictionCurve
            { extremumSlip = 0.2f, extremumValue = 1f, asymptoteSlip = 0.5f, asymptoteValue = 0.75f, stiffness = 1f };

            // Wheel mesh (cylinder)
            var wv      = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wv.name     = wn + "_View";
            wv.transform.SetParent(carRoot.transform);
            wv.transform.localScale = new Vector3(wheelRadius * 2f, wheelRadius * 0.6f, wheelRadius * 2f);
            Object.DestroyImmediate(wv.GetComponent<CapsuleCollider>());
            wv.transform.rotation = Quaternion.Euler(0, 0, 90f);
            SetColor(wv, Color.black);

            wheels[i] = new Wheel
            { WheelCollider = wc, WheelView = wv.transform, SlipForSkid = 0.3f };
        }

        // CarController
        var cc = carRoot.AddComponent<CarController>();
        var so = new SerializedObject(cc);
        AssignWheelProp(so, "FrontLeftWheel",  wheels[0]);
        AssignWheelProp(so, "FrontRightWheel", wheels[1]);
        AssignWheelProp(so, "RearLeftWheel",   wheels[2]);
        AssignWheelProp(so, "RearRightWheel",  wheels[3]);
        so.FindProperty("COM").objectReferenceValue = comGo.transform;

        var cfg = so.FindProperty("CarConfig");
        cfg.FindPropertyRelative("MaxSteerAngle").floatValue   = maxSteerAngle;
        cfg.FindPropertyRelative("MaxMotorTorque").floatValue  = maxMotorTorque;
        cfg.FindPropertyRelative("MaxBrakeTorque").floatValue  = maxBrakeTorque;
        cfg.FindPropertyRelative("MaxRPM").floatValue          = 7000f;
        cfg.FindPropertyRelative("MinRPM").floatValue          = 700f;
        cfg.FindPropertyRelative("CutOffRPM").floatValue       = 6800f;
        cfg.FindPropertyRelative("CutOffOffsetRPM").floatValue = 500f;
        cfg.FindPropertyRelative("CutOffTime").floatValue      = 0.1f;
        cfg.FindPropertyRelative("RpmToNextGear").floatValue   = 6500f;
        cfg.FindPropertyRelative("RpmToPrevGear").floatValue   = 4500f;
        cfg.FindPropertyRelative("MainRatio").floatValue       = 3.7f;
        cfg.FindPropertyRelative("ReversGearRatio").floatValue = 3.36f;
        cfg.FindPropertyRelative("RpmEngineToRpmWheelsLerpSpeed").floatValue = 15f;
        cfg.FindPropertyRelative("AutomaticGearBox").boolValue = true;

        var gearsArr = cfg.FindPropertyRelative("GearsRatio");
        float[] grs  = { 3.36f, 2.10f, 1.48f, 1.16f, 0.94f };
        gearsArr.arraySize = grs.Length;
        for (int i = 0; i < grs.Length; i++)
            gearsArr.GetArrayElementAtIndex(i).floatValue = grs[i];

        var curve = new AnimationCurve();
        curve.AddKey(0f, 0.6f); curve.AddKey(1f, 1f);
        curve.AddKey(4f, 1f);   curve.AddKey(6f, 0.8f); curve.AddKey(7f, 0.1f);
        cfg.FindPropertyRelative("MotorTorqueFromRpmCurve").animationCurveValue = curve;

        // DriveType
        int dtIndex = driveType == DriveTypeOption.AWD ? 2
                    : driveType == DriveTypeOption.FWD ? 1 : 0;
        cfg.FindPropertyRelative("DriveType").enumValueIndex = dtIndex;

        so.ApplyModifiedProperties();

        // UserControl
        carRoot.AddComponent<UserControl>();

        // Save as prefab
        bool ok;
        var prefab = PrefabUtility.SaveAsPrefabAsset(carRoot, prefabPath, out ok);
        Object.DestroyImmediate(carRoot);

        if (ok)
        {
            AssetDatabase.Refresh();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            EditorUtility.DisplayDialog("✅ Done!",
                $"Car prefab created:\n{prefabPath}\n\nDrag it into your RaceScene to use!", "OK");
            Close();
        }
        else
        {
            EditorUtility.DisplayDialog("Error", "Failed to save prefab. Check console.", "OK");
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    static void AssignWheelProp(SerializedObject so, string name, Wheel w)
    {
        var p = so.FindProperty(name);
        p.FindPropertyRelative("WheelCollider").objectReferenceValue = w.WheelCollider;
        p.FindPropertyRelative("WheelView").objectReferenceValue     = w.WheelView;
        p.FindPropertyRelative("SlipForSkid").floatValue             = w.SlipForSkid;
    }

    static void SetColor(GameObject go, Color c)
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
