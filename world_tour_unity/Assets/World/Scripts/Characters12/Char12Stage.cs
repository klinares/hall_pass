using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0 (test only): the stage for the look-slice shots. Two identical sets under the same light, the OLD look (live prefabs: Star dressed by StarWardrobe,
    /// Riff.prefab, Crew_Mint/Orange/Yellow) at x -30 and the NEW look (Star12, Riff12, Crew12_*) at x +30. Driven from the browser:
    /// SendMessage('Char12Stage', 'Cmd', 'look old|new &lt;outfit 0-2&gt; &lt;hair 0-2&gt;' | 'face new &lt;key&gt;' | 'view old|new closeup|full|riff|crew' | 'metrics');
    /// each command answers WT_C12_DONE after the frame has been drawn three times. Logs WT_WORLD_GAME_READY when the sets stand, so the page's blank-canvas guard is satisfied.
    /// </summary>
    public sealed class Char12Stage : MonoBehaviour
    {
        public GameObject newStar, newRiff;
        public GameObject[] newCrew = new GameObject[0];
        public GameObject oldStar, oldRiff;
        public GameObject[] oldCrew = new GameObject[0];
        public Camera cam;

        const float SetX = 30f;
        readonly Dictionary<string, GameObject> _star = new Dictionary<string, GameObject>(), _riff = new Dictionary<string, GameObject>();
        readonly Dictionary<string, List<GameObject>> _crew = new Dictionary<string, List<GameObject>>();
        readonly List<Animator> _anims = new List<Animator>();

        static readonly string[,] Outfits =
        {
            { "top:zipjacket", "0", "0", "bottom:jeans", "2", "0", "shoes:boots", "19" },
            { "top:hoodie", "13", "1", "bottom:shorts", "2", "0", "shoes:sneakers", "20" },
            { "top:tee", "7", "0", "bottom:skirt", "16", "2", "shoes:flats", "5" },
        };
        static readonly string[] HairIds = { "hair:bob", "hair:ponytail", "hair:afro" };
        static readonly int[] HairColors = { AvatarCatalogue.Chestnut, AvatarCatalogue.Honey, AvatarCatalogue.Brown };
        static readonly int[] Skins = { 0, 3, 6 };

        public static AvatarLook SliceLook(int outfit, int hair)
        {
            AvatarLook l = AvatarLook.Default();
            int I(string s) { return int.Parse(s, CultureInfo.InvariantCulture); }
            l.Top = new AvatarPick(Outfits[outfit, 0], I(Outfits[outfit, 1]), I(Outfits[outfit, 2]));
            l.Bottom = new AvatarPick(Outfits[outfit, 3], I(Outfits[outfit, 4]), I(Outfits[outfit, 5]));
            l.Shoes = new AvatarPick(Outfits[outfit, 6], I(Outfits[outfit, 7]));
            l.Hair = new AvatarPick(HairIds[hair], HairColors[hair]);
            l.HairColor = HairColors[hair];
            l.Skin = Skins[hair];
            return l;
        }

        IEnumerator Start()
        {
            Char12Body.BlinksOff = true;
            Build("old", -SetX, oldStar, oldRiff, oldCrew);
            Build("new", SetX, newStar, newRiff, newCrew);
            Look("old", SliceLook(0, 0)); Look("new", SliceLook(0, 0));
            yield return null;
            yield return new WaitForSeconds(1f);
            Freeze();
            View("new", "full");
            yield return null; yield return null;
            UnityEngine.Debug.Log("WT_WORLD_GAME_READY place=char12stage");
        }

        void Build(string set, float x, GameObject star, GameObject riff, GameObject[] crew)
        {
            if (star != null)
            {
                GameObject s = Instantiate(star, new Vector3(x, 0f, 0f), Quaternion.Euler(0f, -18f, 0f));
                s.name = set + "_Star";
                foreach (var c in s.GetComponentsInChildren<MonoBehaviour>(true)) if (c is PlayerController) c.enabled = false;
                _star[set] = s;
            }
            if (riff != null)
            {
                Vector3 nose = new Vector3(Mathf.Sin(-40f * Mathf.Deg2Rad), 0f, Mathf.Cos(-40f * Mathf.Deg2Rad));
                GameObject r = Instantiate(riff, new Vector3(x + 3f, 0f, 0f), Quaternion.LookRotation(-nose, Vector3.up));
                r.name = set + "_Riff";
                _riff[set] = r;
            }
            var l = new List<GameObject>();
            for (int i = 0; i < crew.Length; i++)
            {
                if (crew[i] == null) continue;
                GameObject c = Instantiate(crew[i], new Vector3(x + 6f + i * 1.15f, 0f, 0f), Quaternion.Euler(0f, (i - 1) * -12f, 0f));
                c.name = set + "_" + crew[i].name;
                foreach (var b in c.GetComponentsInChildren<MonoBehaviour>(true)) if (b.GetType().Name == "LookAtPlayer") b.enabled = false;
                l.Add(c);
            }
            _crew[set] = l;
        }

        void Freeze()
        {
            _anims.Clear();
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) _anims.Add(a);
            foreach (Animator a in _anims)
            {
                if (a.runtimeAnimatorController == null) continue;
                if (a.HasState(0, Animator.StringToHash("Move"))) a.Play("Move", 0, 0.3f);
                a.Update(0f);
                a.speed = 0f;
            }
        }

        void Look(string set, AvatarLook l)
        {
            GameObject s;
            if (!_star.TryGetValue(set, out s)) return;
            var body = s.GetComponent<Char12Body>();
            if (body != null) { body.Apply(l); body.BuildNow(); }
            else StarWardrobe.On(s).Apply(l);
        }

        public void Cmd(string cmd)
        {
            StartCoroutine(Run(cmd));
        }

        IEnumerator Run(string cmd)
        {
            string[] a = cmd.Split(' ');
            switch (a[0])
            {
                case "look": Look(a[1], SliceLook(int.Parse(a[2]), int.Parse(a[3]))); break;
                case "face": { AvatarLook l = SliceLook(0, 0); l.Face = new AvatarPick("face:" + a[2], 0); Look(a[1], l); break; }
                case "view": View(a[1], a[2]); break;
                case "metrics": Metrics(); break;
                case "blink": Char12Body.BlinksOff = a[1] == "off"; break;
            }
            yield return null; yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            UnityEngine.Debug.Log("WT_C12_DONE " + cmd);
        }

        Vector3 HeadOf(GameObject s)
        {
            foreach (Transform t in s.GetComponentsInChildren<Transform>(true)) if (t.name == "head") return t.position;
            return s.transform.position + Vector3.up * 1.05f;
        }

        void View(string set, string preset)
        {
            if (cam == null) cam = Camera.main;
            float x = set == "old" ? -SetX : SetX;
            Vector3 target, from; float fov;
            switch (preset)
            {
                case "closeup":
                {
                    Vector3 h = HeadOf(_star[set]) + Vector3.up * 0.31f;
                    target = h + Vector3.down * 0.12f; from = h + new Vector3(-0.55f, 0.02f, 2.05f); fov = 26f; break;
                }
                case "riff":
                    target = new Vector3(x + 3f, 0.55f, 0f); from = new Vector3(x + 3f - 0.9f, 0.95f, 1.9f); fov = 30f; break;
                case "crew":
                    target = new Vector3(x + 7.15f, 0.92f, 0f); from = new Vector3(x + 7.15f, 1.25f, 5.4f); fov = 30f; break;
                default:
                    target = new Vector3(x, 0.86f, 0f); from = new Vector3(x - 0.45f, 1.12f, 3.6f); fov = 30f; break;
            }
            cam.transform.position = from;
            cam.transform.rotation = Quaternion.LookRotation(target - from, Vector3.up);
            cam.fieldOfView = fov;
        }

        // ---------------------------------------------------------------- numbers

        static string F(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        void Metrics()
        {
            // new look: every character's mesh, renderers and draw calls
            foreach (var kv in _star) Count(kv.Key + "_star", kv.Value);
            foreach (var kv in _riff) Count(kv.Key + "_riff", kv.Value);
            foreach (var kv in _crew) for (int i = 0; i < kv.Value.Count; i++) Count(kv.Key + "_crew" + i, kv.Value[i]);
            // apply cost: the same 18 looks through each Star (9 slice looks twice), garbage and time per apply
            foreach (var kv in _star)
            {
                var body = kv.Value.GetComponent<Char12Body>();
                StarWardrobe sw = body == null ? StarWardrobe.On(kv.Value) : null;
                double ms = 0, maxMs = 0; long bytes = 0, maxBytes = 0; int n = 0;
                for (int rep = 0; rep < 2; rep++)
                    for (int o = 0; o < 3; o++)
                        for (int h = 0; h < 3; h++)
                        {
                            AvatarLook l = SliceLook(o, (h + rep) % 3);
                            long m0 = Profiler.GetMonoUsedSizeLong();
                            var t = Stopwatch.StartNew();
                            if (body != null) { body.Apply(l); body.BuildNow(); } else sw.Apply(l);
                            t.Stop();
                            long g = Math.Max(0L, Profiler.GetMonoUsedSizeLong() - m0);
                            ms += t.Elapsed.TotalMilliseconds; bytes += g; n++;
                            maxMs = Math.Max(maxMs, t.Elapsed.TotalMilliseconds); maxBytes = Math.Max(maxBytes, g);
                        }
                UnityEngine.Debug.Log("WT_C12_APPLY set=" + kv.Key + " applies=" + n + " ms_avg=" + F(ms / n) + " ms_max=" + F(maxMs) + " garbageKB_avg=" + F(bytes / 1024.0 / n) + " garbageKB_max=" + F(maxBytes / 1024.0)
                    + " counter=mono-used");
                Look(kv.Key, SliceLook(0, 0));
            }
            UnityEngine.Debug.Log("WT_C12_MEMORY monoUsedMB=" + F(Profiler.GetMonoUsedSizeLong() / 1048576.0) + " allocatedMB=" + F(Profiler.GetTotalAllocatedMemoryLong() / 1048576.0));
        }

        void Count(string who, GameObject g)
        {
            int renderers = 0, draws = 0, verts = 0, tris = 0, blend = 0;
            long meshBytes = 0, texBytes = 0;
            var seen = new HashSet<UnityEngine.Object>();
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                Mesh m = r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : (r.GetComponent<MeshFilter>() != null ? r.GetComponent<MeshFilter>().sharedMesh : null);
                if (m == null) continue;
                renderers++;
                draws += Mathf.Max(1, Mathf.Min(m.subMeshCount, r.sharedMaterials.Length));
                verts += m.vertexCount; tris += (int)(m.GetIndexCount(0) / 3);
                blend += m.blendShapeCount;
                if (seen.Add(m)) meshBytes += Profiler.GetRuntimeMemorySizeLong(m);
                foreach (Material mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    foreach (string p in mat.GetTexturePropertyNames())
                    {
                        Texture t = mat.GetTexture(p);
                        if (t != null && seen.Add(t)) texBytes += Profiler.GetRuntimeMemorySizeLong(t);
                    }
                }
            }
            UnityEngine.Debug.Log("WT_C12_METRICS who=" + who + " renderers=" + renderers + " drawcalls=" + draws + " verts=" + verts + " tris=" + tris + " blendshapes=" + blend
                + " meshKB=" + F(meshBytes / 1024.0) + " texKB=" + F(texBytes / 1024.0));
        }
    }
}
