#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// TrackSelectBuilder - Ek click mein poori Track Selection Screen build kar deta hai!
///
/// Menu: RacingGame > Build Track Selection Screen
///
/// Kya banega:
///   - Background dark overlay
///   - "SELECT YOUR TRACK" header
///   - Kota City card (left) + Space Track card (right)
///   - Glow border on selected card
///   - Track info panel (name + description)
///   - START RACE + BACK buttons
///   - TrackSelectUI component auto-wired
/// </summary>
public static class TrackSelectBuilder
{
    // ── Fonts ──────────────────────────────────────────────────────────────────
    static TMP_FontAsset _font;

    static TMP_FontAsset GetFont()
    {
        if (_font != null) return _font;
        _font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (_font == null)
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (_font == null)
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/RacingGame/Fonts/ElectronicNumbers/ElectronicNumbers SDF.asset");
        return _font;
    }

    // ── Main Build Menu ────────────────────────────────────────────────────────
    [MenuItem("RacingGame/🎮 Build Track Selection Screen")]
    public static void BuildTrackSelectScreen()
    {
        _font = null; // Reset

        // Remove old
        var old = GameObject.Find("TrackSelectCanvas");
        if (old != null) Object.DestroyImmediate(old);

        // ── Root Canvas ──────────────────────────────────────────────────────
        GameObject canvasGO = new GameObject("TrackSelectCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // ── TrackSelectUI Component ──────────────────────────────────────────
        var tsUI = canvasGO.AddComponent<TrackSelectUI>();
        var so = new SerializedObject(tsUI);

        // ── Full-screen Dark Background ──────────────────────────────────────
        var bg = MakeImage(canvasGO, "Background",
            new Color(0.04f, 0.03f, 0.08f, 1f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // ── Subtle top gradient bar ──────────────────────────────────────────
        var topBar = MakeImage(canvasGO, "TopBar",
            new Color(0.08f, 0.04f, 0.16f, 1f),
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -70f), new Vector2(0f, 70f));

        // ── Header ──────────────────────────────────────────────────────────
        MakeLabel(canvasGO, "HeaderText",
            "SELECT YOUR TRACK",
            70, FontStyles.Bold,
            new Color(1f, 0.9f, 0.3f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -38f), new Vector2(900f, 80f));

        // ── Subtitle ────────────────────────────────────────────────────────
        MakeLabel(canvasGO, "SubtitleText",
            "Choose your battlefield",
            26, FontStyles.Italic,
            new Color(0.7f, 0.7f, 0.9f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -98f), new Vector2(700f, 40f));

        // ── Divider Line ─────────────────────────────────────────────────────
        var divider = MakeImage(canvasGO, "Divider",
            new Color(0.4f, 0.3f, 0.8f, 0.6f),
            new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
            new Vector2(0f, -128f), new Vector2(0f, 2f));

        // ═══════════════════════════════════════════════════════════════════
        // TRACK CARDS CONTAINER
        // ═══════════════════════════════════════════════════════════════════
        GameObject cardsRow = new GameObject("CardsRow");
        cardsRow.transform.SetParent(canvasGO.transform, false);
        var crRect = cardsRow.AddComponent<RectTransform>();
        crRect.anchorMin = new Vector2(0.05f, 0.18f);
        crRect.anchorMax = new Vector2(0.95f, 0.82f);
        crRect.offsetMin = Vector2.zero;
        crRect.offsetMax = Vector2.zero;

        // ── KOTA CARD ────────────────────────────────────────────────────────
        Button kotaBtn;
        GameObject kotaGlow;
        BuildTrackCard(
            cardsRow,
            "KotaCard",
            anchorMinX: 0f, anchorMaxX: 0.46f,
            emoji: "🏙️",
            trackTitle: "KOTA CITY",
            trackSubtitle: "Street Racing",
            highlights: new[] { "• Real city roads", "• Tight corners", "• 2 Lap race" },
            cardColor:    new Color(0.10f, 0.08f, 0.20f, 1f),
            accentColor:  new Color(0.3f, 0.7f, 1f, 1f),
            out kotaBtn,
            out kotaGlow
        );

        // ── SPACE CARD ───────────────────────────────────────────────────────
        Button spaceBtn;
        GameObject spaceGlow;
        BuildTrackCard(
            cardsRow,
            "SpaceCard",
            anchorMinX: 0.54f, anchorMaxX: 1f,
            emoji: "🚀",
            trackTitle: "SPACE RACE",
            trackSubtitle: "Zero Gravity Speed",
            highlights: new[] { "• 3 KM straight track", "• Neon borders", "• Asteroid field" },
            cardColor:    new Color(0.06f, 0.08f, 0.18f, 1f),
            accentColor:  new Color(1f, 0.3f, 0.7f, 1f),
            out spaceBtn,
            out spaceGlow
        );

        // ═══════════════════════════════════════════════════════════════════
        // INFO PANEL (bottom center)
        // ═══════════════════════════════════════════════════════════════════
        var infoPanel = MakeImage(canvasGO, "InfoPanel",
            new Color(0.08f, 0.06f, 0.18f, 0.85f),
            new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.17f),
            Vector2.zero, Vector2.zero);

        var trackNameTxt = MakeLabel(infoPanel, "SelectedTrackName",
            "🏙️ KOTA CITY TRACK",
            32, FontStyles.Bold,
            new Color(1f, 0.9f, 0.3f, 1f),
            new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f),
            Vector2.zero, new Vector2(700f, 45f));

        var trackDescTxt = MakeLabel(infoPanel, "SelectedTrackDesc",
            "Kota ki asli sadkon par race karo!",
            22, FontStyles.Normal,
            new Color(0.8f, 0.8f, 1f, 1f),
            new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f),
            Vector2.zero, new Vector2(700f, 35f));

