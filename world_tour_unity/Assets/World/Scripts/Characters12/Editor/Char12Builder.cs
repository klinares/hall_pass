// Phase 12.0 (CHAR12) / 12.1 (CHAR12b): builds the new-look characters. Everything lands under Assets/World/Art12/Characters; nothing live is edited.
// 12.1: one reshaped KayKit rig per body type (Prop12: the Star an 11-year-old, adults, elders, kids), each with its own humanoid Avatar (Avatars/Avatar12_<body>)
// and rest (Rest/Rest12_<body>; the Star's is still Rest12_Human), Bellatrix's rig scaled to a shepherd beside the Star, prefabs Star12, Riff12, Crew12_Mint/Orange/Yellow
// (adults now) and the townspeople Folk12_Mom, _Dad, _Grandma, _Grandpa, _Boy, _Kid.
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

        [MenuItem("World Tour/Phase 12/Build characters (12.1)")]
        public static void BuildAll()
        {
            foreach (string d in new[] { "Textures", "Materials", "Rest", "Prefabs", "Scenes", "Avatars" })
                if (!AssetDatabase.IsValidFolder(Root + "/" + d)) { Directory.CreateDirectory(Root + "/" + d); }
            AssetDatabase.Refresh();
            MakeDetailAtlas();
            Material mat = MakeMaterial();
            var rests = new Dictionary<Body12, Rest12>();
            foreach (Body12 body in System.Enum.GetValues(typeof(Body12))) rests[body] = MakeHumanRest(body);
            Rest12 riff = MakeDogRest();
            var star = MakePerson("Star12", rests[Body12.Girl], mat, StarDefault());
            var crew = new[]
            {
                MakePerson("Crew12_Mint", rests[CrewBodies[0]], mat, Slice12Characters.CrewLooks[0]),
                MakePerson("Crew12_Orange", rests[CrewBodies[1]], mat, Slice12Characters.CrewLooks[1]),
                MakePerson("Crew12_Yellow", rests[CrewBodies[2]], mat, Slice12Characters.CrewLooks[2]),
            };
            var town = new GameObject[TownNames.Length];
            for (int i = 0; i < TownNames.Length; i++) town[i] = MakePerson(TownNames[i], rests[TownBodies[i]], mat, TownLooks[i]);
            var dog = MakeRiff(riff, mat);
            MakeCast(star, dog, crew, rests[Body12.Girl], riff, mat);
            MakeStage(star, dog, crew, town);
            AssetDatabase.SaveAssets();
            Debug.Log("WT_C12_BUILD ok prefabs=" + PrefabDir + " stage=" + StagePath);
        }

        // ---------------------------------------------------------------- the cast

        /// <summary>The crew are adults (a woman, a man, an older woman); their looks stay the 12.0 ones.</summary>
        public static readonly Body12[] CrewBodies = { Body12.Woman, Body12.Man, Body12.ElderWoman };

        public static readonly string[] TownNames = { "Folk12_Mom", "Folk12_Dad", "Folk12_Grandma", "Folk12_Grandpa", "Folk12_Boy", "Folk12_Kid" };
        public static readonly Body12[] TownBodies = { Body12.Woman, Body12.Man, Body12.ElderWoman, Body12.ElderMan, Body12.Boy, Body12.Kid };

        /// <summary>Townspeople in ordinary clothes (catalogue ids and palette colours, so they read like the Star's own wardrobe).</summary>
        public static readonly Look12[] TownLooks =
        {
            new Look12 { top = "top:cardigan", topColor = 9, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:flats", shoesColor = 19, hair = "hair:ponytail", hairColor = 19, face = "face:smile", skin = 3, bag = "bag:tote", bagColor = 21 },
            new Look12 { top = "top:polo", topColor = 13, bottom = "bottom:cargo", bottomColor = 8, shoes = "shoes:sneakers", shoesColor = 22, hair = "hair:fringe", hairColor = 23, face = "face:bigsmile", skin = 5, glasses = "glasses:square", glassesColor = 23 },
            new Look12 { top = "top:sweater", topColor = 3, bottom = "bottom:pleated", bottomColor = 22, shoes = "shoes:flats", shoesColor = 23, hair = "hair:bun", hairColor = 22, face = "face:happy", skin = 1, glasses = "glasses:round", glassesColor = 18 },
            new Look12 { top = "top:vest", topColor = 19, bottom = "bottom:joggers", bottomColor = 22, shoes = "shoes:boots", shoesColor = 19, hair = "hair:spikes", hairColor = 20, hat = "hat:beret", hatColor = 2, face = "face:smile", skin = 7 },
            new Look12 { top = "top:tee", topColor = 4, topPattern = 1, bottom = "bottom:shorts", bottomColor = 12, shoes = "shoes:hightops", shoesColor = 14, hair = "hair:curls", hairColor = 19, hat = "hat:cap", hatColor = 14, face = "face:bigsmile", skin = 6, bag = "bag:backpack", bagColor = 6 },
            new Look12 { top = "top:raincoat", topColor = 7, bottom = "bottom:leggings", bottomColor = 16, shoes = "shoes:rainboots", shoesColor = 7, hair = "hair:pigtails", hairColor = 18, face = "face:freckles", skin = 0 },
        };

        /// <summary>The Star's new-save look (AvatarLook.NewSave, builder RENAME): long straight darkest-brown hair parted near the middle, a navy sweatshirt, light denim
        /// shorts, lilac sparkly clogs, a lilac crossbody waist bag; Bellatrix wears the purple buckle collar.</summary>
        public static Look12 StarDefault()
        {
            return new Look12
            {
                top = "top:sweatshirt", topColor = AvatarCatalogue.Navy, bottom = "bottom:denimshorts", bottomColor = 13, shoes = "shoes:clogs", shoesColor = 15,
                hair = "hair:straight", hairColor = AvatarCatalogue.Espresso, hat = "hat:none", face = "face:smile", skin = 2, bag = "bag:waistbag", bagColor = 15,   // 12.2 (POLISH12): espresso, as AvatarLook.NewSave
                dog = "dog:buckle", dogColor = 16,
            };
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

        // ---------------------------------------------------------------- rest poses and reshaped rigs

        public static string RestPath(Body12 b) { return b == Body12.Girl ? HumanRestPath : Root + "/Rest/Rest12_" + b + ".asset"; }
        static string AvatarPath(Body12 b) { return Root + "/Avatars/Avatar12_" + b + ".asset"; }

        /// <summary>Records a rest from a prefab root: bind poses and joint positions of every uniquely named bone (renderers skipped).</summary>
        static Rest12 Record(GameObject root, string path)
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
            return r;
        }

        /// <summary>
        /// Moves the humanoid joints of a KayKit Rig_Medium (under <paramref name="root"/>, model units) to a body's proportions, keeping every bone's rotation.
        /// Returns the moved bones' names and their new local positions.
        /// </summary>
        static void ReshapeHuman(GameObject root, Prop12 p, List<string> names, List<Vector3> locals)
        {
            var targets = new List<KeyValuePair<Transform, Vector3>>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                Vector3 m;
                if (p.Joint(t.name, out m)) targets.Add(new KeyValuePair<Transform, Vector3>(t, root.transform.TransformPoint(m)));
            }
            // parents come before children in GetComponentsInChildren, so absolute positions can be set in order
            var rot = new Dictionary<Transform, Quaternion>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) rot[t] = t.rotation;
            foreach (var kv in targets) kv.Key.position = kv.Value;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.rotation = rot[t];
            foreach (var kv in targets) { names.Add(kv.Key.name); locals.Add(kv.Key.localPosition); }
        }

        /// <summary>
        /// Puts the rig in the humanoid avatar's own T-pose (the source avatar's skeleton rotations and positions) before it is reshaped, so the new avatar's reference
        /// pose matches the one the clips were retargeted against (12.1 first run, built from the prefab's rest rotations: the feet pointed straight down).
        /// </summary>
        static void TPose(GameObject root, Body12 body)
        {
            Animator an = root.GetComponentInChildren<Animator>(true);
            if (an == null || an.avatar == null) return;
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in an.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
            int changed = 0;
            foreach (SkeletonBone sb in an.avatar.humanDescription.skeleton)
            {
                Transform t;
                if (!byName.TryGetValue(sb.name, out t) || t == an.transform) continue;
                float d = Quaternion.Angle(t.localRotation, sb.rotation);
                if (d > 0.5f || (t.localPosition - sb.position).magnitude > 0.001f)
                {
                    if (body == Body12.Girl) Debug.Log("WT_C12_TPOSE " + sb.name + " rot differs " + d.ToString("0.0") + " deg, pos " + (t.localPosition - sb.position).magnitude.ToString("0.000"));
                    changed++;
                }
                t.localRotation = sb.rotation;
                t.localPosition = sb.position;
            }
            if (body == Body12.Girl) Debug.Log("WT_C12_TPOSE bones changed=" + changed);
        }

        static Rest12 MakeHumanRest(Body12 body)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StarPrefab);
            try
            {
                Prop12 p = Prop12.Of(body);
                var names = new List<string>(); var locals = new List<Vector3>();
                TPose(root, body);
                ReshapeHuman(root, p, names, locals);
                Avatar av = BuildAvatar(root, body);
                // 12.1 (CHAR12c): record the RESHAPED skeleton. Rounds 1-2 recorded after the avatar swap had rebound the Animator, which wrote the chibi bone
                // positions back: the bind poses were the chibi's while the live bones were reshaped, so the skin tore (head 0.35 m above the neck, arms to the knees)
                var byName = new Dictionary<string, Transform>();
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (!byName.ContainsKey(t.name)) byName[t.name] = t;
                for (int i = 0; i < names.Count; i++) { Transform t; if (byName.TryGetValue(names[i], out t)) t.localPosition = locals[i]; }
                Rest12 r = Record(root, RestPath(body));
                r.body = (int)body; r.shapeNames = names.ToArray(); r.shapeLocal = locals.ToArray(); r.avatar = av;
                r.scaleChild = ""; r.scaleValue = 0f; r.design = 1f;
                EditorUtility.SetDirty(r);
                Debug.Log("WT_C12_REST body=" + body + " bones=" + r.names.Length + " moved=" + names.Count + " restHipsY=" + r.At("hips").y.ToString("0.000") + " restHeadY=" + r.At("head").y.ToString("0.000") + " height=" + p.World.ToString("0.00") + "m heads=" + p.Heads
                    + " avatar=" + (av != null && av.isValid && av.isHuman ? "human-ok" : "FAILED"));
                return r;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>A humanoid avatar for the reshaped skeleton: the source avatar's human mapping, the new bone positions (so the clips retarget onto the new lengths).</summary>
        static Avatar BuildAvatar(GameObject root, Body12 body)
        {
            Animator an = root.GetComponentInChildren<Animator>(true);
            if (an == null || an.avatar == null || !an.avatar.isHuman) { Debug.LogWarning("WT_C12_AVATAR no humanoid source avatar on " + root.name); return null; }
            HumanDescription hd = an.avatar.humanDescription;
            var all = new Dictionary<string, Transform>();
            foreach (Transform t in an.GetComponentsInChildren<Transform>(true)) if (!all.ContainsKey(t.name)) all[t.name] = t;
            // the skeleton: every transform of this hierarchy as it now stands (the reshaped T-pose); the source avatar's list also named the model's
            // root ("Rogue(Clone)") and its props, which are not here
            var sk = new List<SkeletonBone>();
            foreach (Transform t in an.GetComponentsInChildren<Transform>(true))
            {
                // the root itself in its own frame: position 0, no rotation, scale 1. With the prefab's 0.85 in the skeleton the avatar's human scale already held
                // it, the Animator applied it again under the scaled root, and the hips sat 0.85 times too low (first build: her feet 3 to 8 cm under the ground)
                bool isRoot = t == an.transform;
                sk.Add(new SkeletonBone { name = t.name, position = isRoot ? Vector3.zero : t.localPosition, rotation = isRoot ? Quaternion.identity : t.localRotation, scale = isRoot ? Vector3.one : t.localScale });
            }
            hd.skeleton = sk.ToArray();
            Avatar av = AvatarBuilder.BuildHumanAvatar(an.gameObject, hd);
            av.name = "Avatar12_" + body;
            if (!av.isValid || !av.isHuman) { Debug.LogWarning("WT_C12_AVATAR invalid for " + body); }
            string path = AvatarPath(body);
            if (AssetDatabase.LoadAssetAtPath<Avatar>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(av, path);
            return av;   // not put on this rig: an avatar swap rebinds the Animator, which writes back the old bone positions (see MakeHumanRest)
        }

        /// <summary>Bellatrix's rig: the 12.0 dog rig with its model scaled so she stands about 0.6 m at the withers beside the 1.5 m Star.</summary>
        public const float DogScale = 0.66f;

        static Rest12 MakeDogRest()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(RiffPrefab);
            try
            {
                Transform model = null;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "Model") { model = t; break; }
                float s0 = model != null ? model.localScale.x : 0.24f;
                if (model != null) model.localScale = Vector3.one * s0 * DogScale;
                // 12.1 r4 (CHAR12d): her skeleton reshaped like the people's: every armature bone moved to Dog12.JointPos (design units x DogScale, root space,
                // centred on x 0), parents first, rotations kept; the moved bones' local positions go into the rest so Rest12.Reshape repeats it on any copy
                var all = root.GetComponentsInChildren<Transform>(true);
                var moved = new List<Transform>();
                for (int i = 0; i < Dog12.JointNames.Length; i++)
                {
                    Transform t = null;
                    foreach (Transform x in all) if (x.name == Dog12.JointNames[i]) { t = x; break; }
                    if (t == null) { Debug.LogWarning("WT_C12_REST dog missing bone " + Dog12.JointNames[i]); continue; }
                    t.position = root.transform.TransformPoint(Dog12.JointPos[i] * DogScale);
                    moved.Add(t);
                }
                Rest12 r = Record(root, RiffRestPath);
                r.body = -1; r.avatar = null;
                r.shapeNames = new string[moved.Count]; r.shapeLocal = new Vector3[moved.Count];
                for (int i = 0; i < moved.Count; i++) { r.shapeNames[i] = moved[i].name; r.shapeLocal[i] = moved[i].localPosition; }
                r.scaleChild = "Model"; r.scaleValue = s0 * DogScale; r.design = DogScale;
                EditorUtility.SetDirty(r);
                Debug.Log("WT_C12_REST dog bones=" + r.names.Length + " modelScale=" + r.scaleValue.ToString("0.000") + " reshaped=" + moved.Count
                    + " withers=" + (r.At("Bone.002").y / DogScale).ToString("0.000") + " pelvis=" + r.At("Bone").ToString("F3"));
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
                rest.Reshape(root.transform);   // 12.1 (CHAR12c): avatar first, then the bones (see Rest12.Reshape); the prefab now keeps the reshaped skeleton
                var an = root.GetComponentInChildren<Animator>(true);
                Transform hips = null;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == "hips") { hips = t; break; }
                int hi = System.Array.IndexOf(rest.shapeNames, "hips");
                bool shaped = hips != null && hi >= 0 && (hips.localPosition - rest.shapeLocal[hi]).magnitude < 1e-4f && an != null && an.avatar == rest.avatar;
                Debug.Log("WT_C12_PREFAB " + name + " shaped=" + shaped + " hipsLocalY=" + (hips != null ? hips.localPosition.y.ToString("0.000") : "?"));
                var body = root.GetComponent<Char12Body>();
                if (body == null) body = root.AddComponent<Char12Body>();
                body.kind = Char12Body.Kind.Human; body.rest = rest; body.material = mat; body.look = look;
                // 12.1 r4 (CHAR12d): the crew and townspeople come in crowds: they build one a frame and share a mesh per look (Char12Queue); the Star builds at once
                body.queued = name != "Star12"; body.shareMesh = name != "Star12";
                Prop12 p = Prop12.Of((Body12)rest.body);
                body.bounds = new Bounds(new Vector3(0f, p.H * 0.5f, 0f), new Vector3(p.H * 1.3f, p.H * 1.25f, p.H * 0.9f));
                root.name = name;
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabDir + "/" + name + ".prefab");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static GameObject MakeRiff(Rest12 rest, Material mat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(RiffPrefab);
            try
            {
                foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Object.DestroyImmediate(smr.gameObject);
                rest.Reshape(root.transform);
                var body = root.GetComponent<Char12Body>();
                if (body == null) body = root.AddComponent<Char12Body>();
                body.kind = Char12Body.Kind.Dog; body.rest = rest; body.material = mat;
                body.look = new Look12 { dog = "dog:buckle", dogColor = 16 };
                // 12.1 r4: she is posed by Bella12Pose (stand, trot, sit); the armature's own clips would write the old bone positions back
                foreach (var an in root.GetComponentsInChildren<Animator>(true)) an.runtimeAnimatorController = null;
                body.bounds = new Bounds(new Vector3(0.05f, 0.5f, 0f), new Vector3(1.4f, 1.4f, 2.0f));
                if (root.GetComponent<Bella12Pose>() == null) root.AddComponent<Bella12Pose>();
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

        static void MakeStage(GameObject star, GameObject riff, GameObject[] crew, GameObject[] town)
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
            // a warm street lamp for the night shot (off by day)
            var lg = new GameObject("Lamp");
            var ll = lg.AddComponent<Light>();
            ll.type = LightType.Point; ll.color = new Color(1f, 0.78f, 0.5f); ll.intensity = 6f; ll.range = 6f; ll.shadows = LightShadows.None;
            lg.transform.position = new Vector3(33.2f, 2.4f, 1.4f);
            lg.SetActive(false);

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
            stg.cam = cam; stg.sun = lt; stg.lamp = ll;
            stg.material = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            stg.newStar = star; stg.newRiff = riff; stg.newCrew = crew; stg.town = town;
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
            Matrix4x4[] hb = null;
            int n = 0; double total = 0;
            foreach (string slot in new[] { AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Hat, AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Guitar, AvatarCatalogue.Face })
                foreach (AvatarItem it in AvatarCatalogue.InSlot(slot))
                {
                    AvatarLook l = StarDefault().ToAvatar();
                    l.Set(slot, new AvatarPick(it.Id, 4, slot == AvatarCatalogue.Top || slot == AvatarCatalogue.Bottom ? 1 : 0));
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    Human12.Build(b, hr, l, slot == AvatarCatalogue.Guitar);
                    b.ToMesh(m, Char12Body.HumanBindOf(human, ref hb));
                    sw.Stop();
                    total += sw.Elapsed.TotalMilliseconds; n++;
                    Debug.Log("WT_C12_MEASURE id=" + it.Id + " verts=" + m.vertexCount + " tris=" + b.T.Count / 3 + " ms=" + sw.Elapsed.TotalMilliseconds.ToString("0.0"));
                }
            var dr = new Dog12.Rig(dog);
            foreach (AvatarItem it in AvatarCatalogue.InSlot(AvatarCatalogue.Dog))
            {
                Dog12.Build(b, dr, new AvatarPick(it.Id, 16)); b.ToMesh(m, dog.bind);
                Debug.Log("WT_C12_MEASURE id=" + it.Id + " verts=" + m.vertexCount + " tris=" + b.T.Count / 3);
            }
            Dog12.Build(b, dr, new AvatarPick("dog:buckle", 16)); b.ToMesh(m, dog.bind);
            Debug.Log("WT_C12_MEASURE id=dog:buckle verts=" + m.vertexCount + " tris=" + b.T.Count / 3);
            Debug.Log("WT_C12_MEASURE people=" + n + " avgMs=" + (total / Mathf.Max(1, n)).ToString("0.0"));
            Object.DestroyImmediate(m);
        }
    }
}
