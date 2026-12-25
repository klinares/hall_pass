using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// SNOW28: the kerb and path snow banks (Xmas12Builder.Banks, "SnowBank_i_j") are opaque white sheets that cross the cobbles in a hard line, like cut paper.
    /// This runs once when the overlay loads: each bank vertex gets UVs (u = how thick the snow is there, v = place along the ground) and the banks draw with a copy
    /// of the snow material's own fade twin (URP Lit transparent, already in the build) with a small generated texture: clear at the rim, ragged and bluish where the
    /// snow is thin, solid white where it is thick. No new asset, no extra draw call, nothing per frame; without the overlay nothing here runs.
    /// </summary>
    public static class SnowSoftEdge
    {
        /// <summary>The switch: false leaves the banks as they were built.</summary>
        public static bool On = true;

        public const string Prefix = "SnowBank_";
        /// <summary>World heights (m) between which the snow goes from nothing to solid. The rim of a bank mesh is below 0, its thickest part about 0.2.</summary>
        public const float ThinY = 0.004f, FullY = 0.085f;
        public const int TexU = 64, TexV = 128;
        const float Ragged = 0.45f;          // how far the noise pushes the outline into the thin snow
        const float VPerMetre = 0.37f;       // the noise repeats every 2.7 m along the ground

        static Material s_Mat;
        static Texture2D s_Tex;

        /// <summary>0 at the rim .. 1 in the thick snow.</summary>
        public static float Thickness(float y) { return Mathf.Clamp01((y - ThinY) / (FullY - ThinY)); }

        /// <summary>Coverage for a thickness u and a noise value n (both 0..1): always 0 at u = 0, always 1 at u = 1, never falls as u rises.</summary>
        public static float Alpha(float u, float n)
        {
            float t = Mathf.Clamp01((u - n * Ragged) / (1f - Ragged));
            return t * t * (3f - 2f * t);
        }

        public static float V(float x, float z) { return (x + z * 0.61f) * VPerMetre; }

        /// <summary>Softens the banks under <paramref name="root"/>. Returns how many were changed.</summary>
        public static int Apply(Transform root, FadeBank bank)
        {
            if (!On || root == null || bank == null) return 0;
            int made = 0, verts = 0;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.StartsWith(Prefix, System.StringComparison.Ordinal)) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (s_Mat == null)
                {
                    Material twin = bank.TwinOf(r.sharedMaterial);
                    if (twin == null) continue;
                    s_Mat = Build(twin);
                }
                Mesh mesh = Application.isEditor ? mf.mesh : mf.sharedMesh;   // in the editor never write into the asset
                Vector3[] p = mesh.vertices;
                var uv = new Vector2[p.Length];
                Matrix4x4 l2w = r.transform.localToWorldMatrix;
                for (int i = 0; i < p.Length; i++)
                {
                    Vector3 w = l2w.MultiplyPoint3x4(p[i]);
                    uv[i] = new Vector2(Thickness(w.y), V(w.x, w.z));
                }
                mesh.uv = uv;
                r.sharedMaterial = s_Mat;
                made++; verts += p.Length;
            }
            Debug.Log("WT_SNOWSOFT banks=" + made + " verts=" + verts + " material=" + (s_Mat != null ? 1 : 0));
            return made;
        }

        static Material Build(Material twin)
        {
            var m = new Material(twin) { name = "snow28_soft (runtime)", renderQueue = 2900 };   // before the flakes and glows
            s_Tex = Texture();
            m.SetTexture("_BaseMap", s_Tex);
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetFloat("_ZWrite", 1f);   // a bank never shows its own far side through its near side
            return m;
        }

        /// <summary>64 x 128 with mips (about 43 KB): across = thickness, down = along the ground (repeats).</summary>
        public static Texture2D Texture()
        {
            var tex = new Texture2D(TexU, TexV, TextureFormat.RGBA32, true) { name = "snow28_edge", wrapModeU = TextureWrapMode.Clamp, wrapModeV = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[TexU * TexV];
            for (int j = 0; j < TexV; j++)
                for (int i = 0; i < TexU; i++)
                {
                    float u = i / (TexU - 1f), v = j / (float)TexV;
                    // three octaves, each a whole number of cells around v so it repeats; u moves the fine ones so the edge breaks into flecks
                    float n = 0.55f * Noise(v * 7f, u * 2f, 7) + 0.3f * Noise(v * 23f, u * 7f, 23) + 0.15f * Noise(v * 61f, u * 19f, 61);
                    n = Mathf.Clamp01((n - 0.5f) * 1.6f + 0.5f);
                    float a = Alpha(u, n);
                    float k = Mathf.Clamp01(u * 1.25f);   // thin snow is a little darker and bluer than deep snow
                    px[j * TexU + i] = new Color(Mathf.Lerp(0.80f, 1f, k), Mathf.Lerp(0.84f, 1f, k), Mathf.Lerp(0.91f, 1f, k), a);
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // value noise, periodic in x with the given period
        static float Noise(float x, float y, int period)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0 % period, y0), b = Hash((x0 + 1) % period, y0), c = Hash(x0 % period, y0 + 1), d = Hash((x0 + 1) % period, y0 + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
    }
}
