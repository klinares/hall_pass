// Phase 11A (GFX): makes the graphics pass's assets. Re-runnable; it never touches a scene.
//   - Assets/World/Resources/WorldGfx/*.mat: the shared materials the runtime graphics code loads (GfxAssets): contact shadow,
//     lamp pool, bulb, lit windows, pond water, foliage sway template, day-cycle sky, three particle looks. Being in Resources is
//     what puts the WorldTour/* shaders in the web build.
//   - Ambient occlusion (SSAO) on the 3D renderer (Assets/World/Settings/Renderer3D.asset): half resolution, depth only, low
//     samples, gentle. GfxQuality turns it off in Fast.
// The scenes are dressed at runtime by WorldTour.World.Graphics.GfxRunner (by the object names the place builders use).
//
//   Unity.exe -batchmode -nographics -projectPath world_tour_unity -executeMethod GfxKit.CreateAll -quit
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public static class GfxKit
{
    public const string Dir = "Assets/World/Resources/WorldGfx";
    public const string RendererPath = "Assets/World/Settings/Renderer3D.asset";
    /// <summary>Set false to build without ambient occlusion (the measured cost decides; see DECISIONS.md 11A builder GFX).</summary>
    public const bool UseSsao = true;

    public static void CreateAll()
    {
        try
        {
            CreateMaterials();
            SetupSsao(UseSsao);
            AssetDatabase.SaveAssets();
            Debug.Log("GfxKit: done");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogError("GfxKit failed: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    public static void CreateMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/World/Resources")) AssetDatabase.CreateFolder("Assets/World", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/World/Resources", "WorldGfx");

        var blob = Mat("gfx_blob", "WorldTour/SoftDisc");
        blob.SetColor("_Color", new Color(0.55f, 0.5f, 0.68f, 0.6f));   // multiplied onto the ground: a soft lilac darkening
        blob.SetFloat("_Falloff", 1.5f);
        blob.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.DstColor);
        blob.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);

        var pool = Mat("gfx_lamp_pool", "WorldTour/SoftDisc");
        pool.SetColor("_Color", new Color(1f, 0.78f, 0.38f, 1f));
        pool.SetFloat("_Falloff", 1.8f);
        Blend(pool, true);

        Mat("gfx_bulb", "WorldTour/Glow").SetColor("_Color", new Color(4.5f, 3f, 1.3f));
        Mat("gfx_window_lit", "WorldTour/Glow").SetColor("_Color", new Color(1.7f, 1.25f, 0.6f));
        Mat("gfx_window_lit2", "WorldTour/Glow").SetColor("_Color", new Color(1.8f, 1.1f, 0.45f));

        var water = Mat("gfx_water", "WorldTour/PondWater");
        water.SetColor("_Deep", new Color(0.16f, 0.42f, 0.62f));
        water.SetColor("_Shallow", new Color(0.4f, 0.74f, 0.88f));

        Mat("gfx_sway", "WorldTour/FoliageSway");
        Mat("gfx_sky", "WorldTour/SkyCycle");

        var dot = Mat("gfx_particle_dot", "WorldTour/GfxParticle");
        dot.SetFloat("_Shape", 0f); dot.SetFloat("_Boost", 4.5f); Blend(dot, true);
        var leaf = Mat("gfx_particle_leaf", "WorldTour/GfxParticle");
        leaf.SetFloat("_Shape", 1f); leaf.SetFloat("_Boost", 1f); Blend(leaf, false);
        var chip = Mat("gfx_particle_chip", "WorldTour/GfxParticle");
        chip.SetFloat("_Shape", 2f); chip.SetFloat("_Boost", 1.1f); Blend(chip, false);
    }

    static Material Mat(string name, string shaderName)
    {
        var shader = Shader.Find(shaderName);
        if (shader == null) throw new System.Exception("missing shader " + shaderName);
        string path = Dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader) { name = name }; AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.enableInstancing = false;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Blend(Material m, bool additive)
    {
        m.SetFloat("_SrcBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", additive ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    }

    /// <summary>Adds (or updates, or with on = false removes) the SSAO feature on the 3D renderer.</summary>
    public static void SetupSsao(bool on)
    {
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
        if (data == null) throw new System.Exception("missing " + RendererPath);
        ScreenSpaceAmbientOcclusion ssao = null;
        foreach (var f in data.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion s) ssao = s;
        var dso = new SerializedObject(data);
        var features = dso.FindProperty("m_RendererFeatures");
        var map = dso.FindProperty("m_RendererFeatureMap");
        if (!on)
        {
            if (ssao == null) return;
            for (int i = features.arraySize - 1; i >= 0; i--)
                if (features.GetArrayElementAtIndex(i).objectReferenceValue == ssao) { features.DeleteArrayElementAtIndex(i); map.DeleteArrayElementAtIndex(i); }
            dso.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.RemoveObjectFromAsset(ssao);
            Object.DestroyImmediate(ssao, true);
            EditorUtility.SetDirty(data);
            return;
        }
        if (ssao == null)
        {
            ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ssao.name = "SSAO";
            AssetDatabase.AddObjectToAsset(ssao, data);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long id);
            features.arraySize++;
            features.GetArrayElementAtIndex(features.arraySize - 1).objectReferenceValue = ssao;
            map.arraySize++;
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }
        var so = new SerializedObject(ssao);
        void F(string n, float v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.floatValue = v; else Debug.LogWarning("GfxKit: no SSAO setting " + n); }
        void B(string n, bool v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.boolValue = v; else Debug.LogWarning("GfxKit: no SSAO setting " + n); }
        void E(string n, int v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.enumValueIndex = v; else Debug.LogWarning("GfxKit: no SSAO setting " + n); }
        B("Downsample", false);   // full resolution: half res with 4 samples left grain on faces at close range
        B("AfterOpaque", false);
        E("Source", 0);            // Depth: no extra normals pass
        E("NormalSamples", 1);     // Medium
        E("Samples", 1);           // Medium, 8 (High, Medium, Low)
        E("BlurQuality", 0);       // High (bilateral: keeps edges, no grain)
        F("Intensity", 0.35f);
        F("DirectLightingStrength", 0.1f);
        F("Radius", 0.15f);
        F("Falloff", 40f);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ssao);
        EditorUtility.SetDirty(data);
    }
}

