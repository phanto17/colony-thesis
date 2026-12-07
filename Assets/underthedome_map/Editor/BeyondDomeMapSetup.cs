// BEYOND THE DOME | Konfiguracja materialow mapy Marsa w Unity (URP)
// Wrzuc do Assets/Editor.  Menu: Tools > Beyond the Dome > Setup Map Materials
//
// Co robi:
//  1. Ustawia import tekstur red_sand / rock_face / snow_02 (normal mapy, anizotropia 8, 2048 px).
//  2. Tworzy w Assets/underthedome_map/Materials trzy materialy:
//       MARS_Terrain - shader "Beyond The Dome/Mars Triplanar" (piasek + skala na zboczach + maski)
//       MARS_Rock    - ten sam shader, sama skala (glazy, wychodnie, formacje, brzegi kraterow)
//       MARS_Ice     - URP/Lit ze snow_02 (biala piana / zamarznieta woda w kraterach)
//  3. Przypisuje je do wszystkich rendererow pod zaznaczonym obiektem (lub calej sceny,
//     gdy nic nie jest zaznaczone) wg nazwy materialu z Blendera:
//       "regolith" -> MARS_Terrain, "ROCK"/"sandstone" -> MARS_Rock, "foam" -> MARS_Ice.

using UnityEditor;
using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public static class BeyondDomeMapSetup
{
    const string Folder = "Assets/underthedome_map/Materials";
    const string TriplanarShader = "Beyond The Dome/Mars Triplanar";

    [MenuItem("Tools/Beyond the Dome/Setup Map Materials")]
    public static void Setup()
    {
        Shader tri = Shader.Find(TriplanarShader);
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (tri == null || lit == null)
        {
            EditorUtility.DisplayDialog("Beyond the Dome",
                "Brak shadera.\n- MarsTriplanar.shader musi byc w Assets\n- projekt musi uzywac URP", "OK");
            return;
        }

        Texture2D sandD = Tex("red_sand_diff", false), sandN = Tex("red_sand_nor_gl", true);
        Texture2D rockD = Tex("rock_face_diff", false), rockN = Tex("rock_face_nor_gl", true);
        Texture2D iceD = Tex("snow_02_diff", false), iceN = Tex("snow_02_nor_gl", true);
        Texture2D gravD = Tex("red_laterite_soil_stones_diff", false), gravN = Tex("red_laterite_soil_stones_nor_gl", true);
        var missing = new List<string>();
        if (!sandD) missing.Add("red_sand_diff_2k"); if (!sandN) missing.Add("red_sand_nor_gl_2k");
        if (!rockD) missing.Add("rock_face_diff_2k"); if (!rockN) missing.Add("rock_face_nor_gl_2k");
        if (!iceD) missing.Add("snow_02_diff_2k"); if (!iceN) missing.Add("snow_02_nor_gl_2k");
        if (!gravD) missing.Add("red_laterite_soil_stones_diff_2k"); if (!gravN) missing.Add("red_laterite_soil_stones_nor_gl_2k");

        EnsureFolder(Folder);

        Material terrain = Mat("MARS_Terrain", tri);
        SetLayers(terrain, sandD, sandN, gravD, gravN, rockD, rockN);
        terrain.SetFloat("_UseVertexMasks", 1f);
        terrain.SetFloat("_SlopeStart", 0.22f); terrain.SetFloat("_SlopeEnd", 0.55f);
        terrain.SetFloat("_SlopeNoise", 0.18f); terrain.SetFloat("_RockToSand", 0.35f);
        terrain.SetFloat("_CavityStrength", 0.2f);
        terrain.SetFloat("_SandContrast", 1.6f); terrain.SetFloat("_SandNormalStrength", 1.2f);
        terrain.SetFloat("_GravelAmount", 0.45f); terrain.SetFloat("_GravelPatchSize", 18f);
        terrain.SetFloat("_MacroStrength", 0.5f); terrain.SetFloat("_DetailAO", 0.5f);
        terrain.SetFloat("_RockTiling", 6f);

        // Skaly: kolor dociagniety do gruntu + piasek/zwir osadzony na plaskich wierzcholkach,
        // dzieki czemu kamienie "siedza" w terenie zamiast odcinac sie od niego.
        Material rock = Mat("MARS_Rock", tri);
        SetLayers(rock, sandD, sandN, gravD, gravN, rockD, rockN);
        rock.SetFloat("_UseVertexMasks", 0f);
        rock.SetFloat("_SlopeStart", 0.06f); rock.SetFloat("_SlopeEnd", 0.32f);
        rock.SetFloat("_SlopeNoise", 0.25f);
        rock.SetFloat("_RockToSand", 0.6f);
        rock.SetFloat("_RockTiling", 3f);
        rock.SetFloat("_GravelAmount", 0.35f);
        rock.SetFloat("_MacroStrength", 0.35f);
        rock.SetFloat("_DetailAO", 0.6f);

        Material ice = Mat("MARS_Ice", lit);
        ice.SetTexture("_BaseMap", iceD);
        ice.SetTexture("_BumpMap", iceN);
        ice.EnableKeyword("_NORMALMAP");
        ice.SetTextureScale("_BaseMap", new Vector2(4, 4));
        ice.SetFloat("_Smoothness", 0.2f);
        ice.SetColor("_BaseColor", new Color(0.80f, 0.83f, 0.86f, 1f));   // brudna biel z lekkim chlodnym odcieniem
        ice.SetFloat("_Cull", 2f);   // tylko przod (sciany wody sa juz skierowane w gore)

        foreach (var m in new[] { terrain, rock, ice }) EditorUtility.SetDirty(m);

        IEnumerable<Renderer> renderers = Selection.activeGameObject
            ? Selection.activeGameObject.GetComponentsInChildren<Renderer>(true)
            : Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);

        int nT = 0, nR = 0, nI = 0, skipped = 0;
        foreach (Renderer r in renderers)
        {
            Material[] slots = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                string n = slots[i] ? slots[i].name : "";
                if (slots[i] == terrain || slots[i] == rock || slots[i] == ice) continue;
                if (n.Contains("regolith")) { slots[i] = terrain; nT++; changed = true; }
                else if (n.Contains("foam") || n.Contains("ICE")) { slots[i] = ice; nI++; changed = true; }
                else if (n.Contains("ROCK") || n.Contains("sandstone") || n.Contains("basalt")) { slots[i] = rock; nR++; changed = true; }
                else skipped++;
            }
            if (changed) r.sharedMaterials = slots;
        }
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog("Beyond the Dome",
            "Teren: " + nT + "   Skaly: " + nR + "   Lod/piana: " + nI + "   Pominiete sloty: " + skipped +
            (missing.Count > 0 ? "\n\nBRAK TEKSTUR w Assets:\n" + string.Join("\n", missing) +
                                 "\n(skopiuj folder 'tekstury' z LICENCJAT MAPA do Assets)" : "\n\nWszystkie tekstury znalezione."),
            "OK");
    }

    static void SetLayers(Material m, Texture2D sD, Texture2D sN, Texture2D gD, Texture2D gN, Texture2D rD, Texture2D rN)
    {
        m.SetTexture("_SandAlbedo", sD); m.SetTexture("_SandNormal", sN);
        m.SetTexture("_GravelAlbedo", gD); m.SetTexture("_GravelNormal", gN);
        m.SetTexture("_RockAlbedo", rD); m.SetTexture("_RockNormal", rN);
    }

    static Material Mat(string name, Shader shader)
    {
        string path = Folder + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != shader) m.shader = shader;
        return m;
    }

    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/');
        string cur = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = cur + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
            cur = next;
        }
    }

    static Texture2D Tex(string nameStart, bool isNormal)
    {
        string path = AssetDatabase.FindAssets("t:Texture2D")
            .Select(g => AssetDatabase.GUIDToAssetPath(g))
            .FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p).ToLowerInvariant().StartsWith(nameStart));
        if (path == null) return null;
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti != null)
        {
            bool ch = false;
            if (isNormal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ch = true; }
            if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; ch = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; ch = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; ch = true; }
            if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; ch = true; }
            if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; ch = true; }
            if (ch) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
