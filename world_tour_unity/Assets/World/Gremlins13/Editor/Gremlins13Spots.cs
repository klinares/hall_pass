using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Gremlins13.Editor
{
    /// <summary>
    /// Stage 13 (BATTLE13), editor only: proposes the gremlin spots of every place from the scenes' own walk data (no scene is changed or saved) and writes
    /// <c>gremlins13.json</c> (Assets/StreamingAssets). For each place: a 0.5 m grid over her walking square; a cell is a candidate when it keeps at least 1.1 m clear of every blocker
    /// (the hub 1.3 m), is at least 6 m from where she starts, 3 m from each crew member and the stage, 4 m from the exit, at least 2.2 m off the walk lines (<see cref="Gremlins13Probe.WalkLineDistance"/>)
    /// and, in the hub, outside the main street band and away from the Christmas gremlin spots and the big tree. Candidates are ranked (beside a prop or a wall beats open floor; a stable hash breaks ties),
    /// the best ones are checked against the click walk's own path finder (reached from PlayerSpawn), and picked one by one at least 6 m apart (the hub 12 m): 4 in the hub, 3 in each venue, then
    /// one roomier spot per venue for its boss. Each gremlin faces the way she comes from (toward PlayerSpawn). Deterministic: the same scenes give the same file.
    /// Run: Unity -batchmode -executeMethod WorldTour.World.Gremlins13.Editor.Gremlins13Spots.Propose -g13out &lt;file&gt;
    /// </summary>
    public static class Gremlins13Spots
    {
        public static readonly string[] Places = { "hub", "coffee", "records", "rec", "rooftop", "club", "theater", "festival", "arena" };

        /// <summary>The boss names (stand-in look until the concepts are approved) and the placeholder rewards (existing wardrobe items and the star sticker art).</summary>
        public static readonly string[][] Bosses =
        {
            // id, venue, name, answers, coins, wear item (existing catalogue id), sticker name
            new[] { "twinkle_tangle", "coffee", "Twinkle Tangle", "3,3,2", "40", "hat:beret", "twinkle tangle" },
            new[] { "skippy_scratch", "records", "Skippy Scratch", "3,3,2", "45", "glasses:cateye", "skippy scratch" },
            new[] { "woofer_wobbler", "rec", "Woofer Wobbler", "3,3,3", "50", "bag:heartbag", "woofer wobbler" },
            new[] { "spotlight_sneak", "rooftop", "Spotlight Sneak", "3,3,3", "55", "hat:headphones", "spotlight sneak" },
            new[] { "feedback_fiend", "club", "Feedback Fiend", "3,3,3", "60", "top:rockerjacket", "feedback fiend" },
            new[] { "curtain_creep", "theater", "Curtain Creep", "4,3,3", "65", "hat:tophat", "curtain creep" },
            new[] { "bunting_bungler", "festival", "Bunting Bungler", "4,3,3", "70", "hat:flowers", "bunting bungler" },
            new[] { "jumbo_jitter", "arena", "Jumbo Jitter", "4,3,3", "80", "hat:crown", "jumbo jitter" },
        };

        static readonly Vector2[] HubAvoid =
        {
            new Vector2(-28.0f, -2.0f), new Vector2(-39.4f, -10.4f), new Vector2(-35.9f, -2.8f), new Vector2(16.2f, -12.6f), new Vector2(-31.0f, -20.2f), new Vector2(-45.0f, -16.0f),   // the Christmas gremlin spots
            new Vector2(27f, 1.5f),    // the big tree
            new Vector2(-42.8f, -19f), // the sled hill
        };

        static uint Hash(float x, float z) { unchecked { uint h = (uint)(Mathf.RoundToInt(x * 2f) * 73856093) ^ (uint)(Mathf.RoundToInt(z * 2f) * 19349663); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h; } }

        sealed class Cand { public Vector3 P; public float Score, Clear; }

        public static void Propose()
        {
            string outPath = null;
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-g13out") outPath = args[i + 1];
            if (string.IsNullOrEmpty(outPath)) outPath = "Assets/StreamingAssets/gremlins13.json";
            string json = Build();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, json, new UTF8Encoding(false));
            Debug.Log("WT_GREM13_SPOTS wrote " + outPath + " bytes=" + json.Length);
        }

        /// <summary>Lead, 2026-12-07: logs the best reachable everyday candidates of one place (same rules as Propose, street gates included) as
        /// "WT_GREM13_CAND place x z clear score", so a single spot can be replaced by hand without re-dealing the others. Run with -g13place &lt;place&gt;.</summary>
        public static void DumpCandidates()
        {
            string place = "coffee";
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-g13place") place = args[i + 1];
            Gremlins13Probe probe = Gremlins13Probe.Read(place);
            int n = 0;
            foreach (Cand c in Candidates(probe, place == "hub"))
            {
                if (n >= 300) break;
                if (!probe.Reachable(c.P)) continue;
                n++;
                Debug.Log("WT_GREM13_CAND " + place + " " + N(c.P.x) + " " + N(c.P.z) + " " + N(c.Clear) + " " + N(c.Score) + " yaw=" + N(Yaw(c.P, probe.Spawn)));
            }
        }

        [MenuItem("Tools/Gremlins13/Propose spots (to the log)")]
        static void Menu() { Debug.Log(Build()); }

        public static string Build()
        {
            var sb = new StringBuilder();
            sb.Append("{\n  \"version\": 1,\n  \"note\": \"stage 13 gremlin spots (x, z in metres on the ground, yaw in degrees from +z), made by Gremlins13Spots from the scenes' walk data; sizes and bosses are data\",\n  \"places\": {\n");
            var bossSpots = new Dictionary<string, Vector3>();
            var bossYaw = new Dictionary<string, float>();
            for (int pi = 0; pi < Places.Length; pi++)
            {
                string place = Places[pi];
                Gremlins13Probe probe = Gremlins13Probe.Read(place);
                bool hub = place == "hub";
                var cands = Candidates(probe, hub);
                int want = hub ? 4 : 3;
                var chosen = Pick(probe, cands, want, hub ? 12f : 6f, new List<Vector3>());
                string[] sizes = hub ? new[] { "small", "medium", "small", "large" } : new[] { "small", "medium", "large" };
                sb.Append("    \"").Append(place).Append("\": [\n");
                for (int i = 0; i < chosen.Count; i++)
                {
                    Vector3 p = chosen[i];
                    sb.Append("      { \"x\": ").Append(N(p.x)).Append(", \"z\": ").Append(N(p.z)).Append(", \"yaw\": ").Append(N(Yaw(p, probe.Spawn))).Append(", \"size\": \"").Append(sizes[i % sizes.Length]).Append("\", ").Append(pi >= 4 && sizes[i % sizes.Length] == "large" ? "\"kind\": \"wire\", " : "").Append("\"color\": ").Append((pi + i) % 6).Append(" }")
                      .Append(i < chosen.Count - 1 ? ",\n" : "\n");
                }
                sb.Append("    ]").Append(pi < Places.Length - 1 ? ",\n" : "\n");
                if (!hub)
                {
                    // the boss: the roomiest candidate at least 4 m from the everyday spots (needs room for the 2x gremlin and the amp it hides behind)
                    var roomy = Candidates(probe, false, 1.8f);
                    var bp = Pick(probe, roomy, 1, 4f, chosen);
                    if (bp.Count == 0) bp = Pick(probe, Candidates(probe, false, 1.3f), 1, 3f, chosen);
                    if (bp.Count > 0) { bossSpots[place] = bp[0]; bossYaw[place] = Yaw(bp[0], probe.Spawn); }
                    Debug.Log("WT_GREM13_SPOTS " + place + " n=" + chosen.Count + " boss=" + (bp.Count > 0 ? 1 : 0) + " cands=" + cands.Count);
                }
                else Debug.Log("WT_GREM13_SPOTS hub n=" + chosen.Count + " cands=" + cands.Count);
            }
            sb.Append("  },\n  \"bosses\": [\n");
            for (int b = 0; b < Bosses.Length; b++)
            {
                string[] d = Bosses[b];
                Vector3 bp; float yaw;
                if (!bossSpots.TryGetValue(d[1], out bp)) bp = Vector3.zero;
                if (!bossYaw.TryGetValue(d[1], out yaw)) yaw = 0f;
                sb.Append("    { \"id\": \"").Append(d[0]).Append("\", \"venue\": \"").Append(d[1]).Append("\", \"name\": \"").Append(d[2]).Append("\", \"phases\": ").Append(d[3].Split(',').Length)
                  .Append(", \"answers\": [").Append(d[3]).Append("], \"x\": ").Append(N(bp.x)).Append(", \"z\": ").Append(N(bp.z)).Append(", \"yaw\": ").Append(N(yaw)).Append(", \"color\": ").Append(b % 6)
                  .Append(", \"coins\": ").Append(d[4]).Append(", \"sticker\": { \"id\": \"grem13-").Append(d[1]).Append("\", \"name\": \"").Append(d[6]).Append("\", \"art\": \"boss_").Append(d[1]).Append("\" }, \"trophy\": \"furn:trophy_").Append(d[1])
                  .Append("\", \"wear\": \"").Append(d[5]).Append("\" }").Append(b < Bosses.Length - 1 ? ",\n" : "\n");
            }
            sb.Append("  ]\n}\n");
            return sb.ToString();
        }

        static string N(float v) { return Math.Round(v, 2).ToString("0.##", CultureInfo.InvariantCulture); }

        /// <summary>The direction (degrees from +z, clockwise) from a spot toward where she starts, rounded to 5 degrees.</summary>
        static float Yaw(Vector3 p, Vector3 toward)
        {
            Vector3 d = toward - p;
            float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            return Mathf.Round(((a % 360f) + 360f) % 360f / 5f) * 5f;
        }

        static List<Cand> Candidates(Gremlins13Probe pr, bool hub, float minClear = -1f)
        {
            float need = minClear > 0f ? minClear : hub ? 1.3f : 1.1f;
            var list = new List<Cand>();
            float b = pr.Bounds - 1f;
            float x0 = -b, x1 = b, z0 = -b, z1 = b;
            if (hub) { x0 = -56f; x1 = 48f; z0 = -31f; z1 = 23f; }
            for (float x = x0; x <= x1; x += 0.5f)
                for (float z = z0; z <= z1; z += 0.5f)
                {
                    var p = new Vector3(x, 0f, z);
                    float c = pr.Clearance(p);
                    if (c < need) continue;
                    if (Vector3.Distance(Flat(p), Flat(pr.Spawn)) < 6f) continue;
                    bool bad = false;
                    foreach (Vector3 cr in pr.Crew) if (Vector3.Distance(Flat(p), Flat(cr)) < 3f) bad = true;
                    if (pr.Stage.HasValue && Vector3.Distance(Flat(p), Flat(pr.Stage.Value)) < 3f) bad = true;
                    if (pr.Exit.HasValue && Vector3.Distance(Flat(p), Flat(pr.Exit.Value)) < 4f) bad = true;
                    if (!hub && NearStreetDoor(pr.Place, p)) bad = true;
                    if (bad) continue;
                    if (pr.WalkLineDistance(p) < 2.2f) continue;
                    if (hub)
                    {
                        if (z > 7f && z < 18f) continue;
                        foreach (Vector2 a in HubAvoid) if (Mathf.Abs(x - a.x) < 3.2f && Mathf.Abs(z - a.y) < 3.2f) bad = true;
                        if (Mathf.Abs(x - 27f) < 6f && Mathf.Abs(z - 1.5f) < 6f) bad = true;
                        if (bad) continue;
                    }
                    // beside a prop or a wall (1.1 to 2.4 m clear) reads as hiding; open floor is second best; a stable hash breaks ties
                    float s = (c <= 2.4f ? 1f : 0.45f) + Mathf.Min(pr.WalkLineDistance(p), 8f) * 0.05f + (Hash(x, z) % 1000) / 1000f * 0.2f;
                    if (minClear > 0f) s = c + (Hash(x, z) % 1000) / 1000f * 0.2f;   // the boss spot: the roomiest
                    list.Add(new Cand { P = p, Score = s, Clear = c });
                }
            list.Sort((a, c) => c.Score.CompareTo(a.Score));
            return list;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>12.5 (lead, 2026-12-06): a spot keeps 5 m from a street gate (both "press E" ranges are 2.4 m, so the prompts never overlap) and 3.5 m from the
        /// spot she comes back to, read from Assets/StreamingAssets/streets125.json. The live gremlins13.json (2026-12-06) is NOT a fresh Propose: only the spots that broke this rule were replaced, each by a spot (coffee 1: from DumpCandidates, kept 6 m from the others and the boss)
        /// from a fresh Propose, keeping its slot's id, size, kind and colour (a fresh run re-deals the sizes, and two old spots failed the battle-view and click checks at another size).</summary>
        public const float StreetGateKeep = 5f, StreetBackKeep = 3.5f;
        static Dictionary<string, Vector2[]> _streetDoors;
        public static bool NearStreetDoor(string place, Vector3 p)
        {
            if (_streetDoors == null)
            {
                _streetDoors = new Dictionary<string, Vector2[]>();
                string f = "Assets/StreamingAssets/streets125.json";
                if (File.Exists(f))
                {
                    var data = JsonUtility.FromJson<StreetFile>(File.ReadAllText(f));
                    if (data != null && data.streets != null)
                        foreach (StreetDoor d in data.streets)
                            if (d != null && d.gate != null && d.back != null)
                                _streetDoors[d.venue] = new[] { new Vector2(d.gate.x, d.gate.z), new Vector2(d.back.x, d.back.z) };
                }
            }
            Vector2[] v;
            if (string.IsNullOrEmpty(place) || !_streetDoors.TryGetValue(place, out v)) return false;
            var q = new Vector2(p.x, p.z);
            return Vector2.Distance(q, v[0]) < StreetGateKeep || Vector2.Distance(q, v[1]) < StreetBackKeep;
        }
        [Serializable] class StreetXZ { public float x, z; }
        [Serializable] class StreetDoor { public string venue; public StreetXZ gate, back; }
        [Serializable] class StreetFile { public StreetDoor[] streets; }

        static List<Vector3> Pick(Gremlins13Probe pr, List<Cand> cands, int want, float apart, List<Vector3> others)
        {
            var chosen = new List<Vector3>();
            int tried = 0;
            foreach (Cand c in cands)
            {
                if (chosen.Count >= want) break;
                bool near = false;
                foreach (Vector3 q in chosen) if (Vector3.Distance(c.P, q) < apart) near = true;
                foreach (Vector3 q in others) if (Vector3.Distance(c.P, q) < Mathf.Min(apart, 4f)) near = true;
                if (near) continue;
                if (++tried > 400) break;
                if (!pr.Reachable(c.P)) continue;
                chosen.Add(c.P);
            }
            return chosen;
        }
    }
}
