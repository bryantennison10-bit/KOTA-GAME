#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class InspectAcuraPrefab
{
    [MenuItem("RacingGame/Load Real Acura on Kota Track")]
    public static void LoadRealAcura()
    {
        string prefabPath = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/Acura.prefab";
        GameObject acuraAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (acuraAsset == null)
        {
            prefabPath = "Assets/Cars/Prefabs/Acura.prefab";
            acuraAsset = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }

        if (acuraAsset == null)
        {
            EditorUtility.DisplayDialog("Error", "Acura.prefab not found in project!", "OK");
            return;
        }

        // 2. Instantiate real Acura from prefab
        // Default to exact Kota track road coordinates provided by user
        Vector3 spawnPos = new Vector3(253.2f, -2.48f, 0f);
        Quaternion spawnRot = Quaternion.Euler(0f, 106.636f, 0f);

        var oldCar = GameObject.Find("PlayerCar");
        if (oldCar != null)
        {
            spawnPos = oldCar.transform.position;
            spawnRot = oldCar.transform.rotation;
            Object.DestroyImmediate(oldCar);
        }

        GameObject car = (GameObject)PrefabUtility.InstantiatePrefab(acuraAsset);
        car.name = "PlayerCar";
        car.tag = "Player";
        PrefabUtility.UnpackPrefabInstance(car, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

        car.transform.position = spawnPos;
        car.transform.rotation = spawnRot;

        // Ensure Reset point is saved at this exact road position
        var resetPoint = GameObject.Find("_ResetPoint");
        if (resetPoint == null) resetPoint = new GameObject("_ResetPoint");
        resetPoint.transform.position = spawnPos;
        resetPoint.transform.rotation = spawnRot;

        // 3. Rigidbody
        var rb = car.GetComponent<Rigidbody>();
        if (rb == null) rb = car.AddComponent<Rigidbody>();
        rb.mass = 1550f;
        rb.linearDamping = 0.12f; // Natural road rolling resistance
        rb.angularDamping = 2.0f; // Rapid stabilization, no lingering spin

        // 4. Load Wheels.FBX mesh asset
        string wheelsFbxPath = "Assets/ACC_Multiplayer/FBX/Cars/Wheels.FBX";
        Object[] wheelSubAssets = AssetDatabase.LoadAllAssetsAtPath(wheelsFbxPath);
        Mesh wheelMesh = null;
        foreach (var sub in wheelSubAssets)
        {
            if (sub is Mesh m && (m.name.Contains("Wheel") || m.name == "Wheel4" || m.name == "Wheel1"))
            {
                wheelMesh = m;
                break;
            }
        }
        Debug.Log("Loaded wheel mesh from Wheels.FBX: " + (wheelMesh != null ? wheelMesh.name : "null"));

        // 5. Find WheelColliders and Visual Wheel Views
        WheelCollider wcFL = null, wcFR = null, wcRL = null, wcRR = null;
        Transform viewFL = null, viewFR = null, viewRL = null, viewRR = null;
        Transform comTrans = null;

        foreach (var t in car.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLower();
            if (n == "wheelcolliderfl") wcFL = t.GetComponent<WheelCollider>();
            if (n == "wheelcolliderfr") wcFR = t.GetComponent<WheelCollider>();
            if (n == "wheelcolliderrl") wcRL = t.GetComponent<WheelCollider>();
            if (n == "wheelcolliderrr") wcRR = t.GetComponent<WheelCollider>();

            if (n == "viewfl") viewFL = t;
            if (n == "viewfr") viewFR = t;
            if (n == "viewrl") viewRL = t;
            if (n == "viewrr") viewRR = t;

            if (n == "com") comTrans = t;
        }

        // 5.1 Enforce Exact Symmetrical Wheel Alignment (Millimeter-matched to Acura 3D body)
        float trackHalfWidth = 0.935f; // Left: -0.935m, Right: +0.935m (1.87m width)
        float frontZ = 1.363f;        // Front axle
        float rearZ = -1.299f;        // Rear axle
        float wheelY = 0.38f;         // Axle height

        if (wcFL != null) wcFL.transform.localPosition = new Vector3(-trackHalfWidth, wheelY, frontZ);
        if (wcFR != null) wcFR.transform.localPosition = new Vector3( trackHalfWidth, wheelY, frontZ);
        if (wcRL != null) wcRL.transform.localPosition = new Vector3(-trackHalfWidth, wheelY, rearZ);
        if (wcRR != null) wcRR.transform.localPosition = new Vector3( trackHalfWidth, wheelY, rearZ);

        // Ensure wheel meshes exist, are active, and face outwards properly
        Transform[] views = new Transform[] { viewFL, viewFR, viewRL, viewRR };
        bool[] isRightSide = new bool[] { false, true, false, true };
        Material wheelMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ACC_Multiplayer/Car FBX/acura/M/Acura_NSXTypeSRewardRecycled_2022_Wheel1B_3D_3DWheel1B_Material.mat");

        for (int i = 0; i < views.Length; i++)
        {
            var v = views[i];
            if (v == null) continue;
            v.gameObject.SetActive(true);

            var mf = v.GetComponentInChildren<MeshFilter>(true);
            var mr = v.GetComponentInChildren<MeshRenderer>(true);

            if (mf == null && wheelMesh != null)
            {
                var wheelObj = new GameObject("WheelMesh");
                wheelObj.transform.SetParent(v, false);
                mf = wheelObj.AddComponent<MeshFilter>();
                mr = wheelObj.AddComponent<MeshRenderer>();
            }

            if (mf != null && (mf.sharedMesh == null) && wheelMesh != null)
            {
                mf.sharedMesh = wheelMesh;
            }

            // Verify child mesh orientation so rims face outwards on both sides
            if (mf != null)
            {
                var meshTrans = mf.transform;
                meshTrans.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                if (isRightSide[i])
                {
                    meshTrans.localPosition = new Vector3(-0.2f, 0f, 0f);
                    meshTrans.localRotation = Quaternion.identity;
                }
                else
                {
                    meshTrans.localPosition = new Vector3(0.2f, 0f, 0f);
                    meshTrans.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }
            }

            if (mr != null)
            {
                mr.gameObject.SetActive(true);
                mr.enabled = true;
                if (wheelMat != null && (mr.sharedMaterial == null || mr.sharedMaterial.name.Contains("Default")))
                {
                    mr.sharedMaterial = wheelMat;
                }
            }
        }

        // 5.5. Setup High-Grip Wheel Physics (Eliminates ice-skating & sticky spinning)
        WheelFrictionCurve fwdCurve = new WheelFrictionCurve
        {
            extremumSlip = 0.3f,
            extremumValue = 1.6f,
            asymptoteSlip = 0.8f,
            asymptoteValue = 1.2f,
            stiffness = 1.0f
        };

        WheelFrictionCurve sideCurve = new WheelFrictionCurve
        {
            extremumSlip = 0.25f,
            extremumValue = 2.0f, // Strong lateral grip — turns accurately and stays planted!
            asymptoteSlip = 0.6f,
            asymptoteValue = 1.5f,
            stiffness = 1.0f
        };

        JointSpring susp = new JointSpring
        {
            spring = 42000f,
            damper = 4500f,
            targetPosition = 0.5f
        };

        WheelCollider[] allWcs = new WheelCollider[] { wcFL, wcFR, wcRL, wcRR };
        foreach (var wc in allWcs)
        {
            if (wc == null) continue;
            wc.mass = 80f;
            wc.radius = 0.35f;
            wc.suspensionDistance = 0.16f;
            wc.suspensionSpring = susp;
            wc.forwardFriction = fwdCurve;
            wc.sidewaysFriction = sideCurve;
            wc.wheelDampingRate = 0.25f;
        }

        // 6. Setup CarController with EXACT original Acura tuning from old project
        var carCtrl = car.GetComponent<CarController>();
        if (carCtrl == null) carCtrl = car.AddComponent<CarController>();

        var so = new SerializedObject(carCtrl);

        void Assign(string prop, WheelCollider wc, Transform view)
        {
            var p = so.FindProperty(prop);
            p.FindPropertyRelative("WheelCollider").objectReferenceValue = wc;
            p.FindPropertyRelative("WheelView").objectReferenceValue = view;
            p.FindPropertyRelative("SlipForSkid").floatValue = 0.3f;
        }

        Assign("FrontLeftWheel", wcFL, viewFL);
        Assign("FrontRightWheel", wcFR, viewFR);
        Assign("RearLeftWheel", wcRL, viewRL);
        Assign("RearRightWheel", wcRR, viewRR);

        if (comTrans != null)
        {
            so.FindProperty("COM").objectReferenceValue = comTrans;
        }
        // Super low Center of Mass (GTA style): keeps car flat and prevents body tilt dragging
        rb.centerOfMass = new Vector3(0f, -0.45f, 0f);

        // Acura CarConfig (Full Sports Car Power & High Speed)
        var cfg = so.FindProperty("CarConfig");
        cfg.FindPropertyRelative("MaxSteerAngle").floatValue = 34f;
        cfg.FindPropertyRelative("MaxMotorTorque").floatValue = 750f; // Full sports car engine power & speed restored!
        cfg.FindPropertyRelative("MaxBrakeTorque").floatValue = 2500f;
        cfg.FindPropertyRelative("AutomaticGearBox").boolValue = true;
        cfg.FindPropertyRelative("DriveType").enumValueIndex = 2; // AWD (All-Wheel-Drive)
        cfg.FindPropertyRelative("MaxRPM").floatValue = 7000f;
        cfg.FindPropertyRelative("MinRPM").floatValue = 700f;
        cfg.FindPropertyRelative("CutOffRPM").floatValue = 6600f;
        cfg.FindPropertyRelative("CutOffOffsetRPM").floatValue = 500f;
        cfg.FindPropertyRelative("CutOffTime").floatValue = 0.09f;
        cfg.FindPropertyRelative("RpmToNextGear").floatValue = 6500f;
        cfg.FindPropertyRelative("RpmToPrevGear").floatValue = 3500f;
        cfg.FindPropertyRelative("MaxForwardSlipToBlockChangeGear").floatValue = 0.25f;
        cfg.FindPropertyRelative("RpmEngineToRpmWheelsLerpSpeed").floatValue = 13f;
        cfg.FindPropertyRelative("MainRatio").floatValue = 3.56f;
        cfg.FindPropertyRelative("ReversGearRatio").floatValue = 4.0f;

        var gearsArr = cfg.FindPropertyRelative("GearsRatio");
        gearsArr.arraySize = 5;
        float[] grs = { 3.83f, 2.36f, 1.67f, 1.312f, 1.0f };
        for (int k = 0; k < 5; k++)
            gearsArr.GetArrayElementAtIndex(k).floatValue = grs[k];

        // Full punchy Acura torque curve
        var curve = new AnimationCurve();
        curve.AddKey(0f, 0.30f);
        curve.AddKey(3.57f, 0.88f);
        curve.AddKey(6.4f, 1.0f);
        curve.AddKey(8.0f, 0.20f);
        cfg.FindPropertyRelative("MotorTorqueFromRpmCurve").animationCurveValue = curve;

        // Original Acura CarDriftConfig (handling & drift assist)
        var drift = so.FindProperty("DriftConfig");
        drift.FindPropertyRelative("EnableSteerAngleMultiplier").boolValue = false;
        drift.FindPropertyRelative("SteerAngleChangeSpeed").floatValue = 180f;
        drift.FindPropertyRelative("MinSpeedForSteerHelp").floatValue = 20f;
        drift.FindPropertyRelative("HelpSteerPower").floatValue = 0.8f; // Original: 0.8 (was 0.1)
        drift.FindPropertyRelative("OppositeAngularVelocityHelpPower").floatValue = 0.2f;
        drift.FindPropertyRelative("PositiveAngularVelocityHelpPower").floatValue = -0.1f;
        drift.FindPropertyRelative("MaxAngularVelocityHelpAngle").floatValue = 90f;
        drift.FindPropertyRelative("AngularVelocityInMaxAngle").floatValue = 0.5f;
        drift.FindPropertyRelative("AngularVelocityInMinAngle").floatValue = 2.0f;
        drift.FindPropertyRelative("HandBrakeForwardStiffness").floatValue = 0.5f;
        drift.FindPropertyRelative("HandBrakeSidewaysStiffness").floatValue = 0.5f;

        so.ApplyModifiedProperties();

        // 7. UserControl & CarAudio
        var userCtrl = car.GetComponent<UserControl>();
        if (userCtrl == null) userCtrl = car.AddComponent<UserControl>();

        var oldTilt = car.GetComponent<BodyTilt>();
        if (oldTilt != null) Object.DestroyImmediate(oldTilt);

        var audio = car.GetComponent<CarAudio>();
        if (audio == null) audio = car.AddComponent<CarAudio>();

        // Remove old Photon or unwanted scripts
        foreach (var mb in car.GetComponents<MonoBehaviour>())
        {
            if (mb != null && mb != carCtrl && mb != userCtrl && mb != audio && !mb.GetType().Name.Contains("Wheel"))
            {
                string sName = mb.GetType().Name;
                if (sName.Contains("Photon") || sName.Contains("Multiplayer") || sName.Contains("Positioning"))
                {
                    Object.DestroyImmediate(mb);
                }
            }
        }

        // 8. Follow Camera (Dynamic Racing Angle)
        var cam = Camera.main;
        if (cam != null)
        {
            var follow = cam.GetComponent<CarCameraController>();
            if (follow == null) follow = cam.gameObject.AddComponent<CarCameraController>();
            follow.SetTarget(car.transform);
            follow.ApplyStyle(CameraStyle.Close);
            cam.transform.position = spawnPos + new Vector3(0, 2.35f, -5.6f);
        }

        // 8.5. Setup Speedometer & Tachometer UI (CarStateCanvas)
        string uiPrefabPath = "Assets/RacingGame/Prefabs/UI/CarStateCanvas.prefab";
        GameObject uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(uiPrefabPath);
        if (uiPrefab != null)
        {
            var oldUI = GameObject.Find("CarStateCanvas");
            if (oldUI != null) Object.DestroyImmediate(oldUI);

            var uiInstance = (GameObject)PrefabUtility.InstantiatePrefab(uiPrefab);
            uiInstance.name = "CarStateCanvas";
            var carUI = uiInstance.GetComponent<CarStateUI>();
            if (carUI != null)
            {
                carUI.SetTargetCar(carCtrl);
            }
            Debug.Log("CarStateCanvas (Speedometer & Tachometer) loaded successfully!");
        }

        // 8.6. Setup In-Game Pause Menu (ESC / P keys)
        string pausePrefabPath = "Assets/RacingGame/Prefabs/UI/PauseMenuCanvas.prefab";
        GameObject pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(pausePrefabPath);
        if (pausePrefab != null)
        {
            var oldPause = GameObject.Find("PauseMenuCanvas");
            if (oldPause != null) Object.DestroyImmediate(oldPause);

            var pauseInstance = (GameObject)PrefabUtility.InstantiatePrefab(pausePrefab);
            pauseInstance.name = "PauseMenuCanvas";
            Debug.Log("PauseMenuCanvas loaded successfully!");
        }
        else
        {
            PauseMenuBuilder.BuildPauseMenu();
        }

        // 9. Convert all materials on Acura to URP Lit
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null)
        {
            foreach (var r in car.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].shader != urpLit)
                    {
                        Texture tex = null;
                        if (mats[i].HasProperty("_BaseMap") && mats[i].GetTexture("_BaseMap") != null) tex = mats[i].GetTexture("_BaseMap");
                        else if (mats[i].HasProperty("_MainTex") && mats[i].GetTexture("_MainTex") != null) tex = mats[i].GetTexture("_MainTex");

                        mats[i].shader = urpLit;
                        if (tex != null) mats[i].SetTexture("_BaseMap", tex);
                        EditorUtility.SetDirty(mats[i]);
                    }
                }
            }
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
        );

        Selection.activeGameObject = car;
        EditorGUIUtility.PingObject(car);

        EditorUtility.DisplayDialog("Acura Complete!",
            "Real Acura with original 3D body AND original 3D alloy wheels has been loaded on Kota Track!\n\nPress PLAY to drive!", "OK");
    }
}
#endif
