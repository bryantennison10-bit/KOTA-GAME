#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// SpaceTrackGenerator - Ek click mein poora Space Race Track ban jaata hai!
/// Menu: RacingGame > Generate Space Race Track
/// </summary>
public static class SpaceTrackGenerator
{
    // === Track Settings ===
    const float TRACK_WIDTH       = 20f;
    const float TRACK_LENGTH      = 3000f;     // 3 km straight!
    const float TRACK_THICKNESS   = 0.5f;
    const int   TRACK_SEGMENTS    = 60;
    const float BORDER_HEIGHT     = 1.2f;
    const float BORDER_WIDTH      = 0.4f;
    const int   ASTEROID_COUNT    = 80;
    const int   STAR_PILLAR_COUNT = 30;

    // === Colors ===
    static readonly Color TRACK_COLOR        = new Color(0.08f, 0.08f, 0.12f, 1f);
    static readonly Color LEFT_BORDER_COLOR  = new Color(0f, 0.8f, 1f, 1f);
    static readonly Color RIGHT_BORDER_COLOR = new Color(1f, 0.2f, 0.6f, 1f);
    static readonly Color ASTEROID_COLOR     = new Color(0.35f, 0.30f, 0.28f, 1f);

    [MenuItem("RacingGame/\U0001f680 Generate Space Race Track (Seedha Space Mein)")]
    public static void GenerateSpaceTrack()
    {
        var old = GameObject.Find("SpaceRaceTrack_Root");
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject("SpaceRaceTrack_Root");

        BuildTrackSurface(root);
        BuildNeonBorders(root);
        BuildCenterLine(root);
        BuildStartGate(root);
        BuildFinishGate(root);
        BuildAsteroids(root);
        BuildGlowPillars(root);
        BuildStarField(root);
        ApplySpaceLighting();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog("\U0001f680 Space Track Ready!",
            "Space Race Track ban gaya!\n\n" +
            "3 KM Seedha Track\n" +
            "Cyan + Pink Neon Borders\n" +
            "80 Floating Asteroids\n" +
            "Glowing Light Pillars\n" +
            "Space Skybox + Dark Lighting\n\n" +
            "Press PLAY to race in SPACE!", "LET'S GOOO!");
    }

    // ── 1. TRACK SURFACE ──────────────────────────────────────────────────────
    static void BuildTrackSurface(GameObject root)
    {
        GameObject trackParent = new GameObject("TrackSurface");
        trackParent.transform.SetParent(root.transform, false);

        Material trackMat = CreateUrpMaterial("SpaceTrack_Road", TRACK_COLOR, 0f, 0.6f);
        Material altMat   = CreateUrpMaterial("SpaceTrack_Road_Alt", new Color(0.10f, 0.10f, 0.16f, 1f), 0f, 0.6f);

        float segLen = TRACK_LENGTH / TRACK_SEGMENTS;

        for (int i = 0; i < TRACK_SEGMENTS; i++)
        {
            float z = i * segLen;
            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "TrackSlab_" + i;
            slab.transform.SetParent(trackParent.transform, false);
            slab.transform.position = new Vector3(0f, -TRACK_THICKNESS * 0.5f, z + segLen * 0.5f);
            slab.transform.localScale = new Vector3(TRACK_WIDTH, TRACK_THICKNESS, segLen);
            Object.DestroyImmediate(slab.GetComponent<BoxCollider>());
            slab.GetComponent<MeshRenderer>().sharedMaterial = (i % 8 < 4) ? trackMat : altMat;
        }

        // One big collider
        GameObject col = new GameObject("TrackCollider");
        col.transform.SetParent(root.transform, false);
        col.transform.position = new Vector3(0f, -TRACK_THICKNESS * 0.5f, TRACK_LENGTH * 0.5f);
        var bc = col.AddComponent<BoxCollider>();
        bc.size = new Vector3(TRACK_WIDTH, TRACK_THICKNESS, TRACK_LENGTH);
    }

