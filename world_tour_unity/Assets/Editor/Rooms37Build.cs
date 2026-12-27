// ROOMS37: what the room builders (Interior12, Rest20Dress, Dog16Dress, Bake22Dress, Home12) share: the near wall with its door, windows, trim and pictures,
// the ceiling beams, the leafy plants, the sign lettering and the dog club's far view. Scene content only; no words are added.
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.World;
using RMB = Slice12Kit.RMB;

public static class Rooms37Build
{
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static void Box(RMB r, Vector3 c, Vector3 s) { r.Box(c, s, 0f, 0, 0, null); }
    static void Ball(RMB r, Vector3 c, Vector3 size, int seg = 10)
    {
        var p = new Vector2[5];
        for (int i = 0; i < 5; i++) { float a = -Mathf.PI / 2f + Mathf.PI * i / 4f; p[i] = new Vector2(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f); }
        p[0].x = 0f; p[4].x = 0f;
        r.Lathe(Matrix4x4.TRS(c, Quaternion.identity, size), p, seg);
    }

    // ================================================================ plants

    /// <summary>The leaves and stems of one plant into the builder's own two leaf batches (and its wood batch for the stems): no new material.</summary>
    public static void Leaves(RMB leaves, RMB light, RMB wood, Vector3 soil, float size, int seed, bool tall)
    {
        var stems = new List<Plant37.Stem>();
        foreach (var l in Plant37.Layout(soil, size, seed, tall, stems)) (l.Light ? light : leaves).Sheet(l.Grid, 0.004f * size, 0, 1f, 1f);
        foreach (var s in stems)
            wood.Box((s.A + s.B) * 0.5f, V(0.022f * size, Vector3.Distance(s.A, s.B), 0.022f * size), 0f, 0, 0, Quaternion.FromToRotation(Vector3.up, s.B - s.A));
    }

    // ================================================================ the near wall and the ceiling

    public sealed class Spec
    {
        public Transform Parent; public string Prefix, MeshDir;
        public float FaceZ, XMin, XMax, Height;
        public float DoorWidth = 1.9f, DoorHeight = 2.7f;
        public bool DoorLeaf = true;                                   // false: the room already has its own open door there
        public float[] WindowX = new float[0]; public float WindowWidth = 3.2f, Sill = 1.0f, Head = 3.1f;
        public bool Ceiling = true, CeilingSlab; public float FarZ = 6.5f;
        public Material Slab;   // BUILD37: the ceiling slab's own light material (null = Trim)
        public Material Wall, Wain, Trim, Door, Glass, Brass, Beam, Art, Art2, Pot, LeafA, LeafB, Wood;
    }

    sealed class Batches
    {
        readonly Dictionary<Material, RMB> _d = new Dictionary<Material, RMB>();
        public RMB R(Material m) { RMB r; if (!_d.TryGetValue(m, out r)) _d[m] = r = new RMB(); return r; }
        public List<MeshRenderer> Make(Transform parent, string dir, string prefix)
        {
            var made = new List<MeshRenderer>();
            foreach (var kv in _d)
            {
                if (kv.Value.VertexCount == 0) continue;
                string name = prefix + "_" + kv.Key.name;
                var mesh = kv.Value.SaveTo(dir, name, false);
                var g = Slice12Kit.Object3D(name, parent, mesh, new[] { kv.Key }, false, false);
                GameObjectUtility.SetStaticEditorFlags(g, 0);           // not part of the bake: nothing else in the room changes its light
                var r = g.GetComponent<MeshRenderer>();
                r.receiveShadows = false; r.enabled = false;            // NearWall37 turns it on while the lens is inside
                made.Add(r);
            }
            return made;
        }
    }

