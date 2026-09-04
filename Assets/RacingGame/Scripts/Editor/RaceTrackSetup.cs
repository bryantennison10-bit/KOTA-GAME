#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.Rendering.Universal;

public static class RaceTrackSetup
{
    [MenuItem("RacingGame/Setup Complete Race System & AI on Kota Track")]
    public static void SetupCompleteRace()
    {
        // 1. Ensure Player Car is placed first
        InspectAcuraPrefab.LoadRealAcura();

        // 2. Setup Start/Finish and Halfway Checkpoint Triggers
        SetupCheckpoints();

        // 3. Setup Race HUD & Finish Victory Canvas
        SetupRaceHUDCanvas();

        // 4. Spawn 3 Different AI Competitor Cars on Starting Grid
        SpawnAICompetitors();

        // 5. Setup Bright Realistic Original Lighting & Atmosphere
        SetupTrackLighting();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Complete Race System (Countdown, Laps, Leaderboard, AI Rivals, Checkpoints, Lighting) setup successfully!");

        EditorUtility.DisplayDialog("Race System Ready!",
            "Complete Race System has been loaded on Kota Track!\n\n" +
            "• 3-2-1-GO! Countdown\n" +
            "• 3 Different AI Rivals (Bugatti Chiron, McLaren P1, Camaro SS) on starting grid!\n" +
            "• Original Bright Daylight, Skybox & Lighting Restored!\n" +
            "• Autonomous Road Navigation & Obstacle Avoidance\n" +
            "• Live Lap & Position Tracking (P1 / P4)\n" +
            "• Start/Finish Line with victory slow-motion\n\n" +
            "Press PLAY to race!", "START RACING!");
    }

