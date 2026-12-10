using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World.Gremlins13;
using WorldTour.World.Gremlins13.Editor;

namespace WorldTour.World.Stickers125.Editor
{
    /// <summary>
    /// Stage 12.5 (STICKERS), editor only: proposes the ten hidden stickers of every area from the scenes' own geometry and walk data (no scene is changed or saved) and writes
    /// <c>stickers125.json</c> (Assets/StreamingAssets). For each area: the solid triangles of every mesh renderer go in a <see cref="Stickers125TriWorld"/>; from a 0.75 m grid of floor she can stand on,
    /// horizontal rays look for wall surfaces 0.8 to 2 m away; a surface is a site when a 0.54 m square of it is flat (four corner rays hit the same plane), she can stand 1 m in front of it
    /// (open floor, reachable by the click walk's path finder), and the decal is FAIR: seen from the nearest walk-line point W with the real follow camera (the Cam12 numbers, standing and running) all five
    /// sample points of its quad are in front of the lens, on screen, unobstructed by any solid, the wall faces the lens, and it is outside the lens-to-her fade tube. Sites are kept 2.5 m from the spawn, the crew,
    /// the stage, the exit and the gremlin spots, picked 10 per area by farthest-point spreading (5 m apart, the hub 11 m; relaxed step by step when an area is tight, and reported). Deterministic.
    /// Run: Unity -batchmode -executeMethod WorldTour.World.Stickers125.Editor.Stickers125Spots.Propose -s125out &lt;file&gt; [-s125areas hub,coffee]
    /// </summary>
    public static class Stickers125Spots
    {
        public const string ScenesDir = "Assets/World/Scenes/";
        public const int PerArea = 10;
        public const float Size = 0.6f;

        /// <summary>How strict a site's view and surface must be. <see cref="Strict"/> first; <see cref="Loose"/> only when an area has fewer than ten strict sites (the log says so). The visibility test holds every sticker to Loose at least.</summary>
        public sealed class Rules
        {
            public float FlatTol = 0.035f, FlatDot = 0.985f, FaceDot = 0.35f, MinD = 1.5f, MaxD = 8f, X0 = 0.08f, X1 = 0.92f, Y0 = 0.14f, Y1 = 0.9f, Tube = 1.5f, Clear = 0.55f;
            public string Name = "strict"; public bool NeedRun = true; public float Step = 0.75f; public int Heights = 1; public float Reach = 2.0f; public float AvoidQ = 2.5f, AvoidS = 2.0f;
        }
        public static readonly Rules Strict = new Rules();
        public static readonly Rules Loose = new Rules { FlatTol = 0.06f, FlatDot = 0.97f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 10f, X0 = 0.1f, X1 = 0.9f, Y0 = 0.12f, Y1 = 0.9f, Tube = 1.2f, Clear = 0.5f, Name = "loose" };
        public static readonly Rules Wide = new Rules { FlatTol = 0.12f, FlatDot = 0.92f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 11f, X0 = 0.12f, X1 = 0.88f, Y0 = 0.12f, Y1 = 0.9f, Tube = 1.0f, Clear = 0.4f, Name = "wide", NeedRun = false, Step = 0.5f, Heights = 3, Reach = 2.6f };
        public static readonly Rules FloorRule = new Rules { FlatTol = 0.2f, FlatDot = 0.85f, FaceDot = 0.35f, MinD = 0.6f, MaxD = 16f, X0 = 0.08f, X1 = 0.92f, Y0 = 0.12f, Y1 = 0.9f, Tube = 1.0f, Clear = 0.3f, Name = "floor", NeedRun = false };
        /// <summary>Round 5: only when an area still has fewer than ten after Last (rooftop had nine): a little more room around doors, crew and the stage, the view band as in Last.</summary>
        public static readonly Rules Final = new Rules { FlatTol = 0.25f, FlatDot = 0.8f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 11f, X0 = 0.12f, X1 = 0.88f, Y0 = 0.1f, Y1 = 0.92f, Tube = 0.8f, Clear = 0.3f, Name = "final", NeedRun = false, Step = 0.35f, Heights = 5, Reach = 3.4f, AvoidQ = 1.6f, AvoidS = 1.3f };
        /// <summary>Round 6 (re-siting single stickers only): Last's bands loosened back a little, face and distance as in round 5, crew/stage/door rules still on in Candidates.</summary>
        public static readonly Rules Rescue = new Rules { FlatTol = 0.2f, FlatDot = 0.85f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 12f, X0 = 0.05f, X1 = 0.95f, Y0 = 0.08f, Y1 = 0.93f, Tube = 0.9f, Clear = 0.3f, Name = "rescue", NeedRun = false, Step = 0.4f, Heights = 4, Reach = 3f, AvoidQ = 2.0f, AvoidS = 1.6f };
        /// <summary>Round 7: the band the runtime test (Stickers125Hunt.VisRoutine) holds a sticker to: viewport x 0.03 to 0.97, y 0.05 to 0.95, face dot above 0.2 (0.15 here, as the offline camera is a model). The edit-mode test uses this, not the tighter generator bands.</summary>
        public static readonly Rules Runtime = new Rules { FlatTol = 0.2f, FlatDot = 0.85f, FaceDot = 0.2f, MinD = 0.6f, MaxD = 22f, X0 = 0.03f, X1 = 0.97f, Y0 = 0.05f, Y1 = 0.95f, Tube = 0.9f, Clear = 0.3f, Name = "runtime", NeedRun = false };
        /// <summary>Round 8: the bar a re-sited sticker must clear in the model, a margin above the runtime test (face above 0.3 against the test's 0.2, viewport x 0.1 to 0.9 against 0.03 to 0.97, y 0.1 to 0.9 against 0.05 to 0.95), from the stand lens and the run lens.</summary>
        public static readonly Rules Margin = new Rules { FlatTol = 0.2f, FlatDot = 0.85f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 12f, X0 = 0.1f, X1 = 0.9f, Y0 = 0.1f, Y1 = 0.9f, Tube = 1.2f, Clear = 0.3f, Name = "margin", NeedRun = false };
        public static readonly Rules Last = new Rules { FlatTol = 0.2f, FlatDot = 0.85f, FaceDot = 0.3f, MinD = 1.4f, MaxD = 11f, X0 = 0.12f, X1 = 0.88f, Y0 = 0.1f, Y1 = 0.92f, Tube = 0.9f, Clear = 0.3f, Name = "last", NeedRun = false, Step = 0.4f, Heights = 4, Reach = 3f, AvoidQ = 2.0f, AvoidS = 1.6f };

        [Serializable] public sealed class SpPose { public float x, z; }
        [Serializable] public sealed class SpSpot { public float x, z; }
        [Serializable] public sealed class Street125Json { public string venue; public SpPose gate, back, arrive, leave; public SpSpot[] spots; }
        [Serializable] sealed class Street125File { public Street125Json[] streets; }

        public sealed class Site
        {
            public Vector3 Q, N, Stand, Walk;
            public float Tilt, Score;
        }

        /// <summary>One area's scene numbers: the walk data, the camera, the solid triangles.</summary>
        public sealed class AreaWorld
        {
            public Stickers125Designs.Area Area;
            public Gremlins13Probe Probe;
            public Stickers125TriWorld World;
            public Vector3 CamOffset, CamOffsetRun;
            public float TiltStand, TiltRun, Fov = 44f;
            public readonly List<Vector3> Avoid = new List<Vector3>();
            public readonly List<Vector3[]> Lines = new List<Vector3[]>();
            public readonly List<Vector3> Crews = new List<Vector3>();   // Crew_1..3: E or a click within 2.5 m talks to them first, so no walk or stand point is within 3.0 m
            public readonly List<Vector3> Stages = new List<Vector3>();   // StageSpot: walking within 1.4 m of it offers the show, so no walk point or stand point is within 1.9 m
            public readonly List<Vector3> Doors = new List<Vector3>();   // every door, exit, gate, stall and street gate: nothing is stuck within 2.5 m of one (E would take the door)
            public readonly List<Vector3> Signs = new List<Vector3>();   // the hub's Text_ signs: walk targets for the plaza, park and streets
            public Street125Json Street;   // the venue's entry in streets125.json (gate, back, arrive, leave, spots)
            public bool Hub;
        }

