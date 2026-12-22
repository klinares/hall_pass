using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>STEAM15L: the Gear Works' own meshes, built in code (no CreatePrimitive, so no collider class the web build strips; no asset in the bundle): a unit cube with flat sides, a 16-sided cylinder along Z, and a toothed gear in the XY plane, extruded along Z.
    /// Cached; <see cref="Clear"/> destroys them (a mesh belongs to no scene, so the place's code frees them when it goes).</summary>
    public static class Steam15GearMeshes
    {
        static readonly Dictionary<string, Mesh> s_Cache = new Dictionary<string, Mesh>();

        public static void Clear() { foreach (Mesh m in s_Cache.Values) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); } s_Cache.Clear(); Steam15Skin.Clear(); }   // ARTC: the skin materials live as long as the meshes
        public static int Count { get { return s_Cache.Count; } }

        static Mesh Make(string name, List<Vector3> v, List<Vector3> n, List<int> t, List<Vector2> uv = null)
        {
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            if (uv == null) uv = Planar(v, n, 1f);
            m.SetUVs(0, uv);   // ARTC: UVs for the pack material's atlas swatch (Steam15Skin); the plain material ignores them
            m.RecalculateBounds();
            return m;
        }

        /// <summary>ARTC: one UV per vertex by projecting along the normal's strongest axis (a cube face fills 0..1 at scale 1). Pure: the tests check the count and the range.</summary>
        public static List<Vector2> Planar(List<Vector3> v, List<Vector3> n, float scale)
        {
            var uv = new List<Vector2>(v.Count);
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 p = v[i], a = n[i]; float ax = Mathf.Abs(a.x), ay = Mathf.Abs(a.y), az = Mathf.Abs(a.z);
                Vector2 q = ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                uv.Add(q * scale + new Vector2(0.5f, 0.5f));
            }
            return uv;
        }

        /// <summary>A cube of side 1 centred on the origin, flat shaded (24 vertices).</summary>
        public static Mesh Cube()
        {
            Mesh m; if (s_Cache.TryGetValue("cube", out m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
            for (int a = 0; a < 3; a++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 nrm = axes[a] * s, u = axes[(a + 1) % 3], w = axes[(a + 2) % 3];
                    int b = v.Count;
                    v.Add(nrm * 0.5f - u * 0.5f - w * 0.5f); v.Add(nrm * 0.5f + u * 0.5f - w * 0.5f); v.Add(nrm * 0.5f + u * 0.5f + w * 0.5f); v.Add(nrm * 0.5f - u * 0.5f + w * 0.5f);
                    for (int i = 0; i < 4; i++) n.Add(nrm);
                    // the winding that faces outward: u x w points along the axis for a = 0..2 (cyclic), so flip for the negative side
                    if (s > 0) { t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3); }
                    else { t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b); t.Add(b + 3); t.Add(b + 2); }
                }
            m = Make("Steam15Gear_Cube", v, n, t); s_Cache["cube"] = m; return m;
        }

        /// <summary>A cylinder of diameter 1 and length 1 along Z, centred, <paramref name="sides"/> sides (smooth sides, flat caps).</summary>
        public static Mesh Cylinder(int sides = 16)
        {
            string key = "cyl" + sides; Mesh m; if (s_Cache.TryGetValue(key, out m) && m != null) return m;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides, c = Mathf.Cos(a) * 0.5f, s = Mathf.Sin(a) * 0.5f;
                v.Add(new Vector3(c, s, -0.5f)); n.Add(new Vector3(c, s, 0f).normalized); uv.Add(new Vector2((float)i / sides, 0f));
                v.Add(new Vector3(c, s, 0.5f)); n.Add(new Vector3(c, s, 0f).normalized); uv.Add(new Vector2((float)i / sides, 1f));
            }
            for (int i = 0; i < sides; i++) { int b = i * 2; t.Add(b); t.Add(b + 2); t.Add(b + 1); t.Add(b + 1); t.Add(b + 2); t.Add(b + 3); }   // outward is the side the cross product of the first two edges points to (Unity: clockwise seen from outside)
            for (int cap = 0; cap < 2; cap++)
            {
                float z = cap == 0 ? -0.5f : 0.5f; int c0 = v.Count;
                v.Add(new Vector3(0, 0, z)); n.Add(new Vector3(0, 0, cap == 0 ? -1f : 1f)); uv.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2f / sides; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, Mathf.Sin(a) * 0.5f, z)); n.Add(new Vector3(0, 0, cap == 0 ? -1f : 1f)); uv.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f)); }
                for (int i = 0; i < sides; i++) { int p = c0 + 1 + i, q = c0 + 1 + (i + 1) % sides; if (cap == 0) { t.Add(c0); t.Add(q); t.Add(p); } else { t.Add(c0); t.Add(p); t.Add(q); } }
            }
            m = Make("Steam15Gear_Cylinder", v, n, t, uv); s_Cache[key] = m; return m;
        }

        /// <summary>The pitch radius of a gear with this many teeth at module <paramref name="module"/> (the tooth pitch in metres divided by pi): neighbours that mesh stand this far apart, radius to radius.</summary>
        public static float PitchRadius(int teeth, float module) { return teeth * module * 0.5f; }

        /// <summary>The angle (radians) of the tooth centre of tooth k.</summary>
        public static float ToothAngle(int teeth, int k) { return k * Mathf.PI * 2f / teeth; }

        /// <summary>A toothed gear in the XY plane with its axis along Z, thickness <paramref name="thick"/> centred on z = 0: <paramref name="teeth"/> teeth (tooth centre 0 on the +X axis), pitch radius from <see cref="PitchRadius"/>, teeth 0.7 module high either side of it. Flat shaded.</summary>
        public static Mesh Gear(int teeth, float module, float thick)
        {
            string key = "gear" + teeth + "_" + module.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + "_" + thick.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
            Mesh m; if (s_Cache.TryGetValue(key, out m) && m != null) return m;
            teeth = Mathf.Clamp(teeth, 6, 80);
            float pr = PitchRadius(teeth, module), root = pr - 0.7f * module, tip = pr + 0.7f * module, p = Mathf.PI * 2f / teeth, h = thick * 0.5f;
            var ring = new List<Vector2>(teeth * 4);
            for (int k = 0; k < teeth; k++)
            {
                float c = k * p;
                ring.Add(Pol(root, c - 0.30f * p)); ring.Add(Pol(tip, c - 0.16f * p)); ring.Add(Pol(tip, c + 0.16f * p)); ring.Add(Pol(root, c + 0.30f * p));
            }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            int N = ring.Count;
            for (int side = 0; side < 2; side++)
            {   // the two faces: a fan round a centre vertex
                float z = side == 0 ? h : -h; Vector3 nrm = new Vector3(0, 0, side == 0 ? 1f : -1f); int c0 = v.Count;
                v.Add(new Vector3(0, 0, z)); n.Add(nrm);
                for (int i = 0; i < N; i++) { v.Add(new Vector3(ring[i].x, ring[i].y, z)); n.Add(nrm); }
                for (int i = 0; i < N; i++) { int a = c0 + 1 + i, b = c0 + 1 + (i + 1) % N; if (side == 0) { t.Add(c0); t.Add(a); t.Add(b); } else { t.Add(c0); t.Add(b); t.Add(a); } }
            }
            for (int i = 0; i < N; i++)
            {   // the rim: one flat quad per ring edge
                Vector2 a = ring[i], b = ring[(i + 1) % N]; Vector2 e = b - a; Vector3 nrm = new Vector3(e.y, -e.x, 0f).normalized;
                int c0 = v.Count;
                v.Add(new Vector3(a.x, a.y, h)); v.Add(new Vector3(b.x, b.y, h)); v.Add(new Vector3(b.x, b.y, -h)); v.Add(new Vector3(a.x, a.y, -h));
                for (int k = 0; k < 4; k++) n.Add(nrm);
                t.Add(c0); t.Add(c0 + 2); t.Add(c0 + 1); t.Add(c0); t.Add(c0 + 3); t.Add(c0 + 2);
            }
            m = Make("Steam15Gear_" + teeth, v, n, t, Planar(v, n, 1f / (2f * tip))); s_Cache[key] = m; return m;
        }

        static Vector2 Pol(float r, float a) { return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
    
        /// <summary>ACT2: the tick on the noticeboard. The town joins its board boxes into one mesh, so the three brass boxes cannot change colour; a done activity gets its own green mark in front of its brass box ("DoneMarkN"), removed again when the day changes.</summary>
        public static void BoardMark(Transform board, int idx, bool done, Material plain)
        {
            string nm = "DoneMark" + idx; Transform have = board.Find(nm);
            if (!done) { if (have != null) UnityEngine.Object.Destroy(have.gameObject); return; }
            if (have != null) return;
            var go = new GameObject(nm); go.transform.SetParent(board, false); go.transform.localPosition = new Vector3(-0.65f, 1.85f - Steam15Town.BoardSlot(idx) * 0.3f, -0.085f);   // POLISH1: the slot among the rows that are drawn
            go.transform.localScale = new Vector3(0.2f, 0.2f, 0.02f);   // ARTC: this statement shared POLISH1's comment line and never ran (the mark would be a metre cube)
            go.AddComponent<MeshFilter>().sharedMesh = Cube(); var r = go.AddComponent<MeshRenderer>(); if (plain != null) r.sharedMaterial = plain;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var pb = new MaterialPropertyBlock(); Color c = new Color(0.30f, 0.80f, 0.35f); pb.SetColor("_BaseColor", c); pb.SetColor("_Color", c); r.SetPropertyBlock(pb);
        }
}
}
