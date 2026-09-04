#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class QuickCarGenerator
{
    [MenuItem("RacingGame/Cars/Generate Thar Prefab")]
    public static void GenerateThar()
    {
        string fbxPath = "Assets/Cars/Thar/THAR.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            EditorUtility.DisplayDialog("Error", "THAR.fbx not found at " + fbxPath, "OK");
            return;
        }
        BuildCar(fbx, "Thar_Player", 280f, 2500f, 32f);
    }

    [MenuItem("RacingGame/Cars/Generate Acura Prefab")]
    public static void GenerateAcura()
    {
        string fbxPath = "Assets/ACC_Multiplayer/Car FBX/acura/acura-nsx.fbx";
        GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (fbx == null)
        {
            EditorUtility.DisplayDialog("Error", "acura-nsx.fbx not found at " + fbxPath, "OK");
            return;
        }
        BuildCar(fbx, "Acura_NSX_Player", 350f, 3000f, 30f);
    }

    static void BuildCar(GameObject model, string name, float motorTorque, float brakeTorque, float steerAngle)
    {
        string folder = "Assets/RacingGame/Prefabs/Cars";
        if (!AssetDatabase.IsValidFolder("Assets/RacingGame/Prefabs"))
            AssetDatabase.CreateFolder("Assets/RacingGame", "Prefabs");
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/RacingGame/Prefabs", "Cars");

        string prefabPath = folder + "/" + name + ".prefab";

        GameObject carRoot = new GameObject(name);
        carRoot.tag = "Player";

        Rigidbody rb = carRoot.AddComponent<Rigidbody>();
        rb.mass = 1500f;
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.5f;

        GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(model, carRoot.transform);
        body.name = "CarMesh";
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.identity;

        // Remove any existing colliders from body
        foreach (var c in body.GetComponentsInChildren<Collider>())
        {
            Object.DestroyImmediate(c);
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

            wc.suspensionSpring = new JointSpring { spring = 40000f, damper = 4500f, targetPosition = 0.5f };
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
        cfg.FindPropertyRelative("MaxSteerAngle").floatValue = steerAngle;
        cfg.FindPropertyRelative("MaxMotorTorque").floatValue = motorTorque;
        cfg.FindPropertyRelative("MaxBrakeTorque").floatValue = brakeTorque;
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

        bool ok;
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(carRoot, prefabPath, out ok);
        Object.DestroyImmediate(carRoot);

        if (ok)
        {
            AssetDatabase.Refresh();
            Selection.activeObject = saved;
            EditorGUIUtility.PingObject(saved);
            EditorUtility.DisplayDialog("Success", $"Created ready-to-drive prefab:\n{prefabPath}\n\nDrag into any scene to race!", "OK");
        }
    }
}
#endif