        static uint Hash(float x, float z, int k) { unchecked { uint h = (uint)(Mathf.RoundToInt(x * 4f) * 73856093) ^ (uint)(Mathf.RoundToInt(z * 4f) * 19349663) ^ (uint)(k * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h; } }
        static float H01(float x, float z, int k) { return (Hash(x, z, k) % 10000) / 10000f; }
        static string N(float v) { return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture); }
        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        public static void Propose()
        {
            string outPath = null, only = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-s125out") outPath = args[i + 1]; if (args[i] == "-s125areas") only = args[i + 1]; }
            if (string.IsNullOrEmpty(outPath)) outPath = "Assets/StreamingAssets/stickers125.json";
            string json = Build(only == null ? null : only.Split(','));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
            Debug.Log("WT_STICK125_SPOTS wrote " + outPath + " bytes=" + json.Length);
        }


        // ---------- 12.5 part 2 (STICKFIX): every wall site that passes the runtime rule, written for hand picking ----------

        /// <summary>-s125areas "theater,arena", -s125out file: one line per flat wall spot (0.25 m grid of floor she can stand on, 16 directions, three heights) that is seen by the Runtime rule from its nearest walk point on both lenses: q, normal, stand, walk, Margin result, and the distances to gremlin spots, crew, doors and stages. No spacing or avoid filter: the caller picks.</summary>
        static float ArgF(string[] a, string k, float d) { for (int i = 0; i < a.Length - 1; i++) if (a[i] == k) return float.Parse(a[i + 1], CultureInfo.InvariantCulture); return d; }