        // ═══════════════════════════════════════════════════════════════════
        // BOTTOM BUTTONS
        // ═══════════════════════════════════════════════════════════════════

        // START RACE button
        Button startBtn = MakeButton(canvasGO, "StartRaceButton",
            "🏁  START RACE",
            new Color(0.15f, 0.60f, 0.25f, 1f),
            new Color(1f, 1f, 1f, 1f),
            new Vector2(0.55f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(180f, -490f), new Vector2(320f, 62f),
            40);

        // BACK button
        Button backBtn = MakeButton(canvasGO, "BackButton",
            "← BACK",
            new Color(0.25f, 0.20f, 0.40f, 1f),
            new Color(0.8f, 0.8f, 1f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-180f, -490f), new Vector2(220f, 62f),
            30);

        // ── Wire up TrackSelectUI ────────────────────────────────────────────
        so.FindProperty("kotaButton").objectReferenceValue       = kotaBtn;
        so.FindProperty("spaceButton").objectReferenceValue      = spaceBtn;
        so.FindProperty("startRaceButton").objectReferenceValue  = startBtn;
        so.FindProperty("backButton").objectReferenceValue       = backBtn;
        so.FindProperty("kotaSelectedGlow").objectReferenceValue  = kotaGlow;
        so.FindProperty("spaceSelectedGlow").objectReferenceValue = spaceGlow;
        so.FindProperty("selectedTrackNameText").objectReferenceValue = trackNameTxt;
        so.FindProperty("selectedTrackDescText").objectReferenceValue = trackDescTxt;
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("🎮 Track Selection Screen Ready!",
            "Track Select UI ban gaya!\n\n" +
            "• Kota City Card (Left)\n" +
            "• Space Race Card (Right)\n" +
            "• Glow highlight on selection\n" +
            "• START RACE + BACK buttons\n\n" +
            "Next Steps:\n" +
            "1. Scene ko save karo\n" +
            "2. Build Settings mein MainMenu + Kota_Race + SpaceRace scenes add karo\n" +
            "3. MainMenuUI mein 'Start Race' button ko TrackSelect scene load karne ke liye set karo",
            "GOT IT!");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // HELPER: Build a Track Card
    // ═══════════════════════════════════════════════════════════════════════════
    static void BuildTrackCard(
        GameObject parent,
        string name,
        float anchorMinX, float anchorMaxX,
        string emoji,
        string trackTitle,
        string trackSubtitle,
        string[] highlights,
        Color cardColor,
        Color accentColor,
        out Button cardButton,
        out GameObject glowBorder)
    {
        // Card background
        GameObject card = new GameObject(name);
        card.transform.SetParent(parent.transform, false);
        var cardRect = card.AddComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(anchorMinX, 0f);
        cardRect.anchorMax = new Vector2(anchorMaxX, 1f);
        cardRect.offsetMin = Vector2.zero;
        cardRect.offsetMax = Vector2.zero;

        var cardImg = card.AddComponent<Image>();
        cardImg.color = cardColor;
        cardButton = card.AddComponent<Button>();
        var colors = cardButton.colors;
        colors.highlightedColor = new Color(
            cardColor.r + 0.1f, cardColor.g + 0.1f, cardColor.b + 0.1f, 1f);
        colors.pressedColor = new Color(
            cardColor.r - 0.05f, cardColor.g - 0.05f, cardColor.b - 0.05f, 1f);
        cardButton.colors = colors;

        // Glow border (shown when selected)
        GameObject glow = new GameObject(name + "_GlowBorder");
        glow.transform.SetParent(card.transform, false);
        var glowRect = glow.AddComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-4f, -4f);
        glowRect.offsetMax = new Vector2( 4f,  4f);
        var glowImg = glow.AddComponent<Image>();
        glowImg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.85f);
        // Put glow behind card content by setting sibling index low
        glowBorder = glow;

