using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Tests
{
    /// <summary>
    /// 11A builder FACE (advisor P1, 2026-11-29: a crew face drawn solid black with red features): the face judge the browser sweep uses in the build
    /// (<see cref="AvatarSweepCheck.FaceFaults"/>, world_sweep.mjs --only faces) passes a normal face and fails the black one; every face texture over every skin tone reads as skin
    /// while the same decal drawn without blending fails; every face decal material is transparent URP Lit; every crew, keeper and townsperson head is skin where its decal sits;
    /// and the face window the build check frames matches the real decal meshes.
    /// </summary>
    public class FaceCheckTests
    {
        static readonly string[] DecalPrefabs =
        {
            "Assets/World/Prefabs/Crew_Mint.prefab", "Assets/World/Prefabs/Crew_Orange.prefab", "Assets/World/Prefabs/Crew_Yellow.prefab",
            "Assets/World/Gameplay/Resources/SubjectFronts/SubjectFront_science.prefab", "Assets/World/Gameplay/Resources/SubjectFronts/SubjectFront_social_studies.prefab",
        };

        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }

        static Texture2D ReadPng(Texture t)
        {
            string p = AssetDatabase.GetAssetPath(t);
            Assert.IsFalse(string.IsNullOrEmpty(p), "texture " + (t != null ? t.name : "null") + " is not an asset");
            var r = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.IsTrue(r.LoadImage(File.ReadAllBytes(p)), p + " does not decode");
            return r;
        }

        /// <summary>A decal texture over a skin tone, averaged over the judged part of the face: blended (what the transparent decal draws, blended in linear like the GPU),
        /// or drawn without blending (the colour premultiplied by its alpha, nothing of the skin: the black face).</summary>
        static Color Over(Color32[] px, int w, int h, Color skin, bool blended)
        {
            Rect uv = AvatarSweepCheck.FaceSampleUv;
            int x0 = Mathf.FloorToInt(uv.xMin * w), x1 = Mathf.CeilToInt(uv.xMax * w), y0 = Mathf.FloorToInt(uv.yMin * h), y1 = Mathf.CeilToInt(uv.yMax * h);
            Color s = skin.linear, sum = Color.clear;
            int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    Color c = px[y * w + x];
                    float a = c.a;
                    Color l = c.linear;
                    Color o = blended ? l * a + s * (1f - a) : l * a;
                    o.a = 1f;
                    sum += o.gamma; n++;   // each pixel as shown (sRGB), averaged as the build check averages the screen
                }
            Color avg = sum / Mathf.Max(1, n);
            avg.a = 1f;
            return avg;
        }

        /// <param name="drawsFace">false for face_decal.mat itself: it is the template each face clones (AvatarCtx.FaceMat sets the face texture at run time), so it holds none.</param>
        static void AssertDecalMaterial(Material m, string who, bool drawsFace = true)
        {
            Assert.IsNotNull(m, who + ": no material");
            Assert.IsNotNull(m.shader, who + ": no shader");
            Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, who + ": " + m.name + " is not URP Lit");
            Assert.AreEqual(1f, m.GetFloat("_Surface"), who + ": " + m.name + " is not transparent (_Surface)");
            Assert.IsTrue(m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"), who + ": " + m.name + " lacks _SURFACE_TYPE_TRANSPARENT");
            Assert.AreEqual(0f, m.GetFloat("_AlphaClip"), who + ": " + m.name + " clips its alpha");
            Assert.IsFalse(m.IsKeywordEnabled("_ALPHATEST_ON"), who + ": " + m.name + " has _ALPHATEST_ON");
            Assert.AreEqual(0f, m.GetFloat("_ZWrite"), who + ": " + m.name + " writes depth");
            Assert.GreaterOrEqual(m.renderQueue, 2501, who + ": " + m.name + " draws in the opaque queue (" + m.renderQueue + ")");
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, m.GetFloat("_DstBlend"), who + ": " + m.name + " does not blend over the head (_DstBlend)");
            // the alpha is applied once: the shader premultiplies (_ALPHAPREMULTIPLY_ON, URP's own setup for Alpha with preserve specular) and blends One,
            // or it does not and blends SrcAlpha. SrcAlpha with the keyword (face_decal.mat before 11A) multiplied it twice: features fainter than drawn.
            float src = m.GetFloat("_SrcBlend");
            if (m.IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"))
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.One, src, who + ": " + m.name + " premultiplies and then blends SrcAlpha (alpha applied twice)");
            else
                Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.SrcAlpha, src, who + ": " + m.name + " blends without its alpha (_SrcBlend " + src + ")");
            Color bc = m.GetColor("_BaseColor");
            Assert.That(bc.r > 0.99f && bc.g > 0.99f && bc.b > 0.99f && bc.a > 0.99f, who + ": " + m.name + " is tinted " + bc);
            if (!drawsFace) return;
            var faces = WardrobeAssets.Load().faces.Select(f => f.tex).ToList();
            Assert.Contains(m.GetTexture("_BaseMap"), faces, who + ": " + m.name + " draws no face texture");
        }

        [Test]
        public void TheJudge_PassesANormalFace_AndFailsTheBlackFace()
        {
            Color skin = Hex("#f6c09c"), white = new Color(0.98f, 0.98f, 0.94f), head = new Color32(240, 210, 158, 255);
            string n;
            // the coffee crew in RIFF's editor shots, read off them: normal at 21:19, black with red features at 22:06 and 22:31
            Assert.IsEmpty(AvatarSweepCheck.FaceFaults(new Color32(236, 205, 151, 255), head, white, skin, out n), "normal face: " + n);
            List<string> black = AvatarSweepCheck.FaceFaults(new Color32(66, 50, 50, 255), head, white, skin, out n);
            CollectionAssert.Contains(black, "face", "black face: " + n);
            CollectionAssert.Contains(black, "decal_dark", "black face: " + n);
            // a head drawn from a dark palette cell fails as "skin" even with a fine decal on it
            List<string> wrong = AvatarSweepCheck.FaceFaults(new Color32(24, 26, 28, 255), new Color32(26, 28, 30, 255), white, skin, out n);
            CollectionAssert.Contains(wrong, "skin", "dark head: " + n);
            // night: a quarter of the light and blue, the white head carries the light, so the same face still passes
            Color light = new Color(0.22f, 0.26f, 0.42f);
            Color L(Color albedo, float k) { Color c = albedo.linear * light * k; c.a = 1f; return c.gamma; }
            Assert.IsEmpty(AvatarSweepCheck.FaceFaults(L(skin, 0.9f), L(skin, 1f), L(Color.white, 1f), skin, out n), "night face: " + n);
            Assert.IsNotEmpty(AvatarSweepCheck.FaceFaults(L(skin, 0.08f), L(skin, 1f), L(Color.white, 1f), skin, out n), "black night face: " + n);
            CollectionAssert.AreEqual(new[] { "unlit" }, AvatarSweepCheck.FaceFaults(Color.black, Color.black, Color.black, skin, out n));
        }

        [Test]
        public void EveryFace_OverEverySkin_ReadsAsSkin_AndWithoutBlendingFails()
        {
            WardrobeAssets a = WardrobeAssets.Load();
            Assert.IsNotNull(a, "no WardrobeAssets");
            Assert.GreaterOrEqual(a.faces.Length, 8, "face textures");
            var skins = AvatarCatalogue.SkinHex.Select(Hex).ToList();
            skins.Add(new Color32(245, 189, 152, 255));   // the crew's and most townspeople's KayKit skin
            skins.Add(new Color32(139, 100, 77, 255));    // the darkest crowd skin
            foreach (FaceTex ft in a.faces)
            {
                Texture2D t = ReadPng(ft.tex);
                try
                {
                    Color32[] px = t.GetPixels32();
                    int clear = px.Count(p => p.a == 0);
                    Assert.Greater(clear / (float)px.Length, 0.75f, ft.id + ": the decal covers too much of the face (" + clear + " of " + px.Length + " clear)");
                    foreach (Color skin in skins)
                    {
                        string n;
                        Color blended = Over(px, t.width, t.height, skin, true), opaque = Over(px, t.width, t.height, skin, false);
                        Assert.IsEmpty(AvatarSweepCheck.FaceFaults(blended, skin, Color.white, skin, out n), ft.id + " on " + skin + ": " + n);
                        Assert.IsNotEmpty(AvatarSweepCheck.FaceFaults(opaque, skin, Color.white, skin, out n), ft.id + " drawn without blending on " + skin + " passed: " + n);
                    }
                }
                finally { Object.DestroyImmediate(t); }
            }
        }

        [Test]
        public void EveryFaceDecalMaterial_IsTransparentLit()
        {
            AssertDecalMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Wardrobe/face_decal.mat"), "face_decal.mat", false);
            AssertDecalMaterial(AssetDatabase.LoadAssetAtPath<Material>("Assets/World/Wardrobe/face_crew_smile.mat"), "face_crew_smile.mat");
            foreach (string p in DecalPrefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                Assert.IsNotNull(go, p);
                int decals = 0;
                foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.name != "FaceDecal") continue;
                    decals++;
                    Assert.IsTrue(r.enabled, p + ": the FaceDecal renderer is off");
                    AssertDecalMaterial(r.sharedMaterial, p);
                }
                Assert.Greater(decals, 0, p + " has no FaceDecal");
            }
            // the Star's own face part, every face in the catalogue (AvatarCtx clones face_decal.mat with the face's texture)
            var star = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Star.prefab"));
            try
            {
                StarWardrobe w = StarWardrobe.On(star);
                foreach (AvatarItem it in AvatarCatalogue.InSlot(AvatarCatalogue.Face))
                {
                    AvatarLook l = AvatarLook.Default();
                    l.Set(AvatarCatalogue.Face, new AvatarPick(it.Id, 0, 0));
                    w.Apply(l);
                    List<Renderer> rs = AvatarSweepCheck.Renderers(w, AvatarCatalogue.Face);
                    Assert.IsNotEmpty(rs, it.Id + " draws no face");
                    foreach (Renderer r in rs) AssertDecalMaterial(r.sharedMaterial, "Star " + it.Id);
                    Assert.IsNotNull(AvatarSweepCheck.HeadOf(w), "the Star has no head renderer");
                }
            }
            finally { Object.DestroyImmediate(star); }
        }

        static bool IsSkin(Color c) { return c.r >= c.g && c.g >= c.b && c.r >= 0.3f && c.r - c.b >= 0.1f; }

        [Test]
        public void EveryDecalHead_IsSkinWhereTheDecalSits()
        {
            var mats = new List<KeyValuePair<string, Material>>();
            foreach (string p in DecalPrefabs)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                Assert.IsNotNull(go, p);
                foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (r.name != "FaceDecal") continue;
                    SkinnedMeshRenderer head = AvatarSweepCheck.HeadBeside(r);
                    Assert.IsNotNull(head, p + ": no head beside the FaceDecal");
                    mats.Add(new KeyValuePair<string, Material>(p, head.sharedMaterial));
                }
            }
            // the hub's townspeople wear the crowd looks' heads (PlaceHubBuilder.Redress), the crew their own
            foreach (string g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/World/Materials/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string file = Path.GetFileName(path);
                if ((file.StartsWith("crowd_") || file.StartsWith("crew_")) && file.EndsWith("_head.mat")) mats.Add(new KeyValuePair<string, Material>(path, AssetDatabase.LoadAssetAtPath<Material>(path)));
            }
            Assert.Greater(mats.Count, 8, "head materials found");
            foreach (var kv in mats)
            {
                Material m = kv.Value;
                Assert.IsNotNull(m, kv.Key + ": no head material");
                Texture tex = m.GetTexture("_BaseMap");
                Assert.IsNotNull(tex, kv.Key + ": " + m.name + " has no texture");
                Texture2D t = ReadPng(tex);
                try
                {
                    Color c = AvatarSweepCheck.CellAverage(t.GetPixels32(), t.width, t.height, AvatarSweepCheck.SkinCellUv) * m.GetColor("_BaseColor");
                    Assert.IsTrue(IsSkin(c), kv.Key + ": " + m.name + " (" + tex.name + ") is " + c + " where the face decal sits, not skin");
                }
                finally { Object.DestroyImmediate(t); }
            }
        }

        [Test]
        public void TheFaceWindow_MatchesTheCrewDecalMeshes()
        {
            // the build check frames the camera and picks its pixels with AvatarSweepCheck.FacePoint: each decal vertex sits where its UV says (it is pushed 6 mm out along its normal)
            foreach (string model in new[] { "Knight", "Mage" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/World/Wardrobe/Meshes/crew_face_decal_" + model + ".asset");
                Assert.IsNotNull(mesh, model);
                Vector3[] v = mesh.vertices;
                Vector2[] uv = mesh.uv;
                Assert.Greater(v.Length, 10, model);
                for (int i = 0; i < v.Length; i++)
                {
                    Vector3 p = AvatarSweepCheck.FacePoint(uv[i].x, uv[i].y);
                    Assert.Less(Mathf.Abs(p.x - v[i].x), 0.012f, model + " vertex " + i + " x");
                    Assert.Less(Mathf.Abs(p.y - v[i].y), 0.012f, model + " vertex " + i + " y");
                    // the decal keeps whole triangles whose centre is in front (z >= 0.18, AvatarArtBuilder.SkinnedDecal), so a corner on the window's rim, where the head
                    // curves back, may sit lower (measured 0.097 on the Knight, 0.104 on the Mage); inside the judged area the face is in front (measured 0.376 to 0.538)
                    Assert.Greater(v[i].z, 0.05f, model + " vertex " + i + " is not on the front of the head");
                    if (AvatarSweepCheck.FaceSampleUv.Contains(uv[i]))
                        Assert.Greater(v[i].z, 0.3f, model + " vertex " + i + " in the judged area is not on the face");
                }
            }
        }
    }
}