    [MenuItem("RacingGame/Boost Track Lighting Brightness (Ujala Badhayein)")]
    public static void RestoreTrackLightingMenu()
    {
        SetupTrackLighting();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Ujala Boosted!",
            "Kota Track ki lighting successfully boost ho gayi hai!\n\n" +
            "• Main Sunlight Intensity: 1.85 (Bright Daylight)\n" +
            "• Sky Fill Light: 0.75 (All shadow areas brightened)\n" +
            "• Transparent soft shadows (no dark spots)\n" +
            "• Skybox 17 + Trilight Ambient active", "OK");
    }

    [MenuItem("RacingGame/Spawn 3 AI Rivals Only")]
    public static void SpawnAIRivalsMenu()
    {
        SpawnAICompetitors();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("AI Rivals Spawned",
            "3 Distinct AI Rivals grid par spawn ho chuke hain!\n\n" +
            "• Bugatti Chiron (Red Rival)\n" +
            "• McLaren P1 (Blue Rival)\n" +
            "• Chevy Camaro (Yellow Rival)\n\n" +
            "Press PLAY to race!", "START RACING!");
    }

    [MenuItem("RacingGame/Reload Clean Saved Kota_Race Scene")]
    public static void ReloadSavedSceneMenu()
    {
        EditorSceneManager.OpenScene("Assets/RacingGame/Scenes/Kota_Race.unity", OpenSceneMode.Single);
        Debug.Log("Reloaded clean saved Kota_Race scene from disk.");
        EditorUtility.DisplayDialog("Scene Reloaded", "Original clean Kota_Race scene disk se reload ho gaya hai!", "OK");
    }

    private static void SetupCheckpoints()
    {
        var player = GameObject.FindWithTag("Player");
        Vector3 pPos = player != null ? player.transform.position : new Vector3(253.2f, -2.48f, 0f);
        Quaternion pRot = player != null ? player.transform.rotation : Quaternion.Euler(0, 106.636f, 0);

        var oldFinish = GameObject.Find("FinishLineTrigger");
        if (oldFinish != null) Object.DestroyImmediate(oldFinish);

        GameObject finishTrigger = new GameObject("FinishLineTrigger");
        finishTrigger.transform.position = pPos + pRot * Vector3.forward * 4.0f;
        finishTrigger.transform.rotation = pRot;
        var bcFinish = finishTrigger.AddComponent<BoxCollider>();
        bcFinish.isTrigger = true;
        bcFinish.size = new Vector3(30f, 10f, 4f);
        finishTrigger.AddComponent<RaceCheckpoint>();

        var oldHalf = GameObject.Find("HalfwayCheckpointTrigger");
        if (oldHalf != null) Object.DestroyImmediate(oldHalf);

        GameObject halfTrigger = new GameObject("HalfwayCheckpointTrigger");
        halfTrigger.transform.position = pPos + pRot * Vector3.forward * 350f;
        halfTrigger.transform.rotation = pRot;
        var bcHalf = halfTrigger.AddComponent<BoxCollider>();
        bcHalf.isTrigger = true;
        bcHalf.size = new Vector3(45f, 12f, 8f);
        var chkHalf = halfTrigger.AddComponent<RaceCheckpoint>();
        var soHalf = new SerializedObject(chkHalf);
        soHalf.FindProperty("type").enumValueIndex = 1;
        soHalf.ApplyModifiedProperties();
    }

    private static void SetupRaceHUDCanvas()
    {
        var oldCanvas = GameObject.Find("RaceManagerCanvas");
        if (oldCanvas != null) Object.DestroyImmediate(oldCanvas);

        GameObject root = new GameObject("RaceManagerCanvas");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        var raceMgr = root.AddComponent<RaceManager>();
        var so = new SerializedObject(raceMgr);

        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RacingGame/Fonts/ElectronicNumbers/ElectronicNumbers SDF.asset");
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        // A. 3-2-1-GO! Countdown Text
        GameObject cdGO = new GameObject("CountdownText");
        cdGO.transform.SetParent(root.transform, false);
        var cdRect = cdGO.AddComponent<RectTransform>();
        cdRect.anchorMin = new Vector2(0.5f, 0.5f);
        cdRect.anchorMax = new Vector2(0.5f, 0.5f);
        cdRect.anchoredPosition = new Vector2(0, 120);
        cdRect.sizeDelta = new Vector2(500, 200);

        var cdTxt = cdGO.AddComponent<TextMeshProUGUI>();
        if (font != null) cdTxt.font = font;
        cdTxt.fontSize = 120;
        cdTxt.alignment = TextAlignmentOptions.Center;
        cdTxt.color = Color.yellow;
        cdTxt.outlineWidth = 0.25f;
        cdTxt.outlineColor = Color.black;
        so.FindProperty("countdownText").objectReferenceValue = cdTxt;

        // B. Top HUD Panel
        GameObject hudPanel = new GameObject("RaceHUDPanel");
        hudPanel.transform.SetParent(root.transform, false);
        var hudRect = hudPanel.AddComponent<RectTransform>();
        hudRect.anchorMin = new Vector2(0, 1);
        hudRect.anchorMax = new Vector2(1, 1);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = Vector2.zero;
        hudRect.sizeDelta = new Vector2(0, 80);

        // Position Badge (Left)
        GameObject posGO = new GameObject("PositionBadge");
        posGO.transform.SetParent(hudPanel.transform, false);
        var posRect = posGO.AddComponent<RectTransform>();
        posRect.anchorMin = new Vector2(0, 0.5f);
        posRect.anchorMax = new Vector2(0, 0.5f);
        posRect.anchoredPosition = new Vector2(180, -10);
        posRect.sizeDelta = new Vector2(250, 60);

        var posTxt = posGO.AddComponent<TextMeshProUGUI>();
        if (font != null) posTxt.font = font;
        posTxt.fontSize = 42;
        posTxt.alignment = TextAlignmentOptions.Left;
        posTxt.color = new Color(1f, 0.85f, 0.1f);
        posTxt.text = "1ST / 4";
        so.FindProperty("positionText").objectReferenceValue = posTxt;

        // Lap Badge (Center)
        GameObject lapGO = new GameObject("LapBadge");
        lapGO.transform.SetParent(hudPanel.transform, false);
        var lapRect = lapGO.AddComponent<RectTransform>();
        lapRect.anchorMin = new Vector2(0.5f, 0.5f);
        lapRect.anchorMax = new Vector2(0.5f, 0.5f);
        lapRect.anchoredPosition = new Vector2(0, -10);
        lapRect.sizeDelta = new Vector2(300, 60);

        var lapTxt = lapGO.AddComponent<TextMeshProUGUI>();
        if (font != null) lapTxt.font = font;
        lapTxt.fontSize = 38;
        lapTxt.alignment = TextAlignmentOptions.Center;
        lapTxt.color = Color.white;
        lapTxt.text = "LAP  1/2";
        so.FindProperty("lapCounterText").objectReferenceValue = lapTxt;

        // Timer Badge (Right)
        GameObject timerGO = new GameObject("TimerBadge");
        timerGO.transform.SetParent(hudPanel.transform, false);
        var timerRect = timerGO.AddComponent<RectTransform>();
        timerRect.anchorMin = new Vector2(1, 0.5f);
        timerRect.anchorMax = new Vector2(1, 0.5f);
        timerRect.anchoredPosition = new Vector2(-180, -10);
        timerRect.sizeDelta = new Vector2(250, 60);

        var timerTxt = timerGO.AddComponent<TextMeshProUGUI>();
        if (font != null) timerTxt.font = font;
        timerTxt.fontSize = 36;
        timerTxt.alignment = TextAlignmentOptions.Right;
        timerTxt.color = new Color(0.3f, 0.85f, 1f);
        timerTxt.text = "00:00.00";
        so.FindProperty("timerText").objectReferenceValue = timerTxt;

        // C. Victory Finish Results Panel
        GameObject finPanel = new GameObject("FinishResultsPanel");
        finPanel.transform.SetParent(root.transform, false);
        var finRect = finPanel.AddComponent<RectTransform>();
        finRect.anchorMin = Vector2.zero;
        finRect.anchorMax = Vector2.one;
        finRect.sizeDelta = Vector2.zero;

        var finBg = finPanel.AddComponent<Image>();
        finBg.color = new Color(0.04f, 0.04f, 0.08f, 0.90f);
        so.FindProperty("finishPanel").objectReferenceValue = finPanel;

        // Card Container
        GameObject card = new GameObject("Card");
        card.transform.SetParent(finPanel.transform, false);
        var cardRect = card.AddComponent<RectTransform>();
        cardRect.sizeDelta = new Vector2(620, 520);
        var cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.10f, 0.12f, 0.16f, 0.98f);

        // Finish Title
        GameObject finTitle = new GameObject("FinishTitle");
        finTitle.transform.SetParent(card.transform, false);
        var ftRect = finTitle.AddComponent<RectTransform>();
        ftRect.anchoredPosition = new Vector2(0, 180);
        ftRect.sizeDelta = new Vector2(500, 70);
        var ftTxt = finTitle.AddComponent<TextMeshProUGUI>();
        if (font != null) ftTxt.font = font;
        ftTxt.fontSize = 48;
        ftTxt.alignment = TextAlignmentOptions.Center;
        ftTxt.color = new Color(1f, 0.85f, 0.15f);
        ftTxt.text = "VICTORY!";
        so.FindProperty("finishTitleText").objectReferenceValue = ftTxt;

        // Final Time
        GameObject fTime = new GameObject("FinalTime");
        fTime.transform.SetParent(card.transform, false);
        var fTimeRect = fTime.AddComponent<RectTransform>();
        fTimeRect.anchoredPosition = new Vector2(0, 90);
        fTimeRect.sizeDelta = new Vector2(500, 50);
        var fTimeTxt = fTime.AddComponent<TextMeshProUGUI>();
        fTimeTxt.fontSize = 28;
        fTimeTxt.alignment = TextAlignmentOptions.Center;
        fTimeTxt.color = Color.white;
        fTimeTxt.text = "TOTAL TIME: 01:24.58";
        so.FindProperty("finalTimeText").objectReferenceValue = fTimeTxt;

        // Best Lap
        GameObject bLap = new GameObject("BestLap");
        bLap.transform.SetParent(card.transform, false);
        var bLapRect = bLap.AddComponent<RectTransform>();
        bLapRect.anchoredPosition = new Vector2(0, 40);
        bLapRect.sizeDelta = new Vector2(500, 50);
        var bLapTxt = bLap.AddComponent<TextMeshProUGUI>();
        bLapTxt.fontSize = 24;
        bLapTxt.alignment = TextAlignmentOptions.Center;
        bLapTxt.color = new Color(0.3f, 0.85f, 1f);
        bLapTxt.text = "BEST LAP: 00:41.20";
        so.FindProperty("bestLapText").objectReferenceValue = bLapTxt;

        // Restart Button
        GameObject rBtn = new GameObject("RestartButton");
        rBtn.transform.SetParent(card.transform, false);
        var rRect = rBtn.AddComponent<RectTransform>();
        rRect.anchoredPosition = new Vector2(0, -60);
        rRect.sizeDelta = new Vector2(340, 55);
        var rImg = rBtn.AddComponent<Image>();
        rImg.color = new Color(0.15f, 0.55f, 0.95f);
        var rButton = rBtn.AddComponent<Button>();
        so.FindProperty("restartRaceButton").objectReferenceValue = rButton;

        GameObject rTxtGO = new GameObject("Text");
        rTxtGO.transform.SetParent(rBtn.transform, false);
        var rTxtRect = rTxtGO.AddComponent<RectTransform>();
        rTxtRect.sizeDelta = rRect.sizeDelta;
        var rTxt = rTxtGO.AddComponent<TextMeshProUGUI>();
        rTxt.fontSize = 24;
        rTxt.alignment = TextAlignmentOptions.Center;
        rTxt.color = Color.white;
        rTxt.text = "RETRY RACE";

        // Exit to Menu Button
        GameObject mBtn = new GameObject("ExitMenuButton");
        mBtn.transform.SetParent(card.transform, false);
        var mRect = mBtn.AddComponent<RectTransform>();
        mRect.anchoredPosition = new Vector2(0, -135);
        mRect.sizeDelta = new Vector2(340, 55);
        var mImg = mBtn.AddComponent<Image>();
        mImg.color = new Color(0.25f, 0.28f, 0.35f);
        var mButton = mBtn.AddComponent<Button>();
        so.FindProperty("exitToMenuButton").objectReferenceValue = mButton;

        GameObject mTxtGO = new GameObject("Text");
        mTxtGO.transform.SetParent(mBtn.transform, false);
        var mTxtRect = mTxtGO.AddComponent<RectTransform>();
        mTxtRect.sizeDelta = mRect.sizeDelta;
        var mTxt = mTxtGO.AddComponent<TextMeshProUGUI>();
        mTxt.fontSize = 24;
        mTxt.alignment = TextAlignmentOptions.Center;
        mTxt.color = Color.white;
        mTxt.text = "MAIN MENU";

        finPanel.SetActive(false);
        so.ApplyModifiedProperties();
    }

    private static void SpawnAICompetitors()
    {
        // Remove previous AI cars
        foreach (var oldAI in Object.FindObjectsByType<AICarController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (oldAI != null) Object.DestroyImmediate(oldAI.gameObject);
        }
        foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (go != null && go.name.StartsWith("AICar_Rival_"))
            {
                Object.DestroyImmediate(go);
            }
        }

        var player = GameObject.FindWithTag("Player");
        Vector3 pPos = player != null ? player.transform.position : new Vector3(253.2f, -2.48f, 0f);
        Quaternion pRot = player != null ? player.transform.rotation : Quaternion.Euler(0, 106.636f, 0);

        // 3 Distinct AI Rivals
        string[] rivalModelNames = { "Bugatti", "Mclaren", "Camero" };

        Vector3[] localGridPositions = {
            new Vector3( 3.8f, 0f,  6.0f), // Rival 1: ahead on right
            new Vector3(-3.8f, 0f, 13.0f), // Rival 2: further ahead on left
            new Vector3( 3.8f, 0f, 20.0f)  // Rival 3: further ahead on right
        };

        Color[] rivalColors = {
            new Color(0.9f, 0.15f, 0.15f), // Red Rival
            new Color(0.15f, 0.45f, 0.95f), // Blue Rival
            new Color(0.95f, 0.8f, 0.1f)    // Yellow Rival
        };

        // Load Wheels.FBX mesh asset
        string wheelsFbxPath = "Assets/ACC_Multiplayer/FBX/Cars/Wheels.FBX";
        Object[] wheelSubAssets = AssetDatabase.LoadAllAssetsAtPath(wheelsFbxPath);
        Mesh wheelMesh = null;
        if (wheelSubAssets != null)
        {
            foreach (var sub in wheelSubAssets)
            {
                if (sub is Mesh m && (m.name.Contains("Wheel") || m.name == "Wheel4" || m.name == "Wheel1"))
                {
                    wheelMesh = m;
                    break;
                }
            }
        }

        for (int i = 0; i < rivalModelNames.Length; i++)
        {
            string carName = rivalModelNames[i];
            string prefabPath = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/" + carName + ".prefab";
            var carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (carPrefab == null) carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cars/Prefabs/" + carName + ".prefab");
            if (carPrefab == null) carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cars/Prefabs/Acura.prefab");
            if (carPrefab == null) continue;

            Vector3 spawnPos = pPos + pRot * localGridPositions[i];
            GameObject aiObj = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            aiObj.name = "AICar_Rival_" + (i + 1) + "_" + carName;
            aiObj.tag = "Untagged";
            PrefabUtility.UnpackPrefabInstance(aiObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            aiObj.transform.position = spawnPos;
            aiObj.transform.rotation = pRot; // Face EXACTLY down the road!
            aiObj.SetActive(true);

            // 1. Rigidbody
            var rb = aiObj.GetComponent<Rigidbody>();
            if (rb == null) rb = aiObj.AddComponent<Rigidbody>();
            rb.mass = 1550f;
            rb.linearDamping = 0.12f;
            rb.angularDamping = 2.0f;
            rb.centerOfMass = new Vector3(0f, -0.45f, 0f);

            // 2. Setup Wheels & Colliders
            WheelCollider wcFL = null, wcFR = null, wcRL = null, wcRR = null;
            Transform viewFL = null, viewFR = null, viewRL = null, viewRR = null;
            Transform comTrans = null;

            foreach (var t in aiObj.GetComponentsInChildren<Transform>(true))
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

            float trackHalfWidth = 0.935f;
            float frontZ = 1.363f;
            float rearZ = -1.299f;
            float wheelY = 0.38f;

            if (wcFL != null) wcFL.transform.localPosition = new Vector3(-trackHalfWidth, wheelY, frontZ);
            if (wcFR != null) wcFR.transform.localPosition = new Vector3( trackHalfWidth, wheelY, frontZ);
            if (wcRL != null) wcRL.transform.localPosition = new Vector3(-trackHalfWidth, wheelY, rearZ);
            if (wcRR != null) wcRR.transform.localPosition = new Vector3( trackHalfWidth, wheelY, rearZ);

            Transform[] views = new Transform[] { viewFL, viewFR, viewRL, viewRR };
            bool[] isRightSide = new bool[] { false, true, false, true };

            for (int w = 0; w < views.Length; w++)
            {
                var v = views[w];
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
                if (mf != null)
                {
                    mf.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                    if (isRightSide[w])
                    {
                        mf.transform.localPosition = new Vector3(-0.2f, 0f, 0f);
                        mf.transform.localRotation = Quaternion.identity;
                    }
                    else
                    {
                        mf.transform.localPosition = new Vector3(0.2f, 0f, 0f);
                        mf.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                }
                if (mr != null)
                {
                    mr.gameObject.SetActive(true);
                    mr.enabled = true;
                }
            }

            WheelFrictionCurve fwdCurve = new WheelFrictionCurve
            {
                extremumSlip = 0.3f, extremumValue = 1.6f,
                asymptoteSlip = 0.8f, asymptoteValue = 1.2f,
                stiffness = 1.0f
            };
            WheelFrictionCurve sideCurve = new WheelFrictionCurve
            {
                extremumSlip = 0.25f, extremumValue = 2.0f,
                asymptoteSlip = 0.6f, asymptoteValue = 1.5f,
                stiffness = 1.0f
            };
            JointSpring susp = new JointSpring { spring = 42000f, damper = 4500f, targetPosition = 0.5f };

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

            // 3. Configure CarController
            var carCtrl = aiObj.GetComponent<CarController>();
            if (carCtrl == null) carCtrl = aiObj.AddComponent<CarController>();

            var so = new SerializedObject(carCtrl);
            void Assign(string prop, WheelCollider wc, Transform view)
            {
                var p = so.FindProperty(prop);
                if (p != null)
                {
                    p.FindPropertyRelative("WheelCollider").objectReferenceValue = wc;
                    p.FindPropertyRelative("WheelView").objectReferenceValue = view;
                    p.FindPropertyRelative("SlipForSkid").floatValue = 0.3f;
                }
            }

            Assign("FrontLeftWheel", wcFL, viewFL);
            Assign("FrontRightWheel", wcFR, viewFR);
            Assign("RearLeftWheel", wcRL, viewRL);
            Assign("RearRightWheel", wcRR, viewRR);

            if (comTrans != null)
            {
                var comProp = so.FindProperty("COM");
                if (comProp != null) comProp.objectReferenceValue = comTrans;
            }

            var cfg = so.FindProperty("CarConfig");
            if (cfg != null)
            {
                cfg.FindPropertyRelative("MaxSteerAngle").floatValue = 34f;
                cfg.FindPropertyRelative("MaxMotorTorque").floatValue = 750f;
                cfg.FindPropertyRelative("MaxBrakeTorque").floatValue = 2500f;
                cfg.FindPropertyRelative("AutomaticGearBox").boolValue = true;
                cfg.FindPropertyRelative("DriveType").enumValueIndex = 2;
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

                var curve = new AnimationCurve();
                curve.AddKey(0f, 0.30f);
                curve.AddKey(3.57f, 0.88f);
                curve.AddKey(6.4f, 1.0f);
                curve.AddKey(8.0f, 0.20f);
                cfg.FindPropertyRelative("MotorTorqueFromRpmCurve").animationCurveValue = curve;
            }

            var drift = so.FindProperty("DriftConfig");
            if (drift != null)
            {
                drift.FindPropertyRelative("EnableSteerAngleMultiplier").boolValue = false;
                drift.FindPropertyRelative("SteerAngleChangeSpeed").floatValue = 180f;
                drift.FindPropertyRelative("MinSpeedForSteerHelp").floatValue = 20f;
                drift.FindPropertyRelative("HelpSteerPower").floatValue = 0.8f;
                drift.FindPropertyRelative("OppositeAngularVelocityHelpPower").floatValue = 0.2f;
                drift.FindPropertyRelative("PositiveAngularVelocityHelpPower").floatValue = -0.1f;
                drift.FindPropertyRelative("MaxAngularVelocityHelpAngle").floatValue = 90f;
                drift.FindPropertyRelative("AngularVelocityInMaxAngle").floatValue = 0.5f;
                drift.FindPropertyRelative("AngularVelocityInMinAngle").floatValue = 2.0f;
                drift.FindPropertyRelative("HandBrakeForwardStiffness").floatValue = 0.5f;
                drift.FindPropertyRelative("HandBrakeSidewaysStiffness").floatValue = 0.5f;
            }
            so.ApplyModifiedProperties();

            // 4. Remove UserControl
            var userCtrl = aiObj.GetComponent<UserControl>();
            if (userCtrl != null) Object.DestroyImmediate(userCtrl);

            // Clean unwanted scripts
            foreach (var mb in aiObj.GetComponents<MonoBehaviour>())
            {
                if (mb != null && mb != carCtrl && !mb.GetType().Name.Contains("Wheel"))
                {
                    string sName = mb.GetType().Name;
                    if (sName.Contains("Photon") || sName.Contains("Multiplayer") || sName.Contains("Positioning"))
                    {
                        Object.DestroyImmediate(mb);
                    }
                }
            }

            // 5. Add AICarController
            var aiCtrl = aiObj.AddComponent<AICarController>();
            aiCtrl.topSpeedKPH = 150f + (i * 10f); // Bugatti: 150 km/h, McLaren: 160 km/h, Camaro: 170 km/h
            aiCtrl.cornerSpeedKPH = 90f;
            aiCtrl.accelerationForce = 22f;
            aiCtrl.rivalColor = rivalColors[i];
        }
    }

    public static void SetupTrackLighting()
    {
        // 1. Remove extra probes and duplicate directional lights (keep at most 1 Directional Light)
        var oldProbe = GameObject.Find("Global_ReflectionProbe");
        if (oldProbe != null) Object.DestroyImmediate(oldProbe);

        Light dirLight = null;
        var allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l != null && l.type == LightType.Directional)
            {
                if (dirLight == null) dirLight = l;
                else Object.DestroyImmediate(l.gameObject);
            }
        }

        if (dirLight == null)
        {
            GameObject lightGo = new GameObject("Directional Light");
            dirLight = lightGo.AddComponent<Light>();
        }

        dirLight.gameObject.name = "Directional Light";
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.85f; // Boosted brightness for crisp daylight
        dirLight.color = new Color(1f, 0.98f, 0.93f);
        dirLight.shadows = LightShadows.Soft;
        dirLight.shadowStrength = 0.50f; // Soft transparent shadows (no harsh dark spots)
        dirLight.shadowBias = 0.05f;
        dirLight.shadowNormalBias = 0.4f;
        dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // 2. CRITICAL FOR URP: Configure UniversalAdditionalLightData so URP lights objects
        var urpData = dirLight.GetComponent<UniversalAdditionalLightData>();
        if (urpData == null) urpData = dirLight.gameObject.AddComponent<UniversalAdditionalLightData>();
        urpData.renderingLayers = 1;
        urpData.shadowRenderingLayers = 1;
        urpData.usePipelineSettings = true;

        // 3. Add Sky Fill Light for illuminated shadows and road visibility
        GameObject fillGo = new GameObject("Directional Light - Fill");
        var fillLight = fillGo.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = 0.75f;
        fillLight.color = new Color(0.92f, 0.96f, 1.0f);
        fillLight.shadows = LightShadows.None;
        fillLight.transform.rotation = Quaternion.Euler(15f, 150f, 0f);

        var urpFill = fillLight.GetComponent<UniversalAdditionalLightData>();
        if (urpFill == null) urpFill = fillLight.gameObject.AddComponent<UniversalAdditionalLightData>();
        urpFill.renderingLayers = 1;
        urpFill.usePipelineSettings = true;

        // 4. Set Original Skybox 17 and Bright Ambient Settings
        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets MOOD WARE/_MW Skybox/MAT/Skybox 17.mat");
        if (skyMat != null)
        {
            RenderSettings.skybox = skyMat;
        }

        RenderSettings.sun = dirLight;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.95f, 1.0f, 1.10f);     // Bright daylight sky
        RenderSettings.ambientEquatorColor = new Color(0.78f, 0.82f, 0.88f); // Horizon daylight
        RenderSettings.ambientGroundColor = new Color(0.58f, 0.60f, 0.64f);  // Asphalt ground bounce
        RenderSettings.ambientIntensity = 1.35f;
        RenderSettings.reflectionIntensity = 1.0f;

        // 5. Update Cameras: Ensure UniversalAdditionalCameraData is active and clearing Skybox
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.3f;
                var camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            }
        }

        // 6. Refresh GI Environment
        DynamicGI.UpdateEnvironment();
        Debug.Log("Kota Track lighting boosted: Main Sun 1.85, Fill Light 0.75, Trilight Ambient active.");
    }
}
#endif
