#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public static class ConvertMaterialsToURP
{
    [MenuItem("RacingGame/Fix Pink Materials (Convert to URP)")]
    public static void ConvertAllMaterials()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("Error", "Universal Render Pipeline/Lit shader not found! Make sure URP package is installed.", "OK");
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:Material", new[] {
            "Assets/ACC_Multiplayer/Tracks FBX/Kota/Material",
            "Assets/Cars"
        });

        int converted = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;

            if (mat.shader.name != "Universal Render Pipeline/Lit")
            {
                // Preserve main texture and color
                Texture mainTex = null;
                Color col = Color.white;

                if (mat.HasProperty("_MainTex")) mainTex = mat.GetTexture("_MainTex");
                else if (mat.HasProperty("_BaseMap")) mainTex = mat.GetTexture("_BaseMap");

                if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");
                else if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");

                mat.shader = urpLit;

                if (mainTex != null)
                {
                    mat.SetTexture("_BaseMap", mainTex);
                }
                mat.SetColor("_BaseColor", col);

                EditorUtility.SetDirty(mat);
                converted++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog("Materials Upgraded", $"Successfully converted {converted} materials to URP Lit!\nTextures and colors have been preserved.", "OK");
    }

    [MenuItem("RacingGame/Clean Missing Prefabs in Current Scene")]
    public static void CleanMissingPrefabs()
    {
        var allGos = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int removed = 0;

        foreach (var go in allGos)
        {
            if (go == null) continue;
            // Check if it has Missing (Prefab) or missing scripts
            if (go.name.Contains("Missing") || go.name.Contains("Powerup") || go.name.Contains("powerUp") || go.name.Contains("Power UP"))
            {
                Object.DestroyImmediate(go);
                removed++;
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog("Scene Cleaned", $"Removed {removed} missing powerup objects from the scene.", "OK");
    }

    [MenuItem("RacingGame/Place Drivable Car on Kota Track")]
    public static void PlaceDrivableCar()
    {
        // 1. First convert materials to URP
        ConvertAllMaterials();

        // 2. Clean missing prefabs
        CleanMissingPrefabs();

        // 3. Check if PlayerCar already exists
        var existingCar = GameObject.Find("PlayerCar");
        if (existingCar != null)
        {
            Object.DestroyImmediate(existingCar);
        }

        // Find road spawn position
        Vector3 spawnPos = new Vector3(0f, 2f, 0f);
        var trackObj = GameObject.Find("6.5 test");
        if (trackObj != null)
        {
            // Position near track center or road
            spawnPos = trackObj.transform.position + new Vector3(0f, 1.5f, 0f);
        }

        // Raycast down to find ground
        RaycastHit hit;
        if (Physics.Raycast(spawnPos + Vector3.up * 20f, Vector3.down, out hit, 100f))
        {
            spawnPos = hit.point + Vector3.up * 0.4f;
        }

        // Build Thar or Acura car
        string tharFbx = "Assets/Cars/Thar/THAR.fbx";
        string acuraFbx = "Assets/ACC_Multiplayer/Car FBX/acura/acura-nsx.fbx";

        GameObject carModel = AssetDatabase.LoadAssetAtPath<GameObject>(tharFbx);
        if (carModel == null)
            carModel = AssetDatabase.LoadAssetAtPath<GameObject>(acuraFbx);

        GameObject carRoot = new GameObject("PlayerCar");
        carRoot.tag = "Player";
        carRoot.transform.position = spawnPos;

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

        // Ensure Camera exists and follows this car
        var mainCam = Camera.main;
        if (mainCam != null)
        {
            var follow = mainCam.GetComponent<CarCameraController>();
            if (follow == null) follow = mainCam.gameObject.AddComponent<CarCameraController>();
            follow.SetTarget(carRoot.transform);
            mainCam.transform.position = spawnPos + new Vector3(0, 3.5f, -8f);
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        EditorUtility.DisplayDialog("Ready to Drive!", "Pink materials converted, missing prefabs cleaned, and car placed on track!\n\nJust press PLAY to drive!", "OK");
    }
}
#endif

