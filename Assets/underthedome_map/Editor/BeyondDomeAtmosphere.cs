// BEYOND THE DOME | Atmosfera Marsa: slonce, niebo, mgla piaskowa, swiatlo wolumetryczne, postprocessing
// Wrzuc do Assets/.../Editor.  Menu: Tools > Beyond the Dome > Setup Mars Atmosphere
// Wymaga pakietu URP Volumetric Fog (com.cqf.urpvolumetricfog) w folderze Packages.
//
// v3: przyziemna mgla dopasowana do terenu (wlasny efekt pelnoekranowy + mapa wysokosci terenu),
//     niebo w kolorze mgly z widocznym sloncem, mgla wolumetryczna jako lekki pyl ze smugami slonca,
//     gesta mgla ograniczajaca widocznosc (~280 m, far clip 300 m), slabsze slonce.
// Co robi (w aktywnej scenie i aktywnym assecie URP):
//  1. Dodaje "Volumetric Fog" do renderera URP i zwieksza zasieg cieni (mapa ma 1,2 km).
//  2. Slonce: niskie, cieple, miekkie cienie.
//  3. Niebo: proceduralne, rdzawo-beżowe (Assets/underthedome_map/Settings/MARS_Sky.mat).
//  4. Statyczna mgla piaskowa: mgla odleglosciowa URP w kolorze pylu.
//  5. Global Volume "MARS_Atmosphere" z profilem: mgla wolumetryczna + tonemapping,
//     korekcja barw, bloom, winieta.  Wszystko mozna potem stroic w Inspectorze.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BeyondDomeAtmosphere
{
    const string Folder = "Assets/underthedome_map/Settings";
    const string ProfilePath = Folder + "/MARS_Atmosphere_Profile.asset";
    const string SkyPath = Folder + "/MARS_Sky.mat";
    const string GroundFogMatPath = Folder + "/MARS_GroundFog.mat";
    const string HeightMapPath = Folder + "/MARS_TerrainHeight.asset";
    const int HeightMapRes = 512;

    static readonly Color SunColor  = new Color(1.00f, 0.84f, 0.68f);
    static readonly Color DustColor = new Color(0.66f, 0.48f, 0.36f);   // kolor mgly = kolor tla (brak "nieba" za mgla)

    // --- zasieg widzenia (mgla gesta jak sciana)
    const float FogStart = 60f;        // od tej odleglosci mgla zaczyna gestniec
    const float FogEnd = 280f;         // tu jest juz pelna (nic nie widac)
    const float FarClip = 2000f;       // cala mapa (1,2 km) zawsze w zasiegu kamery - nic nie "wyrasta" w oczach
    // --- przyziemna warstwa bardzo gestej mgly (liczona od wysokosci NAD GRUNTEM)
    const float GroundFogThickness = 0.8f;     // co tyle metrow nad gruntem gestosc spada ~2,7x
    const float GroundFogDensity = 0.18f;

    [MenuItem("Tools/Beyond the Dome/Setup Mars Atmosphere")]
    public static void Setup()
    {
        var log = new System.Text.StringBuilder();
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/underthedome_map", "Settings");

        // ---------------------------------------------------------- 1. URP: renderer feature + cienie
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) { EditorUtility.DisplayDialog("Beyond the Dome", "Aktywny pipeline to nie URP.", "OK"); return; }
        Undo.RecordObject(urp, "Mars atmosphere");
        urp.shadowDistance = 250f;
        urp.shadowCascadeCount = 4;
        EditorUtility.SetDirty(urp);
        log.AppendLine("URP asset: " + urp.name + " (cienie do 250 m, 4 kaskady)");

        var urpSO = new SerializedObject(urp);
        var rd = urpSO.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue as ScriptableRendererData;
        if (rd == null) { EditorUtility.DisplayDialog("Beyond the Dome", "Nie znaleziono renderera URP.", "OK"); return; }
        bool has = false;
        foreach (var f in rd.rendererFeatures) if (f is VolumetricFogRendererFeature) { has = true; f.SetActive(true); }
        if (!has)
        {
            var feature = ScriptableObject.CreateInstance<VolumetricFogRendererFeature>();
            feature.name = "VolumetricFog";
            AddFeature(rd, feature);
            log.AppendLine("Renderer " + rd.name + ": dodano Volumetric Fog");
        }
        else log.AppendLine("Renderer " + rd.name + ": Volumetric Fog juz byl");

        // ---------------------------------------------------------- 2. slonce
        Light sun = RenderSettings.sun;
        if (sun == null)
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            var go = new GameObject("Sun");
            Undo.RegisterCreatedObjectUndo(go, "Mars atmosphere");
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        Undo.RecordObject(sun, "Mars atmosphere");
        Undo.RecordObject(sun.transform, "Mars atmosphere");
        sun.transform.rotation = Quaternion.Euler(28f, 140f, 0f);   // niskie slonce = dlugie cienie i smugi w pyle
        sun.color = SunColor;
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.9f;
        RenderSettings.sun = sun;
        log.AppendLine("Slonce: " + sun.name);

        // ---------------------------------------------------------- 3. niebo + swiatlo otoczenia
        Shader skyShader = Shader.Find("Beyond The Dome/Mars Dusty Sky");
        if (skyShader == null) { EditorUtility.DisplayDialog("Beyond the Dome", "Brak shadera MarsDustySky.shader w Assets.", "OK"); return; }
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
        if (sky == null) { sky = new Material(skyShader); AssetDatabase.CreateAsset(sky, SkyPath); }
        sky.shader = skyShader;
        sky.SetColor("_HorizonColor", DustColor);
        sky.SetColor("_ZenithColor", DustColor * 0.78f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.60f, 0.48f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.45f, 0.35f);
        RenderSettings.ambientGroundColor = new Color(0.30f, 0.20f, 0.15f);

        // ---------------------------------------------------------- 4. gesta mgla piaskowa = ograniczenie widocznosci
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = DustColor;
        RenderSettings.fogStartDistance = FogStart;
        RenderSettings.fogEndDistance = FogEnd;

        // mapa wysokosci terenu dla przyziemnej mgly
        Vector4 rect;
        Texture2D heightMap = BakeHeightMap(out rect);
        if (heightMap == null) { EditorUtility.DisplayDialog("Beyond the Dome", "Brak kafli TERRAIN_r* w scenie - mapa musi byc w scenie.", "OK"); return; }
        log.AppendLine("Mapa wysokosci terenu: " + HeightMapRes + "x" + HeightMapRes + " -> " + HeightMapPath);

        // material przyziemnej mgly
        Shader gfShader = Shader.Find("Hidden/BeyondTheDome/MarsGroundFog");
        if (gfShader == null) { EditorUtility.DisplayDialog("Beyond the Dome", "Brak shadera MarsGroundFog.shader w Assets.", "OK"); return; }
        Material gf = AssetDatabase.LoadAssetAtPath<Material>(GroundFogMatPath);
        if (gf == null) { gf = new Material(gfShader); AssetDatabase.CreateAsset(gf, GroundFogMatPath); }
        gf.shader = gfShader;
        gf.SetTexture("_FogHeightMap", heightMap);
        gf.SetVector("_FogHeightRect", rect);
        gf.SetColor("_FogColor", DustColor * 1.08f);
        gf.SetFloat("_FogDensity", GroundFogDensity);
        gf.SetFloat("_FogThickness", GroundFogThickness);
        gf.SetFloat("_FogMaxDistance", FogEnd);
        EditorUtility.SetDirty(gf);

        // renderer feature: Full Screen Pass z materialem mgly, przed postprocessingiem
        FullScreenPassRendererFeature gfFeature = null;
        foreach (var f in rd.rendererFeatures)
            if (f is FullScreenPassRendererFeature fs && f.name == "MarsGroundFog") gfFeature = fs;
        if (gfFeature == null)
        {
            gfFeature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            gfFeature.name = "MarsGroundFog";
            AddFeature(rd, gfFeature);
            log.AppendLine("Renderer " + rd.name + ": dodano MarsGroundFog (Full Screen Pass)");
        }
        gfFeature.passMaterial = gf;
        gfFeature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        gfFeature.fetchColorBuffer = true;
        gfFeature.requirements = ScriptableRenderPassInput.Depth;
        gfFeature.SetActive(true);
        EditorUtility.SetDirty(gfFeature);
        EditorUtility.SetDirty(rd);

        // ---------------------------------------------------------- 5. Volume: mgla wolumetryczna + postprocessing
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath) != null) AssetDatabase.DeleteAsset(ProfilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, ProfilePath);

        var fog = Add<VolumetricFogVolumeComponent>(profile);
        fog.enabled.Override(true);
        // lekki pyl w powietrzu: smugi swiatla slonecznego (przyziemna mgla to osobny efekt)
        fog.distance.Override(FogEnd);
        fog.baseHeight.Override(0f);
        fog.maximumHeight.Override(120f);
        fog.density.Override(0.05f);
        fog.attenuationDistance.Override(200f);
        fog.enableMainLightContribution.Override(true);
        fog.anisotropy.Override(0.7f);
        fog.scattering.Override(0.25f);
        fog.tint.Override(new Color(1.0f, 0.78f, 0.58f));
        fog.enableAdditionalLightsContribution.Override(false);
        fog.maxSteps.Override(32);                    // oszczednie pod slabszy PC
        fog.blurIterations.Override(2);

        var tone = Add<Tonemapping>(profile);
        tone.mode.Override(TonemappingMode.ACES);

        var col = Add<ColorAdjustments>(profile);
        col.postExposure.Override(-0.1f);
        col.contrast.Override(12f);
        col.saturation.Override(-6f);
        col.colorFilter.Override(new Color(1.0f, 0.95f, 0.88f));

        var wb = Add<WhiteBalance>(profile);
        wb.temperature.Override(10f);

        var bloom = Add<Bloom>(profile);
        bloom.threshold.Override(1.3f);
        bloom.intensity.Override(0.15f);
        bloom.tint.Override(new Color(1.0f, 0.85f, 0.7f));

        var vig = Add<Vignette>(profile);
        vig.intensity.Override(0.22f);
        vig.smoothness.Override(0.5f);

        EditorUtility.SetDirty(profile);

        GameObject volGO = GameObject.Find("MARS_Atmosphere");
        if (volGO == null)
        {
            volGO = new GameObject("MARS_Atmosphere");
            Undo.RegisterCreatedObjectUndo(volGO, "Mars atmosphere");
        }
        var vol = volGO.GetComponent<Volume>();
        if (vol == null) vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10f;
        vol.sharedProfile = profile;

        // ---------------------------------------------------------- 6. kamera: postprocessing wlaczony
        int cams = 0;
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) continue;
            Undo.RecordObject(data, "Mars atmosphere");
            data.renderPostProcessing = true;
            EditorUtility.SetDirty(data);
            Undo.RecordObject(cam, "Mars atmosphere");
            cam.farClipPlane = FarClip;
            cam.clearFlags = CameraClearFlags.Skybox;       // niebo MARS_Sky: horyzont w kolorze mgly + slonce
            EditorUtility.SetDirty(cam);
            cams++;
        }

        // Cinemachine nadpisuje far clip kamery - ustawiamy go tez w kamerach wirtualnych
        int vcams = 0;
        foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (mb == null || !mb.GetType().Name.StartsWith("Cinemachine")) continue;
            var so = new SerializedObject(mb);
            var fp = so.FindProperty("Lens.FarClipPlane") ?? so.FindProperty("m_Lens.FarClipPlane");
            if (fp == null) continue;
            fp.floatValue = FarClip;
            so.ApplyModifiedProperties();
            vcams++;
        }

        DynamicGI.UpdateEnvironment();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        log.AppendLine("Niebo: " + SkyPath);
        log.AppendLine("Mgla: liniowa " + FogStart + "-" + FogEnd + " m, far clip " + FarClip + " m (kamery Cinemachine: " + vcams + ")");
        log.AppendLine("Przyziemna mgla (wg terenu): gestosc " + GroundFogDensity + ", grubosc " + GroundFogThickness + " m");
        log.AppendLine("Volume: MARS_Atmosphere -> " + ProfilePath);
        log.AppendLine("Kamery z postprocessingiem: " + cams);
        log.AppendLine("\nZapisz scene (Ctrl+S), jesli efekt Ci odpowiada.");
        EditorUtility.DisplayDialog("Beyond the Dome - atmosfera", log.ToString(), "OK");
    }

    static void AddFeature(ScriptableRendererData rd, ScriptableRendererFeature feature)
    {
        AssetDatabase.AddObjectToAsset(feature, rd);
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
        var so = new SerializedObject(rd);
        var list = so.FindProperty("m_RendererFeatures");
        var map = so.FindProperty("m_RendererFeatureMap");
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
        map.arraySize++;
        map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(rd);
    }

    // Rasteryzuje trojkaty kafli TERRAIN_r* z gory do tekstury wysokosci (RFloat).
    // rect = (minX, minZ, 1/sizeX, 1/sizeZ) w metrach swiata.
    static Texture2D BakeHeightMap(out Vector4 rect)
    {
        rect = Vector4.zero;
        var filters = new System.Collections.Generic.List<MeshFilter>();
        Bounds b = new Bounds(); bool init = false;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.name.StartsWith("TERRAIN_r") || mf.sharedMesh == null) continue;
            filters.Add(mf);
            var r = mf.GetComponent<Renderer>();
            if (r == null) continue;
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        if (!init) return null;

        int N = HeightMapRes;
        float minX = b.min.x, minZ = b.min.z, sx = b.size.x, sz = b.size.z;
        float cellX = sx / (N - 1), cellZ = sz / (N - 1);
        var h = new float[N * N];
        for (int i = 0; i < h.Length; i++) h[i] = float.NegativeInfinity;

        foreach (var mf in filters)
        {
            var mesh = mf.sharedMesh;
            var m = mf.transform.localToWorldMatrix;
            var v = mesh.vertices;
            var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) w[i] = m.MultiplyPoint3x4(v[i]);
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                Vector3 a = w[tris[t]], c1 = w[tris[t + 1]], c2 = w[tris[t + 2]];
                int x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(c1.x, c2.x)) - minX) / cellX));
                int x1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.x, Mathf.Max(c1.x, c2.x)) - minX) / cellX));
                int z0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(c1.z, c2.z)) - minZ) / cellZ));
                int z1 = Mathf.Min(N - 1, Mathf.CeilToInt((Mathf.Max(a.z, Mathf.Max(c1.z, c2.z)) - minZ) / cellZ));
                float den = (c1.z - c2.z) * (a.x - c2.x) + (c2.x - c1.x) * (a.z - c2.z);
                if (Mathf.Abs(den) < 1e-8f) continue;
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = minX + x * cellX, pz = minZ + z * cellZ;
                        float l1 = ((c1.z - c2.z) * (px - c2.x) + (c2.x - c1.x) * (pz - c2.z)) / den;
                        float l2 = ((c2.z - a.z) * (px - c2.x) + (a.x - c2.x) * (pz - c2.z)) / den;
                        float l3 = 1f - l1 - l2;
                        if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
                        float y = l1 * a.y + l2 * c1.y + l3 * c2.y;
                        int idx = z * N + x;
                        if (y > h[idx]) h[idx] = y;
                    }
            }
        }
        // dziury (krawedzie) uzupelnij najblizszym sasiadem
        for (int pass = 0; pass < 4; pass++)
            for (int z = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int idx = z * N + x;
                    if (!float.IsNegativeInfinity(h[idx])) continue;
                    float best = float.NegativeInfinity;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, zz = z + dz;
                            if (xx < 0 || zz < 0 || xx >= N || zz >= N) continue;
                            best = Mathf.Max(best, h[zz * N + xx]);
                        }
                    h[idx] = best;
                }
        for (int i = 0; i < h.Length; i++) if (float.IsNegativeInfinity(h[i])) h[i] = b.min.y;

        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(HeightMapPath);
        if (tex == null || tex.width != N || tex.format != TextureFormat.RFloat)
        {
            if (tex != null) AssetDatabase.DeleteAsset(HeightMapPath);
            tex = new Texture2D(N, N, TextureFormat.RFloat, false, true);
            AssetDatabase.CreateAsset(tex, HeightMapPath);
        }
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixelData(h, 0);
        tex.Apply(false, false);
        EditorUtility.SetDirty(tex);

        // uv = (xz - min) / size, przy czym srodek pierwszego/ostatniego texela to min/max
        rect = new Vector4(minX - 0.5f * cellX, minZ - 0.5f * cellZ, 1f / (sx + cellX), 1f / (sz + cellZ));
        return tex;
    }

    static T Add<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T c = profile.Add<T>(false);
        c.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(c, profile);
        return c;
    }
}