    /// <summary>Builds "NearWall37" under s.Parent; returns the renderers that wear s.Wall (the home paints them).</summary>
    public static List<Renderer> NearWall(Spec s)
    {
        var painted = new List<Renderer>();
        if (!Rooms37.NearWalls) return painted;
        var root = new GameObject("NearWall37").transform;
        root.SetParent(s.Parent, false);
        var comp = root.gameObject.AddComponent<NearWall37>();
        comp.faceZ = s.FaceZ; comp.top = s.Height + 0.4f;
        var b = new Batches();
        float z = s.FaceZ;                                             // the inner face; "in" is +z
        const float T = 0.12f;
        var holes = new List<Rect> { new Rect(-s.DoorWidth * 0.5f, 0f, s.DoorWidth, s.DoorHeight) };
        foreach (float wx in s.WindowX) holes.Add(new Rect(wx - s.WindowWidth * 0.5f, s.Sill, s.WindowWidth, s.Head - s.Sill));
        foreach (var p in Rooms37.WallPieces(s.XMin, s.XMax, s.Height, holes))
            Box(b.R(s.Wall), V(p.center.x, p.center.y, z - T * 0.5f), V(p.width, p.height, T));

        // wainscot, chair rail, skirting and cornice, each broken at the door
        float half = s.DoorWidth * 0.5f;
        foreach (var run in new[] { new Vector2(s.XMin, -half), new Vector2(half, s.XMax) })
        {
            float w = run.y - run.x, cx = (run.x + run.y) * 0.5f, wh = Mathf.Min(1.1f, s.Sill - 0.1f);
            if (s.Wain != null)
            {
                Box(b.R(s.Wain), V(cx, wh * 0.5f, z + 0.02f), V(w, wh, 0.04f));
                for (float x = run.x + 0.6f; x < run.y - 0.45f; x += 1.2f) Box(b.R(s.Wain), V(x, wh * 0.52f, z + 0.05f), V(0.9f, wh * 0.56f, 0.03f));
                Box(b.R(s.Trim), V(cx, wh + 0.02f, z + 0.05f), V(w, 0.06f, 0.08f));
            }
            Box(b.R(s.Trim), V(cx, 0.07f, z + 0.04f), V(w, 0.14f, 0.06f));
        }
        Box(b.R(s.Trim), V((s.XMin + s.XMax) * 0.5f, s.Height - 0.1f, z + 0.1f), V(s.XMax - s.XMin, 0.2f, 0.2f));
        foreach (float x in new[] { s.XMin + 0.18f, s.XMax - 0.18f }) Box(b.R(s.Trim), V(x, s.Height * 0.5f, z + 0.06f), V(0.36f, s.Height, 0.12f));

        // the door where the exit mat is: frame, panelled leaf, knob
        foreach (float side in new[] { -1f, 1f }) Box(b.R(s.Trim), V(side * (half + 0.08f), s.DoorHeight * 0.5f, z + 0.02f), V(0.16f, s.DoorHeight, 0.2f));
        Box(b.R(s.Trim), V(0, s.DoorHeight + 0.09f, z + 0.02f), V(s.DoorWidth + 0.5f, 0.18f, 0.22f));
        if (s.DoorLeaf)
        {
            Box(b.R(s.Door), V(0, s.DoorHeight * 0.5f, z - 0.05f), V(s.DoorWidth, s.DoorHeight, 0.06f));
            foreach (float side in new[] { -1f, 1f })
            {
                Box(b.R(s.Door), V(side * s.DoorWidth * 0.23f, 0.62f, z), V(s.DoorWidth * 0.34f, 0.8f, 0.04f));
                Box(b.R(s.Glass), V(side * s.DoorWidth * 0.23f, s.DoorHeight - 0.78f, z - 0.005f), V(s.DoorWidth * 0.34f, 1.0f, 0.02f));
                Box(b.R(s.Trim), V(side * s.DoorWidth * 0.23f, s.DoorHeight - 0.78f, z + 0.012f), V(s.DoorWidth * 0.34f, 0.04f, 0.02f));
            }
            Ball(b.R(s.Brass), V(s.DoorWidth * 0.36f, 1.2f, z + 0.07f), V(0.1f, 0.1f, 0.1f), 8);
        }

        // windows: the bright day outside, frame, bars, sill
        foreach (float wx in s.WindowX)
        {
            float ww = s.WindowWidth, hh = s.Head - s.Sill, my = (s.Sill + s.Head) * 0.5f;
            Box(b.R(s.Glass), V(wx, my, z - T - 0.02f), V(ww, hh, 0.02f));
            Box(b.R(s.Trim), V(wx, s.Sill - 0.03f, z + 0.06f), V(ww + 0.3f, 0.08f, 0.24f));
            Box(b.R(s.Trim), V(wx, s.Head + 0.05f, z + 0.02f), V(ww + 0.24f, 0.1f, 0.14f));
            foreach (float side in new[] { -1f, 1f }) Box(b.R(s.Trim), V(wx + side * (ww * 0.5f + 0.05f), my, z + 0.02f), V(0.1f, hh, 0.12f));
            foreach (float f in new[] { -1f / 6f, 1f / 6f }) Box(b.R(s.Trim), V(wx + f * ww, my, z - 0.06f), V(0.05f, hh, 0.05f));
            Box(b.R(s.Trim), V(wx, s.Sill + hh * 0.66f, z - 0.06f), V(ww, 0.05f, 0.05f));
        }

        // dressing: a picture each side of the door with a lamp over it, and a plant by each jamb
        float gap = half + 0.16f, edge = s.XMax - 0.36f;
        foreach (float wx in s.WindowX) if (wx > 0f) edge = Mathf.Min(edge, wx - s.WindowWidth * 0.5f - 0.15f);
        float room = edge - gap;
        foreach (float side in new[] { -1f, 1f })
        {
            if (room > 0.45f)
            {
                float px = side * (gap + room * 0.5f), pw = Mathf.Min(0.8f, room - 0.08f), py = s.Sill + 0.85f;
                Box(b.R(s.Wood), V(px, py, z + 0.03f), V(pw, pw * 1.2f, 0.05f));
                Box(b.R(s.Art), V(px, py, z + 0.065f), V(pw - 0.12f, pw * 1.2f - 0.12f, 0.02f));
                Box(b.R(s.Art2), V(px, py - pw * 0.16f, z + 0.085f), V(pw * 0.5f, pw * 0.45f, 0.02f));
                Ball(b.R(s.Art2), V(px + pw * 0.12f, py + pw * 0.26f, z + 0.085f), V(pw * 0.24f, pw * 0.24f, 0.03f));
                Box(b.R(s.Brass), V(px, py + pw * 0.6f + 0.18f, z + 0.1f), V(pw * 0.7f, 0.06f, 0.14f));
                Vector3 at = V(side * (gap + 0.3f), 0f, z + 0.34f);
                var pot = b.R(s.Pot);
                pot.Lathe(Matrix4x4.Translate(at), new[] { new Vector2(0, 0), new Vector2(0.16f, 0), new Vector2(0.21f, 0.36f), new Vector2(0.23f, 0.4f), new Vector2(0, 0.37f) }, 12);
                Leaves(b.R(s.LeafA), b.R(s.LeafB), b.R(s.Wood), at + V(0, 0.37f, 0), 0.9f, side < 0 ? 2 : 3, false);
            }
        }
        var wallRs = b.Make(root, s.MeshDir, s.Prefix);
        foreach (var r in wallRs) if (r.sharedMaterial == s.Wall) painted.Add(r);

        // the ceiling in its own meshes, so it is culled by itself: beams across the room (and a slab where the room had no ceiling)
        if (s.Ceiling)
        {
            var c = new Batches();
            float cx = (s.XMin + s.XMax) * 0.5f, w = s.XMax - s.XMin;
            for (float bz = z + 1.6f; bz < s.FarZ - 0.8f; bz += 2.6f) Box(c.R(s.Beam), V(cx, s.Height - 0.08f, bz), V(w, 0.16f, 0.22f));
            foreach (float x in new[] { s.XMin + w * 0.33f, s.XMin + w * 0.67f }) Box(c.R(s.Beam), V(x, s.Height - 0.05f, (z + s.FarZ) * 0.5f), V(0.14f, 0.1f, s.FarZ - z));
            if (s.CeilingSlab) Box(c.R(s.Slab != null ? s.Slab : s.Trim), V(cx, s.Height + 0.05f, (z + s.FarZ) * 0.5f), V(w + 0.4f, 0.1f, s.FarZ - z));
            var cg = new GameObject("Ceiling37").transform; cg.SetParent(root, false);
            c.Make(cg, s.MeshDir, s.Prefix + "_ceil");
        }
        return painted;
    }