    // ── 2. NEON BORDERS ───────────────────────────────────────────────────────
    static void BuildNeonBorders(GameObject root)
    {
        GameObject bp = new GameObject("NeonBorders");
        bp.transform.SetParent(root.transform, false);

        float hw = TRACK_WIDTH * 0.5f;

        MakeEmissiveCube(bp, "LeftBorder",
            new Vector3(-hw - BORDER_WIDTH * 0.5f, BORDER_HEIGHT * 0.5f, TRACK_LENGTH * 0.5f),
            new Vector3(BORDER_WIDTH, BORDER_HEIGHT, TRACK_LENGTH),
            LEFT_BORDER_COLOR, 2.5f);

        MakeEmissiveCube(bp, "RightBorder",
            new Vector3(hw + BORDER_WIDTH * 0.5f, BORDER_HEIGHT * 0.5f, TRACK_LENGTH * 0.5f),
            new Vector3(BORDER_WIDTH, BORDER_HEIGHT, TRACK_LENGTH),
            RIGHT_BORDER_COLOR, 2.5f);

        MakeEmissiveCube(bp, "LeftGutter",
            new Vector3(-hw - 1.5f, -0.01f, TRACK_LENGTH * 0.5f),
            new Vector3(2f, 0.05f, TRACK_LENGTH),
            new Color(0f, 0.4f, 0.5f, 1f), 0f);

        MakeEmissiveCube(bp, "RightGutter",
            new Vector3(hw + 1.5f, -0.01f, TRACK_LENGTH * 0.5f),
            new Vector3(2f, 0.05f, TRACK_LENGTH),
            new Color(0.5f, 0.1f, 0.3f, 1f), 0f);
    }

