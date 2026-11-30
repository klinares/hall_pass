using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>Phase 12.0: what a surface is made of, written per vertex (see the WorldTour/Char12 shader for the channels).</summary>
    public struct Mat12
    {
        public Color32 C;
        public float Tile, Detail, Smooth, Pattern, Scale, Rim, Wrap, Emit;

        public const int TWeave = 0, TKnit = 1, TStrands = 2, TFur = 3;
        /// <summary>Phase 12.1: internal pattern ids past the catalogue's five (0 plain .. 4 checks): 5 glitter (sparkles that catch the light).</summary>
        public const int PGlitter = 5;
        /// <summary>12.1 r5 (CHAR12e): a weave that also glitters: the detail tile plus this, so the pattern channel stays free for the look's pattern (sequin top and
        /// sparkle skirt take patterns 1-4 like every other top and bottom; TESTER 12.1 P2-3). The shader reads tile 4 as a glittering weave.</summary>
        public const int TGlitterWeave = 4;

        public static Mat12 Skin(Color c) { return new Mat12 { C = c, Tile = TWeave, Detail = 0f, Smooth = 0.32f, Scale = 1f, Wrap = 1f }; }
        public static Mat12 Cloth(Color c, int pattern = 0, float smooth = 0.18f) { return new Mat12 { C = c, Tile = TWeave, Detail = 0.45f, Smooth = smooth, Pattern = pattern, Scale = 11f, Rim = 0.05f }; }
        public static Mat12 Denim(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TWeave, Detail = 0.6f, Smooth = 0.14f, Pattern = pattern, Scale = 15f, Rim = 0.05f }; }
        public static Mat12 Knitted(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TKnit, Detail = 0.6f, Smooth = 0.1f, Pattern = pattern, Scale = 6f, Rim = 0.08f }; }
        public static Mat12 Leather(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TWeave, Detail = 0.08f, Smooth = 0.55f, Pattern = pattern, Scale = 6f }; }
        public static Mat12 Rubber(Color c) { return new Mat12 { C = c, Tile = TWeave, Detail = 0f, Smooth = 0.3f, Scale = 1f }; }
        public static Mat12 Hair(Color c) { return new Mat12 { C = c, Tile = TStrands, Detail = 0.55f, Smooth = 0.4f, Scale = 1.4f, Rim = 0.12f }; }
        public static Mat12 Fur(Color c, float rim = 0.45f) { return new Mat12 { C = c, Tile = TFur, Detail = 0.38f, Smooth = 0.26f, Scale = 2.4f, Rim = rim }; }
        public static Mat12 Gloss(Color c, float smooth = 0.86f) { return new Mat12 { C = c, Tile = TWeave, Detail = 0f, Smooth = smooth, Scale = 1f }; }
        public static Mat12 Glow(Color c) { return new Mat12 { C = c, Tile = TWeave, Detail = 0f, Smooth = 0.5f, Scale = 1f, Emit = 0.85f }; }
        public static Mat12 Metal(Color c) { return new Mat12 { C = c, Tile = TWeave, Detail = 0f, Smooth = 0.8f, Scale = 1f, Rim = 0.1f }; }

        public static Mat12 Glitter(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TGlitterWeave, Detail = 0.2f, Smooth = 0.7f, Pattern = pattern, Scale = 8f, Rim = 0.1f }; }
        public static Mat12 Quilted(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TWeave, Detail = 0.3f, Smooth = 0.45f, Pattern = pattern, Scale = 14f, Rim = 0.08f }; }
        public static Mat12 Shiny(Color c, int pattern = 0) { return new Mat12 { C = c, Tile = TWeave, Detail = 0.05f, Smooth = 0.78f, Pattern = pattern, Scale = 6f, Rim = 0.06f }; }

        public Mat12 With(Color c) { Mat12 m = this; m.C = c; return m; }
    }

    /// <summary>
    /// Phase 12.0: the buffers one character mesh is built into. Lists keep their capacity between builds, so a rebuild (a new look) allocates almost nothing;
    /// bone weights go through native arrays. Parts are skinned by distance to bone segments (see <see cref="Skin"/>).
    /// </summary>
    public sealed class Build12
    {
        public readonly List<Vector3> P, N, Blink, Pant;
        public readonly List<Color32> C;
        public readonly List<Vector2> U0;
        public readonly List<Vector4> U1, U2;
        public readonly List<int> T;
        // up to four bones per vertex
        readonly List<Vector4> _wi, _wv;

        /// <summary>
        /// 12.1 r4 (CHAR12d): the buffers are made at their full size once. r3 started them at 16k vertices / 64k indices and let them grow: the first look past
        /// 43.7k triangles (131072 indices) doubled the index list in that apply, a 1 MB array (the 1.39 MB garbage sample). 32768 vertices and 196608 indices
        /// hold every catalogue id (most: 28.8k vertices, 52k triangles).
        /// </summary>
        public const int MaxVerts = 32768, MaxIndices = 196608;

        public Build12() : this(MaxVerts, MaxIndices) { }

        public Build12(int verts, int indices)
        {
            P = new List<Vector3>(verts); N = new List<Vector3>(verts); Blink = new List<Vector3>(verts); Pant = new List<Vector3>(verts);
            C = new List<Color32>(verts); U0 = new List<Vector2>(verts); U1 = new List<Vector4>(verts); U2 = new List<Vector4>(verts);
            T = new List<int>(indices); _wi = new List<Vector4>(verts); _wv = new List<Vector4>(verts);
        }

        /// <summary>About how many bytes the buffers hold (capacity, not count).</summary>
        public long Bytes { get { return (long)P.Capacity * (12 * 4 + 4 + 8 + 16 * 4) + (long)T.Capacity * 4 + (_blinkArr != null ? _blinkArr.Length * 12L : 0) + (_pantArr != null ? _pantArr.Length * 12L : 0); } }
        public bool HasBlink, HasPant;
        /// <summary>Phase 12.1: cloth coordinates are multiplied by this (patterns read at the same size on the slimmer bodies); the detail scale is divided by it, so the weave keeps its size.</summary>
        public float UvScale = 1f;

        public int Count { get { return P.Count; } }

        public void Clear()
        {
            P.Clear(); N.Clear(); Blink.Clear(); Pant.Clear(); C.Clear(); U0.Clear(); U1.Clear(); U2.Clear(); T.Clear(); _wi.Clear(); _wv.Clear(); HasBlink = false; HasPant = false;
        }

        public int Add(Vector3 p, Vector3 n, Mat12 m, Vector2 cloth)
        {
            P.Add(p); N.Add(n); Blink.Add(Vector3.zero); Pant.Add(Vector3.zero);
            C.Add(m.C);
            U0.Add(cloth * UvScale);
            U1.Add(new Vector4(m.Tile, m.Detail, m.Smooth, m.Pattern));
            U2.Add(new Vector4(m.Scale / UvScale, m.Rim, m.Wrap, m.Emit));
            _wi.Add(Vector4.zero); _wv.Add(new Vector4(1f, 0f, 0f, 0f));
            return P.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>A triangle wound so its face points along <paramref name="outward"/> (Unity: clockwise seen from the front).</summary>
        public void TriFacing(int a, int b, int c, Vector3 outward)
        {
            Vector3 f = Vector3.Cross(P[b] - P[a], P[c] - P[a]);
            if (Vector3.Dot(f, outward) >= 0f) Tri(a, b, c); else Tri(a, c, b);
        }

        public void SetColor(int i, Color32 c) { C[i] = c; }

        /// <summary>Phase 12.1: moves vertices [from, Count) from a design frame to the model: p' = dst + (p - src) * s (blend-shape deltas scale too).</summary>
        public void Transform(int from, Vector3 src, Vector3 dst, float s)
        {
            for (int i = from; i < P.Count; i++) { P[i] = dst + (P[i] - src) * s; Blink[i] *= s; Pant[i] *= s; }
        }

        /// <summary>Phase 12.1: the material of vertices [from, to) (per-vertex data only, the cloth coordinates stay).</summary>
        public void SetMat(int from, int to, Mat12 m)
        {
            for (int i = from; i < to && i < P.Count; i++)
            {
                C[i] = m.C;
                U1[i] = new Vector4(m.Tile, m.Detail, m.Smooth, m.Pattern);
                U2[i] = new Vector4(m.Scale / UvScale, m.Rim, m.Wrap, m.Emit);
            }
        }

        // ---------------------------------------------------------------- skinning

        /// <summary>A bone and the segment it owns in model space (from its joint toward its child).</summary>
        public struct Seg { public int Bone; public Vector3 A, B; public Seg(int bone, Vector3 a, Vector3 b) { Bone = bone; A = a; B = b; } }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float l = ab.sqrMagnitude;
            float t = l < 1e-10f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l);
            return (p - (a + ab * t)).magnitude;
        }

        readonly float[] _d = new float[8];

        /// <summary>Skins vertices [from, Count) to the nearest of up to 4 segments: weight exp(-(d - dmin) / soft), normalised.</summary>
        public void Skin(int from, float soft, Seg a) { SkinN(from, soft, a, a, a, a, 1); }
        public void Skin(int from, float soft, Seg a, Seg b) { SkinN(from, soft, a, b, b, b, 2); }
        public void Skin(int from, float soft, Seg a, Seg b, Seg c) { SkinN(from, soft, a, b, c, c, 3); }
        public void Skin(int from, float soft, Seg a, Seg b, Seg c, Seg d) { SkinN(from, soft, a, b, c, d, 4); }

        void SkinN(int from, float soft, Seg s0, Seg s1, Seg s2, Seg s3, int n)
        {
            for (int i = from; i < P.Count; i++)
            {
                Vector3 p = P[i];
                float dmin = float.MaxValue;
                for (int k = 0; k < n; k++)
                {
                    Seg s = k == 0 ? s0 : (k == 1 ? s1 : (k == 2 ? s2 : s3));
                    _d[k] = SegDist(p, s.A, s.B);
                    if (_d[k] < dmin) dmin = _d[k];
                }
                Vector4 wi = Vector4.zero, wv = Vector4.zero;
                float sum = 0f;
                for (int k = 0; k < n; k++)
                {
                    Seg s = k == 0 ? s0 : (k == 1 ? s1 : (k == 2 ? s2 : s3));
                    float w = Mathf.Exp(-(_d[k] - dmin) / Mathf.Max(soft, 1e-4f));
                    if (w < 0.02f) w = 0f;
                    wi[k] = s.Bone; wv[k] = w; sum += w;
                }
                if (sum <= 0f) { wv = new Vector4(1f, 0f, 0f, 0f); wi = new Vector4(s0.Bone, 0f, 0f, 0f); sum = 1f; }
                _wi[i] = wi; _wv[i] = wv / sum;
            }
        }

        /// <summary>Phase 12.1: vertices [from, Count) between two bones: weight of <paramref name="b"/> from <paramref name="wb"/> (0..1) per position.</summary>
        public void Blend(int from, int a, int b, System.Func<Vector3, float> wb)
        {
            for (int i = from; i < P.Count; i++)
            {
                float w = Mathf.Clamp01(wb(P[i]));
                if (w < 0.02f) { _wi[i] = new Vector4(a, 0f, 0f, 0f); _wv[i] = new Vector4(1f, 0f, 0f, 0f); }
                else if (w > 0.98f) { _wi[i] = new Vector4(b, 0f, 0f, 0f); _wv[i] = new Vector4(1f, 0f, 0f, 0f); }
                else { _wi[i] = new Vector4(a, b, 0f, 0f); _wv[i] = new Vector4(1f - w, w, 0f, 0f); }
            }
        }

        /// <summary>12.1 r4: vertex <paramref name="i"/> to up to three bones with the given weights (normalised; weights under 0.02 dropped).</summary>
        public void SetWeights(int i, int b0, float w0, int b1, float w1, int b2, float w2)
        {
            if (w0 < 0.02f) w0 = 0f; if (w1 < 0.02f) w1 = 0f; if (w2 < 0.02f) w2 = 0f;
            float sum = w0 + w1 + w2;
            if (sum <= 0f) { w0 = 1f; sum = 1f; }
            _wi[i] = new Vector4(b0, b1, b2, 0f);
            _wv[i] = new Vector4(w0 / sum, w1 / sum, w2 / sum, 0f);
        }

        /// <summary>12.1 r5: vertex <paramref name="i"/> to up to four bones with the given weights (normalised; weights under 0.02 dropped).</summary>
        public void SetWeights(int i, int b0, float w0, int b1, float w1, int b2, float w2, int b3, float w3)
        {
            if (w0 < 0.02f) w0 = 0f; if (w1 < 0.02f) w1 = 0f; if (w2 < 0.02f) w2 = 0f; if (w3 < 0.02f) w3 = 0f;
            float sum = w0 + w1 + w2 + w3;
            if (sum <= 0f) { w0 = 1f; sum = 1f; }
            _wi[i] = new Vector4(b0, b1, b2, b3);
            _wv[i] = new Vector4(w0 / sum, w1 / sum, w2 / sum, w3 / sum);
        }

        /// <summary>Every vertex from <paramref name="from"/> on goes wholly to one bone.</summary>
        public void Rigid(int from, int bone)
        {
            for (int i = from; i < P.Count; i++) { _wi[i] = new Vector4(bone, 0f, 0f, 0f); _wv[i] = new Vector4(1f, 0f, 0f, 0f); }
        }

        // ---------------------------------------------------------------- mesh

        Vector3[] _blinkArr, _pantArr;

        /// <summary>Phase 12.1: the buffers as a plain (unskinned) mesh: props on the shot stage.</summary>
        public void ToStaticMesh(Mesh m)
        {
            m.Clear();
            m.indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(P); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U0); m.SetUVs(1, U1); m.SetUVs(2, U2);
            m.SetTriangles(T, 0, true);
        }

        /// <summary>Writes the buffers into <paramref name="m"/> (cleared first). Garbage: none from the lists; the blink frame array is kept while the vertex count stays the same.</summary>
        public void ToMesh(Mesh m, Matrix4x4[] bindposes)
        {
            m.Clear();
            m.indexFormat = P.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(P);
            m.SetNormals(N);
            m.SetColors(C);
            m.SetUVs(0, U0);
            m.SetUVs(1, U1);
            m.SetUVs(2, U2);
            m.SetTriangles(T, 0, false);
            m.bindposes = bindposes;
            int n = P.Count;
            var per = new NativeArray<byte>(n, Allocator.Temp);
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                Vector4 v = _wv[i];
                byte c = 0;
                for (int k = 0; k < 4; k++) if (v[k] > 0f) c++;
                if (c == 0) c = 1;
                per[i] = c; total += c;
            }
            var ws = new NativeArray<BoneWeight1>(total, Allocator.Temp);
            int o = 0;
            for (int i = 0; i < n; i++)
            {
                Vector4 v = _wv[i], b = _wi[i];
                // sorted by weight, heaviest first (Unity expects descending order)
                int c = per[i];
                int w0 = o;
                for (int k = 0; k < 4; k++) if (v[k] > 0f) ws[o++] = new BoneWeight1 { boneIndex = (int)b[k], weight = v[k] };
                if (o == w0) ws[o++] = new BoneWeight1 { boneIndex = (int)b[0], weight = 1f };
                for (int x = w0; x < o; x++)
                    for (int y = x + 1; y < o; y++)
                        if (ws[y].weight > ws[x].weight) { BoneWeight1 t = ws[x]; ws[x] = ws[y]; ws[y] = t; }
            }
            m.SetBoneWeights(per, ws);
            per.Dispose(); ws.Dispose();
            m.ClearBlendShapes();
            if (HasBlink)
            {
                if (_blinkArr == null || _blinkArr.Length != n) _blinkArr = new Vector3[n];
                Blink.CopyTo(_blinkArr);
                m.AddBlendShapeFrame("Blink", 100f, _blinkArr, null, null);
            }
            if (HasPant)
            {
                if (_pantArr == null || _pantArr.Length != n) _pantArr = new Vector3[n];
                Pant.CopyTo(_pantArr);
                m.AddBlendShapeFrame("Pant", 100f, _pantArr, null, null);
            }
            m.RecalculateBounds();
        }
    }
}
