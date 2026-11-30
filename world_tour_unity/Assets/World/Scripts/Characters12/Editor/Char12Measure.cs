// Phase 12.1 r5 (CHAR12e): measurements of the new-look characters in the editor, without a build: the TESTER 12.1 checks (planted feet, the run's soles,
// Bellatrix's paws, knees through skirts, bottoms through the raincoat, proportions, the clog's length, the sit's lowest point), shared by the edit-mode
// tests (WorldTour.World.Characters12.Tests) and the batch probe:
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod WorldTour.World.Characters12.EditorTools.Char12Measure.Probe -quit
// Every number is logged as a WT_C12E_ line.
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12.EditorTools
{
    public static class Char12Measure
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F(float v) { return v.ToString("0.###", Inv); }

        // ---------------------------------------------------------------- spawning and posing

        /// <summary>A prefab from Art12/Characters/Prefabs at the origin facing +z, shaped and built (edit mode: Apply builds at once).</summary>
        public static GameObject Spawn(string name, AvatarLook look = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Char12Builder.PrefabDir + "/" + name + ".prefab");
            if (prefab == null) return null;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var body = g.GetComponent<Char12Body>();
            body.EnsureShape();
            if (look != null) body.Apply(look); else body.Rebuild();
            Animator an = g.GetComponentInChildren<Animator>(true);
            if (an != null && an.runtimeAnimatorController != null) { an.cullingMode = AnimatorCullingMode.AlwaysAnimate; an.applyRootMotion = false; }
            return g;
        }

        public static Transform Bone(GameObject g, string n) { foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        /// <summary>A person frozen at normalised time <paramref name="t"/> of the Move blend tree at <paramref name="speed"/>, then the body's own after-Animator pass.</summary>
        public static void PoseMove(GameObject g, float speed, float t)
        {
            Animator an = g.GetComponentInChildren<Animator>(true);
            if (an == null || an.runtimeAnimatorController == null) return;
            an.SetFloat("Speed", speed);
            an.Play("Move", 0, t);
            an.Update(0f);
            g.GetComponent<Char12Body>().PostAnimate();
        }

        /// <summary>The posed mesh in world space (the renderer's lossy scale applied, as Char12Look's stills).</summary>
        public static Vector3[] Posed(Char12Body body, Mesh into)
        {
            SkinnedMeshRenderer smr = body.Renderer;
            smr.BakeMesh(into, true);
            Vector3[] v = into.vertices;
            Transform tr = smr.transform;
            Vector3 s = tr.lossyScale; Quaternion r = tr.rotation; Vector3 p = tr.position;
            for (int i = 0; i < v.Length; i++) v[i] = p + r * Vector3.Scale(v[i], s);
            return v;
        }

        /// <summary>The bone that moves each vertex most (Unity keeps the weights sorted, the first is the largest).</summary>
        public static string[] Dominant(Char12Body body)
        {
            BoneWeight[] w = body.Mesh.boneWeights;
            Transform[] bones = body.Renderer.bones;
            var o = new string[w.Length];
            for (int i = 0; i < w.Length; i++) { int k = w[i].boneIndex0; o[i] = k >= 0 && k < bones.Length && bones[k] != null ? bones[k].name : "?"; }
            return o;
        }

        public sealed class Stats
        {
            public readonly List<float> V = new List<float>();
            public void Add(float x) { V.Add(x); }
            public float P(float q) { if (V.Count == 0) return float.NaN; var s = new List<float>(V); s.Sort(); return s[Mathf.Clamp((int)(q * (s.Count - 1)), 0, s.Count - 1)]; }
            public float Min { get { return P(0f); } }
            public float Max { get { return P(1f); } }
        }

        // ---------------------------------------------------------------- the Star walking and running

        public static readonly List<float> LastSoleGaps = new List<float>();
        public struct Gait { public float ToeP10L, ToeP10R, ToeP20L, ToeP20R, SoleMin, SoleMax, Cadence; }

        /// <summary>
        /// A person moving straight ahead at <paramref name="v"/> m/s for <paramref name="secs"/> s, time stepped at 1/60 s, the Animator played at the body's own
        /// cadence (as Char12Body.Update does in play mode), then its after-Animator pass. The planted toe speed (10th and 20th percentile of each toe's ground speed:
        /// a planted foot reads 0) and the lowest point of the posed mesh above the floor (every 6th frame), after a settling second.
        /// </summary>
        public static Gait Move(GameObject g, float v, float secs)
        {
            const float dt = 1f / 60f;
            var body = g.GetComponent<Char12Body>();
            Animator an = g.GetComponentInChildren<Animator>(true);
            body.ResetMotion();
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            an.SetFloat("Speed", v);
            an.Play("Move", 0, 0f);
            an.Update(0f);
            Transform[] toes = { Bone(g, "toes.l"), Bone(g, "toes.r") };
            Vector3[] last = { toes[0].position, toes[1].position };
            var st = new[] { new Stats(), new Stats() };
            Stats sole = new Stats();
            var m = new Mesh();
            float cad = body.CadenceAt(v);
            int frames = Mathf.RoundToInt(secs * 60f);
            for (int f = 0; f < frames; f++)
            {
                g.transform.position += Vector3.forward * v * dt;
                an.SetFloat("Speed", v);
                an.Update(dt * cad);
                body.PostAnimate(dt);
                bool settled = f > 60;
                for (int k = 0; k < 2; k++)
                {
                    Vector3 p = toes[k].position, q = last[k]; last[k] = p;
                    if (settled) st[k].Add(new Vector2(p.x - q.x, p.z - q.z).magnitude / dt);
                }
                if (settled && f % 6 == 0) { float mn = 9f; foreach (Vector3 x in Posed(body, m)) mn = Mathf.Min(mn, x.y); sole.Add(mn - g.transform.position.y); LastSoleGaps.Add(body.SoleGapNow()); }
            }
            Object.DestroyImmediate(m);
            return new Gait { ToeP10L = st[0].P(0.1f), ToeP10R = st[1].P(0.1f), ToeP20L = st[0].P(0.2f), ToeP20R = st[1].P(0.2f), SoleMin = sole.Min, SoleMax = sole.Max, Cadence = cad };
        }

        // ---------------------------------------------------------------- Bellatrix

        public struct DogRun { public float P20Max, P20Min; public float[] P20; public float MinY; }

        static readonly string[] PawEnds = { "Bone.019_end", "Bone.016_end", "Bone.010_end", "Bone.013_end" };

        /// <summary>Bellatrix driven nose first in a straight line at <paramref name="v"/> m/s (her pose reads the speed from her motion), stepped at 1/60 s: each paw's
        /// planted speed (20th percentile of its ground speed) after a settling second, and the lowest point of her mesh.</summary>
        public static DogRun Trot(GameObject g, float v, float secs)
        {
            const float dt = 1f / 60f;
            var bp = g.GetComponent<Bella12Pose>();
            var body = g.GetComponent<Char12Body>();
            bp.forceSit = 0f; bp.forceTrot = 0f; bp.trotPhase = -1f; bp.lookAt = Vector3.zero;
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.LookRotation(-Vector3.forward));   // her nose is -z of the root: nose to +z
            Transform[] paws = new Transform[4];
            for (int k = 0; k < 4; k++) paws[k] = Bone(g, PawEnds[k]);
            bp.Step(dt);
            Vector3[] last = new Vector3[4];
            for (int k = 0; k < 4; k++) last[k] = paws[k].position;
            var st = new[] { new Stats(), new Stats(), new Stats(), new Stats() };
            float minY = 9f;
            var m = new Mesh();
            int frames = Mathf.RoundToInt(secs * 60f);
            for (int f = 0; f < frames; f++)
            {
                g.transform.position += Vector3.forward * v * dt;
                bp.Step(dt);
                for (int k = 0; k < 4; k++) { Vector3 p = paws[k].position; if (f > 60) st[k].Add(new Vector2(p.x - last[k].x, p.z - last[k].z).magnitude / dt); last[k] = p; }
                if (f > 60 && f % 6 == 0) foreach (Vector3 x in Posed(body, m)) minY = Mathf.Min(minY, x.y);
            }
            Object.DestroyImmediate(m);
            var r = new DogRun { P20 = new float[4], P20Max = 0f, P20Min = 9f, MinY = minY };
            for (int k = 0; k < 4; k++) { r.P20[k] = st[k].P(0.2f); r.P20Max = Mathf.Max(r.P20Max, r.P20[k]); r.P20Min = Mathf.Min(r.P20Min, r.P20[k]); }
            return r;
        }

        /// <summary>Bellatrix sitting and looking up at a face close and high (the stage's forced sit): her lowest point, and which bones carry vertices under -1 cm.</summary>
        public static float Sit(GameObject g, out string below)
        {
            var bp = g.GetComponent<Bella12Pose>();
            var body = g.GetComponent<Char12Body>();
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            bp.forceTrot = 0f; bp.trotPhase = -1f; bp.forceSit = 1f;
            bp.lookAt = g.transform.position + new Vector3(-0.9f, 1.32f, 0.1f);
            for (int i = 0; i < 30; i++) bp.Step(1f / 60f);
            var m = new Mesh();
            Vector3[] v = Posed(body, m);
            string[] dom = Dominant(body);
            float minY = 9f; var n = new Dictionary<string, int>(); int lowI = 0;
            Vector3[] restV = body.Mesh.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                if (v[i].y < minY) lowI = i;
                minY = Mathf.Min(minY, v[i].y);
                if (v[i].y < -0.01f) { int c; n.TryGetValue(dom[i], out c); n[dom[i]] = c + 1; }
            }
            Object.DestroyImmediate(m);
            var sb = new StringBuilder();
            foreach (var kv in n) sb.Append(kv.Key).Append(':').Append(kv.Value).Append(',');
            below = sb.Length > 0 ? sb.ToString() : "none"; below += " lowestRestPos=" + restV[lowI].ToString("F3") + " bone=" + dom[lowI];
            bp.forceSit = 0f;
            return minY;
        }

        /// <summary>Bellatrix standing: withers (top of the body over the front legs) and chest to rump (pelvis, back and upper-leg vertices along her nose).</summary>
        public static Vector2 DogBody(GameObject g)
        {
            var bp = g.GetComponent<Bella12Pose>();
            var body = g.GetComponent<Char12Body>();
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            bp.forceSit = 0f; bp.forceTrot = 0f; bp.trotPhase = -1f;
            bp.Step(0f);
            var m = new Mesh();
            Vector3[] v = Posed(body, m);
            string[] dom = Dominant(body);
            Object.DestroyImmediate(m);
            var parts = new HashSet<string> { "Bone", "Bone.001", "Bone.017", "Bone.014", "Bone.008", "Bone.011" };
            Vector3 nose = -g.transform.forward;
            Transform fl = Bone(g, "Bone.017");
            float flz = Vector3.Dot(fl.position, nose);
            float front = -9f, back = 9f, withers = -9f;
            for (int i = 0; i < v.Length; i++)
            {
                if (!parts.Contains(dom[i])) continue;
                float z = Vector3.Dot(v[i], nose);
                front = Mathf.Max(front, z); back = Mathf.Min(back, z);
                if (Mathf.Abs(z - flz) < 0.08f) withers = Mathf.Max(withers, v[i].y);
            }
            return new Vector2(withers, front - back);
        }

        // ---------------------------------------------------------------- proportions

        public struct Props { public float Crown, Heads, HipJ, Knee, Wrist, Fingertips, MidThigh, Clog, SoleMin; }

        /// <summary>The Star (or any person) idle: crown (posed mesh), head (crown to the head bone at the chin), joints, fingertips, and the clog's length toe to heel
        /// (the left foot's vertices along her facing), as fractions of the crown height (Crown in metres).</summary>
        public static Props Proportions(GameObject g)
        {
            var body = g.GetComponent<Char12Body>();
            PoseMove(g, 0f, 0.3f);
            var m = new Mesh();
            Vector3[] v = Posed(body, m);
            string[] dom = Dominant(body);
            Object.DestroyImmediate(m);
            float crown = -9f, sole = 9f, finger = 9f, fmin = 9f, fmax = -9f;
            for (int i = 0; i < v.Length; i++)
            {
                crown = Mathf.Max(crown, v[i].y); sole = Mathf.Min(sole, v[i].y);
                string bn = dom[i];
                if (bn == "hand.l" || bn == "wrist.l" || bn.StartsWith("handslot.l")) finger = Mathf.Min(finger, v[i].y);
                if (bn == "foot.l" || bn == "toes.l") { fmin = Mathf.Min(fmin, v[i].z); fmax = Mathf.Max(fmax, v[i].z); }
            }
            float H = crown;
            float Y(string n) { Transform t = Bone(g, n); return t != null ? t.position.y : -1f; }
            float head = Y("head"), hip = Y("upperleg.l"), knee = Y("lowerleg.l");
            return new Props { Crown = H, Heads = H / Mathf.Max(0.01f, H - head), HipJ = hip / H, Knee = knee / H, Wrist = Y("wrist.l") / H, Fingertips = finger / H,
                               MidThigh = (hip + knee) * 0.5f / H, Clog = (fmax - fmin) / H, SoleMin = sole };
        }

        // ---------------------------------------------------------------- cloth: what shows through a skirt or a coat

        /// <summary>
        /// A small software z-buffer of the posed mesh seen from the front (<paramref name="side"/>: from her left), 3 mm pixels. Per pixel the nearest triangle's
        /// class (0 other, 1 bare leg: skin coloured and moved by a thigh or shin, 2 <paramref name="cloth"/>, 3 <paramref name="under"/>), and whether a class-2
        /// triangle of the cloth's near half covers the pixel. Returns the pixels where a bare leg is drawn in front of the cloth's near half (a knee through the skirt), and in
        /// <paramref name="underAbove"/> the pixels where the under-colour is the nearest thing above <paramref name="aboveY"/> (bottoms showing above a coat's hem).
        /// </summary>
        /// <summary>Which bones carry the under-colour pixels the last <see cref="Through"/> found above its height (diagnostics).</summary>
        public static string LastUnder = "";
        /// <summary>When set, the next <see cref="Through"/> writes its z-buffer classes there as a PNG (yellow: a hole), then clears it.</summary>
        public static string DebugPng;

        public static int Through(Char12Body body, Color skin, Color cloth, Color under, float aboveY, bool side, out int underAbove)
        {
            var m = new Mesh();
            Vector3[] v = Posed(body, m);
            Object.DestroyImmediate(m);
            Mesh src = body.Mesh;
            var cols = new List<Color32>(); src.GetColors(cols);
            int[] tri = src.GetTriangles(0);
            string[] dom = Dominant(body);
            Color32 cs = skin, cc = cloth, cu = under;
            bool Same(Color32 a, Color32 b) { return Mathf.Abs(a.r - b.r) <= 1 && Mathf.Abs(a.g - b.g) <= 1 && Mathf.Abs(a.b - b.b) <= 1; }
            var cls = new byte[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                bool leg = dom[i].StartsWith("upperleg") || dom[i].StartsWith("lowerleg");
                if (Same(cols[i], cs) && leg) cls[i] = 1;
                else if (Same(cols[i], cc)) cls[i] = 2;
                else if (Same(cols[i], cu)) cls[i] = 3;
            }
            Vector3 o = body.transform.position, fwd = body.transform.forward, right = body.transform.right;
            const float px = 0.003f, x0 = -0.45f, y0 = -0.05f;
            const int W = 300, Hh = 400;
            var depth = new float[W * Hh]; var who = new byte[W * Hh]; var clothHere = new bool[W * Hh]; var triAt = new int[W * Hh];
            for (int i = 0; i < depth.Length; i++) depth[i] = -9f;
            Vector3 Pw(Vector3 w) { Vector3 d = w - o; return side ? new Vector3(-Vector3.Dot(d, fwd), d.y, -Vector3.Dot(d, right)) : new Vector3(-Vector3.Dot(d, right), d.y, Vector3.Dot(d, fwd)); }
            Vector3 P(int i) { return Pw(v[i]); }
            // the near half of the cloth (in front of the body's middle, from the camera): a bare leg drawn in front of THAT is a leg through the cloth (a leg in front
            // of the far half, below a hem that swung up, is just a leg)
            Transform hipsT = null; foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) if (t.name == "hips") { hipsT = t; break; }
            float zc = (hipsT != null ? Pw(hipsT.position).z : 0f) + 0.01f;
            for (int t = 0; t + 2 < tri.Length; t += 3)
            {
                Vector3 a = P(tri[t]), b = P(tri[t + 1]), c = P(tri[t + 2]);
                byte k = cls[tri[t]] == cls[tri[t + 1]] && cls[tri[t]] == cls[tri[t + 2]] ? cls[tri[t]] : (byte)0;
                float ax = (a.x - x0) / px, ay = (a.y - y0) / px, bx = (b.x - x0) / px, by = (b.y - y0) / px, cx = (c.x - x0) / px, cy = (c.y - y0) / px;
                int ix0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx)))), ix1 = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(ax, Mathf.Max(bx, cx))));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy)))), iy1 = Mathf.Min(Hh - 1, Mathf.CeilToInt(Mathf.Max(ay, Mathf.Max(by, cy))));
                float den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy);
                if (Mathf.Abs(den) < 1e-9f) continue;
                for (int y = iy0; y <= iy1; y++)
                    for (int x = ix0; x <= ix1; x++)
                    {
                        float qx = x + 0.5f, qy = y + 0.5f;
                        float l0 = ((by - cy) * (qx - cx) + (cx - bx) * (qy - cy)) / den, l1 = ((cy - ay) * (qx - cx) + (ax - cx) * (qy - cy)) / den, l2 = 1f - l0 - l1;
                        if (l0 < 0f || l1 < 0f || l2 < 0f) continue;
                        float z = l0 * a.z + l1 * b.z + l2 * c.z;
                        int idx = y * W + x;
                        if (k == 2 && z > zc) clothHere[idx] = true;
                        if (z > depth[idx]) { depth[idx] = z; who[idx] = k; triAt[idx] = t; }
                    }
            }
            int through = 0; underAbove = 0;
            var ub = new Dictionary<string, int>();
            // a hole, not a hem: near cloth is also below this pixel in its column (the cloth goes on under the leg there)
            var colMin = new int[W];
            for (int x = 0; x < W; x++) { colMin[x] = int.MaxValue; for (int y = 0; y < Hh; y++) if (clothHere[y * W + x]) { colMin[x] = y; break; } }
            bool png = DebugPng != null;
            Texture2D tex = png ? new Texture2D(W, Hh, TextureFormat.RGB24, false) : null;
            for (int y = 0; y < Hh; y++)
                for (int x = 0; x < W; x++)
                {
                    int idx = y * W + x;
                    bool hole = who[idx] == 1 && clothHere[idx] && y > colMin[x] + 2;
                    if (hole) through++;
                    if (png) tex.SetPixel(x, y, hole ? Color.yellow : (who[idx] == 1 ? new Color(0.9f, 0.5f, 0.45f) : who[idx] == 2 ? (clothHere[idx] ? new Color(0.2f, 0.3f, 0.9f) : new Color(0.5f, 0.6f, 0.9f)) : who[idx] == 3 ? Color.green : (depth[idx] > -9f ? Color.grey : Color.white)));
                    if (who[idx] == 3 && y0 + (y + 0.5f) * px > aboveY) { underAbove++; string bn = dom[tri[triAt[idx]]]; int c; ub.TryGetValue(bn, out c); ub[bn] = c + 1; }
                }
            var sb = new StringBuilder();
            foreach (var kv in ub) sb.Append(kv.Key).Append(':').Append(kv.Value).Append(',');
            LastUnder = sb.ToString();
            if (png) { System.IO.File.WriteAllBytes(DebugPng, tex.EncodeToPNG()); Object.DestroyImmediate(tex); DebugPng = null; }
            return through;
        }

        // ---------------------------------------------------------------- the probe (batch)

        public static void Probe()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Char12Body.BlinksOff = true;
            var sb = new StringBuilder();
            void Log(string s) { Debug.Log(s); sb.AppendLine(s); }
            // the Star: proportions, walk, run
            GameObject star = Spawn("Star12", AvatarLook.NewSave());
            Props pr = Proportions(star);
            Log("WT_C12E_PROP H=" + F(pr.Crown) + " heads=" + F(pr.Heads) + " hipJ=" + F(pr.HipJ) + " knee=" + F(pr.Knee) + " wrist=" + F(pr.Wrist) + " fingertips=" + F(pr.Fingertips)
                + " midThigh=" + F(pr.MidThigh) + " clog=" + F(pr.Clog) + " clogM=" + F(pr.Clog * pr.Crown) + " soleMin=" + F(pr.SoleMin));
            {
                var sbody = star.GetComponent<Char12Body>();
                float keep = sbody.walkRate;
                bool keepLock = sbody.footLock;
                float keepLh = sbody.lockHeight;
                foreach (float lh in new[] { 0.012f })
                foreach (float wr in new[] { 1.2f, 1.4f })
                {
                    sbody.walkRate = wr; sbody.lockHeight = lh;
                    Gait gs = Move(star, 2f, 4f);
                    Log("WT_C12E_CADENCE lockHeight=" + F(lh) + " walkRate=" + F(wr) + " toeP10=" + F(gs.ToeP10L) + "/" + F(gs.ToeP10R) + " toeP20=" + F(gs.ToeP20L) + "/" + F(gs.ToeP20R));
                }
                float keepR = sbody.runRate;
                foreach (float rr in new[] { 1f })
                {
                    sbody.runRate = rr;
                    Gait gs = Move(star, 5f, 4f);
                    Log("WT_C12E_RUNRATE runRate=" + F(rr) + " toeP10=" + F(gs.ToeP10L) + "/" + F(gs.ToeP10R) + " toeP20=" + F(gs.ToeP20L) + "/" + F(gs.ToeP20R) + " soleMin=" + F(gs.SoleMin));
                }
                sbody.walkRate = keep; sbody.runRate = keepR; sbody.footLock = keepLock; sbody.lockHeight = keepLh;
            }
            foreach (float v in new[] { 2f, 3.2f, 5f })
            {
                Gait gt = Move(star, v, 5f);
                LastSoleGaps.Clear();
                Gait gt2 = Move(star, v, 2f); float sgMin = 9f, sgMax = -9f; foreach (float x in LastSoleGaps) { sgMin = Mathf.Min(sgMin, x); sgMax = Mathf.Max(sgMax, x); }
                Log("WT_C12E_SOLEGAP v=" + F(v) + " min=" + F(sgMin) + " max=" + F(sgMax) + " meshSoleMin=" + F(gt2.SoleMin) + " " + star.GetComponent<Char12Body>().DebugRun);
                Log("WT_C12E_GAIT v=" + F(v) + " cadence=" + F(gt.Cadence) + " toeP10=" + F(gt.ToeP10L) + "/" + F(gt.ToeP10R) + " toeP20=" + F(gt.ToeP20L) + "/" + F(gt.ToeP20R)
                    + " soleMin=" + F(gt.SoleMin) + " soleMax=" + F(gt.SoleMax));
            }
            // the walk's lean (hips to the base of the neck, from upright, side view) and the forearms (elbow angle at the back of the swing), over a walk cycle
            foreach (float upr in new[] { 0f, 6f })
            {
                star.GetComponent<Char12Body>().walkUpright = upr;
                float leanMax = 0f, leanAvg = 0f, elbowMin = 180f; int n = 0;
                Transform hips = Bone(star, "hips"), chest = Bone(star, "chest"), head = Bone(star, "head");
                Transform ua = Bone(star, "upperarm.l"), la = Bone(star, "lowerarm.l"), wr = Bone(star, "wrist.l");
                var lines = new StringBuilder();
                Transform kneeL = Bone(star, "lowerleg.l"), thighL = Bone(star, "upperleg.l"), footL = Bone(star, "foot.l");
                for (int k = 0; k < 16; k++)
                {
                    star.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    PoseMove(star, 2f, k / 16f);
                    Vector3 d = head.position - hips.position;
                    float lean = Mathf.Atan2(d.z, d.y) * Mathf.Rad2Deg;
                    Vector3 hc = chest.position - hips.position, ch = head.position - chest.position;
                    float knee = Vector3.Angle(thighL.position - kneeL.position, footL.position - kneeL.position);
                    lines.Append(k).Append(':').Append(F(lean)).Append('/').Append(F(Mathf.Atan2(hc.z, hc.y) * Mathf.Rad2Deg)).Append('/').Append(F(Mathf.Atan2(ch.z, ch.y) * Mathf.Rad2Deg))
                         .Append("/k").Append(F(knee)).Append("/hz").Append(F(hips.position.z - (footL.position.z + Bone(star, "foot.r").position.z) * 0.5f)).Append(' ');
                    leanMax = Mathf.Max(leanMax, lean); leanAvg += lean; n++;
                    if ((la.position - ua.position).z < 0f) elbowMin = Mathf.Min(elbowMin, Vector3.Angle(ua.position - la.position, wr.position - la.position));
                }
                Log("WT_C12E_WALKSHAPE leanAvgDeg=" + F(leanAvg / n) + " leanMaxDeg=" + F(leanMax) + " elbowMinBehindDeg=" + F(elbowMin) + " upright=" + F(star.GetComponent<Char12Body>().walkUpright));
                Log("WT_C12E_WALKPHASES phase:hipsToHead/hipsToChest/chestToHead/kneeL/hipsAheadOfFeet " + lines);
            }
            Object.DestroyImmediate(star);
            // skirts and the raincoat mid-stride: bare leg drawn in front of the cloth (front and side), bottoms above the coat's hem
            Color skin = AvatarColors.Skin(AvatarLook.NewSave().Skin);
            foreach (string id in new[] { "bottom:skirt", "bottom:pleated", "bottom:sparkleskirt", "bottom:tutu", "top:raincoat" })
            {
                AvatarLook l = AvatarLook.NewSave();
                bool coat = id.StartsWith("top:");
                if (coat) l.Top = new AvatarPick(id, 7, 0); else l.Bottom = new AvatarPick(id, 13, 0);
                GameObject g = Spawn("Star12", l);
                var body = g.GetComponent<Char12Body>();
                Color cloth = AvatarColors.Palette(coat ? 7 : 13), under = AvatarColors.Palette(l.Bottom.Color);
                Prop12 p = Prop12.Of(Body12.Girl);
                float coatHem = Mathf.Lerp(p.SeatY, p.KneeY, 0.9f) * Prop12.RootScale + 0.01f;
                int worst = 0, worstSide = 0, underMax = 0; string at = "";
                for (int k = 0; k < 16; k++)
                {
                    g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    PoseMove(g, k < 16 ? 2f : 0f, k / 16f);
                    int u1, u2;
                    int f = Through(body, skin, cloth, under, coat ? coatHem : 9f, false, out u1);
                    int s = Through(body, skin, cloth, under, coat ? coatHem : 9f, true, out u2);
                    if (f > worst) { worst = f; at = (k / 16f).ToString("0.###", Inv); }
                    worstSide = Mathf.Max(worstSide, s); underMax = Mathf.Max(underMax, Mathf.Max(u1, u2));
                }
                foreach (float ph in new[] { 0.3125f, 0.8125f })
                {
                    g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    PoseMove(g, 2f, ph);
                    int dd;
                    DebugPng = System.IO.Path.GetFullPath("../unity_team/wip_char12b/probe/zb_" + id.Replace(':', '_') + "_" + (ph * 16).ToString("0") + ".png");
                    Through(body, skin, cloth, under, coat ? coatHem : 9f, false, out dd);
                    // which bones carry the front-centre cloth at mid-thigh, and where the helpers are
                    {
                        Mesh mm = body.Mesh; var vv = mm.vertices; var bw = mm.boneWeights; var cl = new List<Color32>(); mm.GetColors(cl);
                        Color32 c32 = cloth; int best = -1; float bz = -9f;
                        Prop12 pq = Prop12.Of(Body12.Girl);
                        for (int i = 0; i < vv.Length; i++) if (cl[i].r == c32.r && cl[i].g == c32.g && cl[i].b == c32.b && Mathf.Abs(vv[i].x) < 0.01f && Mathf.Abs(vv[i].y - 0.4f * pq.H) < 0.02f && vv[i].z > bz) { bz = vv[i].z; best = i; }
                        Transform[] bb = body.Renderer.bones;
                        string wts = best < 0 ? "none" : bb[bw[best].boneIndex0].name + ":" + bw[best].weight0.ToString("0.00") + "," + bb[bw[best].boneIndex1].name + ":" + bw[best].weight1.ToString("0.00") + "," + bb[bw[best].boneIndex2].name + ":" + bw[best].weight2.ToString("0.00");
                        Transform hf = Bone(g, Char12Body.SkirtFName), hp = Bone(g, "hips");
                        Log("WT_C12E_CLOTHDBG id=" + id + " ph=" + F(ph) + " " + body.DebugCloth + " frontVert=" + wts + " bones=" + bb.Length + " helperF=" + (hf != null ? (hf.position - hp.position).ToString("F3") + " rot=" + hf.rotation.eulerAngles.ToString("F1") : "missing") + " hipsRot=" + hp.rotation.eulerAngles.ToString("F1"));
                    }
                }
                g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                PoseMove(g, 0f, 0.3f);
                int ui1, ui2; Through(body, skin, cloth, under, coat ? coatHem : 9f, false, out ui1); Through(body, skin, cloth, under, coat ? coatHem : 9f, true, out ui2);
                Log("WT_C12E_CLOTH id=" + id + " legThroughFrontPx=" + worst + "@" + at + " legThroughSidePx=" + worstSide + " underAboveHemPxWalk=" + underMax + " underAboveHemPxIdle=" + Mathf.Max(ui1, ui2) + " underBones=" + LastUnder);
                Object.DestroyImmediate(g);
            }
            // Bellatrix: body ratio, trot at the speeds DogFollower gives her, the forced sit
            GameObject dog = Spawn("Riff12");
            Vector2 db = DogBody(dog);
            Log("WT_C12E_DOGBODY withers=" + F(db.x) + " chestToRump=" + F(db.y) + " ratio=" + F(db.y / Mathf.Max(0.01f, db.x)));
            foreach (float v in new[] { 1.2f, 2f, 3.5f, 5f, 5.6f })
            {
                DogRun r = Trot(dog, v, 3f);
                Vector3 sd = Bella12Pose.Stride(v);
                Log("WT_C12E_DOGRUN v=" + F(v) + " strides=" + F(sd.x) + " duty=" + F(sd.y) + " sweep=" + F(sd.z) + " pawP20=" + F(r.P20[0]) + "/" + F(r.P20[1]) + "/" + F(r.P20[2]) + "/" + F(r.P20[3]) + " minY=" + F(r.MinY));
            }
            string below;
            float sit = Sit(dog, out below);
            Log("WT_C12E_DOGSIT minY=" + F(sit) + " below1cm=" + below);
            Object.DestroyImmediate(dog);
            Char12Body.BlinksOff = false;
            string outp = System.IO.Path.GetFullPath("../unity_team/wip_char12b/probe/c12e_probe.txt");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(outp));
            System.IO.File.WriteAllText(outp, sb.ToString());
            Debug.Log("WT_C12E_PROBE done " + outp);
        }
    }
}
