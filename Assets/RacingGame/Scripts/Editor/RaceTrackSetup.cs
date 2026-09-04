#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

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

        // 4. Spawn AI Competitor Cars on Starting Grid
        SpawnAICompetitors();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Complete Race System (Countdown, Laps, Leaderboard, AI Rivals, Checkpoints) setup successfully!");

        EditorUtility.DisplayDialog("Race System Ready!",
            "Complete Race System has been loaded on Kota Track!\n\n" +
            "â€¢ 3-2-1-GO! Countdown\n" +
            "â€¢ AI Competitor Racers on the starting grid\n" +
            "â€¢ Live Lap & Position (P1/P2/P3) Tracking\n" +
            "â€¢ Start/Finish Line with victory slow-motion\n\n" +
            "Press PLAY to race!", "START RACING!");
    }

    private static void SetupCheckpoints()
    {
        // Start / Finish Line Trigger across Kota Track road at user spawn area
        var oldFinish = GameObject.Find("FinishLineTrigger");
        if (oldFinish != null) Object.DestroyImmediate(oldFinish);

        GameObject finishTrigger = new GameObject("FinishLineTrigger");
        finishTrigger.transform.position = new Vector3(253.2f, -2.48f, 15.0f); // Slightly ahead of spawn
        var bcFinish = finishTrigger.AddComponent<BoxCollider>();
        bcFinish.isTrigger = true;
        bcFinish.size = new Vector3(30f, 10f, 4f); // Wide enough to span whole road width
        var chkFinish = finishTrigger.AddComponent<RaceCheckpoint>();

        // Halfway Checkpoint across opposite side of Kota circuit
        var oldHalf = GameObject.Find("HalfwayCheckpointTrigger");
        if (oldHalf != null) Object.DestroyImmediate(oldHalf);

        GameObject halfTrigger = new GameObject("HalfwayCheckpointTrigger");
        halfTrigger.transform.position = new Vector3(440f, -1.4f, -400f); // Opposite side of track
        var bcHalf = halfTrigger.AddComponent<BoxCollider>();
        bcHalf.isTrigger = true;
        bcHalf.size = new Vector3(45f, 12f, 8f);
        var chkHalf = halfTrigger.AddComponent<RaceCheckpoint>();
        var soHalf = new SerializedObject(chkHalf);
        soHalf.FindProperty("type").enumValueIndex = 1; // HalfwayCheckpoint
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
        so.FindProperty("countdownText").objectReferenceValue = cdTxt;

        // B. Top Bar (Lap, Position, Timer)
        GameObject topBar = new GameObject("TopRaceBar");
        topBar.transform.SetParent(root.transform, false);
        var tbRect = topBar.AddComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 1f);
        tbRect.anchorMax = new Vector2(1f, 1f);
        tbRect.pivot = new Vector2(0.5f, 1f);
        tbRect.anchoredPosition = new Vector2(0, -20);
        tbRect.sizeDelta = new Vector2(-60, 90);

        // Position Badge (Left Top)
        GameObject posGO = new GameObject("PositionText");
        posGO.transform.SetParent(topBar.transform, false);
        var posRect = posGO.AddComponent<RectTransform>();
        posRect.anchorMin = new Vector2(0f, 0.5f);
        posRect.anchorMax = new Vector2(0f, 0.5f);
        posRect.pivot = new Vector2(0f, 0.5f);
        posRect.anchoredPosition = new Vector2(30, 0);
        posRect.sizeDelta = new Vector2(250, 70);

        var posTxt = posGO.AddComponent<TextMeshProUGUI>();
        if (font != null) posTxt.font = font;
        posTxt.fontSize = 54;
        posTxt.text = "1ST / 4";
        posTxt.color = new Color(1f, 0.85f, 0.2f);
        so.FindProperty("positionText").objectReferenceValue = posTxt;

        // Lap Badge (Center Top)
        GameObject lapGO = new GameObject("LapText");
        lapGO.transform.SetParent(topBar.transform, false);
        var lapRect = lapGO.AddComponent<RectTransform>();
        lapRect.anchorMin = new Vector2(0.5f, 0.5f);
        lapRect.anchorMax = new Vector2(0.5f, 0.5f);
        lapRect.anchoredPosition = Vector2.zero;
        lapRect.sizeDelta = new Vector2(300, 70);

        var lapTxt = lapGO.AddComponent<TextMeshProUGUI>();
        if (font != null) lapTxt.font = font;
        lapTxt.fontSize = 44;
        lapTxt.alignment = TextAlignmentOptions.Center;
        lapTxt.text = "LAP 1/3";
        lapTxt.color = Color.white;
        so.FindProperty("lapCounterText").objectReferenceValue = lapTxt;

        // Timer Badge (Right Top)
        GameObject timeGO = new GameObject("TimerText");
        timeGO.transform.SetParent(topBar.transform, false);
        var tmRect = timeGO.AddComponent<RectTransform>();
        tmRect.anchorMin = new Vector2(1f, 0.5f);
        tmRect.anchorMax = new Vector2(1f, 0.5f);
        tmRect.pivot = new Vector2(1f, 0.5f);
        tmRect.anchoredPosition = new Vector2(-30, 0);
        tmRect.sizeDelta = new Vector2(250, 70);

        var tmTxt = timeGO.AddComponent<TextMeshProUGUI>();
        if (font != null) tmTxt.font = font;
        tmTxt.fontSize = 44;
        tmTxt.alignment = TextAlignmentOptions.Right;
        tmTxt.text = "00:00.00";
        tmTxt.color = Color.white;
        so.FindProperty("timerText").objectReferenceValue = tmTxt;

        // C. Finish Victory Panel
        GameObject finPanel = new GameObject("FinishPanel");
        finPanel.transform.SetParent(root.transform, false);
        var fpRect = finPanel.AddComponent<RectTransform>();
        fpRect.anchorMin = Vector2.zero;
        fpRect.anchorMax = Vector2.one;
        fpRect.sizeDelta = Vector2.zero;

        var fpImg = finPanel.AddComponent<Image>();
        fpImg.color = new Color(0f, 0f, 0f, 0.82f);
        so.FindProperty("finishPanel").objectReferenceValue = finPanel;

        // Finish Box
        GameObject fBox = new GameObject("FinishBox");
        fBox.transform.SetParent(finPanel.transform, false);
        var fbRect = fBox.AddComponent<RectTransform>();
        fbRect.anchorMin = new Vector2(0.5f, 0.5f);
        fbRect.anchorMax = new Vector2(0.5f, 0.5f);
        fbRect.sizeDelta = new Vector2(650, 520);
        fbRect.anchoredPosition = Vector2.zero;

        var fbImg = fBox.AddComponent<Image>();
        fbImg.color = new Color(0.12f, 0.13f, 0.16f, 0.96f);

        // Finish Header
        GameObject fTitle = new GameObject("FinishTitle");
        fTitle.transform.SetParent(fBox.transform, false);
        var ftRect = fTitle.AddComponent<RectTransform>();
        ftRect.anchoredPosition = new Vector2(0, 180);
        ftRect.sizeDelta = new Vector2(500, 70);
        var ftTxt = fTitle.AddComponent<TextMeshProUGUI>();
        if (font != null) ftTxt.font = font;
        ftTxt.text = "RACE FINISHED!";
        ftTxt.fontSize = 52;
        ftTxt.alignment = TextAlignmentOptions.Center;
        ftTxt.color = new Color(1f, 0.85f, 0.2f);

        // Position Result
        GameObject fPos = new GameObject("FinishPos");
        fPos.transform.SetParent(fBox.transform, false);
        var fpPosRect = fPos.AddComponent<RectTransform>();
        fpPosRect.anchoredPosition = new Vector2(0, 95);
        fpPosRect.sizeDelta = new Vector2(500, 60);
        var fpPosTxt = fPos.AddComponent<TextMeshProUGUI>();
        if (font != null) fpPosTxt.font = font;
        fpPosTxt.text = "1ST PLACE!";
        fpPosTxt.fontSize = 46;
        fpPosTxt.alignment = TextAlignmentOptions.Center;
        fpPosTxt.color = Color.green;
        so.FindProperty("finishPositionText").objectReferenceValue = fpPosTxt;

        // Total Time
        GameObject fTot = new GameObject("TotalTime");
        fTot.transform.SetParent(fBox.transform, false);
        var fTotRect = fTot.AddComponent<RectTransform>();
        fTotRect.anchoredPosition = new Vector2(0, 30);
        fTotRect.sizeDelta = new Vector2(500, 45);
        var fTotTxt = fTot.AddComponent<TextMeshProUGUI>();
        if (font != null) fTotTxt.font = font;
        fTotTxt.text = "TOTAL TIME: 02:45.32";
        fTotTxt.fontSize = 28;
        fTotTxt.alignment = TextAlignmentOptions.Center;
        fTotTxt.color = Color.white;
        so.FindProperty("totalTimeText").objectReferenceValue = fTotTxt;

        // Best Lap
        GameObject fBest = new GameObject("BestLap");
        fBest.transform.SetParent(fBox.transform, false);
        var fBestRect = fBest.AddComponent<RectTransform>();
        fBestRect.anchoredPosition = new Vector2(0, -15);
        fBestRect.sizeDelta = new Vector2(500, 45);
        var fBestTxt = fBest.AddComponent<TextMeshProUGUI>();
        if (font != null) fBestTxt.font = font;
        fBestTxt.text = "BEST LAP: 00:52.18";
        fBestTxt.fontSize = 26;
        fBestTxt.alignment = TextAlignmentOptions.Center;
        fBestTxt.color = new Color(0.3f, 0.8f, 1f);
        so.FindProperty("bestLapText").objectReferenceValue = fBestTxt;

        // Buttons Helper
        Button CreateFinBtn(string name, string txt, float y, Color col)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(fBox.transform, false);
            var r = b.AddComponent<RectTransform>();
            r.anchoredPosition = new Vector2(0, y);
            r.sizeDelta = new Vector2(380, 58);
            var img = b.AddComponent<Image>();
            img.color = col;
            var btn = b.AddComponent<Button>();

            GameObject lbl = new GameObject("Label");
            lbl.transform.SetParent(b.transform, false);
            var lr = lbl.AddComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.sizeDelta = Vector2.zero;
            var lTxt = lbl.AddComponent<TextMeshProUGUI>();
            if (font != null) lTxt.font = font;
            lTxt.text = txt;
            lTxt.fontSize = 24;
            lTxt.alignment = TextAlignmentOptions.Center;
            lTxt.color = Color.white;
            return btn;
        }

        var rstFinBtn = CreateFinBtn("RestartBtn", "RACE AGAIN", -100, new Color(0.2f, 0.7f, 0.3f));
        var menuFinBtn = CreateFinBtn("MainMenuBtn", "MAIN MENU", -175, new Color(0.35f, 0.35f, 0.4f));

        so.FindProperty("restartRaceButton").objectReferenceValue = rstFinBtn;
        so.FindProperty("exitToMenuButton").objectReferenceValue = menuFinBtn;

        finPanel.SetActive(false);

        so.ApplyModifiedProperties();
    }

    private static void SpawnAICompetitors()
    {
        // Remove previous AI cars
        foreach (var oldAI in GameObject.FindObjectsByType<AICarController>(FindObjectsSortMode.None))
        {
            Object.DestroyImmediate(oldAI.gameObject);
        }

        // Load Car Prefab for AI (Acura)
        string prefabPath = "Assets/ACC_Multiplayer/Prefabs/Cars/Resources/Acura.prefab";
        var carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (carPrefab == null) carPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Cars/Prefabs/Acura.prefab");
        if (carPrefab == null) return;

        // Starting grid offsets behind / beside player: (X: 253.2, Y: -2.48, Z: 0)
        Vector3[] gridOffsets = {
            new Vector3(4.5f, 0f, -8f),   // Rival 1: P2
            new Vector3(-4.5f, 0f, -16f), // Rival 2: P3
            new Vector3(4.5f, 0f, -24f)   // Rival 3: P4
        };

        Color[] rivalColors = {
            new Color(0.9f, 0.15f, 0.15f), // Red Rival
            new Color(0.15f, 0.45f, 0.95f), // Blue Rival
            new Color(0.95f, 0.8f, 0.1f)    // Yellow Rival
        };

        for (int i = 0; i < gridOffsets.Length; i++)
        {
            Vector3 spawnPos = new Vector3(253.2f, -2.48f, 0f) + gridOffsets[i];
            GameObject aiObj = (GameObject)PrefabUtility.InstantiatePrefab(carPrefab);
            aiObj.name = "AICar_Rival_" + (i + 1);
            aiObj.tag = "Untagged"; // Not player
            PrefabUtility.UnpackPrefabInstance(aiObj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            aiObj.transform.position = spawnPos;
            aiObj.transform.rotation = Quaternion.identity;

            // Rigidbody
            var rb = aiObj.GetComponent<Rigidbody>();
            if (rb == null) rb = aiObj.AddComponent<Rigidbody>();
            rb.mass = 1550f;
            rb.linearDamping = 0.12f;
            rb.angularDamping = 2.0f;
            rb.centerOfMass = new Vector3(0f, -0.45f, 0f);

            // CarController
            var carCtrl = aiObj.GetComponent<CarController>();
            if (carCtrl == null) carCtrl = aiObj.AddComponent<CarController>();

            // Remove UserControl (player keyboard) and add AICarController
            var userCtrl = aiObj.GetComponent<UserControl>();
            if (userCtrl != null) Object.DestroyImmediate(userCtrl);

            var aiCtrl = aiObj.AddComponent<AICarController>();

            // Colorize Rival Body so each competitor looks distinct
            foreach (var r in aiObj.GetComponentsInChildren<Renderer>())
            {
                foreach (var m in r.materials)
                {
                    if (m.name.ToLower().Contains("body") || m.name.ToLower().Contains("car"))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", rivalColors[i]);
                        else if (m.HasProperty("_Color")) m.SetColor("_Color", rivalColors[i]);
                    }
                }
            }
        }
    }
}
#endif