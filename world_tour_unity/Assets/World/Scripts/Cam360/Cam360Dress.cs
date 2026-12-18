using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World
{
    /// <summary>
    /// Stage CAM360B: small dressing that the orbit camera shows and nothing else does. The wider views see what the usual low camera never does: roofs with no chimneys, and string-light
    /// posts that end in a bare stick. With the switch on, FollowCamera's scene start calls <see cref="Begin"/>; <see cref="Poll"/> (from Cam360.Tick) then builds, once per scene load, TWO
    /// combined meshes (brick and cream trim for the chimneys; iron and glow for the lantern heads), from the positions Cam360Builder measured into the Cam360Set. They share the town's own
    /// materials, so nothing new is loaded. Nothing here runs with the switch off, and the data is only in a build that carries the Cam360Set.
    /// </summary>
    public static class Cam360Dress
    {
        static Cam360Set.Dress s_Data; static string s_Scene; static bool s_Pending; static GameObject s_Root;
        // CAM360K: the six combined meshes are made with new Mesh(): a scene unload destroys the objects that use them but NOT the meshes (they live until the next unused-assets sweep). They are listed here and destroyed with
        // their scene (sceneUnloaded) or when a place is begun again; one set per scene load, no growth over repeated visits.
        static readonly List<Mesh> s_Meshes = new List<Mesh>(); static bool s_Hooked;
        static void OnUnloaded(Scene sc) { if (sc.name == s_Scene) Release(); }
        static void Release()
        {
            for (int i = 0; i < s_Meshes.Count; i++) if (s_Meshes[i] != null) Object.Destroy(s_Meshes[i]);
            s_Meshes.Clear();
            if (s_Root != null) Object.Destroy(s_Root);
            s_Root = null; s_Pending = false;
        }

        /// <summary>CAM360D: the dressing shows only while the orbit camera is on (it can be switched off in the card while she stands in the town).</summary>
        public static void Show(bool on) { if (s_Root != null) s_Root.SetActive(on); }

        public static void Begin(string scene, Cam360Set set)
        {
            if (s_Root != null && s_Scene == scene) { s_Root.SetActive(true); return; }   // already built for this scene load (the card's switch turned on again)
            if (!s_Hooked) { s_Hooked = true; SceneManager.sceneUnloaded += OnUnloaded; }
            Release();   // CAM360K: the last place's meshes go (a scene load of the same name has already destroyed its objects)
            s_Data = set != null ? set.DressFor(scene) : null;
            if (Cam360.TestMode && ((Application.absoluteURL ?? "").IndexOf("cam360dress=off", System.StringComparison.OrdinalIgnoreCase) >= 0 || Cam360Parts.Off("dress"))) s_Data = null;   // test only: measure the dressing's cost
            s_Scene = scene; s_Pending = s_Data != null;
        }

        public static void Poll()
        {
            if (!s_Pending) return;
            s_Pending = false;
            var sc = SceneManager.GetSceneByName(s_Scene);
            if (!sc.IsValid() || !sc.isLoaded) return;
            Material brick = null, trim = null, iron = null, glow = null, cyp = null, trunk = null;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != sc) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name;
                    if (brick == null && n == "t12_brick_old") brick = m;
                    else if (trim == null && n == "t12_trim_cream") trim = m;
                    else if (iron == null && n == "t12_iron") iron = m;
                    else if (glow == null && (n == "t12_bulb" || n == "t12_bulb_lit")) glow = m;
                    else if (cyp == null && n == "t12_hill_cypress") cyp = m;
                    else if (trunk == null && n == "t12_hill_trunk") trunk = m;
                }
                if (brick != null && trim != null && iron != null && glow != null && cyp != null && trunk != null) break;
            }
            var root = new GameObject("Cam360Dress");
            SceneManager.MoveGameObjectToScene(root, sc);
            s_Root = root;
            var a = new Mb(); var b = new Mb();
            foreach (var c in s_Data.chimneys)
            {
                var o = new Vector3(c.x, c.y, c.z); float yaw = c.w;
                a.Box(o + Vector3.up * 1.2f, new Vector3(0.8f, 2.4f, 0.7f), yaw);
                b.Box(o + Vector3.up * 2.48f, new Vector3(0.96f, 0.16f, 0.86f), yaw);
                a.Box(o + Rot(yaw, -0.18f, 0f) + Vector3.up * 2.72f, new Vector3(0.2f, 0.32f, 0.2f), yaw);
                a.Box(o + Rot(yaw, 0.18f, 0f) + Vector3.up * 2.72f, new Vector3(0.2f, 0.32f, 0.2f), yaw);
            }
            var d = new Mb(); var e = new Mb();
            foreach (var h in s_Data.heads)
            {
                d.Box(h + Vector3.up * 0.04f, new Vector3(0.3f, 0.08f, 0.3f), 0f);        // the plate on the post
                e.Box(h + Vector3.up * 0.22f, new Vector3(0.2f, 0.28f, 0.2f), 0f);        // the lit lantern
                d.Pyramid(h + Vector3.up * 0.38f, 0.3f, 0.2f);                            // its cap
                d.Box(h + Vector3.up * 0.6f, new Vector3(0.06f, 0.06f, 0.06f), 0f);       // a finial
            }
            // CAM360C: a row of dark cypresses along the east edge, past where the lens can reach (she walks to x 56, the lens stands up to 26 m further out, and the trees are not in the collision map): looking east from the edge the view ended in bare snow to the horizon
            var g = new Mb(); var tk = new Mb();
            for (int i = 0; i < 24; i++)
            {
                float z = -62f + i * 3.9f, x = 90f + (i * 7 % 5) * 2.2f - (i % 3) * 1.2f, ks = 1.3f + ((i * 5) % 7) * 0.1f;
                tk.Box(new Vector3(x, 0.6f * ks, z), new Vector3(0.4f * ks, 1.2f * ks, 0.4f * ks), 0f);
                g.Pyramid(new Vector3(x, 0.9f * ks, z), 3.4f * ks, 4.2f * ks);
                g.Pyramid(new Vector3(x, 3.0f * ks, z), 2.5f * ks, 3.4f * ks);
                g.Pyramid(new Vector3(x, 4.9f * ks, z), 1.7f * ks, 3.0f * ks);
            }
            Make(root.transform, "Edge_cypress", g, cyp); Make(root.transform, "Edge_trunks", tk, trunk);
            Make(root.transform, "Chimneys_brick", a, brick); Make(root.transform, "Chimneys_trim", b, trim);
            Make(root.transform, "Heads_iron", d, iron); Make(root.transform, "Heads_glow", e, glow);
            Debug.Log("WT_CAM360DRESS scene=" + s_Scene + " chimneys=" + s_Data.chimneys.Length + " heads=" + s_Data.heads.Length + " verts=" + (a.v.Count + b.v.Count + d.v.Count + e.v.Count));
        }

        static Vector3 Rot(float yaw, float x, float z) { return Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z); }

        static void Make(Transform parent, string name, Mb mb, Material mat)
        {
            if (mb.v.Count == 0 || mat == null) return;
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name }; s_Meshes.Add(mesh);
            mesh.SetVertices(mb.v); mesh.SetNormals(mb.n); mesh.SetUVs(0, mb.uv); mesh.SetTriangles(mb.t, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        }

        /// <summary>A tiny mesh builder: boxes and a four-sided cap, flat normals, planar UVs.</summary>
        sealed class Mb
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();

            // front face = clockwise as seen from the front, i.e. the normal is Cross(p1 - p0, p2 - p0): each triangle is turned to agree with the wanted normal
            void Tr(int a, int b, int c, Vector3 want)
            {
                if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), want) < 0f) { int x = b; b = c; c = x; }
                t.Add(a); t.Add(b); t.Add(c);
            }

            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 nn)
            {
                int i = v.Count; v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                for (int k = 0; k < 4; k++) n.Add(nn);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                Tr(i, i + 1, i + 2, nn); Tr(i, i + 2, i + 3, nn);
            }

            public void Box(Vector3 c, Vector3 s, float yaw)
            {
                var q = Quaternion.Euler(0f, yaw, 0f); Vector3 h = s * 0.5f;
                Vector3 P(float x, float y, float z) { return c + q * new Vector3(x * h.x, y * h.y, z * h.z); }
                Vector3 N(float x, float y, float z) { return q * new Vector3(x, y, z); }
                Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), N(0, 0, 1));
                Quad(P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), N(0, 0, -1));
                Quad(P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), N(1, 0, 0));
                Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), N(-1, 0, 0));
                Quad(P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), P(-1, 1, -1), N(0, 1, 0));
            }

            public void Pyramid(Vector3 baseCentre, float w, float h)
            {
                float k = w * 0.5f; Vector3 top = baseCentre + Vector3.up * h;
                Vector3 a = baseCentre + new Vector3(-k, 0, -k), b = baseCentre + new Vector3(k, 0, -k), c = baseCentre + new Vector3(k, 0, k), d = baseCentre + new Vector3(-k, 0, k);
                Tri(a, b, top, baseCentre); Tri(b, c, top, baseCentre); Tri(c, d, top, baseCentre); Tri(d, a, top, baseCentre);
            }

            void Tri(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 inside)
            {
                Vector3 nn = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                if (Vector3.Dot(nn, (p0 + p1 + p2) / 3f - inside) < 0f) nn = -nn;
                int i = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); n.Add(nn); n.Add(nn); n.Add(nn);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0.5f, 1));
                Tr(i, i + 1, i + 2, nn);
            }
        }
    }
}