        // Accent top stripe
        var topStripe = MakeImage(card, name + "_TopStripe",
            accentColor,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -8f), new Vector2(0f, 8f));

        // Emoji icon
        MakeLabel(card, "Emoji",
            emoji, 80, FontStyles.Normal,
            Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -100f), new Vector2(200f, 100f));

        // Track Title
        MakeLabel(card, "Title",
            trackTitle, 46, FontStyles.Bold,
            accentColor,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -185f), new Vector2(400f, 60f));

        // Subtitle
        MakeLabel(card, "Subtitle",
            trackSubtitle, 24, FontStyles.Italic,
            new Color(0.8f, 0.8f, 0.9f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -235f), new Vector2(380f, 35f));

        // Divider
        MakeImage(card, "CardDivider",
            new Color(accentColor.r, accentColor.g, accentColor.b, 0.4f),
            new Vector2(0.1f, 1f), new Vector2(0.9f, 1f),
            new Vector2(0f, -262f), new Vector2(0f, 1f));

        // Highlight bullets
        float bulletY = -295f;
        foreach (var h in highlights)
        {
            MakeLabel(card, "Bullet",
                h, 22, FontStyles.Normal,
                new Color(0.85f, 0.85f, 1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, bulletY), new Vector2(370f, 32f));
            bulletY -= 36f;
        }

        // Glow is initially inactive (will be activated by TrackSelectUI)
        glow.SetActive(name == "KotaCard"); // Kota selected by default
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // HELPERS
    // ═══════════════════════════════════════════════════════════════════════════

    static GameObject MakeImage(GameObject parent, string name, Color col,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin       = anchorMin;
        rt.anchorMax       = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta       = sizeDelta;
        var img = go.AddComponent<Image>();
        img.color = col;
        return go;
    }

    static TextMeshProUGUI MakeLabel(GameObject parent, string name, string text,
        float fontSize, FontStyles style, Color col,
        Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin       = anchorMin;
        rt.anchorMax       = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta       = sizeDelta;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (GetFont() != null) tmp.font = GetFont();
        tmp.fontSize  = fontSize;
        tmp.fontStyle = style;
        tmp.color     = col;
        tmp.text      = text;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.overflowMode = TextOverflowModes.Overflow; // No wrapping (replaces obsolete enableWordWrapping)
        return tmp;
    }

    static Button MakeButton(GameObject parent, string name, string label,
        Color bgColor, Color textColor,
        Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPos, Vector2 sizeDelta,
        float fontSize)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin       = anchorMin;
        rt.anchorMax       = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta       = sizeDelta;
        var img = go.AddComponent<Image>();
        img.color = bgColor;
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = new Color(
            Mathf.Min(bgColor.r + 0.2f, 1f),
            Mathf.Min(bgColor.g + 0.2f, 1f),
            Mathf.Min(bgColor.b + 0.2f, 1f));
        colors.pressedColor = new Color(bgColor.r * 0.8f, bgColor.g * 0.8f, bgColor.b * 0.8f);
        btn.colors = colors;

        // Button text
        var txtGO = new GameObject("Label");
        txtGO.transform.SetParent(go.transform, false);
        var txtRect = txtGO.AddComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;
        var tmp = txtGO.AddComponent<TextMeshProUGUI>();
        if (GetFont() != null) tmp.font = GetFont();
        tmp.fontSize  = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color     = textColor;
        tmp.text      = label;
        tmp.alignment = TextAlignmentOptions.Center;

        return btn;
    }
}
#endif