    /// <summary>The garden's fourth side: a picket fence with a closed gate, in "NearWall37" as the walls are.</summary>
    public static void NearFence(Transform parent, string dir, string prefix, float faceZ, float xMin, float xMax, Material wood, Material paint)
    {
        if (!Rooms37.NearWalls) return;
        var root = new GameObject("NearWall37").transform; root.SetParent(parent, false);
        var comp = root.gameObject.AddComponent<NearWall37>(); comp.faceZ = faceZ; comp.top = 8f;
        var b = new Batches();
        float z = faceZ - 0.05f;
        foreach (var run in new[] { new Vector2(xMin, -1.0f), new Vector2(1.0f, xMax) })
        {
            foreach (float y in new[] { 0.35f, 0.85f }) Box(b.R(paint), V((run.x + run.y) * 0.5f, y, z), V(run.y - run.x, 0.09f, 0.05f));
            for (float x = run.x + 0.12f; x < run.y; x += 0.34f) Box(b.R(wood), V(x, 0.55f, z + 0.03f), V(0.14f, 1.1f, 0.04f));
        }
        foreach (float x in new[] { -1.05f, 1.05f }) { Box(b.R(paint), V(x, 0.7f, z), V(0.16f, 1.4f, 0.16f)); Ball(b.R(paint), V(x, 1.45f, z), V(0.22f, 0.22f, 0.22f), 8); }
        for (float x = -0.82f; x < 0.9f; x += 0.27f) Box(b.R(wood), V(x, 0.55f, z), V(0.18f, 0.95f, 0.04f));
        foreach (float y in new[] { 0.3f, 0.8f }) Box(b.R(paint), V(0f, y, z + 0.04f), V(1.9f, 0.08f, 0.04f));
        b.Make(root, dir, prefix);
    }

