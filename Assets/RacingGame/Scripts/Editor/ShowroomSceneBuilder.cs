#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

public static class ShowroomSceneBuilder
{
    [MenuItem("RacingGame/Build Complete Main Menu & Showroom Scene")]
    public static void BuildShowroomScene()
    {
        // 1. Create or Open MainMenu Scene
        string scenePath = "Assets/RacingGame/Scenes/MainMenu.unity";
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        // Clear existing scene hierarchy
        foreach (var rootGO in scene.GetRootGameObjects())
        {
            Object.DestroyImmediate(rootGO);
        }

        // 2. Camera setup
        GameObject camGO = new GameObject("Main Camera");
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.07f, 0.09f, 1f);
        camGO.tag = "MainCamera";
        camGO.transform.position = new Vector3(0f, 1.4f, -4.6f);
        camGO.transform.rotation = Quaternion.Euler(11f, 0f, 0f);

        // 3. Studio Lighting
        GameObject dirLightGO = new GameObject("Directional Light");
        var dirLight = dirLightGO.AddComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.intensity = 1.2f;
        dirLight.color = new Color(1f, 0.96f, 0.92f);
        dirLightGO.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        GameObject fillLightGO = new GameObject("Fill Light");
        var fillLight = fillLightGO.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = 0.5f;
        fillLight.color = new Color(0.6f, 0.75f, 1f);
        fillLightGO.transform.rotation = Quaternion.Euler(25f, 140f, 0f);

        // 4. Car Showroom Stand (Platform cylinder)
        GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stand.name = "ShowroomStand";
        stand.transform.position = new Vector3(0f, -0.15f, 0f);
        stand.transform.localScale = new Vector3(5.5f, 0.15f, 5.5f);

        // Dark metallic material for stand
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", new Color(0.12f, 0.13f, 0.15f));
        mat.SetFloat("_Smoothness", 0.85f);
        mat.SetFloat("_Metallic", 0.9f);
        stand.GetComponent<Renderer>().sharedMaterial = mat;

        // Spot to spawn car
        GameObject carSpot = new GameObject("CarSpawnSpot");
        carSpot.transform.position = new Vector3(0f, 0f, 0f);

