using UnityEditor;
using UnityEngine;

/// <summary>
/// Stage 12X gremlins (GREMCODE): makes Assets/World/Season/Gremlins/Resources/Gremlin12.prefab, a prefab VARIANT of the art worker's
/// Assets/World/Season/Christmas/Gremlins/Gremlin12.prefab (no overrides). The runtime (Gremlin12Actor) loads it with Resources.Load("Gremlin12"), which is how the gremlin prefab
/// reaches the build without a scene holding it; the art worker's prefab and every change to it stay the source. Run again after the base prefab is rebuilt only if it was
/// deleted (a variant follows its base on its own). Batch: -executeMethod Gremlin12Setup.Make. Never touches a scene.
/// </summary>
public static class Gremlin12Setup
{
    const string Base = "Assets/World/Season/Christmas/Gremlins/Gremlin12.prefab";
    const string Dir = "Assets/World/Season/Gremlins/Resources";
    const string Out = Dir + "/Gremlin12.prefab";

    const string TopperBase = "Assets/World/Season/Christmas/Gremlins/Topper/furn_tree_topper.prefab";
    const string TopperDir = Dir + "/HomeSpecial";
    const string TopperOut = TopperDir + "/furn_tree_topper.prefab";

    [MenuItem("Tools/World/Gremlins/Make the Resources variant")]
    public static void Make()
    {
        var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Base);
        if (basePrefab == null) { Debug.LogError("WT_GREM_SETUP no base prefab at " + Base); return; }
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/World/Season/Gremlins", "Resources");
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        try { PrefabUtility.SaveAsPrefabAsset(inst, Out); }
        finally { Object.DestroyImmediate(inst); }
        // the reward tree topper: HomeStock.Special loads Resources "HomeSpecial/furn_tree_topper"
        var topBase = AssetDatabase.LoadAssetAtPath<GameObject>(TopperBase);
        if (topBase == null) Debug.LogError("WT_GREM_SETUP no topper prefab at " + TopperBase);
        else
        {
            if (!AssetDatabase.IsValidFolder(TopperDir)) AssetDatabase.CreateFolder(Dir, "HomeSpecial");
            var ti = (GameObject)PrefabUtility.InstantiatePrefab(topBase);
            try { PrefabUtility.SaveAsPrefabAsset(ti, TopperOut); }
            finally { Object.DestroyImmediate(ti); }
            Debug.Log("WT_GREM_SETUP topper=" + (AssetDatabase.LoadAssetAtPath<GameObject>(TopperOut) != null ? 1 : 0) + " path=" + TopperOut);
        }
        AssetDatabase.SaveAssets();
        var v = AssetDatabase.LoadAssetAtPath<GameObject>(Out);
        Debug.Log("WT_GREM_SETUP variant=" + (v != null ? 1 : 0) + " isVariant=" + (v != null && PrefabUtility.GetPrefabAssetType(v) == PrefabAssetType.Variant ? 1 : 0) + " path=" + Out);
    }
}