    // ================================================================ furniture shapes

    /// <summary>A cafe chair with a round cushion, turned legs and a bowed back; <paramref name="o"/> places it (seat opens toward -z).</summary>
    public static void Chair(RMB oak, RMB cushion, Matrix4x4 o)
    {
        Func<float, float, float, Vector3> P = (x, y, z) => o.MultiplyPoint3x4(V(x, y, z));
        Action<RMB, Vector3, Vector3, float, float> Rod = (r, a, b, ra, rb) =>
        {
            float len = Vector3.Distance(a, b);
            r.Lathe(Matrix4x4.TRS(a, Quaternion.FromToRotation(Vector3.up, b - a), Vector3.one),
                new[] { new Vector2(0, 0), new Vector2(ra, 0), new Vector2(rb, len), new Vector2(0, len) }, 8);
        };
        foreach (float sx in new[] { -1f, 1f })
        {
            Rod(oak, P(sx * 0.19f, 0f, -0.19f), P(sx * 0.14f, 0.43f, -0.14f), 0.018f, 0.028f);
            Rod(oak, P(sx * 0.19f, 0f, 0.2f), P(sx * 0.15f, 0.45f, 0.15f), 0.018f, 0.028f);
            Rod(oak, P(sx * 0.15f, 0.45f, 0.15f), P(sx * 0.19f, 0.84f, 0.2f), 0.022f, 0.018f);
        }
        oak.Lathe(o * Matrix4x4.Translate(V(0, 0.42f, 0)), new[] { new Vector2(0, 0), new Vector2(0.22f, 0), new Vector2(0.23f, 0.04f), new Vector2(0, 0.045f) }, 16);
        cushion.Lathe(o * Matrix4x4.Translate(V(0, 0.463f, 0)), new[] { new Vector2(0, 0), new Vector2(0.2f, 0), new Vector2(0.19f, 0.035f), new Vector2(0.12f, 0.055f), new Vector2(0, 0.058f) }, 16);
        Vector3 last = P(-0.19f, 0.84f, 0.2f);
        for (int i = 1; i <= 8; i++)
        {
            float a = Mathf.PI * i / 8f;
            Vector3 next = P(-0.19f * Mathf.Cos(a), 0.84f + 0.13f * Mathf.Sin(a), 0.2f + 0.035f * Mathf.Sin(a));
            Rod(oak, last, next, 0.022f, 0.022f); last = next;
        }
        Rod(oak, P(0f, 0.45f, 0.16f), P(0f, 0.97f, 0.235f), 0.02f, 0.02f);
        cushion.Lathe(o * Matrix4x4.TRS(V(0, 0.74f, 0.19f), Quaternion.Euler(-82f, 0, 0), V(1f, 1f, 1.25f)), new[] { new Vector2(0, 0), new Vector2(0.09f, 0), new Vector2(0.08f, 0.025f), new Vector2(0, 0.032f) }, 12);
    }