        // 5. Canvas Root
        GameObject canvasGO = new GameObject("MainMenuCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        var menuScript = canvasGO.AddComponent<MainShowroomMenuUI>();
        var so = new SerializedObject(menuScript);
        so.FindProperty("carShowroomSpot").objectReferenceValue = carSpot.transform;

        // Sound
        var clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RacingGame/Sounds/Button_Click.wav");
        so.FindProperty("clickClip").objectReferenceValue = clickClip;

        // Font
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RacingGame/Fonts/ElectronicNumbers/ElectronicNumbers SDF.asset");
        if (font == null) font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        // Helper to create panels
        GameObject CreatePanel(string name)
        {
            GameObject p = new GameObject(name);
            p.transform.SetParent(canvasGO.transform, false);
            var r = p.AddComponent<RectTransform>();
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.sizeDelta = Vector2.zero;
            return p;
        }

        // Helper to create buttons
        Button CreateBtn(Transform parent, string name, string labelText, Vector2 pos, Vector2 size, Color col)
        {
            GameObject b = new GameObject(name);
            b.transform.SetParent(parent, false);
            var r = b.AddComponent<RectTransform>();
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            var img = b.AddComponent<Image>();
            img.color = col;

            var btn = b.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = col * 1.25f;
            colors.pressedColor = col * 0.75f;
            btn.colors = colors;

            GameObject l = new GameObject("Label");
            l.transform.SetParent(b.transform, false);
            var lr = l.AddComponent<RectTransform>();
            lr.anchorMin = Vector2.zero;
            lr.anchorMax = Vector2.one;
            lr.sizeDelta = Vector2.zero;

            var txt = l.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.text = labelText;
            txt.fontSize = 24;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;

            return btn;
        }

        // A. HOME PANEL
        GameObject homeP = CreatePanel("HomePanel");
        so.FindProperty("homePanel").objectReferenceValue = homeP;

        // Title
        GameObject titleGO = new GameObject("GameTitle");
        titleGO.transform.SetParent(homeP.transform, false);
        var tRect = titleGO.AddComponent<RectTransform>();
        tRect.anchorMin = new Vector2(0f, 1f);
        tRect.anchorMax = new Vector2(1f, 1f);
        tRect.anchoredPosition = new Vector2(0, -90);
        tRect.sizeDelta = new Vector2(0, 100);

        var titleTxt = titleGO.AddComponent<TextMeshProUGUI>();
        if (font != null) titleTxt.font = font;
        titleTxt.text = "SPEED DRIFT RACING";
        titleTxt.fontSize = 58;
        titleTxt.alignment = TextAlignmentOptions.Center;
        titleTxt.color = new Color(1f, 0.85f, 0.2f); // Gold

        // Left Navigation Bar for Home
        var playBtn = CreateBtn(homeP.transform, "PlayButton", "PLAY NOW", new Vector2(-650, 60), new Vector2(320, 65), new Color(0.2f, 0.7f, 0.3f));
        var garageBtn = CreateBtn(homeP.transform, "GarageButton", "CAR SHOWROOM", new Vector2(-650, -20), new Vector2(320, 65), new Color(0.2f, 0.45f, 0.8f));
        var quitBtn = CreateBtn(homeP.transform, "QuitButton", "QUIT GAME", new Vector2(-650, -100), new Vector2(320, 65), new Color(0.75f, 0.2f, 0.2f));

        so.FindProperty("playButton").objectReferenceValue = playBtn;
        so.FindProperty("garageButton").objectReferenceValue = garageBtn;
        so.FindProperty("quitButton").objectReferenceValue = quitBtn;

        // B. CAR SHOWROOM PANEL
        GameObject carP = CreatePanel("CarSelectPanel");
        so.FindProperty("carSelectPanel").objectReferenceValue = carP;

        var prevCarBtn = CreateBtn(carP.transform, "PrevCarBtn", "â—€ PREV", new Vector2(-480, -280), new Vector2(180, 55), new Color(0.25f, 0.25f, 0.3f));
        var nextCarBtn = CreateBtn(carP.transform, "NextCarBtn", "NEXT â–¶", new Vector2(480, -280), new Vector2(180, 55), new Color(0.25f, 0.25f, 0.3f));
        var carToTrackBtn = CreateBtn(carP.transform, "CarToTrackBtn", "SELECT TRACK â–¶", new Vector2(0, -380), new Vector2(340, 65), new Color(0.2f, 0.7f, 0.3f));
        var carBackBtn = CreateBtn(carP.transform, "CarBackBtn", "â—€ BACK", new Vector2(-750, 440), new Vector2(180, 50), new Color(0.4f, 0.4f, 0.45f));

        so.FindProperty("prevCarBtn").objectReferenceValue = prevCarBtn;
        so.FindProperty("nextCarBtn").objectReferenceValue = nextCarBtn;
        so.FindProperty("carToTrackBtn").objectReferenceValue = carToTrackBtn;
        so.FindProperty("carBackToHomeBtn").objectReferenceValue = carBackBtn;

        // Car Info Box
        GameObject carInfo = new GameObject("CarInfoBox");
        carInfo.transform.SetParent(carP.transform, false);
        var ciRect = carInfo.AddComponent<RectTransform>();
        ciRect.anchorMin = new Vector2(0.5f, 1f);
        ciRect.anchorMax = new Vector2(0.5f, 1f);
        ciRect.anchoredPosition = new Vector2(0, -90);
        ciRect.sizeDelta = new Vector2(600, 110);

        var carName = carInfo.AddComponent<TextMeshProUGUI>();
        if (font != null) carName.font = font;
        carName.text = "ACURA NSX";
        carName.fontSize = 44;
        carName.alignment = TextAlignmentOptions.Center;
        carName.color = Color.white;
        so.FindProperty("carNameText").objectReferenceValue = carName;

        // Top Speed & HP
        GameObject specsGO = new GameObject("SpecsText");
        specsGO.transform.SetParent(carP.transform, false);
        var spRect = specsGO.AddComponent<RectTransform>();
        spRect.anchoredPosition = new Vector2(0, -145);
        spRect.sizeDelta = new Vector2(600, 40);
        var specsTxt = specsGO.AddComponent<TextMeshProUGUI>();
        if (font != null) specsTxt.font = font;
        specsTxt.text = "TOP SPEED: 295 KM/H  â€¢  POWER: 573 HP";
        specsTxt.fontSize = 22;
        specsTxt.alignment = TextAlignmentOptions.Center;
        specsTxt.color = new Color(1f, 0.85f, 0.2f);
        so.FindProperty("topSpeedText").objectReferenceValue = specsTxt;

        // C. TRACK SELECT PANEL
        GameObject trackP = CreatePanel("TrackSelectPanel");
        so.FindProperty("trackSelectPanel").objectReferenceValue = trackP;

        // Track Preview Card Frame
        GameObject cardGO = new GameObject("TrackCard");
        cardGO.transform.SetParent(trackP.transform, false);
        var cdRect = cardGO.AddComponent<RectTransform>();
        cdRect.anchoredPosition = new Vector2(0, 40);
        cdRect.sizeDelta = new Vector2(650, 370);

        var previewImg = cardGO.AddComponent<Image>();
        previewImg.color = Color.white;
        so.FindProperty("trackPreviewImage").objectReferenceValue = previewImg;

        // Track Name & Laps
        GameObject tNameGO = new GameObject("TrackName");
        tNameGO.transform.SetParent(trackP.transform, false);
        var tnRect = tNameGO.AddComponent<RectTransform>();
        tnRect.anchoredPosition = new Vector2(0, 265);
        tnRect.sizeDelta = new Vector2(800, 60);

        var tNameTxt = tNameGO.AddComponent<TextMeshProUGUI>();
        if (font != null) tNameTxt.font = font;
        tNameTxt.text = "KOTA TRACK";
        tNameTxt.fontSize = 42;
        tNameTxt.alignment = TextAlignmentOptions.Center;
        tNameTxt.color = new Color(1f, 0.85f, 0.2f);
        so.FindProperty("trackNameText").objectReferenceValue = tNameTxt;

        var prevTrackBtn = CreateBtn(trackP.transform, "PrevTrackBtn", "â—€ PREV", new Vector2(-450, 40), new Vector2(160, 60), new Color(0.25f, 0.25f, 0.3f));
        var nextTrackBtn = CreateBtn(trackP.transform, "NextTrackBtn", "NEXT â–¶", new Vector2(450, 40), new Vector2(160, 60), new Color(0.25f, 0.25f, 0.3f));
        var startRaceBtn = CreateBtn(trackP.transform, "StartRaceBtn", "START RACE â–¶", new Vector2(0, -220), new Vector2(380, 75), new Color(0.2f, 0.75f, 0.3f));
        var trackBackBtn = CreateBtn(trackP.transform, "TrackBackBtn", "â—€ BACK", new Vector2(-750, 440), new Vector2(180, 50), new Color(0.4f, 0.4f, 0.45f));

        so.FindProperty("prevTrackBtn").objectReferenceValue = prevTrackBtn;
        so.FindProperty("nextTrackBtn").objectReferenceValue = nextTrackBtn;
        so.FindProperty("startRaceBtn").objectReferenceValue = startRaceBtn;
        so.FindProperty("trackBackBtn").objectReferenceValue = trackBackBtn;

        // Track Wallpaper Sprites array
        var sprKota = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RacingGame/Sprites/UI/Wallpapers/kota image psd.png");
        var sprDelhi = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RacingGame/Sprites/UI/Wallpapers/new delhi.png");
        var sprMumbai = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RacingGame/Sprites/UI/Wallpapers/mumbai 2.png");
        var sprJaipur = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RacingGame/Sprites/UI/Wallpapers/JAIPUR CITY.png");

        var sprArr = so.FindProperty("trackSprites");
        sprArr.arraySize = 4;
        sprArr.GetArrayElementAtIndex(0).objectReferenceValue = sprKota;
        sprArr.GetArrayElementAtIndex(1).objectReferenceValue = sprDelhi;
        sprArr.GetArrayElementAtIndex(2).objectReferenceValue = sprMumbai;
        sprArr.GetArrayElementAtIndex(3).objectReferenceValue = sprJaipur;

        // EventSystem
        GameObject esGO = new GameObject("EventSystem");
        esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
        esGO.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Complete MainMenu & Showroom Scene built and saved!");
    }
}
#endif