        public static void Cands()
        {
            string outPath = null, only = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-s125out") outPath = args[i + 1]; if (args[i] == "-s125areas") only = args[i + 1]; }
            var sb = new StringBuilder();
            foreach (Stickers125Designs.Area da in AvailableAreas(only == null ? null : only.Split(',')))
            {
                Stickers125Designs.Area dd = da;
                Load(dd, w =>
                {
                    WalkLines(w);
                    Gremlins13Probe pr = w.Probe;
                    float b = pr.Bounds - 0.3f; int count = 0; var seen = new HashSet<long>();
                    Rules rl = Runtime;
                    for (float x = -b; x <= b; x += 0.25f)
                        for (float z = -b; z <= b; z += 0.25f)
                        {
                            var sp = new Vector3(x, 0f, z);
                            if (pr.Clearance(sp) < 0.3f) continue;
                            for (int k = 0; k < 16; k++)
                            {
                                float ang = k * 22.5f * Mathf.Deg2Rad;
                                var dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                                float t; Vector3 nrm;
                                if (!w.World.Raycast(new Vector3(x, 1f, z), dir, 2.2f, out t, out nrm)) continue;
                                if (t < 0.7f || Mathf.Abs(nrm.y) > 0.2f) continue;
                                Vector3 n = Flat(nrm).normalized;
                                if (Vector3.Dot(n, -dir) < 0.9f) continue;
                                foreach (float hy in new[] { 0.8f, 1.1f, 1.4f })
                                {
                                    Vector3 q = new Vector3(x + dir.x * t, hy, z + dir.z * t);
                                    long key = ((long)Mathf.RoundToInt(q.x * 4f) * 100000L + Mathf.RoundToInt(q.z * 4f)) * 16L + Mathf.RoundToInt(hy * 4f);
                                    if (!seen.Add(key)) continue;
                                    Vector3 right = Vector3.Cross(Vector3.up, n).normalized;
                                    bool flat = true; float minTt = 0.7f;
                                    foreach (Vector3 off in new[] { Vector3.zero, right * 0.27f + Vector3.up * 0.27f, -right * 0.27f + Vector3.up * 0.27f, right * 0.27f - Vector3.up * 0.27f, -right * 0.27f - Vector3.up * 0.27f })
                                    {
                                        Vector3 o = q + off + n * 0.7f; float tt; Vector3 nn;
                                        if (!w.World.Raycast(o, -n, 1.0f, out tt, out nn) || Mathf.Abs(tt - 0.7f) > rl.FlatTol || Vector3.Dot(nn, n) < rl.FlatDot) { flat = false; break; }
                                        minTt = Mathf.Min(minTt, tt);
                                    }
                                    if (!flat) continue;
                                    q += n * (0.7f - minTt);
                                    Vector3 stand;
                                    if (!PickStand(w, q, n, rl, true, out stand)) continue;
                                    Vector3 walk = NearestWalk(w, q);
                                    float dw = Vector3.Distance(Flat(q), walk);
                                    if (dw < rl.MinD || dw > rl.MaxD) continue;
                                    float s0 = Seen(w, walk, q, n, false, rl), s1 = Seen(w, walk, q, n, true, rl);
                                    if (s0 < 0.999f || s1 < 0.999f) continue;
                                    float m0 = Seen(w, walk, q, n, false, Margin), m1 = Seen(w, walk, q, n, true, Margin);
                                    float dg = 99f; foreach (Vector3 av in w.Avoid) dg = Mathf.Min(dg, Mathf.Min(Vector3.Distance(Flat(q), Flat(av)), Vector3.Distance(stand, Flat(av))));
                                    float dc = 99f; foreach (Vector3 c in w.Crews) dc = Mathf.Min(dc, Mathf.Min(Vector3.Distance(Flat(walk), c), Vector3.Distance(stand, c)));
                                    float dr = 99f; foreach (Vector3 d in w.Doors) dr = Mathf.Min(dr, Mathf.Min(Vector3.Distance(Flat(q), d), Vector3.Distance(stand, d)));
                                    float dst = 99f; foreach (Vector3 d in w.Stages) dst = Mathf.Min(dst, Mathf.Min(Vector3.Distance(walk, d), Vector3.Distance(stand, d)));
                                    sb.Append("{\"area\":\"").Append(dd.Id).Append("\",\"x\":").Append(N(q.x)).Append(",\"y\":").Append(N(q.y)).Append(",\"z\":").Append(N(q.z)).Append(",\"nx\":").Append(N(n.x)).Append(",\"nz\":").Append(N(n.z))
                                      .Append(",\"sx\":").Append(N(stand.x)).Append(",\"sz\":").Append(N(stand.z)).Append(",\"wx\":").Append(N(walk.x)).Append(",\"wz\":").Append(N(walk.z)).Append(",\"margin\":").Append(N(Mathf.Min(m0, m1)))
                                      .Append(",\"dg\":").Append(N(dg)).Append(",\"dc\":").Append(N(dc)).Append(",\"dr\":").Append(N(dr)).Append(",\"dst\":").Append(N(dst)).Append("}" + (char)10);
                                    count++;
                                }
                            }
                        }
                    if (Array.IndexOf(args, "-s125floor") >= 0)   // 12.5 part 3 (STICK3): decals lying on open ground (streets whose walls are out of her reach)
                    {
                        float fstep = ArgF(args, "-s125fstep", 0.5f), fdw = ArgF(args, "-s125fdw", 2f), fclr = ArgF(args, "-s125fclr", 0.7f);
                        for (float fx = -b; fx <= b; fx += fstep)
                            for (float fz = -b; fz <= b; fz += fstep)
                            {
                                var g = new Vector3(fx, 0f, fz);
                                if (pr.Clearance(g) < fclr || !pr.Reachable(g)) continue;
                                float ft; Vector3 fn;
                                if (!w.World.Raycast(new Vector3(fx, 2f, fz), Vector3.down, 4f, out ft, out fn) || fn.y < 0.97f) continue;
                                float gy = 2f - ft;
                                if (gy < -0.3f || gy > 0.4f) continue;
                                var q = new Vector3(fx, gy, fz);
                                Vector3 walk = NearestWalk(w, q);
                                float dw = Vector3.Distance(g, walk);
                                if (dw < fdw || dw > 12f) continue;
                                float f0 = Seen(w, walk, q, Vector3.up, false, FloorRule), f1 = Seen(w, walk, q, Vector3.up, true, FloorRule);
                                if (f0 < 0.999f || f1 < 0.999f) continue;
                                float dg = 99f; foreach (Vector3 av in w.Avoid) dg = Mathf.Min(dg, Vector3.Distance(g, Flat(av)));
                                float dc = 99f; foreach (Vector3 c in w.Crews) dc = Mathf.Min(dc, Mathf.Min(Vector3.Distance(Flat(walk), c), Vector3.Distance(g, c)));
                                float dr = 99f; foreach (Vector3 d in w.Doors) dr = Mathf.Min(dr, Vector3.Distance(g, d));
                                float dst = 99f; foreach (Vector3 d in w.Stages) dst = Mathf.Min(dst, Mathf.Min(Vector3.Distance(walk, d), Vector3.Distance(g, d)));
                                sb.Append("{\"area\":\"").Append(dd.Id).Append("\",\"floor\":1,\"x\":").Append(N(q.x)).Append(",\"y\":").Append(N(q.y)).Append(",\"z\":").Append(N(q.z)).Append(",\"nx\":0,\"nz\":0")
                                  .Append(",\"sx\":").Append(N(g.x)).Append(",\"sz\":").Append(N(g.z)).Append(",\"wx\":").Append(N(walk.x)).Append(",\"wz\":").Append(N(walk.z)).Append(",\"margin\":").Append(N(Mathf.Min(f0, f1)))
                                  .Append(",\"dg\":").Append(N(dg)).Append(",\"dc\":").Append(N(dc)).Append(",\"dr\":").Append(N(dr)).Append(",\"dst\":").Append(N(dst)).Append("}" + (char)10);
                                count++;
                            }
                    }
                    Debug.Log("WT_STICK125_CANDS area=" + dd.Id + " n=" + count + " lines=" + w.Lines.Count + " crews=" + w.Crews.Count + " avoid=" + w.Avoid.Count);
                });
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        }

        // ---------- round 6: re-site single stickers in an existing data file ----------

        static Site ToSite(S125Sticker k)
        {
            return new Site { Q = new Vector3(k.X, k.Y, k.Z), N = k.Ny > 0.5f ? Vector3.up : new Vector3(k.Nx, 0f, k.Nz), Stand = new Vector3(k.Sx, 0f, k.Sz), Walk = new Vector3(k.Wx, 0f, k.Wz), Tilt = k.Tilt };
        }

        /// <summary>-s125in the data to start from, -s125out the file to write, -s125fix "rec:7,club:3,rooftop:crew,festival:crew,rooftop:fill": n = move that sticker, crew = move every sticker whose stand or walk point is within 3 m of a crew member, fill = add stickers up to ten. Every other sticker stays exactly where it is.</summary>
        public static void Resite()
        {
            string inPath = null, outPath = null, fix = "";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-s125in") inPath = args[i + 1]; if (args[i] == "-s125out") outPath = args[i + 1]; if (args[i] == "-s125fix") fix = args[i + 1]; }
            if (string.IsNullOrEmpty(inPath) || string.IsNullOrEmpty(outPath)) { Debug.LogError("WT_STICK125_RESITE needs -s125in and -s125out"); return; }
            _margin = Array.IndexOf(args, "-s125margin") >= 0;
            Stickers125Data data = Stickers125Data.Parse(File.ReadAllText(inPath));
            var given = new Dictionary<string, List<Site>>();
            foreach (S125Area a in data.Areas) { var l = new List<Site>(); foreach (S125Sticker k in a.Stickers) l.Add(ToSite(k)); given[a.Id] = l; }
            var specs = new Dictionary<string, List<string>>();
            foreach (string part in fix.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split(':');
                if (kv.Length != 2) continue;
                if (!specs.ContainsKey(kv[0])) specs[kv[0]] = new List<string>();
                specs[kv[0]].Add(kv[1]);
            }
            foreach (Stickers125Designs.Area da in AvailableAreas(null))
            {
                if (!specs.ContainsKey(da.Id) || !given.ContainsKey(da.Id)) continue;
                List<Site> list = given[da.Id]; List<string> sp = specs[da.Id];
                Load(da, w => { WalkLines(w); ResiteIn(w, list, sp); });
            }
            string json = Build(null, given);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
            var cnt = new StringBuilder();
            foreach (var kvp in given) cnt.Append(kvp.Key).Append('=').Append(kvp.Value.Count).Append(' ');
            Debug.Log("WT_STICK125_RESITE wrote " + outPath + " bytes=" + json.Length + " counts: " + cnt);
        }

        static bool NearCrew(AreaWorld w, Site s)
        {
            foreach (Vector3 c in w.Crews) if (Vector3.Distance(Flat(s.Walk), c) < 3.0f || Vector3.Distance(Flat(s.Stand), c) < 3.0f) return true;
            return false;
        }

        static bool _margin;   // -s125margin 1: a re-site candidate must also clear the Margin rules from both lenses

        static void ResiteIn(AreaWorld w, List<Site> list, List<string> sp)
        {
            var move = new List<int>(); bool fill = false;
            foreach (string t in sp)
            {
                int n;
                if (t == "fill") fill = true;
                else if (t == "crew") { for (int i = 0; i < list.Count; i++) if (NearCrew(w, list[i]) && !move.Contains(i)) move.Add(i); }
                else if (int.TryParse(t, out n) && n >= 1 && n <= list.Count && !move.Contains(n - 1)) move.Add(n - 1);
            }
            Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " have=" + list.Count + " move=" + string.Join(",", move.ConvertAll(m => (m + 1).ToString()).ToArray()) + " fill=" + fill + " crew=" + w.Crews.Count);
            var cand = new List<Site>();
            foreach (Rules rl in new[] { Wide, Last, Final, Rescue })
                foreach (Site c in Candidates(w, rl)) { bool dup = false; foreach (Site u in cand) if (Vector3.Distance(u.Q, c.Q) < 0.8f) { dup = true; break; } if (!dup) cand.Add(c); }
            Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " candidates=" + cand.Count);
            var placed = new List<Site>();
            foreach (int idx in move)
            {
                Site old = list[idx]; Site best = null; float bd = float.MaxValue;
                foreach (Site c in cand)
                {
                    bool clash = false;
                    for (int i = 0; i < list.Count && !clash; i++) if (!move.Contains(i) && Vector3.Distance(list[i].Q, c.Q) < 0.9f) clash = true;
                    foreach (Site p in placed) if (Vector3.Distance(p.Q, c.Q) < 0.9f) clash = true;
                    if (clash) continue;
                    if (_margin && Seen(w, c.Walk, c.Q, c.N, false, Runtime) < 0.999f) continue;
                    if (_margin) { bool near2 = false; for (int i = 0; i < list.Count && !near2; i++) if (!move.Contains(i) && Vector3.Distance(Flat(list[i].Q), Flat(c.Q)) < 1.2f) near2 = true; foreach (Site p in placed) if (Vector3.Distance(Flat(p.Q), Flat(c.Q)) < 1.2f) near2 = true; if (near2) continue; }
                    float d = Vector3.Distance(Flat(c.Q), Flat(old.Q));
                    if (_margin && (Seen(w, c.Walk, c.Q, c.N, false, Margin) < 0.999f || Seen(w, c.Walk, c.Q, c.N, true, Margin) < 0.999f)) d += 100f;   // prefer a site with a margin over the runtime bar
                    if (d < bd) { bd = d; best = c; }
                }
                if (best == null) { Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " n=" + (idx + 1) + " NO SITE, kept"); placed.Add(old); continue; }
                Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " n=" + (idx + 1) + " from=" + N(old.Q.x) + ":" + N(old.Q.z) + " to=" + N(best.Q.x) + ":" + N(best.Q.z) + " moved=" + N(bd));
                list[idx] = best; placed.Add(best);
            }
            while (fill && list.Count < PerArea)
            {
                Site best = null; float bm = -1f;
                foreach (Site c in cand)
                {
                    float md = float.MaxValue;
                    foreach (Site k in list) md = Mathf.Min(md, Vector3.Distance(Flat(c.Q), Flat(k.Q)));
                    if (md < 0.9f) continue;
                    if (md > bm) { bm = md; best = c; }
                }
                if (best == null) { Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " fill: NO SITE at " + list.Count); break; }
                list.Add(best);
                Debug.Log("WT_STICK125_RESITE area=" + w.Area.Id + " n=" + list.Count + " added at=" + N(best.Q.x) + ":" + N(best.Q.z) + " apart=" + N(bm));
            }
        }


        // ---------- round 7: a failing sticker becomes a sibling of a passing one ----------
        // The runtime test measured what the real camera shows from each walk point, so a sticker is placed on the same wall a little beside a sticker that PASSED, with the same walk point (same camera), and a stand point shifted by the same amount. The offline view model is not used.

        static bool CleanSite(AreaWorld w, Site s)
        {
            foreach (Vector3 c in w.Crews) if (Vector3.Distance(Flat(s.Walk), c) < 3.0f || Vector3.Distance(Flat(s.Stand), c) < 3.0f) return false;
            foreach (Vector3 g in w.Stages) if (Vector3.Distance(Flat(s.Walk), g) < 2.4f || Vector3.Distance(Flat(s.Stand), g) < 2.4f) return false;
            if (!w.Hub) foreach (Vector3 d in w.Doors) if (Vector3.Distance(Flat(s.Walk), d) < 2.0f || Vector3.Distance(Flat(s.Stand), d) < 2.5f || Vector3.Distance(Flat(s.Q), d) < 2.6f) return false;
            return true;
        }

        /// <summary>The wall points beside neighbour s: along the wall by off metres and up or down by dy, flat under the whole decal, off every other sticker. Null when the wall is not there.</summary>
        static Site Sibling(AreaWorld w, Site s, float off, float dy, List<Site> others)
        {
            if (s.N.y > 0.5f) return null;
            Vector3 n = s.N; Vector3 t = Vector3.Cross(Vector3.up, n).normalized;
            Vector3 q = s.Q + t * off; q.y = Mathf.Clamp(s.Q.y + dy, 0.6f, 1.8f);
            float minTt = 9f;
            foreach (Vector3 o in new[] { Vector3.zero, t * 0.25f + Vector3.up * 0.25f, -t * 0.25f + Vector3.up * 0.25f, t * 0.25f - Vector3.up * 0.25f, -t * 0.25f - Vector3.up * 0.25f })
            {
                float tt; Vector3 nn;
                if (!w.World.Raycast(q + o + n * 0.7f, -n, 1.0f, out tt, out nn) || Mathf.Abs(tt - 0.7f) > 0.12f || Vector3.Dot(nn, n) < 0.95f) return null;
                minTt = Mathf.Min(minTt, tt);
            }
            q += n * (0.7f - minTt);
            foreach (Site o in others) if (Vector3.Distance(o.Q, q) < 0.9f) return null;
            Vector3 stand = s.Stand + t * off; stand.y = 0f;
            if (w.Probe.Clearance(stand) < 0.3f || !w.Probe.Reachable(stand)) return null;
            var r = new Site { Q = q, N = n, Stand = stand, Walk = s.Walk, Tilt = -s.Tilt };
            return CleanSite(w, r) ? r : null;
        }

        static Site FirstSibling(AreaWorld w, Site s, List<Site> others, float[] offs, float[] dys)
        {
            foreach (float dy in dys) foreach (float off in offs) { Site r = Sibling(w, s, off, dy, others); if (r != null) return r; }
            return null;
        }

        /// <summary>-s125in, -s125out, -s125fix "arena:6,club:3,club:4,theater:10,rooftop:fill". Only the named stickers change; fill adds up to ten.</summary>
        public static void Neighbour()
        {
            string inPath = null, outPath = null, fix = "";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) { if (args[i] == "-s125in") inPath = args[i + 1]; if (args[i] == "-s125out") outPath = args[i + 1]; if (args[i] == "-s125fix") fix = args[i + 1]; }
            if (string.IsNullOrEmpty(inPath) || string.IsNullOrEmpty(outPath)) { Debug.LogError("WT_STICK125_NEIGHBOUR needs -s125in and -s125out"); return; }
            Stickers125Data data = Stickers125Data.Parse(File.ReadAllText(inPath));
            var given = new Dictionary<string, List<Site>>();
            foreach (S125Area a in data.Areas) { var l = new List<Site>(); foreach (S125Sticker k in a.Stickers) l.Add(ToSite(k)); given[a.Id] = l; }
            var specs = new Dictionary<string, List<string>>();
            foreach (string part in fix.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split(':');
                if (kv.Length != 2) continue;
                if (!specs.ContainsKey(kv[0])) specs[kv[0]] = new List<string>();
                specs[kv[0]].Add(kv[1]);
            }
            foreach (Stickers125Designs.Area da in AvailableAreas(null))
            {
                if (!specs.ContainsKey(da.Id) || !given.ContainsKey(da.Id)) continue;
                List<Site> list = given[da.Id]; List<string> sp = specs[da.Id];
                Load(da, w => { WalkLines(w); NeighbourIn(w, list, sp); });
            }
            string json = Build(null, given);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
            var cnt = new StringBuilder();
            foreach (var kvp in given) cnt.Append(kvp.Key).Append('=').Append(kvp.Value.Count).Append(' ');
            Debug.Log("WT_STICK125_NEIGHBOUR wrote " + outPath + " bytes=" + json.Length + " counts: " + cnt);
        }

        static void NeighbourIn(AreaWorld w, List<Site> list, List<string> sp)
        {
            var move = new List<int>(); bool fill = false;
            foreach (string t in sp) { int n; if (t == "fill") fill = true; else if (int.TryParse(t, out n) && n >= 1 && n <= list.Count && !move.Contains(n - 1)) move.Add(n - 1); }
            var pass = new List<int>();   // the neighbours: not being moved, clear of crew, stage and doors
            for (int i = 0; i < list.Count; i++) if (!move.Contains(i) && CleanSite(w, list[i])) pass.Add(i);
            Debug.Log("WT_STICK125_NEIGHBOUR area=" + w.Area.Id + " have=" + list.Count + " move=" + string.Join(",", move.ConvertAll(m => (m + 1).ToString()).ToArray()) + " fill=" + fill + " clean_neighbours=" + pass.Count);
            float[] offs = { 1.4f, -1.4f, 2.0f, -2.0f, 1.0f, -1.0f, 2.6f, -2.6f };
            float[] dys = { 0f, 0.35f, -0.35f };
            foreach (int idx in move)
            {
                Site old = list[idx]; Site got = null; int from = -1;
                var order = new List<int>(pass); order.Sort((a, b) => Vector3.Distance(Flat(list[a].Q), Flat(old.Q)).CompareTo(Vector3.Distance(Flat(list[b].Q), Flat(old.Q))));
                var others = new List<Site>(); for (int i = 0; i < list.Count; i++) if (i != idx) others.Add(list[i]);
                foreach (int ni in order)
                {
                    got = FirstSibling(w, list[ni], others, offs, dys);
                    if (got != null) { from = ni; break; }
                }
                if (got == null) { Debug.Log("WT_STICK125_NEIGHBOUR area=" + w.Area.Id + " n=" + (idx + 1) + " NO SITE, kept"); continue; }
                list[idx] = got;
                Debug.Log("WT_STICK125_NEIGHBOUR area=" + w.Area.Id + " n=" + (idx + 1) + " from=" + N(old.Q.x) + ":" + N(old.Q.z) + " to=" + N(got.Q.x) + ":" + N(got.Q.z) + " beside=" + (from + 1) + " walk=" + N(got.Walk.x) + ":" + N(got.Walk.z));
            }
            while (fill && list.Count < PerArea)
            {
                Site best = null; float bm = -1f; int bi = -1;
                foreach (int ni in pass)
                    foreach (float dy in dys) foreach (float off in offs)
                    {
                        Site c = Sibling(w, list[ni], off, dy, list);
                        if (c == null) continue;
                        float md = float.MaxValue; foreach (Site k in list) md = Mathf.Min(md, Vector3.Distance(Flat(c.Q), Flat(k.Q)));
                        if (md > bm) { bm = md; best = c; bi = ni; }
                    }
                if (best == null) { Debug.Log("WT_STICK125_NEIGHBOUR area=" + w.Area.Id + " fill: NO SITE at " + list.Count); break; }
                list.Add(best);
                Debug.Log("WT_STICK125_NEIGHBOUR area=" + w.Area.Id + " n=" + list.Count + " added at=" + N(best.Q.x) + ":" + N(best.Q.z) + " beside=" + (bi + 1) + " apart=" + N(bm));
            }
        }

        [MenuItem("Tools/Stickers125/Propose spots (to the log)")]
        static void Menu() { Debug.Log(Build(null)); }

        /// <summary>The area ids that have a scene on disk (the extra streets only once their scenes exist).</summary>
        public static List<Stickers125Designs.Area> AvailableAreas(string[] only)
        {
            var l = new List<Stickers125Designs.Area>();
            foreach (Stickers125Designs.Area a in Stickers125Designs.Areas)
            {
                if (only != null && Array.IndexOf(only, a.Id) < 0) continue;
                if (File.Exists(ScenesDir + a.Scene + ".unity")) l.Add(a);
            }
            return l;
        }

        public static string Build(string[] only, Dictionary<string, List<Site>> given = null)
        {
            var sb = new StringBuilder();
            var used = new HashSet<string>();
            sb.Append("{\n  \"version\": 1,\n  \"note\": \"stage 12.5 hidden stickers (x, y, z in metres, nx and nz the wall's outward direction, sx and sz where she stands, wx and wz the walk-line point it was checked from), made by Stickers125Spots from the scenes' own geometry\",\n  \"coins\": 3,\n");
            var areas = new StringBuilder();
            List<Stickers125Designs.Area> list = AvailableAreas(only);
            for (int ai = 0; ai < list.Count; ai++)
            {
                Stickers125Designs.Area a = list[ai];
                List<Site> sites = given != null ? (given.ContainsKey(a.Id) ? given[a.Id] : new List<Site>()) : Solve(a);
                List<string> ids = Stickers125Designs.Ids(a.Theme, a.Street);
                areas.Append("    { \"id\": \"").Append(a.Id).Append("\", \"name\": \"").Append(a.Name).Append("\", \"theme\": \"").Append(a.Theme).Append("\", \"gift\": \"").Append(a.Gift).Append("\", \"giftName\": \"").Append(a.GiftName).Append("\", \"stickers\": [\n");
                for (int i = 0; i < sites.Count; i++)
                {
                    Site s = sites[i];
                    used.Add(ids[i]);
                    areas.Append("      { \"n\": ").Append(i + 1).Append(", \"design\": \"").Append(ids[i]).Append("\", \"x\": ").Append(N(s.Q.x)).Append(", \"y\": ").Append(N(s.Q.y)).Append(", \"z\": ").Append(N(s.Q.z))
                         .Append(", \"nx\": ").Append(N(s.N.x)).Append(", \"nz\": ").Append(N(s.N.z)).Append(s.N.y > 0.5f ? ", \"ny\": 1" : "").Append(", \"sx\": ").Append(N(s.Stand.x)).Append(", \"sz\": ").Append(N(s.Stand.z))
                         .Append(", \"wx\": ").Append(N(s.Walk.x)).Append(", \"wz\": ").Append(N(s.Walk.z)).Append(", \"vis\": 1, \"tilt\": ").Append(N(s.Tilt)).Append(" }").Append(i < sites.Count - 1 ? ",\n" : "\n");
                }
                areas.Append("    ] }").Append(ai < list.Count - 1 ? ",\n" : "\n");
            }
            sb.Append("  \"designs\": {\n");
            bool first = true;
            foreach (string[] t in Stickers125Designs.Themes)
                for (int i = 1; i < t.Length; i++)
                {
                    string id = "stk125_" + t[0] + "_" + t[i];
                    bool b = used.Contains(id + "_b");
                    if (!used.Contains(id) && !b) continue;
                    string nm = Stickers125Designs.NameOf(t[0], i - 1);
                    if (used.Contains(id)) { sb.Append(first ? "" : ",\n").Append("    \"").Append(id).Append("\": \"").Append(nm).Append("\""); first = false; }
                    if (b) { sb.Append(first ? "" : ",\n").Append("    \"").Append(id).Append("_b\": \"").Append(nm).Append("\""); first = false; }
                }
            sb.Append("\n  },\n  \"areas\": [\n").Append(areas).Append("  ]\n}\n");
            return sb.ToString();
        }

        // ---------- one area ----------

        /// <summary>Reads an area's scene (the walk data through the gremlin probe, then the scene itself for triangles and the camera) and closes it. Public for the visibility test.</summary>
        public static AreaWorld Load(Stickers125Designs.Area a, Action<AreaWorld> use)
        {
            var w = new AreaWorld { Area = a, Hub = a.Id == "hub" };
            if (!a.Street) w.Probe = Gremlins13Probe.Read(a.Id);   // opens and closes the scene itself
            Scene sc = EditorSceneManager.OpenScene(ScenesDir + a.Scene + ".unity", OpenSceneMode.Additive);
            try
            {
                if (a.Street)
                {
                    w.Probe = new Gremlins13Probe { Place = a.Id };   // a street scene is read with the probe's own (private) scene scan
                    typeof(Gremlins13Probe).GetMethod("Scan", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(w.Probe, new object[] { sc });
                }
                ScanDoors(w, sc);
                w.World = new Stickers125TriWorld();
                Vector3 offset = new Vector3(0f, 6.6f, -11.4f);
                foreach (GameObject root in sc.GetRootGameObjects())
                {
                    if (root.name == "Player" || root.name == "Riff") continue;
                    foreach (FollowCamera fc in root.GetComponentsInChildren<FollowCamera>(true)) { offset = fc.offset; Camera c = fc.GetComponent<Camera>(); if (c != null) w.Fov = c.fieldOfView; }
                    foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(false))
                    {
                        if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                        string rn = r.transform.root.name;
                        if (rn == "Player" || rn == "Riff") continue;
                        MeshFilter mf = r.GetComponent<MeshFilter>();
                        if (mf == null || mf.sharedMesh == null) continue;
                        w.World.Add(mf.sharedMesh, r.transform.localToWorldMatrix);
                    }
                }
                w.World.Build();
                Cam12.Preset p = Cam12.For(sc.name);
                w.CamOffset = Cam12.Scale(offset, p, 0f);
                w.CamOffsetRun = Cam12.Scale(offset, p, 1f);
                w.TiltStand = w.TiltRun = p.tilt;
                Debug.Log("WT_STICK125_SPOTS scene=" + sc.name + " triangles=" + w.World.Triangles + " bounds=" + w.Probe.Bounds + " spawn=" + w.Probe.Spawn + " spawnClear=" + N(w.Probe.Clearance(w.Probe.Spawn)) + " fov=" + w.Fov + " camStand=" + w.CamOffset + " tilt=" + p.tilt);
                if (use != null) use(w);
            }
            finally { if (sc.IsValid()) EditorSceneManager.CloseScene(sc, true); }
            return w;
        }

        public static List<Site> Solve(Stickers125Designs.Area a)
        {
            List<Site> result = null;
            Load(a, w => { result = SolveIn(w); });
            return result ?? new List<Site>();
        }

        static void ScanDoors(AreaWorld w, Scene sc)
        {
            string venue = w.Area.Street ? w.Area.Id.Substring(3) : w.Area.Id;
            foreach (GameObject root in sc.GetRootGameObjects())
            {
                if (root.name == "Player" || root.name == "Riff") continue;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
                {
                    string n = t.name;
                    if (n == "StageSpot") w.Stages.Add(Flat(t.position));
                    if (n.StartsWith("ShopDoor_", StringComparison.Ordinal) || n == "BoutiqueDoor" || n == "HomeDoor" || n == "DoorOut" || n == "Door_W" || n == "Door_E" || n == "ExitSpot" || n == "ExitDoor"
                        || n.IndexOf("Stall", StringComparison.OrdinalIgnoreCase) >= 0 || n.StartsWith("Gate", StringComparison.Ordinal))
                        w.Doors.Add(Flat(t.position));
                    if (w.Hub && n.StartsWith("Text_", StringComparison.Ordinal)) w.Signs.Add(Flat(t.position));
                }
            }
            string gp = "Assets/StreamingAssets/streets125.json";
            if (File.Exists(gp))
            {
                Street125File f = JsonUtility.FromJson<Street125File>(File.ReadAllText(gp));
                if (f != null && f.streets != null)
                    foreach (Street125Json e in f.streets)
                        if (e != null && e.venue == venue)
                        {
                            w.Street = e;
                            if (!w.Area.Street)   // the venue side: the gate to the street and the spot she comes back to
                            {
                                if (e.gate != null) w.Doors.Add(new Vector3(e.gate.x, 0f, e.gate.z));
                                if (e.back != null) w.Doors.Add(new Vector3(e.back.x, 0f, e.back.z));
                            }
                            else   // the street side: where she arrives and leaves, the posters and photo pads
                            {
                                if (e.arrive != null) w.Doors.Add(new Vector3(e.arrive.x, 0f, e.arrive.z));
                                if (e.leave != null) w.Doors.Add(new Vector3(e.leave.x, 0f, e.leave.z));
                                if (e.gate != null) w.Doors.Add(new Vector3(e.gate.x, 0f, e.gate.z));
                                if (e.spots != null) foreach (SpSpot sp in e.spots) w.Doors.Add(new Vector3(sp.x, 0f, sp.z));
                            }
                        }
            }
            Debug.Log("WT_STICK125_SPOTS area=" + w.Area.Id + " doors=" + w.Doors.Count + " signs=" + w.Signs.Count);
        }

        static Vector3 Trim(Vector3 from, Vector3 to, float gap) { Vector3 d = Flat(to) - Flat(from); float l = d.magnitude; return l <= gap + 0.5f ? Flat(from) + d.normalized * 0.5f * Mathf.Min(l, 1f) : Flat(to) - d / l * gap; }

        static void WalkLines(AreaWorld w)
        {
            Gremlins13Probe pr = w.Probe;
            var targets = new List<Vector3>(pr.Crew);
            if (pr.Stage.HasValue) targets.Add(pr.Stage.Value);
            if (pr.Exit.HasValue) targets.Add(pr.Exit.Value);
            foreach (Vector3 t in pr.Crew) { w.Crews.Add(Flat(t)); w.Lines.Add(new[] { pr.Spawn, Trim(pr.Spawn, t, 3.0f) }); }   // the lines stop short of what offers a card: a walk point at a line's end would stand in the offer
            if (pr.Stage.HasValue) w.Lines.Add(new[] { pr.Spawn, Trim(pr.Spawn, pr.Stage.Value, 2.4f) });
            if (pr.Exit.HasValue) w.Lines.Add(new[] { pr.Spawn, Trim(pr.Spawn, pr.Exit.Value, 2.4f) });
            if (w.Area.Street && w.Street != null)   // down the street: spawn to every poster, photo pad, the leave point (each line stops 2.6 m short)
            {
                if (w.Street.spots != null) foreach (SpSpot sp in w.Street.spots) w.Lines.Add(new[] { pr.Spawn, Trim(pr.Spawn, new Vector3(sp.x, 0f, sp.z), 2.6f) });
                if (w.Street.leave != null) w.Lines.Add(new[] { pr.Spawn, Trim(pr.Spawn, new Vector3(w.Street.leave.x, 0f, w.Street.leave.z), 2.6f) });
            }
            if (w.Hub)   // the plaza, the park and the streets: from the spawn to every shop door, the bus stop and every sign
            {
                foreach (Vector3 d in w.Doors) w.Lines.Add(new[] { pr.Spawn, d + new Vector3(0f, 0f, -2.5f) });
                foreach (Vector3 d in w.Signs) w.Lines.Add(new[] { pr.Spawn, new Vector3(d.x, 0f, Mathf.Min(d.z, 19f)) });
            }
            if (pr.Exit.HasValue && pr.Stage.HasValue) w.Lines.Add(new[] { pr.Exit.Value, pr.Stage.Value });
            w.Avoid.Add(pr.Spawn); w.Avoid.AddRange(pr.Crew);
            if (pr.Stage.HasValue) w.Avoid.Add(pr.Stage.Value);
            if (pr.Exit.HasValue) w.Avoid.Add(pr.Exit.Value);
            // the gremlin spots and the boss spot of this place (gremlins13.json) so a battle and a sticker never share a corner
            string gp = "Assets/StreamingAssets/gremlins13.json";
            if (File.Exists(gp))
            {
                Gremlins13Data g = Gremlins13Data.Parse(File.ReadAllText(gp));
                foreach (G13Spot s in g.SpotsOf(w.Area.Id)) w.Avoid.Add(new Vector3(s.X, 0f, s.Z));
                G13Boss b = g.BossOfVenue(w.Area.Id);
                if (b != null) w.Avoid.Add(new Vector3(b.X, 0f, b.Z));
            }
        }

        /// <summary>The nearest point on the place's walk lines (the hub's main street band: z 9 to 16, x -58 to 50).</summary>
        public static Vector3 NearestWalk(AreaWorld w, Vector3 p)
        {
            Vector3 best = w.Probe.Spawn; float bd = float.MaxValue;
            foreach (Vector3[] l in w.Lines)
            {
                Vector2 a = new Vector2(l[0].x, l[0].z), b = new Vector2(l[1].x, l[1].z), pa = new Vector2(p.x, p.z) - a, ba = b - a;
                float h = ba.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
                Vector2 c = a + ba * h; float d = (new Vector2(p.x, p.z) - c).magnitude;
                if (d < bd) { bd = d; best = new Vector3(c.x, 0f, c.y); }
            }
            if (w.Hub)
            {
                Vector3 c = new Vector3(Mathf.Clamp(p.x, -58f, 50f), 0f, Mathf.Clamp(p.z, 9f, 16f));
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z));
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        /// <summary>The lens for a player standing at <paramref name="at"/>: position and rotation (the follow camera's own rotation rule: LookRotation(-offset) tilted back up).</summary>
        public static void Lens(AreaWorld w, Vector3 at, bool run, out Vector3 pos, out Quaternion rot)
        {
            Vector3 off = run ? w.CamOffsetRun : w.CamOffset;
            pos = at + off;
            rot = Quaternion.LookRotation(-off, Vector3.up) * Quaternion.Euler(-(run ? w.TiltRun : w.TiltStand), 0f, 0f);
        }

        public static Vector3 Viewport(Vector3 camPos, Quaternion rot, float fovDeg, Vector3 p)
        {
            Vector3 v = Quaternion.Inverse(rot) * (p - camPos);
            float th = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad);
            if (v.z < 0.05f) return new Vector3(-9f, -9f, v.z);
            return new Vector3(0.5f + 0.5f * v.x / (v.z * th * (16f / 9f)), 0.5f + 0.5f * v.y / (v.z * th), v.z);
        }

        /// <summary>The five sample points of a decal's quad (centre and the four corners pulled in to 80 percent).</summary>
        public static Vector3[] Samples(Vector3 q, Vector3 n)
        {
            bool floor = Mathf.Abs(n.y) > 0.9f;
            Vector3 right = floor ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized, upv = floor ? Vector3.forward : Vector3.up;
            float h = Size * 0.5f * 0.8f;
            return new[] { q, q + right * h + upv * h, q - right * h + upv * h, q + right * h - upv * h, q - right * h - upv * h };
        }

        /// <summary>The fair-view rule for one site from one lens. Returns the share of the five points seen (1 = all), 0 when the wall faces away or the decal is inside the fade tube.</summary>
        public static float Seen(AreaWorld w, Vector3 walk, Vector3 q, Vector3 n, bool run) { return Seen(w, walk, q, n, run, Strict); }

        public static float Seen(AreaWorld w, Vector3 walk, Vector3 q, Vector3 n, bool run, Rules r)
        {
            Vector3 cam; Quaternion rot;
            Lens(w, walk, run, out cam, out rot);
            if (Vector3.Dot((cam - q).normalized, n) < r.FaceDot) return 0f;
            // the lens-to-her tube (the camera guard fades props in it): a decal this close to the line would sit on a prop that is fading away
            Vector3 her = walk + Vector3.up * 1f;
            Vector3 ab = her - cam; float t = Mathf.Clamp01(Vector3.Dot(q - cam, ab) / ab.sqrMagnitude);
            if (Vector3.Distance(q, cam + ab * t) < r.Tube) return 0f;
            int ok = 0;
            foreach (Vector3 s in Samples(q, n))
            {
                Vector3 v = Viewport(cam, rot, w.Fov, s);
                if (v.z < 0.5f || v.x < r.X0 || v.x > r.X1 || v.y < r.Y0 || v.y > r.Y1) continue;
                if (!w.World.Clear(cam, s + n * 0.01f, 0.03f)) continue;
                ok++;
            }
            return ok / 5f;
        }

        static List<Site> SolveIn(AreaWorld w)
        {
            WalkLines(w);
            List<Site> pick = new List<Site>(); List<Site> union = w.Hub ? FloorSites(w) : new List<Site>();   // the hub: stickers on the ground too, for the plaza and the park
            foreach (Rules rules in new[] { Strict, Loose, Wide, Last, Final })
            {
                List<Site> reach = Candidates(w, rules);
                foreach (Site extra in union) { bool dup = false; foreach (Site r0 in reach) if (Vector3.Distance(r0.Q, extra.Q) < 0.8f) { dup = true; break; } if (!dup) reach.Add(extra); }   // a looser rule keeps what the stricter one found
                union = reach;
                float sep = w.Hub ? 11f : 5f;
                foreach (int cap in w.Hub ? new[] { 1, 2, 3, 4, 99 } : new[] { 99 })
                {
                    sep = w.Hub ? 11f : 5f;
                    for (int attempt = 0; attempt < 14; attempt++)
                    {
                        pick = Spread(reach, PerArea, sep, w.Probe.Spawn, w.Hub, cap);
                        if (pick.Count >= PerArea || sep <= 0.8f) break;
                        sep = Mathf.Max(0.8f, sep * 0.8f);
                    }
                    if (pick.Count >= PerArea && (!w.Hub || (Zones(pick) >= 5 && OffWall(pick) >= 4))) break;
                }
                Debug.Log("WT_STICK125_SPOTS area=" + w.Area.Id + " rules=" + rules.Name + " reachable=" + reach.Count + " picked=" + pick.Count + " sep=" + N(sep));
                if (pick.Count >= PerArea && (!w.Hub || (Zones(pick) >= 5 && OffWall(pick) >= 4))) break;
            }
            pick.Sort((p, c) => Vector3.Distance(Flat(p.Q), Flat(w.Probe.Spawn)).CompareTo(Vector3.Distance(Flat(c.Q), Flat(w.Probe.Spawn))));
            return pick;
        }

        /// <summary>Where she stands to take a wall sticker: 1 m in front of it, else (a narrow street) a little farther, up to 2.1 m (the take range is 2.4 m, the click walk's 2.2 m): the first open spot, and with <paramref name="needReach"/> the first the click walk can reach.</summary>
        static bool PickStand(AreaWorld w, Vector3 q, Vector3 n, Rules rl, bool needReach, out Vector3 stand)
        {
            foreach (float d in new[] { 1.0f, 1.4f, 1.8f, 2.1f })
            {
                Vector3 s = q + n * d; s.y = 0f;
                if (w.Probe.Clearance(s) < rl.Clear) continue;
                if (needReach && !w.Probe.Reachable(s)) continue;
                stand = s; return true;
            }
            stand = Vector3.zero; return false;
        }

        /// <summary>Stickers lying on the open ground of the hub (plaza, park, streets): a flat spot at least 1.5 m from anything solid, fair from the nearest walk line, reachable, 2.6 m from every door.</summary>
        static List<Site> FloorSites(AreaWorld w)
        {
            Gremlins13Probe pr = w.Probe;
            var l = new List<Site>();
            int tried = 0;
            for (float x = -56f; x <= 48f; x += 2f)
                for (float z = -31f; z <= 23f; z += 2f)
                {
                    var g = new Vector3(x, 0f, z);
                    if (pr.Clearance(g) < 1.2f || Vector3.Distance(g, Flat(pr.Spawn)) < 3f) continue;
                    tried++;
                    float t; Vector3 nn;
                    if (!w.World.Raycast(new Vector3(x, 2f, z), Vector3.down, 4f, out t, out nn) || nn.y < 0.97f) continue;
                    float gy = 2f - t;
                    if (gy < -0.3f || gy > 0.4f) continue;
                    var q = new Vector3(x, gy, z);
                    bool near = false;
                    foreach (Vector3 av in w.Avoid) if (Vector3.Distance(g, Flat(av)) < 2.5f) near = true;
                    foreach (Vector3 dr in w.Doors) if (Vector3.Distance(g, dr) < 2.6f) near = true;
                    if (near) continue;
                    Vector3 walk = NearestWalk(w, q);
                    float dw = Vector3.Distance(g, walk);
                    if (dw < 3f || dw > 12f) continue;   // not close to the lens (a ground sticker near her feet falls off the bottom of the real hub view)
                    if (Seen(w, walk, q, Vector3.up, false, FloorRule) < 0.999f) continue;
                    if (!pr.Reachable(g)) continue;
                    l.Add(new Site { Q = q, N = Vector3.up, Stand = g, Walk = walk, Tilt = (H01(x, z, 5) - 0.5f) * 30f, Score = H01(x, z, 7) + 1.2f });
                }
            Debug.Log("WT_STICK125_SPOTS area=hub floor tried=" + tried + " fair=" + l.Count);
            return l;
        }

        static List<Site> Candidates(AreaWorld w, Rules rl)
        {
            Gremlins13Probe pr = w.Probe;
            var sites = new List<Site>();
            float b = pr.Bounds - 0.5f;
            float x0 = -b, x1 = b, z0 = -b, z1 = b;
            if (w.Hub) { x0 = -56f; x1 = 48f; z0 = -31f; z1 = 23f; }
            int rays = 0; int[] rj = new int[8];
            for (float x = x0; x <= x1; x += rl.Step)
                for (float z = z0; z <= z1; z += rl.Step)
                {
                    var s = new Vector3(x, 0f, z);
                    if (pr.Clearance(s) < rl.Clear) continue;
                    if (Vector3.Distance(s, Flat(pr.Spawn)) < 3f) continue;
                    for (int k = 0; k < 24; k++)
                    {
                        float ang = k * 15f * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                        float t; Vector3 nrm;
                        rays++;
                        if (!w.World.Raycast(new Vector3(x, 1f, z), dir, rl.Reach, out t, out nrm)) continue;
                        rj[0]++;
                        if (t < 0.8f || Mathf.Abs(nrm.y) > 0.2f) continue;
                        Vector3 n = Flat(nrm).normalized;
                        if (Vector3.Dot(n, -dir) < 0.55f) continue;
                        for (int hh = 0; hh < rl.Heights; hh++)
                        {
                        float hy = 0.62f + 0.82f * H01(x, z, k + hh * 31);
                        // the point on the wall at height hy, straight ahead of the standing point
                        Vector3 q = new Vector3(x + dir.x * t, hy, z + dir.z * t);
                        // flat patch: the centre and four corners of the quad all hit the same plane
                        Vector3 right = Vector3.Cross(Vector3.up, n).normalized;
                        bool flat = true; float minTt = 0.7f;
                        foreach (Vector3 off in new[] { Vector3.zero, right * 0.27f + Vector3.up * 0.27f, -right * 0.27f + Vector3.up * 0.27f, right * 0.27f - Vector3.up * 0.27f, -right * 0.27f - Vector3.up * 0.27f })
                        {
                            Vector3 o = q + off + n * 0.7f;
                            float tt; Vector3 nn;
                            if (!w.World.Raycast(o, -n, 1.0f, out tt, out nn) || Mathf.Abs(tt - 0.7f) > rl.FlatTol || Vector3.Dot(nn, n) < rl.FlatDot) { flat = false; break; }
                            minTt = Mathf.Min(minTt, tt);
                        }
                        if (!flat) { rj[1]++; continue; }
                        q += n * (0.7f - minTt);   // sit on the part of the patch that stands out most, so no corner is buried
                        Vector3 stand;
                        if (!PickStand(w, q, n, rl, false, out stand)) { rj[2]++; continue; }
                        bool near = false;
                        foreach (Vector3 av in w.Avoid) if (Vector3.Distance(Flat(q), Flat(av)) < rl.AvoidQ || Vector3.Distance(stand, Flat(av)) < rl.AvoidS) near = true;
                        foreach (Vector3 dr in w.Doors) if (Vector3.Distance(Flat(q), dr) < 2.6f || Vector3.Distance(stand, dr) < 2.5f) near = true;
                        if (near) { rj[3]++; continue; }
                        Vector3 walk = NearestWalk(w, q);
                        float dw = Vector3.Distance(Flat(q), walk);
                        if (dw < rl.MinD || dw > rl.MaxD) { rj[4]++; continue; }
                        bool onStage = false; foreach (Vector3 sg in w.Stages) if (Vector3.Distance(Flat(walk), sg) < 1.5f || Vector3.Distance(Flat(stand), sg) < 1.5f) onStage = true;
                        if (onStage) { rj[3]++; continue; }
                        if (!w.Hub) { float dm = w.Area.Street ? 1.4f : 2.0f; foreach (Vector3 dr in w.Doors) if (Vector3.Distance(Flat(walk), dr) < dm) onStage = true; if (onStage) { rj[3]++; continue; } }
                        foreach (Vector3 cr in w.Crews) if (Vector3.Distance(Flat(walk), cr) < 3.0f || Vector3.Distance(Flat(stand), cr) < 3.0f) onStage = true;
                        if (onStage) { rj[3]++; continue; }   // the walk point is where the test (and she) stands: never inside a door's or exit's 1.5 m offer zone
                        if (Seen(w, walk, q, n, false, rl) < 0.999f || (rl.NeedRun && Seen(w, walk, q, n, true, rl) < 0.999f)) { rj[5]++; continue; }
                        sites.Add(new Site { Q = q, N = n, Stand = stand, Walk = walk, Tilt = (H01(x, z, k + 99) - 0.5f) * 10f, Score = H01(x, z, 7) + (dw >= 2.5f && dw <= 6f ? 0.35f : 0f) });
                        }
                    }
                }
            Debug.Log("WT_STICK125_SPOTS area=" + w.Area.Id + " rules=" + rl.Name + " rays=" + rays + " fair=" + sites.Count + " walls=" + rj[0] + " notflat=" + rj[1] + " standblocked=" + rj[2] + " avoid=" + rj[3] + " dist=" + rj[4] + " unseen=" + rj[5]);
            // de-duplicate sites closer than 1 m, keep the best-scored 600, then only those the click walk can reach (its own path finder)
            sites.Sort((p, c) => c.Score.CompareTo(p.Score));
            var uniq = new List<Site>();
            foreach (Site s in sites) { bool dup = false; foreach (Site u in uniq) if (Vector3.Distance(u.Q, s.Q) < 0.8f) { dup = true; break; } if (!dup) uniq.Add(s); if (uniq.Count >= 600) break; }
            var reach = new List<Site>();
            int unreach = 0; var dump = new System.Text.StringBuilder();
            foreach (Site s in uniq) { Vector3 st; if (PickStand(w, s.Q, s.N, rl, true, out st)) { s.Stand = st; reach.Add(s); } else unreach++; dump.Append("(" + N(s.Q.x) + "," + N(s.Q.z) + (reach.Contains(s) ? "" : "!") + ")"); }
            Debug.Log("WT_STICK125_SPOTS area=" + w.Area.Id + " rules=" + rl.Name + " uniq=" + uniq.Count + " unreachable=" + unreach + " at " + dump);
            return reach;
        }

        /// <summary>Farthest-point spreading: start from the best-scored site, then keep adding the one whose distance to the chosen is largest (at least <paramref name="sep"/>), scores breaking ties.</summary>
        static int OffWall(List<Site> l) { int n = 0; foreach (Site s in l) if (s.Q.z < 20f) n++; return n; }

        static int Zones(List<Site> l) { var h = new HashSet<int>(); foreach (Site s in l) h.Add(Zone(s)); return h.Count; }

        static int Zone(Site s) { return Mathf.FloorToInt((s.Q.x + 56f) / 26f) * 10 + Mathf.FloorToInt((s.Q.z + 31f) / 18f); }

        static List<Site> Spread(List<Site> all, int want, float sep, Vector3 spawn, bool hub = false, int cap = 99)
        {
            var chosen = new List<Site>();
            if (all.Count == 0) return chosen;
            chosen.Add(all[0]);
            while (chosen.Count < want)
            {
                Site best = null; float bs = -1f;
                foreach (Site s in all)
                {
                    float md = float.MaxValue;
                    foreach (Site c in chosen) md = Mathf.Min(md, sep > 1.6f ? Vector3.Distance(Flat(c.Q), Flat(s.Q)) : Vector3.Distance(c.Q, s.Q));   // wide spacing counts on the ground, the last tight steps count in 3D (two stickers on one wall at different heights)
                    if (md < sep) continue;
                    if (hub) { int zc = 0; foreach (Site c in chosen) if (Zone(c) == Zone(s)) zc++; if (zc >= cap) continue; }   // the hub: at most cap per 26 x 18 m block, so the ten are spread over plaza, park and streets
                    float v = Mathf.Min(md, 30f) + s.Score * 6f;
                    if (v > bs) { bs = v; best = s; }
                }
                if (best == null) break;
                chosen.Add(best);
            }
            return chosen;
        }
    }
}
