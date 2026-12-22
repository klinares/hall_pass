using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 12.4 (HOMEROOM): one of the four rooms of Home12. The four rooms are the same 12 m square at the same place in the game (HomeGame switches one on at a time),
/// but they are BAKED side by side, 60 m apart on x (their lightmaps cannot share a place). On Awake a room slides to the origin, where the grid, her spawn and every
/// piece are. Baked lightmaps live on the renderers, so moving a static room costs nothing and the light stays on it.
/// </summary>
public sealed class Home12Space : MonoBehaviour
{
    public int index;

    /// <summary>ART-E item 20 switch: false = the room is exactly as built (nothing south of the street door but paving and a bare sky).</summary>
    public static bool SouthView = true;
    const float MirrorZ = -6f;   // the open south side of the room: her street door frame stands at z -6.15
    Transform _south;

    void Awake()
    {
        transform.position = Vector3.zero;
        if (SouthView) BuildSouthView();
    }

    /// <summary>
    /// ART-E item 20: looking out of the street door (the orbit view) shows a bare paved plane and a green strip. The yard to the north already has houses, trees and a hedge (the "View" meshes, merged per material).
    /// The same meshes and materials are placed again, mirrored across the front of the room, as the houses opposite: no new mesh, no new texture, no new material. The grass and the paving are not repeated.
    /// The neighbours' window renderers join Home12Light so their evening glow follows the others. Cost: the same draw calls as the north view (about a dozen), once per room that is switched on.
    /// </summary>
    void BuildSouthView()
    {
        if (_south != null) return;
        var windows = new List<Renderer>();
        var made = new List<GameObject>();
        _south = new GameObject("ViewSouth").transform;
        _south.SetParent(transform, false);
        _south.localPosition = new Vector3(0f, 0f, 2f * MirrorZ);
        _south.localScale = new Vector3(1f, 1f, -1f);   // z' = 2 * MirrorZ - z; the negative scale flips the faces, Unity turns the winding with it
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
        {
            Transform p = r.transform.parent;
            if (p == null || p == transform || p == _south || !p.name.StartsWith("View") || p.name == "ViewPorch") continue;
            Material m = r.sharedMaterial;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (m == null || mf == null || mf.sharedMesh == null || m.name.Contains("yard_grass")) continue;
            var g = new GameObject(r.name + "_S");
            g.layer = r.gameObject.layer;
            g.transform.SetParent(_south, false);
            g.transform.localPosition = transform.InverseTransformPoint(r.transform.position);
            g.transform.localRotation = Quaternion.Inverse(transform.rotation) * r.transform.rotation;
            g.transform.localScale = r.transform.localScale;
            g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var c = g.AddComponent<MeshRenderer>();
            c.sharedMaterial = m;
            c.shadowCastingMode = r.shadowCastingMode; c.receiveShadows = r.receiveShadows;
            c.lightProbeUsage = r.lightProbeUsage; c.reflectionProbeUsage = r.reflectionProbeUsage;
            c.enabled = r.enabled;
            if (p.name == "ViewWindows") windows.Add(c);
            made.Add(g);
        }
        if (made.Count == 0) { Destroy(_south.gameObject); _south = null; return; }
        if (windows.Count > 0)
        {
            Home12Light light = FindFirstObjectByType<Home12Light>(FindObjectsInactive.Include);
            if (light != null) light.AddWindows(windows.ToArray());
        }
    }
}
