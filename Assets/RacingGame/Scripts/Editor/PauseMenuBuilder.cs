#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TMPro;

public static class PauseMenuBuilder
{
    [MenuItem("RacingGame/Build Pause Menu in Current Scene")]
    public static GameObject BuildPauseMenu()
    {
        var existing = GameObject.Find("PauseMenuCanvas");
        if (existing != null) Object.DestroyImmediate(existing);

        // 1. Root Canvas
        GameObject root = new GameObject("PauseMenuCanvas");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        root.AddComponent<GraphicRaycaster>();
        var pauseScript = root.AddComponent<PauseMenuUI>();

        // Button Click Sound
        var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/Button_Click.wav");
        var so = new SerializedObject(pauseScript);
        so.FindProperty("buttonClickClip").objectReferenceValue = clickClip;

        // Font
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RacingGame/Fonts/ElectronicNumbers/ElectronicNumbers SDF.asset");
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        // 2. Pause Panel (Dark Semi-transparent Overlay)
        GameObject pausePanel = new GameObject("PausePanel");
        pausePanel.transform.SetParent(root.transform, false);
        var pRect = pausePanel.AddComponent<RectTransform>();
        pRect.anchorMin = Vector2.zero;
        pRect.anchorMax = Vector2.one;
        pRect.offsetMin = Vector2.zero;
        pRect.offsetMax = Vector2.zero;

        var pImg = pausePanel.AddComponent<Image>();
        pImg.color = new Color(0f, 0f, 0f, 0.78f);
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;

        // Center Box
        GameObject box = new GameObject("CenterBox");
        box.transform.SetParent(pausePanel.transform, false);
        var bRect = box.AddComponent<RectTransform>();
        bRect.anchorMin = new Vector2(0.5f, 0.5f);
        bRect.anchorMax = new Vector2(0.5f, 0.5f);
        bRect.sizeDelta = new Vector2(500, 560);
        bRect.anchoredPosition = Vector2.zero;

        var bImg = box.AddComponent<Image>();
        bImg.color = new Color(0.12f, 0.12f, 0.15f, 0.95f);

        // Title Text
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(box.transform, false);
        var tRect = titleGO.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 1f);
        tRect.anchorMax = new Vector2(1f, 1f);
        tRect.anchoredPosition = new Vector2(0, -50);
        tRect.sizeDelta = new Vector2(0, 60);

        var titleText = titleGO.AddComponent<TextMeshProUGUI>();
        if (font != null) titleText.font = font;
        titleText.text = "PAUSED";
        titleText.fontSize = 46;
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.color = new Color(1f, 0.85f, 0.2f, 1f); // Racing gold

        // Buttons Helper
        Button CreateMenuBtn(string name, string text, float yPos, Color btnColor)
        {
            GameObject btnGO = new GameObject(name);
            btnGO.transform.SetParent(box.transform, false);
            var btnRect = btnGO.AddComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0.5f, 0.5f);
            btnRect.anchorMax = new Vector2(0.5f, 0.5f);
            btnRect.sizeDelta = new Vector2(360, 60);
            btnRect.anchoredPosition = new Vector2(0, yPos);

            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = btnColor;

            var btn = btnGO.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = btnColor * 1.25f;
            colors.pressedColor = btnColor * 0.75f;
            btn.colors = colors;

            GameObject labelGO = new GameObject("Label");
            labelGO.transform.SetParent(btnGO.transform, false);
            var lRect = labelGO.AddComponent<RectTransform>();
            lRect.anchorMin = Vector2.zero;
            lRect.anchorMax = Vector2.one;
            lRect.sizeDelta = Vector2.zero;

            var label = labelGO.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = 24;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;

            return btn;
        }

        var resBtn = CreateMenuBtn("ResumeButton", "RESUME", 80, new Color(0.2f, 0.65f, 0.3f, 1f));
        var rstBtn = CreateMenuBtn("RestartButton", "RESTART TRACK", 0, new Color(0.25f, 0.4f, 0.75f, 1f));
        var setBtn = CreateMenuBtn("SettingsButton", "SETTINGS", -80, new Color(0.35f, 0.35f, 0.4f, 1f));
        var extBtn = CreateMenuBtn("MainMenuButton", "MAIN MENU", -160, new Color(0.75f, 0.2f, 0.2f, 1f));

        so.FindProperty("resumeButton").objectReferenceValue = resBtn;
        so.FindProperty("restartButton").objectReferenceValue = rstBtn;
        so.FindProperty("settingsButton").objectReferenceValue = setBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = extBtn;

        // 3. Settings Panel
        GameObject setPanel = new GameObject("SettingsPanel");
        setPanel.transform.SetParent(root.transform, false);
        var sRect = setPanel.AddComponent<RectTransform>();
        sRect.anchorMin = Vector2.zero;
        sRect.anchorMax = Vector2.one;
        sRect.offsetMin = Vector2.zero;
        sRect.offsetMax = Vector2.zero;

        var sImg = setPanel.AddComponent<Image>();
        sImg.color = new Color(0f, 0f, 0f, 0.85f);
        so.FindProperty("settingsPanel").objectReferenceValue = setPanel;

        // Settings Box
        GameObject sBox = new GameObject("SettingsBox");
        sBox.transform.SetParent(setPanel.transform, false);
        var sbRect = sBox.AddComponent<RectTransform>();
        sbRect.anchorMin = new Vector2(0.5f, 0.5f);
        sbRect.anchorMax = new Vector2(0.5f, 0.5f);
        sbRect.sizeDelta = new Vector2(500, 420);
        sbRect.anchoredPosition = Vector2.zero;

        var sbImg = sBox.AddComponent<Image>();
        sbImg.color = new Color(0.12f, 0.12f, 0.15f, 0.95f);

        // Settings Title
        GameObject sTitleGO = new GameObject("SettingsTitle");
        sTitleGO.transform.SetParent(sBox.transform, false);
        var stRect = sTitleGO.AddComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0f, 1f);
        stRect.anchorMax = new Vector2(1f, 1f);
        stRect.anchoredPosition = new Vector2(0, -45);
        stRect.sizeDelta = new Vector2(0, 50);

        var stText = sTitleGO.AddComponent<TextMeshProUGUI>();
        if (font != null) stText.font = font;
        stText.text = "AUDIO SETTINGS";
        stText.fontSize = 36;
        stText.alignment = TextAlignmentOptions.Center;
        stText.color = new Color(1f, 0.85f, 0.2f, 1f);

        var backBtn = CreateMenuBtn("BackButton", "BACK", -120, new Color(0.35f, 0.35f, 0.4f, 1f));
        backBtn.transform.SetParent(sBox.transform, false);
        so.FindProperty("backFromSettingsButton").objectReferenceValue = backBtn;

        pausePanel.SetActive(false);
        setPanel.SetActive(false);

        so.ApplyModifiedProperties();

        // Save as Prefab
        string dir = "Assets/RacingGame/Prefabs/UI";
        if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
        string prefabPath = dir + "/PauseMenuCanvas.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

        Debug.Log("PauseMenuCanvas successfully built & saved to: " + prefabPath);
        return root;
    }
}
#endif