    static void MakeEmissiveCube(GameObject parent, string name, Vector3 pos, Vector3 scale, Color col, float emStrength)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());

        Material mat = CreateUrpMaterial(name + "_Mat", col, 0f, 0.9f);
        if (emStrength > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * emStrength);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    // ── 3. CENTER DASHED LINE ─────────────────────────────────────────────────
    static void BuildCenterLine(GameObject root)
    {
        GameObject lp = new GameObject("CenterLine");
        lp.transform.SetParent(root.transform, false);

        Material lineMat = CreateUrpMaterial("CenterLine_Mat", Color.white, 0f, 0.8f);
        lineMat.EnableKeyword("_EMISSION");
        lineMat.SetColor("_EmissionColor", Color.white * 0.8f);

        float dashLen = 8f, gapLen = 6f;
        float total = dashLen + gapLen;
        int count = Mathf.FloorToInt(TRACK_LENGTH / total);

        for (int i = 0; i < count; i++)
        {
            GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            dash.name = "Dash_" + i;
            dash.transform.SetParent(lp.transform, false);
            dash.transform.position = new Vector3(0f, 0.01f, i * total + dashLen * 0.5f);
            dash.transform.localScale = new Vector3(0.35f, 0.02f, dashLen);
            Object.DestroyImmediate(dash.GetComponent<BoxCollider>());
            dash.GetComponent<MeshRenderer>().sharedMaterial = lineMat;
        }
    }

    // ── 4. START GATE ─────────────────────────────────────────────────────────
    static void BuildStartGate(GameObject root)
    {
        GameObject g = new GameObject("StartGate");
        g.transform.SetParent(root.transform, false);
        g.transform.position = new Vector3(0f, 0f, -5f);
        BuildGateArch(g, "START", new Color(0.1f, 1f, 0.3f, 1f));
    }

    // ── 5. FINISH GATE ────────────────────────────────────────────────────────
    static void BuildFinishGate(GameObject root)
    {
        GameObject g = new GameObject("FinishGate");
        g.transform.SetParent(root.transform, false);
        g.transform.position = new Vector3(0f, 0f, TRACK_LENGTH + 5f);
        BuildGateArch(g, "FINISH", new Color(1f, 0.85f, 0.1f, 1f));
    }

    static void BuildGateArch(GameObject parent, string label, Color col)
    {
        float hw = TRACK_WIDTH * 0.5f + 2f;
        float archH = 8f;
        float pilW = 1.5f;

        Material gateMat = CreateUrpMaterial(label + "_GateMat", col, 0f, 0.9f);
        gateMat.EnableKeyword("_EMISSION");
        gateMat.SetColor("_EmissionColor", col * 3f);
        gateMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

        void Pillar(string pname, float x)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.name = pname;
            p.transform.SetParent(parent.transform, false);
            p.transform.localPosition = new Vector3(x, archH * 0.5f, 0);
            p.transform.localScale = new Vector3(pilW, archH, pilW);
            Object.DestroyImmediate(p.GetComponent<BoxCollider>());
            p.GetComponent<MeshRenderer>().sharedMaterial = gateMat;
        }

        Pillar(label + "_PillarL", -hw);
        Pillar(label + "_PillarR",  hw);

        var top = GameObject.CreatePrimitive(PrimitiveType.Cube);
        top.name = label + "_TopBeam";
        top.transform.SetParent(parent.transform, false);
        top.transform.localPosition = new Vector3(0, archH + 0.5f, 0);
        top.transform.localScale = new Vector3(hw * 2f + pilW, 1f, pilW);
        Object.DestroyImmediate(top.GetComponent<BoxCollider>());
        top.GetComponent<MeshRenderer>().sharedMaterial = gateMat;

        GameObject lg = new GameObject(label + "_Light");
        lg.transform.SetParent(parent.transform, false);
        lg.transform.localPosition = new Vector3(0, archH * 0.5f, 0);
        var light = lg.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = col;
        light.intensity = 8f;
        light.range = 30f;
    }

    // ── 6. ASTEROIDS ──────────────────────────────────────────────────────────
    static void BuildAsteroids(GameObject root)
    {
        GameObject ap = new GameObject("Asteroids");
        ap.transform.SetParent(root.transform, false);

        Material baseMat = CreateUrpMaterial("Asteroid_Mat", ASTEROID_COLOR, 0f, 0.15f);
        Material glowMat = CreateUrpMaterial("Asteroid_Glow", new Color(0.6f, 0.3f, 0.1f, 1f), 0f, 0.3f);
        glowMat.EnableKeyword("_EMISSION");
        glowMat.SetColor("_EmissionColor", new Color(0.5f, 0.2f, 0.05f) * 1.5f);

        var rng = new System.Random(42);

        for (int i = 0; i < ASTEROID_COUNT; i++)
        {
            float z    = (float)(rng.NextDouble() * TRACK_LENGTH);
            float side = (rng.NextDouble() > 0.5) ? 1f : -1f;
            float x    = side * (TRACK_WIDTH * 0.5f + 5f + (float)(rng.NextDouble() * 60f));
            float y    = (float)(rng.NextDouble() * 80f - 10f);
            float sz   = (float)(rng.NextDouble() * 8f + 1.5f);

            GameObject a = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            a.name = "Asteroid_" + i;
            a.transform.SetParent(ap.transform, false);
            a.transform.position = new Vector3(x, y, z);
            a.transform.localScale = new Vector3(
                sz * (float)(0.6 + rng.NextDouble() * 0.8),
                sz * (float)(0.5 + rng.NextDouble() * 0.7),
                sz * (float)(0.6 + rng.NextDouble() * 0.9));
            a.transform.rotation = Random.rotation;
            Object.DestroyImmediate(a.GetComponent<Collider>());
            a.GetComponent<MeshRenderer>().sharedMaterial = (i % 10 == 0) ? glowMat : baseMat;
        }
    }

    // ── 7. GLOW PILLARS along track sides ─────────────────────────────────────
    static void BuildGlowPillars(GameObject root)
    {
        GameObject pp = new GameObject("GlowPillars");
        pp.transform.SetParent(root.transform, false);

        float spacing = TRACK_LENGTH / STAR_PILLAR_COUNT;
        float hw = TRACK_WIDTH * 0.5f + 3.5f;

        for (int i = 0; i < STAR_PILLAR_COUNT; i++)
        {
            float z   = i * spacing + spacing * 0.5f;
            bool left = (i % 2 == 0);
            Color col = left ? LEFT_BORDER_COLOR : RIGHT_BORDER_COLOR;
            float x   = left ? -hw : hw;

            // Cylinder pillar
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pillar_" + i;
            pillar.transform.SetParent(pp.transform, false);
            pillar.transform.position = new Vector3(x, 3f, z);
            pillar.transform.localScale = new Vector3(0.3f, 3f, 0.3f);
            Object.DestroyImmediate(pillar.GetComponent<Collider>());

            Material pm = CreateUrpMaterial("Pillar_Mat_" + i, col, 0f, 1f);
            pm.EnableKeyword("_EMISSION");
            pm.SetColor("_EmissionColor", col * 4f);
            pm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            pillar.GetComponent<MeshRenderer>().sharedMaterial = pm;

            // Cap sphere
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Cap_" + i;
            cap.transform.SetParent(pp.transform, false);
            cap.transform.position = new Vector3(x, 6.5f, z);
            cap.transform.localScale = Vector3.one * 0.8f;
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.GetComponent<MeshRenderer>().sharedMaterial = pm;

            // Point light
            GameObject lg = new GameObject("PillarLight_" + i);
            lg.transform.SetParent(pp.transform, false);
            lg.transform.position = new Vector3(x, 7f, z);
            var pl = lg.AddComponent<Light>();
            pl.type = LightType.Point;
            pl.color = col;
            pl.intensity = 3f;
            pl.range = 18f;
        }
    }

    // ── 8. STAR FIELD ─────────────────────────────────────────────────────────
    static void BuildStarField(GameObject root)
    {
        GameObject sf = new GameObject("StarField");
        sf.transform.SetParent(root.transform, false);

        var rng = new System.Random(99);
        Color[] starColors = {
            Color.white,
            new Color(0.7f, 0.85f, 1f),   // Blue
            new Color(1f, 0.95f, 0.6f),    // Yellow
        };

        for (int i = 0; i < 200; i++)
        {
            float x = (float)(rng.NextDouble() * 400f - 200f);
            float y = (float)(rng.NextDouble() * 150f + 20f);
            float z = (float)(rng.NextDouble() * (TRACK_LENGTH + 200f) - 100f);
            float sz = (float)(rng.NextDouble() * 0.6f + 0.1f);

            Color col = starColors[i % starColors.Length];

            GameObject star = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            star.name = "Star_" + i;
            star.transform.SetParent(sf.transform, false);
            star.transform.position = new Vector3(x, y, z);
            star.transform.localScale = Vector3.one * sz;
            Object.DestroyImmediate(star.GetComponent<Collider>());

            Material sm = CreateUrpMaterial("Star_Mat_" + i, col, 0f, 1f);
            sm.EnableKeyword("_EMISSION");
            sm.SetColor("_EmissionColor", col * 3f);
            sm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            star.GetComponent<MeshRenderer>().sharedMaterial = sm;
        }
    }

    // ── 9. SPACE LIGHTING ─────────────────────────────────────────────────────
    static void ApplySpaceLighting()
    {
        var allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Light mainDirLight = null;
        foreach (var l in allLights)
        {
            if (l == null) continue;
            if (l.type == LightType.Directional)
            {
                if (mainDirLight == null) mainDirLight = l;
                else Object.DestroyImmediate(l.gameObject);
            }
        }

        if (mainDirLight == null)
        {
            var go = new GameObject("SpaceSunLight");
            mainDirLight = go.AddComponent<Light>();
        }

        mainDirLight.gameObject.name = "SpaceSunLight";
        mainDirLight.type = LightType.Directional;
        mainDirLight.color = new Color(1.0f, 0.92f, 0.80f, 1f);
        mainDirLight.intensity = 0.9f;
        mainDirLight.shadows = LightShadows.Soft;
        mainDirLight.shadowStrength = 0.85f;
        mainDirLight.transform.rotation = Quaternion.Euler(30f, -40f, 0f);

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.04f, 0.04f, 0.08f, 1f);
        RenderSettings.ambientIntensity = 0.1f;
        RenderSettings.sun = mainDirLight;
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0.6f;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

        // Use space/dark skybox
        Material spaceSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets MOOD WARE/_MW Skybox/MAT/Skybox 20.mat");
        if (spaceSky == null)
            spaceSky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Assets MOOD WARE/_MW Skybox/MAT/Skybox 17.mat");
        if (spaceSky != null)
            RenderSettings.skybox = spaceSky;

        // Cameras: far clip 5000 for space depth
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (cam == null) continue;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.farClipPlane = 5000f;
            cam.allowHDR = true;
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null) camData.renderPostProcessing = true;
        }

        DynamicGI.UpdateEnvironment();
    }

    // ── BONUS: Space Lighting Only ────────────────────────────────────────────
    [MenuItem("RacingGame/\U0001f30c Apply Space Lighting Only")]
    public static void ApplySpaceLightingMenu()
    {
        ApplySpaceLighting();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorUtility.DisplayDialog("Space Lighting Applied!",
            "Space ka dark atmosphere set ho gaya!\n\n" +
            "Dark ambient (near-black space)\n" +
            "Space skybox applied\n" +
            "Cameras: Far clip = 5000m\n\n" +
            "Ab space jaisa dikhega!", "AWESOME!");
    }

    // ── HELPER: Create URP Material ───────────────────────────────────────────
    static Material CreateUrpMaterial(string name, Color baseColor, float unused, float smoothness)
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) urpLit = Shader.Find("Standard");

        var mat = new Material(urpLit) { name = name };

        if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color"))      mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic", 0f);

        return mat;
    }
}
#endif
