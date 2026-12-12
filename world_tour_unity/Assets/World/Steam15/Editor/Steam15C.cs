using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Steam15.Editor
{
    /// <summary>Stage 15C looks: the layered skyline with roofs, chimneys and lit windows, the low town and rail yard below the dock, the light wood-and-brass gangway with rope rails, the dock railing.
    /// All of it is visual only: combined meshes made in code (one draw each), no colliders, and kept out of the bake and the walk mask.</summary>
    public static partial class Steam15Builder
    {
        /// <summary>Plain mesh builder: flat-shaded faces, one vertex colour per face.</summary>
        sealed class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>();
            public Color col = Color.white;
            public void Face(Vector3 inside, params Vector3[] p)
            {
                Vector3 nr = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized; Vector3 cen = Vector3.zero; foreach (var q in p) cen += q; cen /= p.Length;
                bool flip = Vector3.Dot(nr, cen - inside) < 0f; if (flip) nr = -nr;
                int o = v.Count; foreach (var q in p) { v.Add(q); n.Add(nr); c.Add(col); }
                for (int i = 1; i < p.Length - 1; i++) { if (flip) { t.Add(o); t.Add(o + i + 1); t.Add(o + i); } else { t.Add(o); t.Add(o + i); t.Add(o + i + 1); } }
            }
            // front faces are clockwise in Unity; Face() takes any order and flips to point away from `inside`, then the triangles are wound as seen from the front
            public void Box(Vector3 center, Vector3 size, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 x = q * Vector3.right * size.x * 0.5f, y = Vector3.up * size.y * 0.5f, z = q * Vector3.forward * size.z * 0.5f;
                Func<int, int, int, Vector3> P = (a, b, d) => center + x * a + y * b + z * d;
                Face(center, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1)); Face(center, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
                Face(center, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1)); Face(center, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
                Face(center, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)); Face(center, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1));
            }
            /// <summary>A bar from a to b with a w by h cross-section (w across, h up).</summary>
            public void Beam(Vector3 a, Vector3 b, float w, float h)
            {
                Vector3 d = b - a; float len = d.magnitude; if (len < 0.001f) return; d /= len;
                Vector3 up = Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up; Vector3 r = Vector3.Cross(up, d).normalized, u = Vector3.Cross(d, r).normalized;
                Vector3 m = (a + b) * 0.5f, hx = d * len * 0.5f, hy = u * h * 0.5f, hz = r * w * 0.5f;
                Func<int, int, int, Vector3> P = (i, j, k) => m + hx * i + hy * j + hz * k;
                Face(m, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1)); Face(m, P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), P(-1, -1, 1));
                Face(m, P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1)); Face(m, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
                Face(m, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1)); Face(m, P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1));
            }
            /// <summary>A gable roof: ridge along local x, eaves at y0, ridge at y0+rh.</summary>
            public void Gable(Vector3 c0, float w, float d, float rh, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 ins = c0 + Vector3.up * rh * 0.3f;
                Func<float, float, float, Vector3> P = (x, y, z) => c0 + q * new Vector3(x, y, z);
                float hw = w * 0.5f, hd = d * 0.5f;
                Face(ins, P(-hw, 0, hd), P(-hw, rh, 0), P(hw, rh, 0), P(hw, 0, hd)); Face(ins, P(-hw, 0, -hd), P(-hw, rh, 0), P(hw, rh, 0), P(hw, 0, -hd));
                Face(ins, P(-hw, 0, -hd), P(-hw, 0, hd), P(-hw, rh, 0)); Face(ins, P(hw, 0, -hd), P(hw, 0, hd), P(hw, rh, 0));
            }
            public void Pyramid(Vector3 c0, float w, float d, float h, float yaw)
            {
                var q = Quaternion.Euler(0, yaw, 0); Vector3 ins = c0 + Vector3.up * h * 0.2f; float hw = w * 0.5f, hd = d * 0.5f; Vector3 tip = c0 + Vector3.up * h;
                Func<float, float, Vector3> P = (x, z) => c0 + q * new Vector3(x, 0, z);
                Face(ins, P(-hw, -hd), P(hw, -hd), tip); Face(ins, P(hw, -hd), P(hw, hd), tip); Face(ins, P(hw, hd), P(-hw, hd), tip); Face(ins, P(-hw, hd), P(-hw, -hd), tip);
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
                Directory.CreateDirectory(Own + "Meshes"); string p = Own + "Meshes/" + name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m;
            }
        }

        static Material PlainMat(string name, Color c, float smooth = 0.05f) { return Mat(name, c, 0f, smooth); }
        static Material WindowMat()
        {
            string mp = Own + "Materials/Steam15_Window.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Mobile/Particles/Additive")); AssetDatabase.CreateAsset(m, mp); }
            m.mainTexture = null; EditorUtility.SetDirty(m); return m;
        }
        static GameObject Combined(Transform parent, string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g;
        }

        /// <summary>One building: walls, a roof (gable, flat with a parapet, or a tower with a spire), chimneys, and a few warm lit windows on the faces that look at the town.</summary>
        static void Bldg(MB walls, MB roofs, MB wins, System.Random rnd, Vector3 g, float w, float d, float h, float yaw, int kind, float lit, Vector3 look, bool chimneys = true)
        {
            Vector3 c = g + Vector3.up * h * 0.5f; walls.Box(c, new Vector3(w, h, d), yaw);
            var q = Quaternion.Euler(0, yaw, 0); Vector3 top = g + Vector3.up * h;
            if (kind == 2) roofs.Pyramid(top, w * 1.05f, d * 1.05f, Mathf.Min(w, d) * 1.1f, yaw);
            else if (kind == 1) { roofs.Box(top + Vector3.up * 0.25f, new Vector3(w + 0.4f, 0.5f, d + 0.4f), yaw); }
            else if (w >= d) roofs.Gable(top, w + 0.8f, d + 0.8f, Mathf.Min(w, d) * 0.32f, yaw); else roofs.Gable(top, d + 0.8f, w + 0.8f, Mathf.Min(w, d) * 0.32f, yaw + 90f);
            if (chimneys)
            {
                int nc = kind == 2 ? 0 : 1 + rnd.Next(3);
                for (int i = 0; i < nc; i++)
                {
                    Vector3 off = q * new Vector3(((float)rnd.NextDouble() - 0.5f) * w * 0.7f, 0, ((float)rnd.NextDouble() - 0.5f) * d * 0.5f); float ch = 3f + (float)rnd.NextDouble() * (rnd.Next(5) == 0 ? 14f : 3.5f);
                    roofs.Box(top + off + Vector3.up * (ch * 0.5f + 0.2f), new Vector3(1.3f, ch, 1.3f), yaw); roofs.Box(top + off + Vector3.up * (ch + 0.45f), new Vector3(1.7f, 0.5f, 1.7f), yaw);
                }
            }
            if (lit <= 0f || wins == null) return;
            // windows on the faces that look toward `look`
            foreach (var face in new[] { new Vector3(0, 0, 1), new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(-1, 0, 0) })
            {
                Vector3 nrm = q * face; if (Vector3.Dot(nrm, (look - c).normalized) < 0.25f) continue;
                float span = Mathf.Abs(face.z) > 0 ? w : d; Vector3 tan = Vector3.Cross(Vector3.up, nrm).normalized; Vector3 fc = c + nrm * ((Mathf.Abs(face.z) > 0 ? d : w) * 0.5f + 0.06f);
                for (float s = -span * 0.5f + 2f; s < span * 0.5f - 1f; s += 3.4f) for (float y = 2.6f; y < h - 1.8f; y += 3.6f)
                {
                    if (rnd.NextDouble() > lit) continue;
                    Vector3 pc = fc - Vector3.up * (h * 0.5f) + tan * s + Vector3.up * y; float ww = 0.55f, wh = 0.9f;
                    float k = 0.8f + (float)rnd.NextDouble() * 0.2f; wins.col = new Color(1f * k, 0.72f * k, 0.38f * k, 1f);
                    wins.Face(c, pc - tan * ww - Vector3.up * wh, pc - tan * ww + Vector3.up * wh, pc + tan * ww + Vector3.up * wh, pc + tan * ww - Vector3.up * wh);
                }
            }
        }

        /// <summary>The hazy skyline: three rings at 95, 135 and 170 m, with roofs and chimneys, a few lit windows, a spire here and there. The fog does the depth.</summary>
        static void SkylineC(Transform root)
        {
            var ring = Group(root, "Skyline"); var rnd = new System.Random(1515); Vector3 centre = new Vector3(28f, 0f, 24f);
            var win = WindowMat();
            float[][] L = { new[] { 96f, 112f, 12f, 24f, 11f, 18f }, new[] { 132f, 148f, 20f, 38f, 14f, 22f }, new[] { 168f, 186f, 28f, 54f, 16f, 28f } };
            Color[] wall = { new Color(0.44f, 0.30f, 0.25f), new Color(0.54f, 0.39f, 0.33f), new Color(0.64f, 0.48f, 0.40f) }, roof = { new Color(0.26f, 0.16f, 0.14f), new Color(0.34f, 0.22f, 0.19f), new Color(0.42f, 0.29f, 0.25f) };
            for (int li = 0; li < 3; li++)
            {
                var walls = new MB(); var roofs = new MB(); var wins = new MB(); var l = L[li];
                float circ = 2f * Mathf.PI * (l[0] + l[1]) * 0.5f, a = 0f; int count = 0;
                while (a < 360f)
                {
                    float w = l[4] + (float)rnd.NextDouble() * (l[5] - l[4]), dd = l[4] + (float)rnd.NextDouble() * (l[5] - l[4]); float rr = l[0] + (float)rnd.NextDouble() * (l[1] - l[0]);
                    float h = l[2] + (float)rnd.NextDouble() * (l[3] - l[2]); float ang = (a + w * 0.5f / circ * 360f) * Mathf.Deg2Rad; a += (w + 1.5f + (float)rnd.NextDouble() * 3f) / circ * 360f;
                    Vector3 gp = centre + new Vector3(Mathf.Cos(ang) * rr, 0, Mathf.Sin(ang) * rr); float yaw = -ang * Mathf.Rad2Deg + 90f;
                    int kind = rnd.Next(14) == 0 ? 2 : rnd.Next(5) == 0 ? 1 : 0; if (kind == 2) { w = dd = 8f + (float)rnd.NextDouble() * 3f; h += 8f; }
                    walls.col = wall[li]; roofs.col = roof[li];
                    Bldg(walls, roofs, wins, rnd, gp, w, dd, h, yaw, kind, 0.13f - li * 0.02f, centre); count++;
                    if (rnd.Next(9) == 0) { var st = gp + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (dd * 0.5f + 3f); roofs.col = roof[li]; roofs.Box(st + Vector3.up * (h * 0.5f + 8f), new Vector3(3.2f, h + 16f, 3.2f), yaw); }   // a tall works stack
                }
                Combined(ring, "SkyWalls" + li, walls.ToMesh("Steam15C_SkyWalls" + li), PlainMat("Steam15_SkyWall" + li, wall[li]));
                Combined(ring, "SkyRoofs" + li, roofs.ToMesh("Steam15C_SkyRoofs" + li), PlainMat("Steam15_SkyRoof" + li, roof[li]));
                Combined(ring, "SkyWindows" + li, wins.ToMesh("Steam15C_SkyWin" + li), win);
                Debug.Log("S15C skyline layer " + li + ": " + count + " buildings, " + (walls.v.Count + roofs.v.Count + wins.v.Count) + " verts");
            }
        }

        /// <summary>Rooftops and a rail yard below and beyond the dock deck, so no bare ground shows from the deck.</summary>
        static void LowTownC(Transform root, float deckTop)
        {
            var g = Group(root, "LowTown"); var rnd = new System.Random(77); var walls = new MB(); var roofs = new MB(); var wins = new MB();
            Vector3 deckC = new Vector3(51f, 0, 52f);
            Func<float, float, float, float, bool> Free = (x, z, hw, hd) =>
            {
                if (x + hw > 43f && x - hw < 59f && z + hd > 18f && z - hd < 67f) return false;       // dock, ramp and the strip beside them
                if (x - hw < 34.5f && z - hd < 66f) return false;                                      // station hall and its forecourt side
                if (z - hd < 31f) return false;                                                         // the houses of the east street
                if (x + hw > 56f && x - hw < 72f && z + hd > 40f && z - hd < 66f) return false;        // under the airship
                if (z > 66f && z < 82f && x > 34f && x < 135f) return false;                           // the rail yard
                return true;
            };
            int n = 0;
            for (float cx = 38f; cx < 150f; cx += 13f) for (float cz = 33f; cz < 140f; cz += 13f)
            {
                float x = cx + ((float)rnd.NextDouble() - 0.5f) * 2f, z = cz + ((float)rnd.NextDouble() - 0.5f) * 2f; float w = 8f + (float)rnd.NextDouble() * 3f, d = 8f + (float)rnd.NextDouble() * 3f;
                if (!Free(x, z, w * 0.5f + 0.6f, d * 0.5f + 0.6f)) continue;
                float dist = Vector3.Distance(new Vector3(x, 0, z), deckC); float h = Mathf.Lerp(2.4f, 5.4f, Mathf.Clamp01((dist - 12f) / 30f)) + (float)rnd.NextDouble() * 1.6f; if (dist > 50f) h += (dist - 50f) * 0.14f + (float)rnd.NextDouble() * 5f;
                float yaw = rnd.Next(4) == 0 ? 90f : 0f; walls.col = Color.Lerp(new Color(0.46f, 0.30f, 0.24f), new Color(0.56f, 0.38f, 0.30f), (float)rnd.NextDouble()); roofs.col = Color.Lerp(new Color(0.30f, 0.17f, 0.13f), new Color(0.38f, 0.22f, 0.17f), (float)rnd.NextDouble());
                Bldg(walls, roofs, wins, rnd, new Vector3(x, 0, z), w, d, h, yaw, rnd.Next(6) == 0 ? 1 : 0, dist > 35f ? 0.10f : 0f, deckC); n++;
            }
            Combined(g, "LowWalls", walls.ToMesh("Steam15C_LowWalls"), PlainMat("Steam15_LowWall", new Color(0.50f, 0.34f, 0.27f)));
            Combined(g, "LowRoofs", roofs.ToMesh("Steam15C_LowRoofs"), PlainMat("Steam15_LowRoof", new Color(0.34f, 0.20f, 0.15f)));
            if (wins.v.Count > 0) Combined(g, "LowWindows", wins.ToMesh("Steam15C_LowWin"), WindowMat());
            // rail yard: tracks running east-west beyond the hall's gable (z 68 to 80), and three more running north-south in the strip between the hall and the dock
            var ry = Group(root, "RailYard"); var bal = new MB(); var rails = new MB(); var cars = new MB(); var sl = new MB();
            Action<Vector3, Vector3> Track = (a, b) =>
            {
                Vector3 d = (b - a); float len = d.magnitude; Vector3 f = d / len; Vector3 s = Vector3.Cross(Vector3.up, f);
                bal.Box((a + b) * 0.5f + Vector3.up * 0.08f, Mathf.Abs(f.x) > 0.5f ? new Vector3(len, 0.16f, 2.8f) : new Vector3(2.8f, 0.16f, len), 0f);
                for (float u = 0.5f; u < len; u += 1.1f) sl.Beam(a + f * u + Vector3.up * 0.2f - s * 1.1f, a + f * u + Vector3.up * 0.2f + s * 1.1f, 0.22f, 0.14f);
                foreach (float o in new[] { -0.72f, 0.72f }) rails.Beam(a + s * o + Vector3.up * 0.34f, b + s * o + Vector3.up * 0.34f, 0.09f, 0.16f);
            };
            for (int i = 0; i < 4; i++) { float z = 69f + i * 3.2f; Track(new Vector3(36f, 0, z), new Vector3(130f, 0, z)); }
            for (int i = 0; i < 3; i++) { float x = 36.2f + i * 3.4f; Track(new Vector3(x, 0, 31f), new Vector3(x, 0, 66f)); }
            Color[] cc = { new Color(0.30f, 0.13f, 0.10f), new Color(0.18f, 0.17f, 0.17f), new Color(0.34f, 0.26f, 0.14f) };
            for (int i = 0; i < 9; i++)
            {
                float z = 69f + (i % 4) * 3.2f, x = 48f + (i * 9.7f) % 76f; cars.col = cc[i % 3]; cars.Box(new Vector3(x, 1.35f, z), new Vector3(7.4f, 2.1f, 2.5f), 0f);
                cars.col = new Color(0.12f, 0.1f, 0.1f); cars.Box(new Vector3(x, 0.55f, z), new Vector3(7.0f, 0.3f, 1.7f), 0f);
            }
            for (int i = 0; i < 3; i++) { cars.col = cc[(i + 1) % 3]; cars.Box(new Vector3(36.2f + i * 3.4f, 1.35f, 38f + i * 9f), new Vector3(2.5f, 2.1f, 7.4f), 0f); }
            Combined(ry, "Ballast", bal.ToMesh("Steam15C_Ballast"), PlainMat("Steam15_Ballast", new Color(0.24f, 0.21f, 0.19f)));
            Combined(ry, "Sleepers", sl.ToMesh("Steam15C_Sleepers"), PlainMat("Steam15_Sleeper", new Color(0.20f, 0.14f, 0.10f)));
            Combined(ry, "Rails", rails.ToMesh("Steam15C_Rails"), Mat("Steam15_RailSteel", new Color(0.30f, 0.28f, 0.27f), 0.7f, 0.45f));
            Combined(ry, "Wagons", cars.ToMesh("Steam15C_Wagons"), PlainMat("Steam15_Wagon", new Color(0.30f, 0.16f, 0.12f), 0.1f));
            Debug.Log("S15C low town " + n + " buildings");
        }

        /// <summary>The gangway: light wood boards with brass edge beams and posts, two ropes each side, from the deck edge to the airship's door.</summary>
        static void GangwayC(Transform parent, Vector3 p0, Vector3 p1)
        {
            var g = Group(parent, "GangwayC"); var wood = new MB(); var brass = new MB(); var rope = new MB();
            Vector3 d = p1 - p0; float len = d.magnitude; Vector3 f = d / len; Vector3 s = Vector3.forward; Vector3 up = Vector3.Cross(f, s); if (up.y < 0) up = -up;   // up is across the slope, in the x-y plane
            float half = 0.8f;
            for (float u = 0.15f; u < len - 0.1f; u += 0.34f) wood.Beam(p0 + f * u + up * 0.04f - s * half, p0 + f * u + up * 0.04f + s * half, 0.3f, 0.06f);
            foreach (float z in new[] { -half - 0.04f, half + 0.04f }) { brass.Beam(p0 + s * z, p1 + s * z, 0.1f, 0.14f); brass.Beam(p0 + s * z + up * 0.02f - f * 0.02f, p1 + s * z + up * 0.02f, 0.1f, 0.14f); }
            int np = Mathf.Max(2, Mathf.RoundToInt(len / 1.3f)); var posts = new List<Vector3[]>();
            for (int i = 0; i <= np; i++)
            {
                Vector3 b = p0 + f * (len * i / np) + up * 0.05f;
                foreach (float z in new[] { -half - 0.04f, half + 0.04f })
                {
                    Vector3 pb = b + s * z; brass.Beam(pb, pb + Vector3.up * 1.05f, 0.08f, 0.08f); brass.Box(pb + Vector3.up * 1.08f, new Vector3(0.14f, 0.1f, 0.14f), 0f);
                }
            }
            foreach (float z in new[] { -half - 0.04f, half + 0.04f })
                foreach (float hy in new[] { 1.0f, 0.55f })
                    for (int i = 0; i < np; i++)
                    {
                        Vector3 a = p0 + f * (len * i / np) + up * 0.05f + s * z + Vector3.up * hy, b = p0 + f * (len * (i + 1) / np) + up * 0.05f + s * z + Vector3.up * hy;
                        Vector3 m = (a + b) * 0.5f + Vector3.down * 0.07f;   // the rope sags a little between posts
                        rope.Beam(a, m, 0.045f, 0.045f); rope.Beam(m, b, 0.045f, 0.045f);
                    }
            Combined(g, "GangwayBoards", wood.ToMesh("Steam15C_GangBoards"), Mat("Steam15_Wood", new Color(0.78f, 0.62f, 0.40f), 0f, 0.12f));
            Combined(g, "GangwayBrass", brass.ToMesh("Steam15C_GangBrass"), Mat("Steam15_Rail", new Color(0.46f, 0.33f, 0.16f), 0.25f, 0.25f));
            Combined(g, "GangwayRope", rope.ToMesh("Steam15C_GangRope"), Mat("Steam15_Rope", new Color(0.72f, 0.62f, 0.44f), 0f, 0.05f));
        }

        /// <summary>A railing along the dock's edges: brass posts, a top and a middle pipe rail. Gaps where the ramp and the gangway meet the deck.</summary>
        static void DockRailC(Transform parent, float deckTop)
        {
            var brassM = Mat("Steam15_Rail", new Color(0.46f, 0.33f, 0.16f), 0.25f, 0.25f);
            Action<string, Vector3, Vector3> Edge = (name, a, b) =>
            {
                var g = new GameObject(name).transform; g.SetParent(parent, false); var m = new MB(); Vector3 d = b - a; float len = d.magnitude; Vector3 f = d / len;
                int np = Mathf.Max(1, Mathf.RoundToInt(len / 1.6f));
                for (int i = 0; i <= np; i++) { Vector3 p = a + f * (len * i / np); m.Beam(p, p + Vector3.up * 1.05f, 0.09f, 0.09f); m.Box(p + Vector3.up * 1.08f, new Vector3(0.15f, 0.1f, 0.15f), 0f); }
                m.Beam(a + Vector3.up * 1.0f, b + Vector3.up * 1.0f, 0.07f, 0.07f); m.Beam(a + Vector3.up * 0.55f, b + Vector3.up * 0.55f, 0.06f, 0.06f); m.Beam(a + Vector3.up * 0.08f, b + Vector3.up * 0.08f, 0.1f, 0.16f);
                Combined(g, name + "Mesh", m.ToMesh("Steam15C_" + name), brassM);
            };
            float y = deckTop;
            Edge("DockRailEastA", new Vector3(56.95f, y, 40.4f), new Vector3(56.95f, y, 59.6f)); Edge("DockRailEastB", new Vector3(56.95f, y, 62.4f), new Vector3(56.95f, y, 63.5f));   // 15F: the gap for the gangway moved north to z 61
            Edge("DockRailNorth", new Vector3(45.5f, y, 63.55f), new Vector3(56.95f, y, 63.55f)); Edge("DockRailWest", new Vector3(45.15f, y, 40.4f), new Vector3(45.15f, y, 63.55f));
            Edge("DockRailSouth", new Vector3(51.4f, y, 40.05f), new Vector3(56.95f, y, 40.05f));
        }

        // ---- 15C signs: SIGNS15's three textures on the pack's own poster and signboard meshes, through materials of our own (URP Lit, flat normal, white AO: no normal or AO maps)
        static Material SignMat(string name, string file, bool clip, bool repeat, int maxSize = 2048)
        {
            string tp = Own + "Textures/" + file + ".png"; AssetDatabase.ImportAsset(tp);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
            if (ti != null) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaIsTransparency = clip; ti.mipmapEnabled = true; ti.maxTextureSize = maxSize; ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = true; ti.compressionQuality = 60; ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.anisoLevel = 4; ti.SaveAndReimport(); }
            string mp = Own + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tp)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.22f);
            if (clip) { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = 2450; }
            EditorUtility.SetDirty(m); return m;
        }

        static GameObject SignAt(string prefabName, Vector3 pos, float yaw, float scale, Material mat, Transform parent, string name)
        {
            string p = Find(prefabName, "Prefabs/Street"); if (p == null) { Debug.LogWarning("S15C missing " + prefabName); return null; }
            var g = Place(p, pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale, parent, name);
            foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = mat;
            return g;
        }

        static void SignsC(Transform root)
        {
            var g = Group(root, "Signs");
            var mPoster = SignMat("Steam15_SignPoster", "Steam15_Poster_A", true, false, 1024); var m1 = SignMat("Steam15_SignBoard1", "Steam15_Signboard_01", false, true, 1024); var m2 = SignMat("Steam15_SignBoard2", "Steam15_Signboard_02", false, true);
            // posters on the house fronts: two a house, beside the door, the shop names of SIGNS15 (the poster number is the pack's own mesh: 1 airships, 2 bakery, 3 tea, 4 books, 5 clocks, 6 gear works, 7 garden fair, 8 tickets, 9 lamps)
            int[] order = { 3, 2, 6, 5, 4, 9, 8, 7, 1 }; int k = 0;
            foreach (var h in s_Houses)
            {
                var q = Quaternion.Euler(0, h.th, 0); Vector3 o = q * Vector3.back;
                foreach (float dx in new[] { -4.6f, 4.6f })
                {
                    int num = order[k++ % order.Length]; Vector3 pos = h.c + q * (new Vector3(37f + dx, 0f, 19.86f) - TplC) + Vector3.up * 1.9f + o * 0.08f;
                    SignAt("Poster_0" + num, pos, Mathf.Atan2(-o.z, o.x) * Mathf.Rad2Deg, 1.4f, mPoster, g, "Poster_0" + num);
                }
            }
            SignAt("Poster_06", new Vector3(9.35f, 4.5f, 5f), 0f, 2.2f, mPoster, g, "GatePoster");   // the gate: BRASSWICK GEAR WORKS
            SignAt("Street_Signboard_01", new Vector3(41.5f, 0f, 17.0f), 180f, 0.8f, m1, g, "Signboard_Docks");
            SignAt("Street_Signboard_01", new Vector3(13.2f, 0f, -1.5f), 180f, 0.8f, m1, g, "Signboard_Works");
            foreach (var v in new[] { new Vector3(33.6f, 0f, -6.4f), new Vector3(11.4f, 0f, -6.6f), new Vector3(28.4f, 0f, -21f), new Vector3(70.5f, 0f, 5.6f) }) SignAt("Street_Signboard_02", v, 0f, 1.0f, m2, g, "Signboard_02");
        }
    }
}
