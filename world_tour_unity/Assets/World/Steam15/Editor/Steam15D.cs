using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldTour.World.Steam15.Editor
{
    /// <summary>Stage 15D graphics for Steam15 only: light shafts and coloured haze, two baked reflection probes, drifting steam, a moving cloud band, a bobbing airship, birds and pennants.
    /// Every piece is visual only (no colliders, no shadows, one combined mesh or a handful of draws), stays out of the bake and the walk mask, and is gathered under "Steam15Fx" so the Lite level can skip it.</summary>
    public static partial class Steam15Builder
    {
        sealed class QB
        {
            public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color ca, Color cb, Color cd, Color ce, Vector2 ua, Vector2 ub, Vector2 ud, Vector2 ue)
            { int o = v.Count; v.Add(a); v.Add(b); v.Add(d); v.Add(e); c.Add(ca); c.Add(cb); c.Add(cd); c.Add(ce); uv.Add(ua); uv.Add(ub); uv.Add(ud); uv.Add(ue); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            public Mesh ToMesh(string name, bool doubleSided)
            {
                var m = new Mesh { name = name }; var vs = new List<Vector3>(v); var us = new List<Vector2>(uv); var cs = new List<Color>(c); var tr = new List<int>(t);
                if (doubleSided) { int n0 = vs.Count; vs.AddRange(v); us.AddRange(uv); cs.AddRange(c); for (int i = 0; i < t.Count; i += 3) { tr.Add(t[i] + n0); tr.Add(t[i + 2] + n0); tr.Add(t[i + 1] + n0); } }   // 15F: the back face gets its own vertices, so its normals do not cancel the front's (shared vertices made zero normals: black pennants)
                m.SetVertices(vs); m.SetUVs(0, us); m.SetColors(cs); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.RecalculateNormals();
                Directory.CreateDirectory(Own + "Meshes"); string p = Own + "Meshes/" + name + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(m, p); return m;
            }
        }

        static Texture2D SaveTex(string file, int w, int h, Func<int, int, Color> px, bool mips, bool repeat)
        {
            string tp = Own + "Textures/" + file + ".png"; Directory.CreateDirectory(Own + "Textures");
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t.SetPixel(x, y, px(x, y));
            File.WriteAllBytes(tp, t.EncodeToPNG()); AssetDatabase.ImportAsset(tp);
            var ti = (TextureImporter)AssetImporter.GetAtPath(tp);
            if (ti != null) { ti.alphaIsTransparency = true; ti.mipmapEnabled = mips; ti.maxTextureSize = 256; ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.Compressed; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        }

        static Material ParticleMat(string name, string shader, Texture2D tex)
        {
            string mp = Own + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, mp); }
            m.shader = Shader.Find(shader); m.mainTexture = tex; EditorUtility.SetDirty(m); return m;
        }

        static float Hash(int x, int y, int s) { unchecked { int h = x * 374761393 + y * 668265263 + s * 1274126177; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        static float VNoise(float x, float y, int s)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy, s), Hash(ix + 1, iy, s), fx), Mathf.Lerp(Hash(ix, iy + 1, s), Hash(ix + 1, iy + 1, s), fx), fy);
        }

        static void GraphicsD(Transform root, Transform dock, float deckTop)
        {
            var fxRoot = new GameObject("Steam15Fx").transform; fxRoot.SetParent(root, false); var fx = fxRoot.gameObject.AddComponent<WorldTour.World.Steam15.Steam15Fx>();
            // ---- light shafts: crossed additive strips along the sun's direction (11 degrees down), a long soft slant through the street gaps, the square and the hall
            Vector3 sunDir = (Quaternion.Euler(11f, 40f, 0f) * Vector3.forward).normalized;
            var shaftTex = SaveTex("Steam15_Shaft", 32, 8, (x, y) => { float u = Mathf.Abs((x + 0.5f) / 32f * 2f - 1f); float a = Mathf.Pow(Mathf.Clamp01(1f - u), 1.6f); return new Color(1f, 0.82f, 0.55f, a); }, false, false);
            var addMat = ParticleMat("Steam15_Shaft", "Mobile/Particles/Additive", shaftTex);
            var sq = new QB();
            var starts = new[] { new Vector3(24f, 9.5f, -34f), new Vector3(17f, 8.5f, -26f), new Vector3(31f, 8f, -28f), new Vector3(20f, 9f, 4f), new Vector3(28f, 8f, 14f), new Vector3(14f, 9f, 20f), new Vector3(30f, 9.5f, 24f), new Vector3(40f, 11f, 30f), new Vector3(44f, 12f, 52f), new Vector3(8f, 9f, -4f) };
            for (int i = 0; i < starts.Length; i++)
            {
                Vector3 a = starts[i], b = a + sunDir * (36f + (i % 3) * 6f); float w = 3.2f + (i % 4) * 0.9f;
                Vector3 r = Vector3.Cross(Vector3.up, sunDir).normalized * w * 0.5f, u2 = Vector3.up * w * 0.5f; Vector3 mid = (a + b) * 0.5f;
                Color c0 = new Color(1, 1, 1, 0f), c1 = new Color(1f, 0.85f, 0.6f, 0.16f);
                foreach (var side in new[] { r, u2 })
                {   // start, mid, end: fade in and out along its length
                    sq.Quad(a - side, mid - side, mid + side, a + side, c0, c1, c1, c0, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                    sq.Quad(mid - side, b - side, b + side, mid + side, c1, c0, c0, c1, new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0));
                }
            }
            var shaftsG = Combined(fxRoot, "Shafts", sq.ToMesh("Steam15D_Shafts", true), addMat); shaftsG.GetComponent<MeshRenderer>().sharedMaterial = addMat; fx.shafts = shaftsG;
            // ---- coloured haze: two open bands at the skyline, warm orange low, lilac higher (vertex colours, additive)
            var hz = new QB();
            Action<float, float, float, Color, Color> Band = (rad, h, y0, lo, hi) =>
            {
                int seg = 40; for (int s = 0; s < seg; s++)
                {
                    float a0 = s * Mathf.PI * 2f / seg, a1 = (s + 1) * Mathf.PI * 2f / seg; Vector3 p0 = new Vector3(Mathf.Cos(a0) * rad + 22f, y0, Mathf.Sin(a0) * rad + 20f), p1 = new Vector3(Mathf.Cos(a1) * rad + 22f, y0, Mathf.Sin(a1) * rad + 20f);
                    hz.Quad(p0, p1, p1 + Vector3.up * h, p0 + Vector3.up * h, lo, lo, hi, hi, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                }
            };
            Band(112f, 34f, -2f, new Color(1f, 0.52f, 0.28f, 0.34f), new Color(0.8f, 0.5f, 0.6f, 0f));
            Band(150f, 55f, -2f, new Color(0.95f, 0.5f, 0.45f, 0.30f), new Color(0.55f, 0.45f, 0.75f, 0f));
            var hazeMat = ParticleMat("Steam15_Haze", "Mobile/Particles/Additive", null);
            fx.haze = Combined(fxRoot, "Haze", hz.ToMesh("Steam15D_Haze", true), hazeMat);
            // ---- a drifting cloud band: a ring in the sky with a soft noise texture, scrolled by Steam15Fx
            var cloudTex = SaveTex("Steam15_Cloud", 256, 128, (x, y) =>
            {
                float n = 0f, amp = 0.55f, f = 4f; for (int o = 0; o < 4; o++) { n += amp * VNoise(x / 256f * f * 2f, y / 128f * f, o + 7); f *= 2f; amp *= 0.5f; }
                // wrap sideways: blend the seam
                float n2 = 0f; amp = 0.55f; f = 4f; for (int o = 0; o < 4; o++) { n2 += amp * VNoise((x - 256f) / 256f * f * 2f, y / 128f * f, o + 7); f *= 2f; amp *= 0.5f; }
                float k = x / 256f; n = Mathf.Lerp(n2, n, k * k * (3 - 2 * k));
                float a = Mathf.SmoothStep(0.42f, 0.72f, n); float soft = Mathf.Sin(Mathf.Clamp01(y / 127f) * Mathf.PI); return new Color(1f, 0.88f, 0.76f, a * soft * 0.85f);
            }, true, true);
            var cloudMat = ParticleMat("Steam15_Cloud", "Mobile/Particles/Alpha Blended", cloudTex);
            var cl = new QB(); int cseg = 48; float cr = 158f;
            for (int s = 0; s < cseg; s++)
            {
                float a0 = s * Mathf.PI * 2f / cseg, a1 = (s + 1) * Mathf.PI * 2f / cseg; Vector3 q0 = new Vector3(Mathf.Cos(a0) * cr + 22f, 0, Mathf.Sin(a0) * cr + 20f), q1 = new Vector3(Mathf.Cos(a1) * cr + 22f, 0, Mathf.Sin(a1) * cr + 20f);
                float u0 = s * 3f / cseg, u1 = (s + 1) * 3f / cseg; Color tint = new Color(1f, 0.82f, 0.68f, 1f);
                cl.Quad(q0 + Vector3.up * 40f, q1 + Vector3.up * 40f, q1 + Vector3.up * 100f, q0 + Vector3.up * 100f, tint, tint, tint, tint, new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, 1), new Vector2(u0, 1));
            }
            var cloudsG = Combined(fxRoot, "Clouds", cl.ToMesh("Steam15D_Clouds", true), cloudMat); fx.clouds = cloudsG.GetComponent<Renderer>();
            // ---- drifting steam: the pack's looping steam at street vents and in the track pits
            string steam = Pack + "Prefabs/VFX/Steam.prefab"; var sg = Group(fxRoot, "DriftSteam");
            foreach (var p in new[] { new Vector3(17f, -0.9f, 40f), new Vector3(27.5f, -0.9f, 50f), new Vector3(20f, -0.9f, 62f), new Vector3(24f, 0.1f, -22f), new Vector3(40f, 0.1f, 10f), new Vector3(60f, 0.1f, 10f), new Vector3(16f, 0.1f, -34f), new Vector3(8f, 0.1f, 6f) })
                Place(steam, p, Quaternion.identity, Vector3.one, sg, "Vent");
            fx.extraSteam = sg.gameObject;
            // ---- two baked reflection probes (small cubemaps): the square with its streets, and the station and dock
            var pg = Group(fxRoot, "Probes"); var plist = new List<ReflectionProbe>();
            // batchmode has no GPU to bake with, so the probe is Custom with a tiny generated sunset cubemap (8 px faces, ~2 KB): warm horizon, lilac sky, dark warm ground
            string cp = Own + "Textures/Steam15_Probe.cubemap"; AssetDatabase.DeleteAsset(cp);
            var cube = new Cubemap(8, TextureFormat.RGBA32, true);
            Func<Vector3, Color> sky = d => { float h = d.y; Color hor = new Color(0.95f, 0.62f, 0.38f), top = new Color(0.42f, 0.38f, 0.62f), gnd = new Color(0.26f, 0.2f, 0.17f); return h >= 0 ? Color.Lerp(hor, top, Mathf.Clamp01(h * 1.6f)) : Color.Lerp(hor * 0.7f, gnd, Mathf.Clamp01(-h * 2f)); };
            foreach (CubemapFace f in new[] { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ })
            {
                var cols = new Color[8 * 8];
                for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
                {
                    float u = (x + 0.5f) / 4f - 1f, v = 1f - (y + 0.5f) / 4f; Vector3 d;
                    switch (f) { case CubemapFace.PositiveX: d = new Vector3(1, v, -u); break; case CubemapFace.NegativeX: d = new Vector3(-1, v, u); break; case CubemapFace.PositiveY: d = new Vector3(u, 1, -v); break; case CubemapFace.NegativeY: d = new Vector3(u, -1, v); break; case CubemapFace.PositiveZ: d = new Vector3(u, v, 1); break; default: d = new Vector3(-u, v, -1); break; }
                    cols[y * 8 + x] = sky(d.normalized);
                }
                cube.SetPixels(cols, f);
            }
            cube.Apply(true); AssetDatabase.CreateAsset(cube, cp);
            Action<string, Vector3, Vector3, int> Probe = (n, pos, size, res) =>
            {
                var g = new GameObject(n); g.transform.SetParent(pg, false); g.transform.position = pos; var rp = g.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Custom; rp.customBakedTexture = cube; rp.intensity = 0.75f; rp.size = size; rp.boxProjection = false; rp.hdr = false; rp.importance = 1; plist.Add(rp);
            };
            Probe("Probe_Square", new Vector3(24f, 3f, 3f), new Vector3(90f, 30f, 90f), 128);
            Probe("Probe_Station", new Vector3(34f, 5f, 44f), new Vector3(70f, 30f, 70f), 64);
            fx.probes = plist.ToArray();
            // ---- the airship bobs
            var ship = dock.Find("Airship"); fx.airship = ship;
            // ---- birds: seven of them circling over the square, wings flapping
            var birdMat = Mat("Steam15_Bird", new Color(0.10f, 0.09f, 0.09f), 0f, 0.1f);
            var wq = new QB(); wq.Quad(new Vector3(0, 0, 0.1f), new Vector3(0.55f, 0, 0.03f), new Vector3(0.62f, 0, -0.14f), new Vector3(0, 0, -0.12f), Color.white, Color.white, Color.white, Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var wing = wq.ToMesh("Steam15D_Wing", true); var bq = new QB(); bq.Quad(new Vector3(-0.05f, 0, 0.18f), new Vector3(0.05f, 0, 0.18f), new Vector3(0.05f, 0, -0.18f), new Vector3(-0.05f, 0, -0.18f), Color.white, Color.white, Color.white, Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var bodyM = bq.ToMesh("Steam15D_BirdBody", true);
            var bg = Group(fxRoot, "Birds"); var bl = new List<WorldTour.World.Steam15.Steam15Fx.Bird>(); var rnd = new System.Random(15);
            for (int i = 0; i < 7; i++)
            {
                var b = new GameObject("Bird").transform; b.SetParent(bg, false); Piece(b, "Body", bodyM, birdMat, Vector3.zero, Vector3.one).transform.localRotation = Quaternion.Euler(0, 90, 0);
                var wl = Piece(b, "WingL", wing, birdMat, new Vector3(0, 0, 0), new Vector3(1, 1, 1)).transform; var wr = Piece(b, "WingR", wing, birdMat, Vector3.zero, new Vector3(-1, 1, 1)).transform;
                foreach (var rr in b.GetComponentsInChildren<Renderer>()) { rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveShadows = false; }
                bl.Add(new WorldTour.World.Steam15.Steam15Fx.Bird { body = b, wingL = wl, wingR = wr, centre = new Vector2(24f + (float)(rnd.NextDouble() * 16 - 8), 6f + (float)(rnd.NextDouble() * 20 - 10)), radius = 14f + (float)rnd.NextDouble() * 14f, height = 15f + (float)rnd.NextDouble() * 10f, speed = 4f + (float)rnd.NextDouble() * 2.5f, phase = (float)(rnd.NextDouble() * 6.28) });
            }
            fx.birds = bl.ToArray(); fx.birdsRoot = bg.gameObject;
            // ---- pennants on the mooring mast and two dock poles
            var flagMat = Mat("Steam15_Pennant", new Color(0.70f, 0.18f, 0.14f), 0f, 0.1f); var ironM = Mat("Steam15_Iron", new Color(0.18f, 0.17f, 0.17f), 0.6f, 0.4f);
            var fq = new QB(); fq.Quad(new Vector3(0, 0.3f, 0), new Vector3(1.5f, 0.05f, 0), new Vector3(1.5f, -0.05f, 0), new Vector3(0, -0.3f, 0), Color.white, Color.white, Color.white, Color.white, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var pen = fq.ToMesh("Steam15D_Pennant", true); var fgp = Group(fxRoot, "Flags"); var fl = new List<Transform>();
            foreach (var p in new[] { new Vector3(56.2f, deckTop + 4.4f, 58.6f), new Vector3(45.4f, deckTop + 3.4f, 63.4f), new Vector3(56.8f, deckTop + 3.4f, 41f) })
            {
                var pivot = new GameObject("Flag").transform; pivot.SetParent(fgp, false); pivot.position = p; Piece(pivot, "Pennant", pen, flagMat, new Vector3(0.04f, 0, 0), Vector3.one); fl.Add(pivot);
                if (p.y < deckTop + 4f) { var pole = Prim(PrimitiveType.Cylinder, fgp, "Pole", ironM, p + Vector3.down * 1.7f, new Vector3(0.1f, 1.7f, 0.1f)); UnityEngine.Object.DestroyImmediate(pole.GetComponent<Collider>()); }
            }
            fx.flags = fl.ToArray(); fx.flagsRoot = fgp.gameObject;
            foreach (var r in fxRoot.GetComponentsInChildren<Renderer>(true)) { if (r is ParticleSystemRenderer) continue; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            foreach (var c in fxRoot.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            var film = root.Find("FilmLook"); if (film != null) fx.film = film.GetComponent<Volume>();
            Debug.Log("S15D graphics: shafts " + starts.Length + " probes " + plist.Count + " birds " + bl.Count + " flags " + fl.Count);
        }
    }
}
