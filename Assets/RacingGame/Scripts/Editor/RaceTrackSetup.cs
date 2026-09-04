#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.Rendering;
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

    [MenuItem("RacingGame/Fix Purple Screen & Restore Kota Daylight Skybox (Porple Screen Theek Karein)")]
    public static void ApplyKotaOriginalSkyboxMenu()
    {
        FixCarParticles();
        ConvertAllSceneMaterialsToURP();
        SetupRaceHUDCanvas();
        SetupTrackLighting();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorUtility.DisplayDialog("Purple Screen Fixed & Kota Skybox Restored!",
            "Purple shader error aur start screen fix ho gaya hai! Kota Track ka asli Skybox 17 active ho gaya hai!\n\n" +
            "• Countdown Text Font & URP UI Shaders Fixed (No Purple Quads!)\n" +
            "• Car Backfire & Particle Shaders Cleaned\n" +
            "• Skybox 17 (Clean White Clouds & Blue Sky)\n" +
            "• Warm Natural Sunlight (Intensity 2.40)\n" +
            "• Sky Fill Bounce Light (Intensity 0.90)\n" +
            "• Ambient Intensity 1.60\n" +
            "• Zero Purple/Magenta shader issues!\n\n" +
            "Ab Game View bilkul saaf aur bright dikhega!", "BOHOT BADHIYA!");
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

    [MenuItem("RacingGame/Fix Pink Cars (Gulabi Cars Fix Karein)")]
    public static void FixPinkCarsMenu()
    {
        int count = ConvertAllSceneMaterialsToURP();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        EditorUtility.DisplayDialog("Pink Cars Fixed!",
            $"{count} materials successfully converted to Universal Render Pipeline/Lit!\n\n" +
            "• Bugatti Chiron\n" +
            "• McLaren P1\n" +
            "• Chevy Camaro\n\n" +
            "All pink shader errors have been fixed! Original supercar paints & textures restored.", "OK");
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

        TMP_FontAsset universalFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (universalFont == null)
            universalFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (universalFont == null)
            universalFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RacingGame/Fonts/ElectronicNumbers/ElectronicNumbers SDF.asset");

        // A. 3-2-1-GO! Countdown Text (Clean URP UI font, no broken instance shaders)
        GameObject cdGO = new GameObject("CountdownText");
        cdGO.transform.SetParent(root.transform, false);
        var cdRect = cdGO.AddComponent<RectTransform>();
        cdRect.anchorMin = new Vector2(0.5f, 0.5f);
        cdRect.anchorMax = new Vector2(0.5f, 0.5f);
        cdRect.anchoredPosition = new Vector2(0, 100);
        cdRect.sizeDelta = new Vector2(500, 200);

        var cdTxt = cdGO.AddComponent<TextMeshProUGUI>();
        if (universalFont != null) cdTxt.font = universalFont;
        cdTxt.fontSize = 110;
        cdTxt.fontStyle = FontStyles.Bold;
        cdTxt.alignment = TextAlignmentOptions.Center;
        cdTxt.color = Color.yellow;
        cdTxt.text = ""; // Empty initially to prevent any placeholder quad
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
        if (universalFont != null) posTxt.font = universalFont;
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
        if (universalFont != null) lapTxt.font = universalFont;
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
        if (universalFont != null) timerTxt.font = universalFont;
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
        if (universalFont != null) ftTxt.font = universalFont;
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

            // 6. Ensure all materials on AI car use URP Lit (NO MORE PINK SHADER ERROR!)
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit != null)
            {
                foreach (var r in aiObj.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] mats = r.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        var mat = mats[m];
                        if (mat != null && mat.shader != urpLit)
                        {
                            Texture tex = null;
                            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) tex = mat.GetTexture("_BaseMap");
                            else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null) tex = mat.GetTexture("_MainTex");

                            Color col = Color.white;
                            if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");
                            else if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");

                            mat.shader = urpLit;
                            if (tex != null) mat.SetTexture("_BaseMap", tex);
                            if (col != Color.white) mat.SetColor("_BaseColor", col);

                            if (mat.name.ToLower().Contains("glass") || mat.name.ToLower().Contains("window"))
                            {
                                mat.SetFloat("_Surface", 1);
                                mat.renderQueue = (int)RenderQueue.Transparent;
                                mat.SetOverrideTag("RenderType", "Transparent");
                            }
                            EditorUtility.SetDirty(mat);
                        }
                    }
                }
            }
        }
    }

    public static void SetupTrackLighting()
    {
        // 1. Remove artificial headlights, extra probes and volume overrides
        var oldProbe = GameObject.Find("Global_ReflectionProbe");
        if (oldProbe != null) Object.DestroyImmediate(oldProbe);

        var oldVol = GameObject.Find("Track_Lighting_Volume");
        if (oldVol != null) Object.DestroyImmediate(oldVol);

        var oldHeadlight = GameObject.Find("Camera_SceneLighting_Headlight");
        if (oldHeadlight != null) Object.DestroyImmediate(oldHeadlight);

        // Also clean up any headlights attached directly to cameras
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cam != null)
            {
                var h = cam.transform.Find("Camera_SceneLighting_Headlight");
                if (h != null) Object.DestroyImmediate(h.gameObject);

                cam.clearFlags = CameraClearFlags.Skybox;
                cam.nearClipPlane = 0.3f;
                cam.farClipPlane = 2000f;
                cam.allowHDR = true;

                // Disable post-processing so the skybox is raw, authentic and never washed out
                var camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData != null)
                {
                    camData.renderPostProcessing = false;
                }
            }
        }

        // 2. Setup Main Sunlight (Directional Light) - Matching Original Kota Track
        Light dirLight = null;
        Light skyFillLight = null;

        var allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var l in allLights)
        {
            if (l != null && l.type == LightType.Directional)
            {
                if (l.gameObject.name == "Directional Light" && dirLight == null)
                {
                    dirLight = l;
                }
                else if ((l.gameObject.name.Contains("SkyFill") || l.gameObject.name.Contains("Fill") || l.gameObject.name.Contains("(1)")) && skyFillLight == null)
                {
                    skyFillLight = l;
                }
                else if (dirLight == null)
                {
                    dirLight = l;
                }
                else
                {
                    Object.DestroyImmediate(l.gameObject);
                }
            }
        }

        if (dirLight == null)
        {
            GameObject lightGo = new GameObject("Directional Light");
            dirLight = lightGo.AddComponent<Light>();
        }

        dirLight.gameObject.name = "Directional Light";
        dirLight.type = LightType.Directional;
        // Warm natural sunlight (Exact Kota Track Color: 1.0, 0.957, 0.839)
        dirLight.color = new Color(1.0f, 0.96f, 0.88f, 1.0f);
        dirLight.intensity = 2.40f; // Bright crisp daytime sun
        dirLight.shadows = LightShadows.Soft;
        dirLight.shadowStrength = 0.40f; // Soft realistic contact shadows, no pitch-black darkness
        dirLight.shadowBias = 0.05f;
        dirLight.shadowNormalBias = 0.4f;
        dirLight.shadowNearPlane = 0.2f;
        dirLight.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var urpData = dirLight.GetComponent<UniversalAdditionalLightData>();
        if (urpData == null) urpData = dirLight.gameObject.AddComponent<UniversalAdditionalLightData>();
        urpData.renderingLayers = 1;
        urpData.shadowRenderingLayers = 1;
        urpData.usePipelineSettings = true;

        // 3. Setup Soft Sky Fill Light for realistic ambient bounce (Original Kota Track Directional Light (1))
        if (skyFillLight == null)
        {
            GameObject fillGo = new GameObject("Directional Light - SkyFill");
            skyFillLight = fillGo.AddComponent<Light>();
        }

        skyFillLight.gameObject.name = "Directional Light - SkyFill";
        skyFillLight.type = LightType.Directional;
        // Natural soft sky blue bounce
        skyFillLight.color = new Color(0.82f, 0.90f, 1.0f, 1.0f);
        skyFillLight.intensity = 0.90f; // Illuminates buildings and shadowed side of track
        skyFillLight.shadows = LightShadows.None;
        skyFillLight.transform.rotation = Quaternion.Euler(15f, 150f, 0f);

        var fillUrp = skyFillLight.GetComponent<UniversalAdditionalLightData>();
        if (fillUrp == null) fillUrp = skyFillLight.gameObject.AddComponent<UniversalAdditionalLightData>();
        fillUrp.renderingLayers = 1;
        fillUrp.shadowRenderingLayers = 0;
        fillUrp.usePipelineSettings = true;

        // 4. RenderSettings: Skybox 17, Ambient & Reflections
        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets MOOD WARE/_MW Skybox/MAT/Skybox 17.mat");
        if (skyMat != null)
        {
            RenderSettings.skybox = skyMat;
        }

        RenderSettings.sun = dirLight;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1.60f; // Bright ambient illumination
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.60f, 0.70f, 1.0f);
        RenderSettings.ambientEquatorColor = new Color(0.40f, 0.44f, 0.48f, 1.0f);
        RenderSettings.ambientGroundColor = new Color(0.25f, 0.25f, 0.25f, 1.0f);
        RenderSettings.subtractiveShadowColor = new Color(0.42f, 0.478f, 0.627f, 1.0f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.reflectionIntensity = 1.20f;
        RenderSettings.reflectionBounces = 1;
        RenderSettings.defaultReflectionResolution = 128;

        // 5. Connect Original Lighting Data Asset if available
        var lda = AssetDatabase.LoadAssetAtPath<LightingDataAsset>("Assets/KotaTrack/Scene/LightingData.asset");
        if (lda != null)
        {
            Lightmapping.lightingDataAsset = lda;
        }

        // 6. Refresh GI Environment & Save
        DynamicGI.UpdateEnvironment();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Bright Natural Kota City Daytime Lighting applied successfully! (Sun 2.40, SkyFill 0.90, Ambient 1.60)");
    }

    public static void FixCarParticles()
    {
        // 1. Disable legacy Backfire and particle systems that produce massive pink billboards behind the car
        foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ps == null) continue;
            string n = ps.gameObject.name.ToLower();
            if (n.Contains("backfire") || n.Contains("burnout") || n.Contains("skid") || n.Contains("fuzz") || n.Contains("smoke") || n.Contains("mana shield") || n.Contains("stabeffect"))
            {
                var main = ps.main;
                main.playOnAwake = false;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.gameObject.SetActive(false);
                EditorUtility.SetDirty(ps.gameObject);
            }
        }
    }

    public static int ConvertAllSceneMaterialsToURP()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpParticle == null) urpParticle = Shader.Find("Universal Render Pipeline/Unlit");
        if (urpLit == null) return 0;

        // Ensure clean URP particle material
        Material urpParticleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/RacingGame/Materials/URP_ExhaustParticle.mat");
        if (urpParticleMat == null && urpParticle != null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/RacingGame/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/RacingGame", "Materials");
            }
            urpParticleMat = new Material(urpParticle);
            urpParticleMat.name = "URP_ExhaustParticle";
            urpParticleMat.SetFloat("_Surface", 1); // Transparent
            urpParticleMat.SetColor("_BaseColor", new Color(1f, 0.7f, 0.3f, 0.25f));
            AssetDatabase.CreateAsset(urpParticleMat, "Assets/RacingGame/Materials/URP_ExhaustParticle.mat");
        }

        int count = 0;
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (r == null) continue;

            if (r is ParticleSystemRenderer psr)
            {
                var pMats = psr.sharedMaterials;
                bool needsFix = false;
                for (int m = 0; m < pMats.Length; m++)
                {
                    if (pMats[m] == null || pMats[m].shader == null || !pMats[m].shader.name.StartsWith("Universal Render Pipeline"))
                    {
                        needsFix = true;
                        break;
                    }
                }
                if (needsFix && urpParticleMat != null)
                {
                    psr.sharedMaterial = urpParticleMat;
                    EditorUtility.SetDirty(psr);
                    count++;
                }
                continue;
            }

            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                var mat = mats[i];
                if (mat != null && mat.shader != urpLit)
                {
                    // Skip TMP and Skybox and Particle shaders
                    if (mat.shader != null && (mat.shader.name.StartsWith("TextMeshPro") || mat.shader.name.StartsWith("Skybox") || mat.shader.name.StartsWith("Universal Render Pipeline/Particles")))
                        continue;

                    Texture tex = null;
                    if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) tex = mat.GetTexture("_BaseMap");
                    else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null) tex = mat.GetTexture("_MainTex");

                    Color col = Color.white;
                    if (mat.HasProperty("_BaseColor")) col = mat.GetColor("_BaseColor");
                    else if (mat.HasProperty("_Color")) col = mat.GetColor("_Color");

                    mat.shader = urpLit;
                    if (tex != null) mat.SetTexture("_BaseMap", tex);
                    if (col != Color.white) mat.SetColor("_BaseColor", col);

                    if (mat.name.ToLower().Contains("glass") || mat.name.ToLower().Contains("window"))
                    {
                        mat.SetFloat("_Surface", 1);
                        mat.renderQueue = (int)RenderQueue.Transparent;
                        mat.SetOverrideTag("RenderType", "Transparent");
                    }
                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }
        }
        return count;
    }

    [InitializeOnLoadMethod]
    private static void AutoApplyLightingOnCompile()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name == "Kota_Race")
            {
                FixCarParticles();
                ConvertAllSceneMaterialsToURP();
                SetupRaceHUDCanvas();
                SetupTrackLighting();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveOpenScenes();
            }
        };
    }
}
#endif
