// Phase 12.1 (CHAR12c): editor stills and measurements of the new-look characters, posed with their real clips (idle and walk), without a WebGL build.
// The prefabs are spawned exactly as the stage and Town12_Preview spawn them (no extra reshape), so a prefab saved with the wrong skeleton shows here.
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod WorldTour.World.Characters12.EditorTools.Char12Look.BuildAndShoot -c12out <dir> -quit
// Writes <dir>/<who>_<pose>_<view>.png (orthographic, 1 px = 2.5 mm) and <dir>/look.json (joint heights, crown, fingertips, soles), and logs WT_C12_LOOK lines.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12.EditorTools
{
    public static class Char12Look
    {
        const int W = 480, Hpx = 840;
        const float PxPerM = 400f;   // 2.5 mm a pixel: 2.1 m tall frames
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>BuildAll, then the stills, in one Unity run.</summary>
        public static void BuildAndShoot() { Char12Builder.BuildAll(); Shoot(); }

        static string Arg(string key, string def)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == key) return a[i + 1];
            return def;
        }

        static string F(float v) { return v.ToString("0.0000", Inv); }

        public static void Shoot()
        {
            string outDir = Arg("-c12out", Path.GetFullPath("../unity_team/wip_char12b/probe"));
            string who = Arg("-c12who", "Star12,Crew12_Mint,Crew12_Orange,Crew12_Yellow,Folk12_Mom,Folk12_Dad,Folk12_Grandma,Folk12_Grandpa,Folk12_Boy,Folk12_Kid,Riff12");
            Directory.CreateDirectory(outDir);
            // shaders not yet compiled in this editor's cache draw NOTHING under asynchronous compilation (rounds r3a-r3d: empty stills); compile them now
            ShaderUtil.allowAsyncCompilation = false;
            // the project's default pipeline is the 2D one, which draws no UniversalForward pass (rounds r3a-r3e: empty stills); like PlaceAPreview, point the
            // pipeline at the 3D asset for the shots and put it back after (job.sh also reverts any ProjectSettings change)
            RenderPipelineAsset oldQ = QualitySettings.renderPipeline, oldG = GraphicsSettings.defaultRenderPipeline;
            var pipe = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/World/Settings/UniversalRP_3D.asset");
            if (pipe != null) { QualitySettings.renderPipeline = pipe; GraphicsSettings.defaultRenderPipeline = pipe; }
            try { ShootAll(outDir, who); }
            finally { QualitySettings.renderPipeline = oldQ; GraphicsSettings.defaultRenderPipeline = oldG; }
        }

        static void ShootAll(string outDir, string who)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.8f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.6f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.33f, 0.31f);
            var lg = new GameObject("Key");
            var key = lg.AddComponent<Light>();
            key.type = LightType.Directional; key.color = new Color(1f, 0.95f, 0.88f); key.intensity = 1.5f; key.shadows = LightShadows.None;
            lg.transform.rotation = Quaternion.Euler(30f, 200f, 0f);
            RenderSettings.sun = key;

            var cg = new GameObject("Cam");
            var cam = cg.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Hpx / PxPerM * 0.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.93f, 0.92f, 0.9f);
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 30f;
            var cd = cg.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = false;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cd.renderShadows = false;
            var rt = new RenderTexture(W, Hpx, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(W, Hpx, TextureFormat.RGB24, false);

            var json = new StringBuilder("{\n");
            bool first = true;
            foreach (string name in who.Split(','))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Char12Builder.PrefabDir + "/" + name + ".prefab");
                if (prefab == null) { Debug.LogWarning("WT_C12_LOOK missing " + name); continue; }
                bool dog = name.StartsWith("Riff");
                string[] poses = dog ? new[] { "stand", "trot", "sit" } : new[] { "idle", "walk" };
                foreach (string pose in poses)
                {
                    var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    g.transform.position = Vector3.zero;
                    g.transform.rotation = Quaternion.identity;
                    var body = g.GetComponent<Char12Body>();
                    body.EnsureShape();
                    body.Rebuild();
                    Pose(g, pose, dog);
                    string m = Measure(g, body, name, pose, dog);
                    json.Append(first ? "" : ",\n").Append("  \"").Append(name).Append('_').Append(pose).Append("\": ").Append(m);
                    first = false;
                    // the posed body as a static baked mesh (edit-mode cameras do not draw the skinned renderer here), plus a 1.5 m pole with a tick every 0.25 m
                    var bm = new Mesh();
                    body.Renderer.BakeMesh(bm, true);
                    var still = new GameObject("Still");
                    still.transform.SetPositionAndRotation(body.Renderer.transform.position, body.Renderer.transform.rotation);
                    still.transform.localScale = body.Renderer.transform.lossyScale;   // BakeMesh leaves the rig root's 0.85 out
                    still.AddComponent<MeshFilter>().sharedMesh = bm;
                    still.AddComponent<MeshRenderer>().sharedMaterial = Arg("-c12mat", "real") == "still" ? StillMat() : body.Renderer.sharedMaterial;
                    body.Renderer.enabled = false;
                    var pole = Pole(dog);
                    foreach (string view in new[] { "front", "side" })
                    {
                        float cy = Hpx / PxPerM * 0.5f - 0.03f;
                        if (view == "front") { cg.transform.position = dog ? new Vector3(0f, cy, -8f) : new Vector3(0f, cy, 8f); cg.transform.rotation = Quaternion.Euler(0f, dog ? 0f : 180f, 0f); }
                        else { cg.transform.position = new Vector3(8f, dog ? 0.6f : cy, dog ? -0.22f : 0f); cg.transform.rotation = Quaternion.Euler(0f, -90f, 0f); }
                        cam.targetTexture = rt;
                        cam.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, W, Hpx), 0, 0);
                        tex.Apply();
                        RenderTexture.active = null;
                        cam.targetTexture = null;
                        File.WriteAllBytes(Path.Combine(outDir, name + "_" + pose + "_" + view + ".png"), tex.EncodeToPNG());
                    }
                    Object.DestroyImmediate(g); Object.DestroyImmediate(still); Object.DestroyImmediate(bm); Object.DestroyImmediate(pole);
                }
            }
            json.Append("\n}\n");
            File.WriteAllText(Path.Combine(outDir, "look.json"), json.ToString());
            Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            Debug.Log("WT_C12_LOOK done " + outDir);
        }

        static Material s_PoleMat, s_Still;

        /// <summary>The stills draw the body's vertex colours with URP's particle lit shader (the Char12 shader draws nothing under an edit-mode Camera.Render in batch
        /// mode); shapes and colours are what these stills check, the real material is checked in the WebGL build.</summary>
        static Material StillMat()
        {
            if (s_Still != null) return s_Still;
            Shader sh = Shader.Find("Hidden/WorldTour/Char12Still");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            s_Still = new Material(sh);
            s_Still.SetColor("_BaseColor", Color.white);
            s_Still.SetFloat("_Smoothness", 0.25f);
            return s_Still;
        }

        /// <summary>A measuring pole beside the figure: 1.5 m (people) or 0.6 m (the dog), dark ticks every 0.25 m (0.1 m for the dog).</summary>
        static GameObject Pole(bool dog)
        {
            if (s_PoleMat == null) { s_PoleMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); s_PoleMat.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.7f)); }
            var root = new GameObject("Pole");
            float h = dog ? 0.6f : 1.5f, step = dog ? 0.1f : 0.25f;
            Vector3 at = dog ? new Vector3(-0.3f, 0f, 0.75f) : new Vector3(-0.5f, 0f, -0.3f);
            void Box(Vector3 c, Vector3 size, Color col)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false); b.transform.localPosition = c; b.transform.localScale = size;
                var m = new Material(s_PoleMat); m.SetColor("_BaseColor", col); b.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            Box(new Vector3(0f, h * 0.5f, 0f), new Vector3(0.02f, h, 0.02f), new Color(0.6f, 0.65f, 0.75f));
            for (float y = 0f; y <= h + 1e-3f; y += step) Box(new Vector3(0f, y, 0f), new Vector3(0.07f, 0.006f, 0.07f), new Color(0.15f, 0.15f, 0.2f));
            root.transform.position = at;
            return root;
        }

        static Transform Find(GameObject g, string n) { foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        /// <summary>People: the Move blend tree at Speed 0 (idle, 0.4 of the clip) or 2 (walk, at the widest stride). Bellatrix: standing, or her sit-and-look-up.</summary>
        static void Pose(GameObject g, string pose, bool dog)
        {
            Animator an = g.GetComponentInChildren<Animator>(true);
            if (dog)
            {
                // 12.1 r4: she is posed by Bella12Pose alone (no clips): standing, mid-trot (left fore and right hind swinging), or sitting and looking up
                var bp = g.GetComponent<Bella12Pose>();
                if (bp != null)
                {
                    bp.forceSit = pose == "sit" ? 1f : 0f;
                    bp.forceTrot = pose == "trot" ? 1.8f : 0f;
                    bp.trotPhase = pose == "trot" ? float.Parse(Arg("-c12trot", "0.72"), Inv) : -1f;
                    bp.lookAt = pose == "sit" ? g.transform.position + new Vector3(0f, 1.32f, -0.9f) : Vector3.zero;
                    bp.EditorPose();
                }
                return;
            }
            if (an == null || an.runtimeAnimatorController == null) return;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            an.applyRootMotion = false;
            float speed = pose == "walk" ? 2f : 0f;
            Transform fl = Find(g, "foot.l"), fr = Find(g, "foot.r");
            float best = -1f, bestT = 0.4f;
            if (pose == "walk")
                for (int k = 0; k < 24; k++)
                {
                    float t = k / 24f;
                    Sample(an, speed, t);
                    float sep = Mathf.Abs(fl.position.z - fr.position.z);
                    sep -= 2.5f * Mathf.Max(fl.position.y, fr.position.y);   // prefer a contact pose: a long stride with both feet near the ground
                    if (sep > best) { best = sep; bestT = t; }
                }
            Sample(an, speed, bestT);
            g.transform.position = Vector3.zero;
            var cb = g.GetComponent<Char12Body>();
            if (cb != null) cb.PostAnimate();   // 12.1 r4: the calm walk, planted soles and relaxed arms, as in the game
        }

        static void Sample(Animator an, float speed, float t)
        {
            an.SetFloat("Speed", speed);
            an.Play("Move", 0, t);
            an.Update(0f);
            an.transform.root.position = Vector3.zero;
        }

        /// <summary>Joint heights and the baked mesh's crown, fingertips and soles (world metres; the character stands at the origin).</summary>
        static string Measure(GameObject g, Char12Body body, string name, string pose, bool dog)
        {
            var sb = new StringBuilder("{");
            void Add(string k, float v) { sb.Append('"').Append(k).Append("\":").Append(F(v)).Append(','); }
            SkinnedMeshRenderer smr = body.Renderer;
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            Vector3[] v = baked.vertices;
            Transform tr = smr.transform;
            var bw = smr.sharedMesh.boneWeights;
            Transform[] bones = smr.bones;
            float minY = 1e9f, maxY = -1e9f, minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
            var groupMin = new Dictionary<string, float>(); var groupMax = new Dictionary<string, float>();
            for (int i = 0; i < v.Length; i++)
            {
                Vector3 w = tr.position + tr.rotation * Vector3.Scale(v[i], tr.lossyScale);
                minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y);
                minX = Mathf.Min(minX, w.x); maxX = Mathf.Max(maxX, w.x); minZ = Mathf.Min(minZ, w.z); maxZ = Mathf.Max(maxZ, w.z);
                if (i >= bw.Length) continue;
                Transform b = bones[bw[i].boneIndex0];
                string gname = b == null ? "?" : b.name.Replace(".l", "").Replace(".r", "");
                float mn, mx;
                if (!groupMin.TryGetValue(gname, out mn) || w.y < mn) groupMin[gname] = w.y;
                if (!groupMax.TryGetValue(gname, out mx) || w.y > mx) groupMax[gname] = w.y;
            }
            Object.DestroyImmediate(baked);
            Add("meshMinY", minY); Add("meshMaxY", maxY); Add("width", maxX - minX); Add("depth", maxZ - minZ);
            foreach (var kv in groupMin) { Add("min_" + kv.Key, kv.Value); Add("max_" + kv.Key, groupMax[kv.Key]); }
            if (!dog)
            {
                foreach (string bn in new[] { "hips", "spine", "chest", "head", "upperarm.l", "lowerarm.l", "wrist.l", "hand.l", "upperleg.l", "lowerleg.l", "foot.l", "toes.l", "toes.r", "foot.r" })
                {
                    Transform t = Find(g, bn);
                    if (t != null) { Add("y_" + bn, t.position.y); if (bn.StartsWith("foot") || bn.StartsWith("toes")) Add("z_" + bn, t.position.z); }
                }
                Transform hips = Find(g, "hips");
                if (hips != null) Add("hipsLocalY", hips.localPosition.y);
                Animator an = g.GetComponentInChildren<Animator>(true);
                if (an != null) Add("humanScale", an.humanScale);
                Prop12 p = Prop12.Of(body.rest != null && body.rest.body >= 0 ? (Body12)body.rest.body : Body12.Girl);
                Add("designWorld", p.World); Add("designHeads", p.Heads);
            }
            sb.Append("\"verts\":").Append(body.Vertices).Append('}');
            string s = sb.ToString();
            Debug.Log("WT_C12_LOOK " + name + " " + pose + " " + s);
            return s;
        }
    }
}
