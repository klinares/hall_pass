using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15.Editor
{
    /// <summary>Stage 15B box 2: the playable place. Walk areas, walk surfaces, the walk mask the game's planner reads, dressed backs, the film look, steam, refuel stations. Staged with -s15stage N
    /// (1 sky and film, 2 steam and refuel stations, 3 baked probes and lightmaps, 4 our own tanks) so the heap can be read after each.</summary>
    public static partial class Steam15Builder
    {
        sealed class HouseRef { public Transform holder; public Vector3 c; public float th; }
        static readonly List<HouseRef> s_Houses = new List<HouseRef>();
        static readonly List<GameObject> s_RoadTiles = new List<GameObject>();
        const string Own = "Assets/World/Steam15/";

        // ---- the walk areas (x0 x1 z0 z1, height at z0 and at z1) read from the approved sketch
        struct Wk
        {
            public float x0, x1, z0, z1, h0, h1; public string name;
            public Wk(string n, float a, float b, float c, float d, float ha = 0f, float hb = 0f) { name = n; x0 = a; x1 = b; z0 = c; z1 = d; h0 = ha; h1 = hb; }
            public float H(float z) { return z1 <= z0 ? h0 : Mathf.Lerp(h0, h1, Mathf.InverseLerp(z0, z1, z)); }
        }
        static List<Wk> Walks(float deckTop, float rampLow)
        {
            return new List<Wk>
            {
                new Wk("Square", 9.6f, 35.6f, -9f, 20f), new Wk("Yard", -3f, 9.6f, -8f, 19.8f), new Wk("Forecourt", 13.6f, 30.4f, 19.5f, 22.2f),
                new Wk("PlatW", 13.6f, 16f, 22f, 58.5f), new Wk("PlatI", 20.5f, 23.5f, 22f, 58.5f), new Wk("PlatE", 28f, 30.4f, 22f, 58.5f),
                new Wk("EastStreet", 35.6f, 78.4f, 5f, 15f), new Wk("SouthStreet", 19f, 29f, -45f, -9f), new Wk("RampFoot", 45f, 51f, 14.5f, 22f),
                new Wk("Ramp", 45f, 51f, 22f, 40f, rampLow, deckTop), new Wk("Deck", 45.3f, 56.7f, 40f, 63.7f, deckTop, deckTop),
            };
        }

        const float Cell = 0.25f, MX0 = -16f, MZ0 = -58f; const int MW = 432, MH = 512;

        static Bounds RB(Transform t)
        {
            Bounds b = default; bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (r is ParticleSystemRenderer) continue; if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return any ? b : new Bounds(t.position, Vector3.zero);
        }

        static readonly Dictionary<string, Vector3> s_PieceLen = new Dictionary<string, Vector3>();
        /// <summary>The prefab's size at rotation 0 as (length, axis, height) with axis 0 = x, 1 = z.</summary>
        static Vector3 PieceLen(string path)
        {
            Vector3 v; if (s_PieceLen.TryGetValue(path, out v)) return v;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(path)); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = RB(g.transform); UnityEngine.Object.DestroyImmediate(g);
            v = b.size.x >= b.size.z ? new Vector3(b.size.x, 0, b.size.y) : new Vector3(b.size.z, 1, b.size.y);
            s_PieceLen[path] = v; return v;
        }

        /// <summary>Places a prefab so that the centre of its bounds in x and z is at c and its lowest point at y.</summary>
        static GameObject PlaceB(string path, Vector3 c, float y, Quaternion rot, Transform parent, string name = null)
        {
            var g = Place(path, Vector3.zero, rot, Vector3.one, parent, name); if (g == null) return null;
            var b = RB(g.transform); g.transform.position += new Vector3(c.x - b.center.x, y - b.min.y, c.z - b.center.z);
            return g;
        }

        /// <summary>Pieces end to end from a to b (y of each end given), the long axis along the run, rising with it.</summary>
        static void RunPieces(string path, Vector3 a, Vector3 b, Transform parent, string name, float sy = 1f)
        {
            var pl = PieceLen(path); float L = pl.x;
            Vector3 d = b - a; float len = new Vector2(d.x, d.z).magnitude; if (len < 0.3f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / L)); float step = len / n; var dir = new Vector3(d.x, 0, d.z).normalized;
            float yaw = pl.y == 0 ? -Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg : Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(d.y, len) * Mathf.Rad2Deg;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            if (Mathf.Abs(pitch) > 0.01f) q = Quaternion.AngleAxis(pitch, Vector3.Cross(dir, Vector3.up)) * q;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 0.5f) / n; var c = a + new Vector3(d.x, 0, d.z) * t; float y = Mathf.Lerp(a.y, b.y, t);
                var g = Place(path, Vector3.zero, q, new Vector3(1f, sy, 1f), parent, name); if (g == null) return;
                var bb = RB(g.transform);
                float dy = Mathf.Abs(pitch) > 0.01f ? (y + pl.z * sy * 0.5f) - bb.center.y : y - bb.min.y;
                g.transform.position += new Vector3(c.x - bb.center.x, dy, c.z - bb.center.z);
            }
        }

        // ---- materials of our own (URP Lit, no textures)
        static Material Mat(string name, Color c, float metal, float smooth)
        {
            string p = Own + "Materials/" + name + ".mat"; Directory.CreateDirectory(Own + "Materials");
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
            m.color = c; m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m); return m;
        }

        static Mesh Lathe(string name, float[] prof, int seg)
        {
            var vs = new List<Vector3>(); var tr = new List<int>(); int n = prof.Length / 2;
            for (int s = 0; s <= seg; s++) { float a = s * Mathf.PI * 2f / seg; for (int i = 0; i < n; i++) vs.Add(new Vector3(Mathf.Cos(a) * prof[i * 2], prof[i * 2 + 1], Mathf.Sin(a) * prof[i * 2])); }
            for (int s = 0; s < seg; s++) for (int i = 0; i < n - 1; i++) { int a = s * n + i, b = (s + 1) * n + i; tr.Add(a); tr.Add(b); tr.Add(a + 1); tr.Add(b); tr.Add(b + 1); tr.Add(a + 1); }
            var m = new Mesh { name = name }; m.SetVertices(vs); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds();
            Directory.CreateDirectory(Own + "Meshes"); string p = Own + "Meshes/" + name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m;
        }

        static GameObject Piece(Transform parent, string name, Mesh mesh, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale; if (rot.HasValue) g.transform.localRotation = rot.Value;
            g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; return g;
        }

        static GameObject Prim(PrimitiveType t, Transform parent, string name, Material mat, Vector3 pos, Vector3 scale, Quaternion? rot = null)
        {
            var g = GameObject.CreatePrimitive(t); g.name = name; UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; if (rot.HasValue) g.transform.localRotation = rot.Value; g.GetComponent<MeshRenderer>().sharedMaterial = mat; return g;
        }

        static int Stage() { int s; return int.TryParse(Arg("-s15stage"), out s) ? s : 4; }

        static void Box2(Transform root, List<Item> tpl, List<Item> items)
        {
            int stage = Stage(); Debug.Log("S15B box2 stage " + stage);
            // 0. pack components with a missing script (the pack's own gear rotator) go; our spinner replaces it below
            int missing = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) { if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0) missing += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); }
            Debug.Log("S15B missing scripts removed " + missing);
            string wall4 = Find("Wall_4x3_m_01", "Prefabs/House"), fence = Find("Fence_01", "Prefabs/Street"), factWall = Find("Factory_Wall_01", "Prefabs/Factory");
            // 1. dressed backs and sides of every house (modules of the pack's own wall, placed by their bounds)
            var dress = Group(root, "HouseDress"); int dressed = 0;
            foreach (var h in s_Houses)
            {
                var q = Quaternion.Euler(0, h.th, 0); var hh = h;
                Action<float, float, float, float> W = (lx, lz, rot, y0) => { var c = hh.c + q * (new Vector3(lx, 0, lz) - TplC); PlaceB(wall4, c, y0, Quaternion.Euler(0, rot + hh.th, 0), dress, "Dress"); dressed++; };
                foreach (float x in new[] { 33f, 37f }) foreach (float y in new[] { 0.6f, 3.6f, 6.6f }) W(x, 28.04f, 270f, y);   // back plane, three floors
                foreach (float y in new[] { 0.6f, 3.6f }) W(41f, 28.04f, 270f, y);
                foreach (float z in new[] { 22f, 26f }) foreach (float y in new[] { 0.6f, 3.6f }) { W(30.96f, z, 180f, y); W(43.04f, z, 0f, y); }
            }
            Debug.Log("S15B dress modules " + dressed);
            // 2. the clock tower, where the pack's own scene has it
            Place(Pack + "Prefabs/Collected_Buildings/Palace_01.prefab", new Vector3(1.1f, 0, 32f), Quaternion.identity, Vector3.one, Group(root, "ClockTower"), "Palace_01");
            // 3. the factory yard: a fence line on the square side with the gate gap (z 3.2 to 6.8), brick wall modules north and south
            var fy = Group(root, "FactoryYard");
            RunPieces(fence, new Vector3(9.6f, 0, -8.4f), new Vector3(9.6f, 0, 3.2f), fy, "YardFence");
            RunPieces(fence, new Vector3(9.6f, 0, 6.8f), new Vector3(9.6f, 0, 20.2f), fy, "YardFence");
            string col = Find("Factory_Column_01", "Prefabs/Factory");
            Place(col, new Vector3(9.6f, 0, 3.0f), Quaternion.identity, Vector3.one, fy, "GateColumn"); Place(col, new Vector3(9.6f, 0, 7.0f), Quaternion.identity, Vector3.one, fy, "GateColumn");
            RunPieces(factWall, new Vector3(-3.1f, 0, -8.5f), new Vector3(9.6f, 0, -8.5f), fy, "YardWallS"); RunPieces(factWall, new Vector3(-3.1f, 0, 20.4f), new Vector3(9.6f, 0, 20.4f), fy, "YardWallN");
            // 4. overlapping road tiles (z-fighting patches): the later of two tiles on the same level goes
            int dup = 0;
            for (int i = 0; i < s_RoadTiles.Count; i++)
            {
                var gi = s_RoadTiles[i]; if (gi == null) continue; var bi = RB(gi.transform);
                for (int j = 0; j < i; j++)
                {
                    var gj = s_RoadTiles[j]; if (gj == null) continue; var bj = RB(gj.transform);
                    if (Mathf.Abs(bi.max.y - bj.max.y) > 0.3f) continue;
                    float ox = Mathf.Min(bi.max.x, bj.max.x) - Mathf.Max(bi.min.x, bj.min.x), oz = Mathf.Min(bi.max.z, bj.max.z) - Mathf.Max(bi.min.z, bj.min.z);
                    if (ox > 0.25f && oz > 0.25f) { UnityEngine.Object.DestroyImmediate(gi); s_RoadTiles[i] = null; dup++; break; }
                }
            }
            Debug.Log("S15B overlapping road tiles removed " + dup);
            // 4b. gaps: any 6 m cell of a ground walk area with no road tile under it gets one of the pack's road tiles (a little low, so a tile already there wins)
            {
                string roadP = Find("Road_6x6_m", "Prefabs/Street/Road"); var fill = Group(root, "RoadFill"); int filled = 0;
                var have = s_RoadTiles.Where(t => t != null).Select(t => RB(t.transform)).ToList();
                var gw = Walks(5f, 0.1f).Where(w => w.name == "Square" || w.name == "Yard" || w.name == "EastStreet" || w.name == "SouthStreet" || w.name == "RampFoot").ToList();
                for (int ci = -2; ci < 16; ci++) for (int cj = -12; cj < 12; cj++)
                {
                    float cx = ci * 6f + 3f, cz = cj * 6f + 3f; bool need = false;
                    for (int a = 0; a < 5 && !need; a++) for (int b = 0; b < 5 && !need; b++)
                    {
                        float x = cx - 2.4f + a * 1.2f, z = cz - 2.4f + b * 1.2f;
                        if (!gw.Any(w => x >= w.x0 - 0.5f && x <= w.x1 + 0.5f && z >= w.z0 - 0.5f && z <= w.z1 + 0.5f)) continue;
                        if (!have.Any(bb => x >= bb.min.x + 0.05f && x <= bb.max.x - 0.05f && z >= bb.min.z + 0.05f && z <= bb.max.z - 0.05f)) need = true;
                    }
                    if (need) { Place(roadP, new Vector3(cx, -0.04f, cz), Quaternion.identity, Vector3.one, fill, "FillTile"); filled++; }
                }
                Debug.Log("S15B fill tiles " + filled);
            }
            // 5. the wall gears turn (our spinner); plain boards over the shop fronts and the gate
            int gears = 0, gi2 = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject); string nm = src != null ? src.name : "";
                if (nm.StartsWith("Gear_")) { var sp = t.gameObject.AddComponent<Steam15Spin>(); sp.axis = Vector3.up; sp.degreesPerSecond = (gi2++ % 2 == 0 ? 1 : -1) * (5f + (gi2 % 3) * 2f); gears++; }
            }
            Debug.Log("S15B gears spinning " + gears);
            var boardMat = Mat("Steam15_Board", new Color(0.24f, 0.16f, 0.10f), 0f, 0.25f); var trimMat = Mat("Steam15_Brass", new Color(0.72f, 0.54f, 0.22f), 0.8f, 0.45f);
            var boards = Group(root, "Boards");
            Action<Vector3, float, float> Board = (c, yaw, w) =>
            {
                var b = new GameObject("Board").transform; b.SetParent(boards, false); b.position = c; b.rotation = Quaternion.Euler(0, yaw, 0);
                Prim(PrimitiveType.Cube, b, "Plank", boardMat, Vector3.zero, new Vector3(w, 0.62f, 0.1f));
                Prim(PrimitiveType.Cube, b, "TrimTop", trimMat, new Vector3(0, 0.33f, 0), new Vector3(w + 0.1f, 0.05f, 0.14f)); Prim(PrimitiveType.Cube, b, "TrimBottom", trimMat, new Vector3(0, -0.33f, 0), new Vector3(w + 0.1f, 0.05f, 0.14f));
            };
            SignsC(root);   // 15C: SIGNS15 textures on the pack's poster and signboard meshes, in place of the plain boards
            // 6. the dock: ramp rails and the walk surfaces
            var dock = root.Find("Dock");
            float deckTop = 5.1f, rampLow;
            var deckTiles = dock.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Deck").ToList();
            if (deckTiles.Count > 0) deckTop = deckTiles.Max(t => RB(t).max.y);
            rampLow = 0.1f + (deckTop - 5f);
            Debug.Log("S15B deck top " + deckTop + " ramp low " + rampLow);
            RunPieces(Find("Fence_01", "Prefabs/Street"), new Vector3(44.6f, rampLow, 22f), new Vector3(44.6f, deckTop, 40f), dock, "RampRail", 0.45f); RunPieces(Find("Fence_01", "Prefabs/Street"), new Vector3(51.4f, rampLow, 22f), new Vector3(51.4f, deckTop, 40f), dock, "RampRail", 0.45f);
            var surf = Group(root, "WalkSurfaces"); var cols = new List<Collider>();
            {
                var g = new GameObject("Walk_Deck"); g.transform.SetParent(surf, false); g.transform.position = new Vector3(51f, deckTop - 0.1f, 51.85f); var bc = g.AddComponent<BoxCollider>(); bc.size = new Vector3(11.4f, 0.2f, 23.7f); cols.Add(bc);
                float ang = Mathf.Atan2(deckTop - rampLow, 18f) * Mathf.Rad2Deg; var r = new GameObject("Walk_Ramp"); r.transform.SetParent(surf, false); r.transform.rotation = Quaternion.Euler(-ang, 0, 0);
                r.transform.position = new Vector3(48f, (deckTop + rampLow) * 0.5f - 0.1f * Mathf.Cos(ang * Mathf.Deg2Rad), 31f); var rc = r.AddComponent<BoxCollider>(); rc.size = new Vector3(6f, 0.2f, 18f / Mathf.Cos(ang * Mathf.Deg2Rad)); cols.Add(rc);
            }
            // 7. ground under everything (our own dark cobble); the station's track pits are left open
            var groundMat = Mat("Steam15_Ground", new Color(0.40f, 0.35f, 0.30f), 0f, 0.05f); var gr = Group(root, "Ground");
            Action<float, float, float, float> Slab = (x0, x1, z0, z1) => Prim(PrimitiveType.Cube, gr, "Ground", groundMat, new Vector3((x0 + x1) / 2, -0.2f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.1f, z1 - z0));
            Slab(-200, 13.4f, -200, 200); Slab(31.4f, 260, -200, 200); Slab(13.4f, 31.4f, -200, 21.9f); Slab(13.4f, 31.4f, 61.5f, 200);
            Prim(PrimitiveType.Cube, gr, "PitFloor", groundMat, new Vector3(22.4f, -1.06f, 45.2f), new Vector3(18f, 0.1f, 46.6f));
            // 7b. box 2c: ground to the horizon and a hazy skyline ring, the hall's gable, the dock's base, rails, the airship moored with a gangway
            Box2c(root, dock, deckTop, rampLow);
            // 8. the look (stage 1), steam and refuel stations (2), probes (3), tanks (4)
            if (stage >= 1) Look(root);
            var stations = new List<Transform>();
            if (stage >= 2) Steam(root, stations, stage >= 4);
            if (stage >= 2) GraphicsD(root, dock, deckTop);   // 15D
            // 9. the walk mask (and fences wherever a walk edge has nothing standing at it)
            var walks = Walks(deckTop, rampLow);
            Fences(root, walks, fence, factWall);
            var place = new GameObject("Steam15Place").AddComponent<Steam15Place>(); place.transform.SetParent(root, false);
            place.surfaces = cols.ToArray();
            var leave = new GameObject("LeaveSpot").transform; leave.SetParent(place.transform, false); leave.position = new Vector3(22.5f, 0, -7.2f); place.leaveSpot = leave;
            var spn = new GameObject("PlayerSpawn").transform; spn.SetParent(root, false); spn.position = new Vector3(22.5f, 0, -3f); spn.rotation = Quaternion.identity;
            var wp = new GameObject("PlaceInfo").AddComponent<WorldPlace>(); wp.transform.SetParent(root, false); wp.placeId = "coffee"; wp.interior = "steam15";
            BakeMask(root, walks, place, true);
            if (stage >= 3) Probes(root);
        }


        // ---- box 2c: nothing may show the edge of the world; the dock stands on something; the airship is seen and moored
        static void Box2c(Transform root, Transform dock, float deckTop, float rampLow)
        {
            var brick = Mat("Steam15_Brick", new Color(0.46f, 0.24f, 0.17f), 0f, 0.1f);
            var iron = Mat("Steam15_Iron", new Color(0.16f, 0.15f, 0.15f), 0.6f, 0.3f);
            var sky = Mat("Steam15_Skyline", new Color(0.50f, 0.36f, 0.30f), 0f, 0.05f);
            var g = Group(root, "Box2c");
            // the hall's gable end with buffers (sketch: gable wall and track buffers at z 60)
            // 15F: the end of the hall is no longer one flat slab: two brick piers and a lintel with three arched windows frame a wide opening, and the rail yard and the hazy skyline show through it
            Prim(PrimitiveType.Cube, g, "HallGableL", brick, new Vector3(14.35f, 7f, 62.4f), new Vector3(2.1f, 14f, 0.8f)); Prim(PrimitiveType.Cube, g, "HallGableR", brick, new Vector3(30.45f, 7f, 62.4f), new Vector3(2.1f, 14f, 0.8f));
            Prim(PrimitiveType.Cube, g, "HallLintel", brick, new Vector3(22.4f, 11.5f, 62.4f), new Vector3(18.2f, 5f, 0.8f));
            Prim(PrimitiveType.Cube, g, "HallArchBand", iron, new Vector3(22.4f, 8.95f, 62.0f), new Vector3(14.2f, 0.3f, 0.3f));
            foreach (var wx in new[] { 17.4f, 22.4f, 27.4f })
            {
                Prim(PrimitiveType.Cube, g, "ArchWin", iron, new Vector3(wx, 11.0f, 61.95f), new Vector3(1.8f, 2.6f, 0.1f));
                Prim(PrimitiveType.Cylinder, g, "ArchWinTop", iron, new Vector3(wx, 12.3f, 61.95f), new Vector3(1.8f, 0.05f, 1.8f), Quaternion.Euler(90f, 0f, 0f));
            }
            foreach (var bx in new[] { 19.2f, 25.6f }) { Prim(PrimitiveType.Cube, g, "Buffer", iron, new Vector3(bx, 0.7f, 61.3f), new Vector3(0.9f, 0.7f, 0.7f)); }
            // under the deck: a brick base inset a little, iron pillars at the corners come from the supports already there
            Prim(PrimitiveType.Cube, g, "DeckBase", brick, new Vector3(51f, (deckTop - 0.35f) / 2f - 0.1f, 52f), new Vector3(11.6f, deckTop - 0.35f + 0.2f, 23.6f));
            // under the ramp: steps of brick following the slope, and a solid parapet on both open sides
            float run = 18f, z0 = 22f; int n = 6;
            for (int i = 0; i < n; i++)
            {
                float zc = z0 + (i + 0.5f) * run / n, top = rampLow + (deckTop - rampLow) * (zc - z0) / run - 0.45f; if (top < 0.1f) continue;
                Prim(PrimitiveType.Cube, g, "RampBase", brick, new Vector3(48f, top / 2f - 0.1f, zc), new Vector3(5.8f, top + 0.2f, run / n));
            }
            float ang = Mathf.Atan2(deckTop - rampLow, run) * Mathf.Rad2Deg; float len = run / Mathf.Cos(ang * Mathf.Deg2Rad);
            foreach (var rx in new[] { 44.9f, 51.1f })
                Prim(PrimitiveType.Cube, g, "RampParapet", brick, new Vector3(rx, (deckTop + rampLow) * 0.5f + 0.45f, 31f), new Vector3(0.25f, 0.9f, len), Quaternion.Euler(-ang, 0, 0));
            // the dock edge: a brass railing (15C)
            DockRailC(Group(root, "DockRail"), deckTop);
            // the airship: moored high over the deck's east side so the square and the deck both see it, a gangway from the deck edge to its side
            var ship = dock.Find("Airship");
            if (ship != null)
            {
                ship.localScale = Vector3.one * 1.3f; var b = RB(ship); Vector3 want = new Vector3(62.0f + b.size.x / 2f, deckTop + 1.0f, 59f + b.size.z / 2f);   // 15F: absolute scale (the scene is rebuilt from its saved copy, so '* 1.3f' compounded on every rebuild: the ship was ~40 m long); west end at x 62, south side at z 59   // 15F: the default arrival camera looks north and its frame tops out at about 9 degrees over the horizon, so a ship HIGHER can never show; it moors lower and farther north so its near end falls inside the right edge of the arrival frame
                ship.position += new Vector3(want.x - b.center.x, want.y - b.min.y, want.z - b.center.z);
                b = RB(ship); float gy = b.min.y + 2.6f;   // 15F: the door of the gondola (bounds.size.y includes the balloon, so 35 % of it put the stairs up at the envelope)
                float x0 = 57.1f, x1 = b.min.x + 0.6f; float dx = x1 - x0, dy = gy - deckTop; float gl = Mathf.Sqrt(dx * dx + dy * dy);
                float gang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                Vector3 mid = new Vector3((x0 + x1) / 2f, (deckTop + gy) / 2f, 61f); Debug.Log("S15F ship bounds " + b.min + " " + b.max + " gangway " + x0 + " " + deckTop + " -> " + x1 + " " + gy);
                // 15F: a second, farther airship berthed beyond the station hall's far end, so the opening of the hall (and the arrival frame) shows one. Visual only, no bob.
                var old = dock.Find("AirshipFar"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
                var far = UnityEngine.Object.Instantiate(ship.gameObject, dock); far.name = "AirshipFar"; far.transform.localScale = Vector3.one * 0.8f; far.transform.rotation = Quaternion.identity;
                { var fb = RB(far.transform); far.transform.position += new Vector3(22.5f - fb.center.x, 4.0f - fb.min.y, 96f - fb.center.z); }
                GangwayC(g, new Vector3(x0, deckTop, 61f), new Vector3(x1, gy, 61f));
                // 15F: the dark GangFence slab at the gangway foot is gone (it read as a black box in the dock shot)
                Prim(PrimitiveType.Cylinder, g, "MooringMast", iron, new Vector3(56.2f, deckTop + 2.2f, 58.6f), new Vector3(0.3f, 2.2f, 0.3f));
                foreach (var c in g.GetComponentsInChildren<Collider>(true)) if (c.name == "Gangway" || c.name.StartsWith("Gang") || c.name == "MooringMast") UnityEngine.Object.DestroyImmediate(c);
            }
            // the hazy skyline in three layers, the low town and rail yard below the dock (15C)
            SkylineC(root); LowTownC(root, deckTop);
            foreach (var cc in g.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(cc);   // visual only: the walk mask (not these boxes) keeps her on the walkable ground, and solids under the ramp closed its cells
        }

        // ---- the walk mask: 1 where she can stand (inside a walk area, and nothing solid at her height there)
        static byte[] s_Mask; static List<Bounds> s_Blockers; static float[] s_Hmap;
        static void BakeMask(Transform root, List<Wk> walks, Steam15Place place, bool store)
        {
            var mask = new byte[MW * MH]; var hmap = new float[MW * MH]; var inWalk = new bool[MW * MH];
            foreach (var w in walks)
                for (int iz = Mathf.Max(0, Mathf.FloorToInt((w.z0 - MZ0) / Cell)); iz < Mathf.Min(MH, Mathf.CeilToInt((w.z1 - MZ0) / Cell)); iz++)
                    for (int ix = Mathf.Max(0, Mathf.FloorToInt((w.x0 - MX0) / Cell)); ix < Mathf.Min(MW, Mathf.CeilToInt((w.x1 - MX0) / Cell)); ix++)
                    { float x = MX0 + (ix + 0.5f) * Cell, z = MZ0 + (iz + 0.5f) * Cell; if (x < w.x0 || x > w.x1 || z < w.z0 || z > w.z1) continue; inWalk[ix + iz * MW] = true; hmap[ix + iz * MW] = w.H(z); }
            var blockers = new List<(Bounds b, bool solid)>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name == "Ground" || r.name == "PitFloor" || r.name.StartsWith("Glow")) continue;
                bool tile = false; for (var t = r.transform; t != null && t != root; t = t.parent) if (t.name == "Steam15Fx" || t.name == "Deck" || t.name == "Ramp" || t.name == "Support" || t.name == "RampRail" || t.name == "RampBase" || t.name == "DeckBase" || t.name == "RampParapet" || t.name == "DeckRailEast" || t.name == "Gangway" || t.name == "GangRail" || t.name == "GangFence" || t.name == "MooringMast" || t.name == "GangwayC" || t.name == "DockRail" || t.name == "Skyline" || t.name == "LowTown" || t.name == "RailYard" || t.name == "Block" || t.name == "Chimney" || t.name.Contains("Roof") || t.name.Contains("Truss") || t.name.Contains("Hatch") || t.name.Contains("Palace")) tile = true;
                var b = r.bounds; if (b.size.x > 60f || b.size.z > 60f) continue;
                blockers.Add((b, !tile));
            }
            s_Blockers = blockers.Select(x => x.b).ToList();
            for (int i = 0; i < mask.Length; i++) mask[i] = (byte)(inWalk[i] ? 1 : 0);
            foreach (var bl in blockers)
            {
                if (!bl.solid) continue; var b = bl.b;
                int x0 = Mathf.Max(0, Mathf.FloorToInt((b.min.x - MX0) / Cell)), x1 = Mathf.Min(MW - 1, Mathf.FloorToInt((b.max.x - MX0) / Cell)), z0 = Mathf.Max(0, Mathf.FloorToInt((b.min.z - MZ0) / Cell)), z1 = Mathf.Min(MH - 1, Mathf.FloorToInt((b.max.z - MZ0) / Cell));
                for (int iz = z0; iz <= z1; iz++) for (int ix = x0; ix <= x1; ix++) { int k = ix + iz * MW; if (mask[k] == 0) continue; float h = hmap[k]; if (b.min.y < h + 2.1f && b.max.y > h + 0.45f) mask[k] = 0; }
            }
            s_Mask = mask; s_Hmap = hmap;
            if (store && place != null) { place.mask = mask; place.maskX0 = MX0; place.maskZ0 = MZ0; place.maskCell = Cell; place.maskW = MW; place.maskH = MH; WriteMaskPng(mask, inWalk); }
            int open = 0; foreach (var m in mask) open += m; Debug.Log("S15B mask open cells " + open + " = " + (open * Cell * Cell).ToString("F0") + " m2");
        }

        static void WriteMaskPng(byte[] mask, bool[] inWalk)
        {
            var t = new Texture2D(MW, MH, TextureFormat.RGB24, false);
            for (int i = 0; i < mask.Length; i++) t.SetPixel(i % MW, i / MW, mask[i] == 1 ? new Color(0.3f, 0.8f, 0.4f) : inWalk[i] ? new Color(0.8f, 0.3f, 0.3f) : new Color(0.15f, 0.15f, 0.15f));
            File.WriteAllBytes("D:/repos/scratchbuild/steam15b/mask.png", t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
        }

        // ---- fences at every walk edge that has nothing standing there
        static void Fences(Transform root, List<Wk> walks, string fence, string factWall)
        {
            BakeMask(root, walks, null, false);
            var fz = Group(root, "EdgeFences"); var hm = s_Hmap; var bl = s_Blockers;
            var inW = new bool[MW * MH];
            foreach (var w in walks) for (int iz = 0; iz < MH; iz++) for (int ix = 0; ix < MW; ix++) { float x = MX0 + (ix + 0.5f) * Cell, z = MZ0 + (iz + 0.5f) * Cell; if (x >= w.x0 && x <= w.x1 && z >= w.z0 && z <= w.z1) inW[ix + iz * MW] = true; }
            Func<int, int, bool> InW = (ix, iz) => ix >= 0 && iz >= 0 && ix < MW && iz < MH && inW[ix + iz * MW];
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            var runs = new Dictionary<string, List<int>>(); int uncovered = 0;
            for (int iz = 0; iz < MH; iz++) for (int ix = 0; ix < MW; ix++)
            {
                if (!inW[ix + iz * MW]) continue;
                int di = 0;
                foreach (var d in dirs)
                {
                    di++;
                    if (InW(ix + d.x, iz + d.y)) continue;
                    float h = hm[ix + iz * MW]; float x = MX0 + (ix + 0.5f) * Cell + d.x * 0.5f, z = MZ0 + (iz + 0.5f) * Cell + d.y * 0.5f; var p = new Vector3(x, h + 1.0f, z);
                    bool cov = false; foreach (var b in bl) if (b.Contains(p)) { cov = true; break; }
                    if (cov) continue;
                    uncovered++;
                    bool onRamp = false; foreach (var w in walks) if (w.name == "Ramp" && x > w.x0 - 0.6f && x < w.x1 + 0.6f && z >= w.z0 - 0.01f && z <= w.z1 + 0.01f) onRamp = true;
                    if (onRamp) continue;
                    string key = di + ":" + (d.x != 0 ? ix.ToString() : iz.ToString()) + ":" + Mathf.RoundToInt(h * 10);
                    if (!runs.ContainsKey(key)) runs[key] = new List<int>(); runs[key].Add(d.x != 0 ? iz : ix);
                }
            }
            int placed = 0;
            foreach (var kv in runs)
            {
                var f = kv.Key.Split(':'); int di = int.Parse(f[0]) - 1, line = int.Parse(f[1]); float h = int.Parse(f[2]) / 10f; var d = dirs[di];
                var l = kv.Value; l.Sort(); int a = l[0], prev = l[0];
                for (int i = 1; i <= l.Count; i++)
                {
                    if (i < l.Count && l[i] <= prev + 2) { prev = l[i]; continue; }
                    float u0 = a * Cell, u1 = (prev + 1) * Cell;
                    if (u1 - u0 >= 0.7f)
                    {
                        float off = 0.5f; bool alongZ = d.x != 0;
                        float c = alongZ ? MX0 + (line + 0.5f) * Cell + d.x * (Cell * 0.5f + off) : MZ0 + (line + 0.5f) * Cell + d.y * (Cell * 0.5f + off);
                        Vector3 pa = alongZ ? new Vector3(c, h, MZ0 + u0) : new Vector3(MX0 + u0, h, c), pb = alongZ ? new Vector3(c, h, MZ0 + u1) : new Vector3(MX0 + u1, h, c);
                        bool yard = (pa.x < 9.4f && pb.x < 9.4f) && h < 0.5f;
                        RunPieces(yard ? factWall : fence, pa, pb, fz, "Edge", h > 0.5f ? 0.45f : 1f); placed++;
                    }
                    if (i < l.Count) { a = l[i]; prev = l[i]; }
                }
            }
            Debug.Log("S15B uncovered edge cells " + uncovered + " fence runs " + placed);
        }

        // ---- sky, light, haze, film
        static void Look(Transform root)
        {
            var sun = new GameObject("Sun"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.shadows = LightShadows.None; l.color = new Color(1f, 0.80f, 0.58f); l.intensity = 1.55f;
            sun.transform.rotation = Quaternion.Euler(11f, 40f, 0f); sun.transform.SetParent(root, false); RenderSettings.sun = l;
            var sky = SkyMaterial(Quaternion.Euler(11f, 40f, 0f) * Vector3.back);
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.58f, 0.68f); RenderSettings.ambientEquatorColor = new Color(0.66f, 0.54f, 0.46f); RenderSettings.ambientGroundColor = new Color(0.30f, 0.25f, 0.21f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = new Color(0.86f, 0.70f, 0.56f); RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 190f;
            // the Phase 12 sunset film recipe (Town12Builder.Profile kind 1), as our own profile asset
            string pp = Own + "Steam15_Film.asset"; AssetDatabase.DeleteAsset(pp);
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, pp);
            var tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var bloom = p.Add<Bloom>(); bloom.threshold.Override(0.85f); bloom.intensity.Override(0.7f); bloom.scatter.Override(0.7f); bloom.tint.Override(new Color(1f, 0.9f, 0.82f)); bloom.highQualityFiltering.Override(false);
            var grade = p.Add<ColorAdjustments>(); grade.postExposure.Override(0.45f); grade.contrast.Override(5f); grade.saturation.Override(8f);
            var wb = p.Add<WhiteBalance>(); wb.temperature.Override(16f); wb.tint.Override(2f);
            var smh = p.Add<ShadowsMidtonesHighlights>(); smh.shadows.Override(new Vector4(0.86f, 0.95f, 1.22f, 0.08f)); smh.highlights.Override(new Vector4(1.12f, 1.0f, 0.84f, 0f));
            var vig = p.Add<Vignette>(); vig.intensity.Override(0.16f); vig.smoothness.Override(0.45f);
            foreach (var c in p.components) AssetDatabase.AddObjectToAsset(c, p);
            EditorUtility.SetDirty(p);
            var vg = new GameObject("FilmLook"); vg.transform.SetParent(root, false); var vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 10; vol.sharedProfile = p;
        }

        // our own sky: a late-afternoon gradient cubemap made in code (64 px faces), warm horizon, soft lilac top, a low sun glow
        static Material SkyMaterial(Vector3 toSun)
        {
            string cp = Own + "Textures/Steam15_Sky.asset"; Directory.CreateDirectory(Own + "Textures"); AssetDatabase.DeleteAsset(cp);
            var cm = new Cubemap(64, TextureFormat.RGB24, false); cm.name = "Steam15_Sky";
            Func<Vector3, Color> col = d =>
            {
                d.Normalize(); float e = d.y; Color hz = new Color(1f, 0.74f, 0.50f), mid = new Color(0.90f, 0.62f, 0.52f), top = new Color(0.42f, 0.46f, 0.68f), low = new Color(0.50f, 0.40f, 0.33f);
                Color c = e >= 0 ? (e < 0.3f ? Color.Lerp(hz, mid, e / 0.3f) : Color.Lerp(mid, top, Mathf.Clamp01((e - 0.3f) / 0.7f))) : Color.Lerp(hz * 0.8f, low, Mathf.Clamp01(-e * 3f));
                float g = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, toSun.normalized)), 24f); c += new Color(1f, 0.7f, 0.35f) * g * 0.55f;
                float sd = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(d, toSun.normalized)), 900f); c += new Color(1f, 0.95f, 0.8f) * sd * 2f;
                return c;
            };
            for (int f = 0; f < 6; f++)
            {
                var px = new Color[64 * 64];
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
                {
                    float u = (x + 0.5f) / 32f - 1f, v = (y + 0.5f) / 32f - 1f; Vector3 d;
                    switch ((CubemapFace)f) { case CubemapFace.PositiveX: d = new Vector3(1, v, -u); break; case CubemapFace.NegativeX: d = new Vector3(-1, v, u); break; case CubemapFace.PositiveY: d = new Vector3(u, 1, v); break; case CubemapFace.NegativeY: d = new Vector3(u, -1, -v); break; case CubemapFace.PositiveZ: d = new Vector3(u, v, 1); break; default: d = new Vector3(-u, v, -1); break; }
                    px[x + y * 64] = col(d);
                }
                cm.SetPixels(px, (CubemapFace)f);
            }
            cm.Apply(false, true); AssetDatabase.CreateAsset(cm, cp);
            string mp = Own + "Materials/Steam15_Sky.mat"; AssetDatabase.DeleteAsset(mp);
            var m = new Material(Shader.Find("Skybox/Cubemap")); m.SetTexture("_Tex", cm); AssetDatabase.CreateAsset(m, mp); return m;
        }

        // ---- steam from chimneys and pipes, warm lamp glows, the three refuel stations
        static void Steam(Transform root, List<Transform> stations, bool tanks)
        {
            string smoke = Pack + "Prefabs/VFX/Smoke.prefab", steam = Pack + "Prefabs/VFX/Steam.prefab";
            var fx = Group(root, "Steam");
            foreach (var t in root.GetComponentsInChildren<Transform>(true).ToList())
            {
                if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue; var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject); if (src == null) continue;
                if (src.name.StartsWith("Factory_Chimney_")) { var b = RB(t); Place(smoke, new Vector3(b.center.x, b.max.y, b.center.z), Quaternion.identity, Vector3.one, fx, "ChimneySmoke"); }
            }
            int hc = 0;
            foreach (var h in s_Houses) { if (hc++ % 2 != 0) continue; foreach (Transform c in h.holder) if (c.name.StartsWith("Chimney_02")) { var b = RB(c); Place(steam, new Vector3(b.center.x, b.max.y, b.center.z), Quaternion.identity, Vector3.one, fx, "HouseSteam"); break; } }
            // glows on every lamp post (a crossed pair of soft additive quads: no lights, no shadows)
            var glowMat = GlowMat(); var gmesh = GlowMesh(); var gl = Group(root, "Glows"); int n = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true).ToList())
            {
                if (t == null || !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue; var src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject); if (src == null || !src.name.StartsWith("Lamppost_")) continue;
                var b = RB(t); Piece(gl, "Glow", gmesh, glowMat, new Vector3(b.center.x, b.max.y - 0.55f, b.center.z), Vector3.one * 2.6f); n++;
            }
            Debug.Log("S15B glows " + n);
            // refuel stations: pipes, gear, hydrant, the pack's steam particle (played once on E), and a tank of our own (stage 4)
            string pipe = Find("Pipes_v1_01", "Prefabs"), gear = Find("Gear_02", "Prefabs"), hyd = Find("Hydrant_01", "Prefabs");
            var copper = Mat("Steam15_Copper", new Color(0.46f, 0.27f, 0.17f), 0.5f, 0.4f); var brass = Mat("Steam15_Brass", new Color(0.72f, 0.54f, 0.22f), 0.8f, 0.45f);
            Mesh tankMesh = null, bandMesh = null, capMesh = null;
            if (tanks)
            {
                tankMesh = Lathe("Steam15_Tank", new float[] { 0.0f, 0.0f, 0.56f, 0.0f, 0.66f, 0.08f, 0.66f, 1.78f, 0.58f, 1.96f, 0.38f, 2.14f, 0.14f, 2.22f, 0.0f, 2.24f }, 28);
                bandMesh = Lathe("Steam15_TankBand", new float[] { 0.665f, -0.05f, 0.72f, -0.03f, 0.72f, 0.03f, 0.665f, 0.05f }, 28);
                capMesh = Lathe("Steam15_TankGauge", new float[] { 0.0f, 0.0f, 0.2f, 0.0f, 0.22f, 0.03f, 0.2f, 0.06f, 0.0f, 0.06f }, 20);
            }
            var stationsRoot = Group(root, "Refuel");
            var pos = new[] { new Vector3(30.8f, 0, 1.6f), new Vector3(27.0f, 0, 21.0f), new Vector3(12.6f, 0, 9.2f) };   // 15C: square, forecourt, factory gate: well apart
            for (int i = 0; i < 3; i++)
            {
                var st = new GameObject("RefuelStation_" + (i + 1)).transform; st.SetParent(stationsRoot, false); st.position = pos[i]; stations.Add(st);
                var rf = st.gameObject.AddComponent<Steam15Refuel>(); rf.stationId = "s" + (i + 1);
                PlaceB(hyd, pos[i] + new Vector3(1.05f, 0, 0.2f), 0.1f, Quaternion.identity, st, "Hydrant");
                PlaceB(pipe, pos[i] + new Vector3(-0.85f, 0, 0.1f), 0.1f, Quaternion.identity, st, "Pipe");
                var gearObj = PlaceB(gear, pos[i] + new Vector3(0f, 0, -0.95f), 0.5f, Quaternion.Euler(90, 0, 0), st, "Gear"); if (gearObj != null) { var sp = gearObj.AddComponent<Steam15Spin>(); sp.axis = Vector3.up; sp.degreesPerSecond = 14f * (i % 2 == 0 ? 1 : -1); }
                float topY = 1.5f;
                if (tanks)
                {
                    Piece(st, "Tank", tankMesh, copper, new Vector3(0, 0.1f, 0), Vector3.one);
                    foreach (float y in new[] { 0.5f, 1.1f, 1.7f }) Piece(st, "Band", bandMesh, brass, new Vector3(0, 0.1f + y, 0), Vector3.one);
                    Piece(st, "Gauge", capMesh, brass, new Vector3(0, 1.3f, -0.66f), Vector3.one, Quaternion.Euler(-90, 0, 0));
                    topY = 2.5f;
                }
                var pf = Prefab(steam); var puff = (GameObject)PrefabUtility.InstantiatePrefab(pf, st); puff.name = "Puff"; puff.transform.position = pos[i] + new Vector3(0, topY, 0);
                foreach (var ps in puff.GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.loop = false; m.playOnAwake = false; PrefabUtility.RecordPrefabInstancePropertyModifications(ps); }
                rf.puff = puff.GetComponent<ParticleSystem>() ?? puff.GetComponentInChildren<ParticleSystem>(true);
            }
        }

        static Material GlowMat()
        {
            string tp = Own + "Textures/Steam15_Glow.png"; Directory.CreateDirectory(Own + "Textures");
            if (!File.Exists(tp))
            {
                var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f; float a = Mathf.Clamp01(1f - d); a = a * a * a; t.SetPixel(x, y, new Color(1f, 0.78f, 0.45f, a)); }
                File.WriteAllBytes(tp, t.EncodeToPNG()); AssetDatabase.ImportAsset(tp);
            }
            var ti = (TextureImporter)AssetImporter.GetAtPath(tp); if (ti != null && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.maxTextureSize = 64; ti.SaveAndReimport(); }
            string mp = Own + "Materials/Steam15_Glow.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find("Mobile/Particles/Additive")); AssetDatabase.CreateAsset(m, mp); }
            m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp); EditorUtility.SetDirty(m); return m;
        }

        static Mesh GlowMesh()
        {
            var m = new Mesh { name = "Steam15_Glow" }; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            for (int k = 0; k < 2; k++)
            {
                float a = k * Mathf.PI / 2f; var r = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.5f; int o = v.Count;
                v.Add(-r + Vector3.down * 0.5f); v.Add(r + Vector3.down * 0.5f); v.Add(r + Vector3.up * 0.5f); v.Add(-r + Vector3.up * 0.5f);
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                tr.AddRange(new[] { o, o + 2, o + 1, o, o + 3, o + 2, o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds(); Directory.CreateDirectory(Own + "Meshes"); AssetDatabase.DeleteAsset(Own + "Meshes/Steam15_Glow.asset"); AssetDatabase.CreateAsset(m, Own + "Meshes/Steam15_Glow.asset"); return m;
        }

        // ---- stage 3: baked lighting at small sizes: indirect light and sky occlusion into at most two 1024 atlases (about 1 texel per metre); the big transport meshes stay off the atlases and read the probes
        static void BakeLighting(UnityEngine.SceneManagement.Scene sc, Transform root)
        {
            int flagged = 0, skipped = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.name; bool big = false; for (var t = r.transform; t != null && t != root; t = t.parent) if (t.name == "Skyline" || t.name == "Box2c" || t.name.StartsWith("Airship") || t.name.StartsWith("Steam_Locomotive") || t.name.StartsWith("Railcar") || t.name.StartsWith("Locomotive_Trailer") || t.name.StartsWith("Glow") || t.name == "Glows" || t.name == "Steam" || t.name == "Refuel") big = true;
                var mf = r.GetComponent<MeshFilter>(); bool uv2 = mf != null && mf.sharedMesh != null && mf.sharedMesh.uv2 != null && mf.sharedMesh.uv2.Length > 0;
                if (big || !uv2) { skipped++; continue; }
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic); flagged++;
            }
            Debug.Log("S15B bake: static for GI " + flagged + ", left to probes/dynamic " + skipped);
            foreach (var l in root.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Directional) l.lightmapBakeType = LightmapBakeType.Mixed;
            var ls = new LightingSettings { lightmapper = LightingSettings.Lightmapper.ProgressiveCPU, mixedBakeMode = MixedLightingMode.IndirectOnly, bakedGI = true, realtimeGI = false, autoGenerate = false,
                lightmapResolution = 1.0f, lightmapMaxSize = 1024, lightmapPadding = 2, directSampleCount = 16, indirectSampleCount = 48, environmentSampleCount = 64, maxBounces = 2, ao = false, lightmapCompression = LightmapCompression.NormalQuality };
            AssetDatabase.DeleteAsset(Own + "Steam15_LightingSettings.lighting"); AssetDatabase.CreateAsset(ls, Own + "Steam15_LightingSettings.lighting");
            Lightmapping.lightingSettings = ls;
            Lightmapping.Clear();
            bool ok = Lightmapping.Bake();
            EditorSceneManager.SaveScene(sc, ScenePath);
            var lm = LightmapSettings.lightmaps; long bytes = 0; var sizes = new List<string>();
            foreach (var d in lm) { if (d.lightmapColor != null) { sizes.Add(d.lightmapColor.width + "x" + d.lightmapColor.height); bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(d.lightmapColor); } }
            Debug.Log("S15B bake done ok=" + ok + " atlases=" + lm.Length + " [" + string.Join(",", sizes) + "] runtime bytes " + bytes);
        }

        // ---- stage 3: light probes along the walks (the big transport pieces and the characters take their light from them)
        static void Probes(Transform root)
        {
            var g = new GameObject("LightProbes"); g.transform.SetParent(root, false); var lp = g.AddComponent<LightProbeGroup>(); var pts = new List<Vector3>();
            foreach (var w in Walks(5.1f, 0.2f)) for (float x = w.x0 + 1f; x < w.x1; x += 8f) for (float z = w.z0 + 1f; z < w.z1; z += 8f) { float h = w.H(z); pts.Add(new Vector3(x, h + 1.0f, z)); if (w.name != "Ramp") pts.Add(new Vector3(x, h + 4.5f, z)); }
            lp.probePositions = pts.ToArray(); Debug.Log("S15B probes " + pts.Count);
        }
    }
}