    /// <summary>The shop counter's face (at x, toward -x): rounded flutes under the top and a brass foot rail.</summary>
    public static void CounterFront(RMB flutes, RMB brass, float x, float z0, float z1)
    {
        var round = new[] { new Vector2(0, 0), new Vector2(0.05f, 0), new Vector2(0.05f, 0.86f), new Vector2(0, 0.86f) };
        for (float z = z0; z <= z1; z += 0.13f) flutes.Lathe(Matrix4x4.Translate(V(x, 0.1f, z)), round, 8);
        brass.Box(V(x - 0.12f, 0.2f, (z0 + z1) * 0.5f), V(0.045f, 0.045f, z1 - z0), 0f, 0, 0, null);
    }

    // ================================================================ sign lettering

    const string SignFont = "Assets/World/Art12/Town12/Fonts/LilitaOne SDF.asset";
    const string SignMat = "Assets/World/Art12/Town12/t12_sign_bold.mat";

    /// <summary>A sign made by ShopSign.Text, in the town's (the game's) lettering instead of the typewriter face; the same words, fitted to the same box.</summary>
    public static void Lettering(GameObject go, Vector2 size)
    {
        if (!Rooms37.Lettering) return;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SignFont);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(SignMat);
        var t = go.GetComponent<TextMeshPro>();
        if (font == null || t == null || !font.HasCharacters(t.text)) { Debug.LogWarning("WT_ROOMS37 lettering kept for " + go.name); return; }
        t.font = font;
        if (mat != null) t.fontSharedMaterial = mat;
        t.fontStyle = FontStyles.Normal;
        t.characterSpacing = 3f;
        t.fontSize = size.y * 1.2f * 10f;
        for (int i = 0; i < 8; i++)
        {
            t.ForceMeshUpdate();
            float w = t.preferredWidth, h = t.preferredHeight;
            if (w <= size.x * 1.001f && h <= size.y * 1.35f) break;
            float k = Mathf.Min(w > 0f ? size.x / w : 1f, h > 0f ? size.y * 1.35f / h : 1f);
            t.fontSize *= Mathf.Clamp(k, 0.5f, 0.99f);
        }
    }

    // ================================================================ the dog club's far view (behind the hedge at z 11)

    /// <summary>Rounded hills, pointed trees on trunks and a few clouds, all in batches the club already draws.</summary>
    public static void Horizon(RMB hill, RMB tree, RMB trunk, RMB cloud)
    {
        var rnd = new System.Random(37);
        Func<float, float, float> R = (a, b) => a + (float)rnd.NextDouble() * (b - a);
        for (int i = 0; i < 6; i++) Ball(hill, V(-20f + i * 8f + R(-1.5f, 1.5f), -0.6f, R(19f, 22f)), V(R(11f, 14f), R(6f, 8.4f), 5f), 20);
        for (int i = 0; i < 11; i++)
        {
            float x = -11f + i * 2.2f + R(-0.6f, 0.6f), z = R(12.4f, 14.6f), h = R(2.6f, 4.3f), w = R(0.5f, 0.75f);
            trunk.Box(V(x, 1.0f, z), V(0.18f, 2.0f, 0.18f), 0f, 0, 0, null);
            tree.Lathe(Matrix4x4.Translate(V(x, 1.5f, z)), new[] { new Vector2(0, 0), new Vector2(w * 0.8f, 0.1f), new Vector2(w, 0.55f), new Vector2(w * 0.6f, (h - 1.5f) * 0.7f), new Vector2(0, h - 1.2f) }, 10);
        }
        foreach (var c in new[] { V(-12f, 9.5f, 23f), V(2f, 11f, 24f), V(13f, 8.8f, 23f) })
            for (int i = 0; i < 4; i++) Ball(cloud, c + V((i - 1.5f) * 1.3f, (i == 1 || i == 2) ? 0.35f : 0f, i * 0.05f), V(R(1.9f, 2.6f), R(0.9f, 1.4f), 0.5f), 12);
    }
}
