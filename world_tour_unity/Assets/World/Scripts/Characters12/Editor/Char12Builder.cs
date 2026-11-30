// Phase 12.0 (CHAR12): builds the new-look character slice. Everything lands under Assets/World/Art12/Characters; nothing live is edited.
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod WorldTour.World.Characters12.EditorTools.Char12Builder.BuildAll
// Makes: Textures/char12_detail_n.png (2x2 detail normals generated here: weave, knit, strands, fur), Materials/Char12.mat and stage_ground.mat,
// Rest/Rest12_Human.asset (from Star.prefab) and Rest12_Riff.asset (from Riff.prefab), Prefabs/Star12, Riff12, Crew12_Mint, Crew12_Orange, Crew12_Yellow, SliceCast12,
// Scenes/Char12_Stage.unity (the shot stage: the coffee street's light and post profile, old and new sets side by side).
//   -executeMethod ...Char12Builder.Measure   logs the editor-side build cost of the slice looks (vertices, ms, garbage) without a GPU.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12.EditorTools
{
    public static class Char12Builder
    {
        public const string Root = "Assets/World/Art12/Characters";
        public const string TexPath = Root + "/Textures/char12_detail_n.png";
        public const string MatPath = Root + "/Materials/Char12.mat";
        public const string GroundPath = Root + "/Materials/stage_ground.mat";
        public const string HumanRestPath = Root + "/Rest/Rest12_Human.asset";
        public const string RiffRestPath = Root + "/Rest/Rest12_Riff.asset";
        public const string PrefabDir = Root + "/Prefabs";
        public const string StagePath = Root + "/Scenes/Char12_Stage.unity";
        const string StarPrefab = "Assets/World/Prefabs/Star.prefab", RiffPrefab = "Assets/World/Prefabs/Riff.prefab";
        const string CoffeeScene = "Assets/World/Scenes/Place_Coffee.unity", CoffeeProfile = "Assets/World/Settings/CoffeeVolumeProfile.asset";

        [MenuItem("World Tour/Phase 12/Build character slice")]
        public static void BuildAll()
        {
            foreach (string d in new[] { "Textures", "Materials", "Rest", "Prefabs", "Scenes" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + d)) { Directory.CreateDirectory(Root + "/" + d); }
            AssetDatabase.Refresh();
            MakeDetailAtlas();
            Material mat = MakeMaterial();
            Rest12 human = MakeRest(StarPrefab, HumanRestPath);
            Rest12 riff = MakeRest(RiffPrefab, RiffRestPath);
            var star = MakePerson("Star12", human, mat, new Look12());
            var crew = new[]
            {
                MakePerson("Crew12_Mint", human, mat, Slice12Characters.CrewLooks[0]),
                MakePerson("Crew12_Orange", human, mat, Slice12Characters.CrewLooks[1]),
                MakePerson("Crew12_Yellow", human, mat, Slice12Characters.CrewLooks[2]),
            };
            var dog = MakeRiff(riff, mat);
            MakeCast(star, dog, crew, human, riff, mat);
            MakeStage(star, dog, crew);
            AssetDatabase.SaveAssets();
            Debug.Log("WT_C12_BUILD ok prefabs=" + PrefabDir + " stage=" + StagePath);
        }

        // ---------------------------------------------------------------- detail normals

        static float Frac(float x) { return x - Mathf.Floor(x); }

        static float Height(int tile, float u, float v, float[] fur)
        {
            switch (tile)
            {
                case 0:   // plain weave: warp and weft threads crossing over and under
                {
                    const int n = 16;
                    float fu = Frac(u * n), fv = Frac(v * n);
                    int iu = Mathf.FloorToInt(u * n), iv = Mathf.FloorToInt(v * n);
                    bool over = ((iu + iv) & 1) == 0;
                    float warp = Mathf.Pow(Mathf.Sin(Mathf.PI * fu), 0.6f) * (over ? 1f : 0.45f) * (0.75f + 0.25f * Mathf.Sin(Mathf.PI * fv));
                    float weft = Mathf.Pow(Mathf.Sin(Mathf.PI * fv), 0.6f) * (over ? 0.45f : 1f) * (0.75f + 0.25f * Mathf.Sin(Mathf.PI * fu));
                    return Mathf.Max(warp, weft);
                }
                case 1:   // knit: columns of V stitches
                {
                    const int nc = 8, nr = 10;
                    float x = Frac(u * nc) - 0.5f, y = Frac(v * nr) - 0.5f;
                    float l = Mathf.Exp(-((x + 0.2f - y * 0.4f) * (x + 0.2f - y * 0.4f) / 0.018f + y * y / 0.09f));
                    float r = Mathf.Exp(-((x - 0.2f + y * 0.4f) * (x - 0.2f + y * 0.4f) / 0.018f + y * y / 0.09f));
                    return Mathf.Max(l, r);
                }
                case 2:   // hair strands along v
                {
                    float h = 0.5f * Mathf.Sin(2f * Mathf.PI * (14f * u + 0.25f * Mathf.Sin(2f * Mathf.PI * v)))
                            + 0.3f * Mathf.Sin(2f * Mathf.PI * (27f * u + 0.6f + 0.3f * Mathf.Sin(2f * Mathf.PI * (2f * v + 0.3f))))
                            + 0.2f * Mathf.Sin(2f * Mathf.PI * (47f * u + 0.8f * Mathf.Sin(2f * Mathf.PI * v + 1f)));
                    return 0.5f + 0.5f * h;
                }
                default:  // fur: stamped short strands (precomputed)
                {
                    int x = Mathf.Clamp(Mathf.FloorToInt(u * 256f), 0, 255), y = Mathf.Clamp(Mathf.FloorToInt(v * 256f), 0, 255);
                    return fur[y * 256 + x];
                }
            }
        }

        static float[] FurField()
        {
            var f = new float[256 * 256];
            var rnd = new System.Random(12);
            for (int k = 0; k < 2600; k++)
            {
                float cx = (float)rnd.NextDouble() * 256f, cy = (float)rnd.NextDouble() * 256f;
                float len = 14f + (float)rnd.NextDouble() * 16f, w = 1.4f + (float)rnd.NextDouble() * 1.4f, tilt = ((float)rnd.NextDouble() - 0.5f) * 0.35f;
                float hgt = 0.55f + (float)rnd.NextDouble() * 0.45f;
                for (int dy = 0; dy < (int)len; dy++)
                    for (int dx = -4; dx <= 4; dx++)
                    {
                        float t = dy / len;
                        float px = cx + dx + tilt * dy, py = cy + dy;
                        float prof = Mathf.Exp(-(dx * dx) / (w * w)) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, t * 1.2f + 0.05f)) * hgt;
                        int ix = ((int)px % 256 + 256) % 256, iy = ((int)py % 256 + 256) % 256;
                        f[iy * 256 + ix] = Mathf.Max(f[iy * 256 + ix], prof);
                    }
            }
            return f;
        }

        static void MakeDetailAtlas()
        {
            const int T = 256, W = 512;
            float[] fur = FurField();
            var h = new float[4][];
            for (int k = 0; k < 4; k++)
            {
                h[k] = new float[T * T];
                for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) h[k][y * T + x] = Height(k, (x + 0.5f) / T, (y + 0.5f) / T, fur);
            }
            float[] strength = { 2.2f, 3.0f, 1.6f, 2.4f };
            var tex = new Texture2D(W, W, TextureFormat.RGBA32, false, true);
            var px = new Color32[W * W];
            for (int k = 0; k < 4; k++)
            {
                int ox = (k % 2) * T, oy = (k / 2) * T;
                for (int y = 0; y < T; y++)
                    for (int x = 0; x < T; x++)
                    {
                        float dx = h[k][y * T + (x + 1) % T] - h[k][y * T + (x + T - 1) % T];
                        float dy = h[k][((y + 1) % T) * T + x] - h[k][((y + T - 1) % T) * T + x];
                        Vector3 n = new Vector3(-dx * strength[k], -dy * strength[k], 1f).normalized;
                        px[(oy + y) * W + ox + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    }
            }
            tex.SetPixels32(px);
            File.WriteAllBytes(TexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
            var imp = (TextureImporter)AssetImporter.GetAtPath(TexPath);
            imp.textureType = TextureImporterType.NormalMap;
            imp.mipmapEnabled = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.filterMode = FilterMode.Trilinear;
            imp.anisoLevel = 2;
            imp.maxTextureSize = 512;
            imp.SaveAndReimport();
        }

        static Material MakeMaterial()
        {
            Shader sh = Shader.Find("WorldTour/Char12");
            if (sh == null) throw new System.Exception("char12: shader WorldTour/Char12 not found");
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (m == null) { m = new Material(sh) { name = "Char12" }; AssetDatabase.CreateAsset(m, MatPath); }
            m.shader = sh;
            m.SetTexture("_DetailAtlas", AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath));
            m.enableInstancing = false;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- rest poses

        static Rest12 MakeRest(string prefab, string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefab);
            try
            {
                var names = new List<string>(); var bind = new List<Matrix4x4>(); var pos = new List<Vector3>();
                var counts = new Dictionary<string, int>();
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) counts[t.name] = counts.TryGetValue(t.name, out int c) ? c + 1 : 1;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == root.transform || t.GetComponent<Renderer>() != null || counts[t.name] > 1) continue;
                    names.Add(t.name);
                    bind.Add(t.worldToLocalMatrix * root.transform.localToWorldMatrix);
                    pos.Add(root.transform.InverseTransformPoint(t.position));
                }
                var r = AssetDatabase.LoadAssetAtPath<Rest12>(path);
                bool fresh = r == null;
                if (fresh) r = ScriptableObject.CreateInstance<Rest12>();
                r.names = names.ToArray(); r.bind = bind.ToArray(); r.pos = pos.ToArray();
                if (fresh) AssetDatabase.CreateAsset(r, path); else EditorUtility.SetDirty(r);
                Debug.Log("WT_C12_REST " + path + " bones=" + names.Count);
                return r;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---------------------------------------------------------------- prefabs

        static GameObject MakePerson(string name, Rest12 rest, Material mat, Look12 look)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StarPrefab);
            try
            {
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject);
                foreach (var pc in root.GetComponentsInChildren<PlayerController>(true)) Object.DestroyImmediate(pc);
                var body = root.AddComponent<Char12Body>();
                body.kind = Char12Body.Kind.Human; body.rest = rest; body.material = mat; body.look = look;
                root.name = name;
                string path = PrefabDir + "/" + name + ".prefab";
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static GameObject MakeRiff(Rest12 rest, Material mat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(RiffPrefab);
            try
            {
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject);
                var body = root.AddComponent<Char12Body>();
                body.kind = Char12Body.Kind.Dog; body.rest = rest; body.material = mat;
                body.bounds = new Bounds(new Vector3(0.07f, 0.55f, 0f), new Vector3(1.6f, 1.6f, 2.2f));
                root.name = "Riff12";
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/Riff12.prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void MakeCast(GameObject star, GameObject riff, GameObject[] crew, Rest12 human, Rest12 dog, Material mat)
        {
            var g = new GameObject("SliceCast12");
            try
            {
                var c = g.AddComponent<SliceCast>();
                c.star = star; c.riff = riff; c.crew = crew; c.humanRest = human; c.riffRest = dog; c.material = mat;
                void Spot(string n, Vector3 p, float yaw) { var s = new GameObject(n); s.transform.SetParent(g.transform, false); s.transform.localPosition = p; s.transform.localRotation = Quaternion.Euler(0, yaw, 0); }
                Spot("Cast_Star", new Vector3(0f, 0f, 0f), 180f);
                Spot("Cast_Riff", new Vector3(1.2f, 0f, -0.6f), 0f);
                Spot("Cast_Crew_0", new Vector3(3f, 0f, 2f), 200f);
                Spot("Cast_Crew_1", new Vector3(4.2f, 0f, 2.2f), 180f);
                Spot("Cast_Crew_2", new Vector3(5.4f, 0f, 2f), 160f);
                PrefabUtility.SaveAsPrefabAsset(g, PrefabDir + "/SliceCast12.prefab");
            }
            finally { Object.DestroyImmediate(g); }
        }

        // ---------------------------------------------------------------- the shot stage

        static void MakeStage(GameObject star, GameObject riff, GameObject[] crew)
        {
            // the coffee street's light, read from its scene (not saved)
            Scene cof = EditorSceneManager.OpenScene(CoffeeScene, OpenSceneMode.Single);
            var amb = new[] { RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor };
            AmbientMode ambMode = RenderSettings.ambientMode; float ambI = RenderSettings.ambientIntensity;
            bool fog = RenderSettings.fog; Color fogC = RenderSettings.fogColor; FogMode fogM = RenderSettings.fogMode; float fogD = RenderSettings.fogDensity;
            Material sky = RenderSettings.skybox;
            Light sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            Color sunC = sun != null ? sun.color : new Color(1f, 0.83f, 0.62f); float sunI = sun != null ? sun.intensity : 2.1f;
            Quaternion sunR = sun != null ? sun.transform.rotation : Quaternion.Euler(30f, -40f, 0f);
            float sunS = sun != null ? sun.shadowStrength : 0.9f;

            Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = ambMode; RenderSettings.ambientSkyColor = amb[0]; RenderSettings.ambientEquatorColor = amb[1]; RenderSettings.ambientGroundColor = amb[2];
            RenderSettings.ambientIntensity = ambI;
            RenderSettings.fog = fog; RenderSettings.fogColor = fogC; RenderSettings.fogMode = fogM; RenderSettings.fogDensity = fogD;
            RenderSettings.skybox = sky;

            var sg = new GameObject("Sun");
            var lt = sg.AddComponent<Light>();
            lt.type = LightType.Directional; lt.color = sunC; lt.intensity = sunI; lt.shadows = LightShadows.Soft; lt.shadowStrength = sunS;
            sg.transform.rotation = sunR;
            RenderSettings.sun = lt;

            var vg = new GameObject("Volume");
            var vol = vg.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(CoffeeProfile);

            var gm = AssetDatabase.LoadAssetAtPath<Material>(GroundPath);
            if (gm == null)
            {
                gm = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "stage_ground" };
                AssetDatabase.CreateAsset(gm, GroundPath);
            }
            gm.SetColor("_BaseColor", new Color(0.86f, 0.8f, 0.76f));
            gm.SetFloat("_Smoothness", 0.12f);
            EditorUtility.SetDirty(gm);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(14f, 1f, 6f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = gm;

            var cg = new GameObject("Main Camera");
            cg.tag = "MainCamera";
            var cam = cg.AddComponent<Camera>();
            cam.fieldOfView = 30f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var cd = cg.AddComponent<UniversalAdditionalCameraData>();
            cd.renderPostProcessing = true;
            cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cd.antialiasingQuality = AntialiasingQuality.High;
            cg.AddComponent<AudioListener>();

            var stg = new GameObject("Char12Stage").AddComponent<Char12Stage>();
            stg.cam = cam;
            stg.newStar = star; stg.newRiff = riff; stg.newCrew = crew;
            stg.oldStar = AssetDatabase.LoadAssetAtPath<GameObject>(StarPrefab);
            stg.oldRiff = AssetDatabase.LoadAssetAtPath<GameObject>(RiffPrefab);
            stg.oldCrew = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Crew_Mint.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Crew_Orange.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Crew_Yellow.prefab"),
            };
            EditorSceneManager.SaveScene(s, StagePath);
        }

        // ---------------------------------------------------------------- editor-side numbers

        public static void Measure()
        {
            var human = AssetDatabase.LoadAssetAtPath<Rest12>(HumanRestPath);
            var dog = AssetDatabase.LoadAssetAtPath<Rest12>(RiffRestPath);
            var b = new Build12();
            var m = new Mesh();
            var hr = new Human12.Rig(human);
            for (int rep = 0; rep < 3; rep++)
                for (int o = 0; o < 3; o++)
                    for (int h = 0; h < 3; h++)
                    {
                        AvatarLook l = Char12Stage.SliceLook(o, h);
                        long g0 = System.GC.GetAllocatedBytesForCurrentThread();
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        Human12.Build(b, hr, l);
                        b.ToMesh(m, human.bind);
                        sw.Stop();
                        long g = System.GC.GetAllocatedBytesForCurrentThread() - g0;
                        if (rep == 2) Debug.Log("WT_C12_MEASURE look=" + o + "," + h + " verts=" + m.vertexCount + " tris=" + b.T.Count / 3 + " ms=" + sw.Elapsed.TotalMilliseconds.ToString("0.0") + " garbageKB=" + (g / 1024.0).ToString("0.0"));
                    }
            var dr = new Dog12.Rig(dog);
            Dog12.Build(b, dr); b.ToMesh(m, dog.bind);
            Debug.Log("WT_C12_MEASURE riff verts=" + m.vertexCount + " tris=" + b.T.Count / 3);
            Object.DestroyImmediate(m);
        }
    }
}
