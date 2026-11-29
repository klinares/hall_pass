using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Phase 11A: readable shop signs. <see cref="Text"/> makes a TextMeshPro 3D sign in the bold Courier Prime SDF already in the project, at a FIXED font size measured
/// in the Editor to fit its box (the 10B signs used TMP auto-size, which did not hold in the build: "BOUTIQUE" ran across the whole back wall and off the street sign).
/// Used by every shop builder (and free for the hub's door signs).
/// </summary>
public static class ShopSign
{
    public const string FontPath = "Assets/Fonts/CourierPrime/CourierPrime-Bold SDF.asset";

    /// <summary>A sign text named "Text_" + text under <paramref name="parent"/> (unscaled), centred on <paramref name="localPos"/>, facing -z (the camera side), fitting <paramref name="size"/> metres.</summary>
    public static GameObject Text(Transform parent, string text, Vector3 localPos, Vector2 size, Color ink, float yaw = 0f)
    {
        var go = new GameObject("Text_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        var t = go.AddComponent<TextMeshPro>();
        t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        t.text = text;
        t.color = ink;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.rectTransform.sizeDelta = size;
        t.enableAutoSizing = false;
        t.fontStyle = FontStyles.Bold;
        t.characterSpacing = 2f;
        t.raycastTarget = false;
        // first guess (an em is about fontSize / 10 m; Courier is 0.6 em a letter), then measure and shrink until it fits both ways
        float em = Mathf.Min(size.x / Mathf.Max(1, text.Length) / 0.64f, size.y * 1.25f);
        t.fontSize = em * 10f;
        for (int i = 0; i < 6; i++)
        {
            t.ForceMeshUpdate();
            float w = t.preferredWidth, h = t.preferredHeight;
            if (w <= size.x * 1.001f && h <= size.y * 1.35f) break;
            float k = Mathf.Min(w > 0f ? size.x / w : 1f, h > 0f ? size.y * 1.35f / h : 1f);
            t.fontSize *= Mathf.Clamp(k, 0.5f, 0.99f);
        }
        Debug.Log("ShopSign " + text + " fontSize=" + t.fontSize.ToString("0.00") + " width=" + t.preferredWidth.ToString("0.00") + " of " + size.x.ToString("0.00"));
        var mr = go.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }
}

/// <summary>
/// 10B: the boutique's signs became TextMeshPro text (they were 5 x 7 pixel-letter meshes). 11A: <see cref="Apply"/> remakes the street sign on the coffee street with
/// <see cref="ShopSign.Text"/> without rebuilding the street (Unity -batchmode -executeMethod BoutiqueSignFix.Apply); the boutique's own scene is rebuilt by
/// InteriorBoutiqueBuilder.CreateScene. Safe to run again.
/// </summary>
public static class BoutiqueSignFix
{
    const string Coffee = "Assets/World/Scenes/Place_Coffee.unity";

    /// <summary>Kept for older callers: the same as <see cref="ShopSign.Text"/>.</summary>
    public static GameObject SignText(Transform parent, string text, Vector3 localPos, Vector2 size, Color ink) { return ShopSign.Text(parent, text, localPos, size, ink); }

    public static void Apply()
    {
        int code = 0;
        try
        {
            SwapCoffee();
            AssetDatabase.SaveAssets();
            Debug.Log("BoutiqueSignFix: done");
        }
        catch (System.Exception e) { Debug.LogError("BoutiqueSignFix: " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    /// <summary>The coffee street's boutique sign text, remade at a size that fits its panel (no exit, for a batch of builders).</summary>
    internal static void SwapCoffee() { Swap(Coffee, "BoutiqueSign", new Vector3(0f, 0.1f, 0f), new Vector2(3.1f, 0.9f)); }

    /// <summary>11A: the coffee street's HOME sign too (its pixel letters sat under the scaled panel and ran off it, "?OME"): the same fitted TMP text. Safe to run again.</summary>
    internal static void SwapCoffeeHome() { Swap(Coffee, "HomeSign", new Vector3(0f, 0.1f, 0f), new Vector2(3.1f, 0.9f), "HOME"); }

    /// <summary>Both coffee street signs (Unity -batchmode -executeMethod BoutiqueSignFix.Signs11A).</summary>
    public static void Signs11A()
    {
        int code = 0;
        try { SwapCoffee(); SwapCoffeeHome(); AssetDatabase.SaveAssets(); Debug.Log("BoutiqueSignFix.Signs11A: done"); }
        catch (System.Exception e) { Debug.LogError("BoutiqueSignFix: " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void Swap(string scenePath, string panelName, Vector3 offset, Vector2 size, string word = "BOUTIQUE")
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        GameObject panel = null;
        foreach (var g in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (g.name == panelName) panel = g;
        if (panel == null) throw new System.Exception("no " + panelName + " in " + scenePath);
        // an earlier text is a child of the panel or a sibling of it, named the same
        string tn = "Text_" + word;
        for (int i = panel.transform.childCount - 1; i >= 0; i--) if (panel.transform.GetChild(i).name == tn) Object.DestroyImmediate(panel.transform.GetChild(i).gameObject);
        for (int i = panel.transform.parent.childCount - 1; i >= 0; i--) if (panel.transform.parent.GetChild(i).name == tn) Object.DestroyImmediate(panel.transform.parent.GetChild(i).gameObject);
        Transform p = panel.transform;
        Vector3 pos = p.localPosition + new Vector3(offset.x, offset.y, -p.localScale.z * 0.5f - 0.03f);
        ShopSign.Text(p.parent, word, pos, size, new Color32(0x2b, 0x23, 0x50, 255));
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
