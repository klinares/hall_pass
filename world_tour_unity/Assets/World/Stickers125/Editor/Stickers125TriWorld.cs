using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Stickers125.Editor
{
    /// <summary>
    /// Stage 12.5 (STICKERS), editor only: the places' solid geometry as world-space triangles in a 2 m ground grid, with its own ray test (no Physics: the scenes have no colliders and the editor's physics scene
    /// is not something to depend on in a batch run). Used by the data maker and the visibility test to find wall surfaces for the decals and to see whether anything stands between the lens and a sticker.
    /// </summary>
    public sealed class Stickers125TriWorld
    {
        readonly List<Vector3> _v = new List<Vector3>();   // three per triangle
        float _x0, _z0;
        int _nx, _nz;
        const float Cell = 2f;
        List<int>[] _cells;
        int[] _stamp;
        int _ray;

        public int Triangles { get { return _v.Count / 3; } }

        /// <summary>Adds every triangle of a mesh, transformed to world space.</summary>
        public void Add(Mesh m, Matrix4x4 l2w)
        {
            if (m == null) return;
            var verts = new List<Vector3>(); m.GetVertices(verts);
            for (int i = 0; i < verts.Count; i++) verts[i] = l2w.MultiplyPoint3x4(verts[i]);
            var idx = new List<int>();
            for (int sm = 0; sm < m.subMeshCount; sm++)
            {
                idx.Clear(); m.GetTriangles(idx, sm);
                for (int i = 0; i + 2 < idx.Count; i += 3) { _v.Add(verts[idx[i]]); _v.Add(verts[idx[i + 1]]); _v.Add(verts[idx[i + 2]]); }
            }
        }

        /// <summary>Fills the ground grid. Call once after all <see cref="Add"/> calls.</summary>
        public void Build()
        {
            float minx = float.MaxValue, minz = float.MaxValue, maxx = float.MinValue, maxz = float.MinValue;
            foreach (Vector3 p in _v) { minx = Mathf.Min(minx, p.x); maxx = Mathf.Max(maxx, p.x); minz = Mathf.Min(minz, p.z); maxz = Mathf.Max(maxz, p.z); }
            if (_v.Count == 0) { minx = minz = 0; maxx = maxz = 1; }
            _x0 = minx - 1f; _z0 = minz - 1f;
            _nx = Mathf.Max(1, Mathf.CeilToInt((maxx - _x0 + 1f) / Cell));
            _nz = Mathf.Max(1, Mathf.CeilToInt((maxz - _z0 + 1f) / Cell));
            _cells = new List<int>[_nx * _nz];
            int tris = _v.Count / 3;
            _stamp = new int[tris];
            for (int t = 0; t < tris; t++)
            {
                Vector3 a = _v[t * 3], b = _v[t * 3 + 1], c = _v[t * 3 + 2];
                int ix0 = Clamp(Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - _x0) / Cell), _nx), ix1 = Clamp(Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - _x0) / Cell), _nx);
                int iz0 = Clamp(Mathf.FloorToInt((Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - _z0) / Cell), _nz), iz1 = Clamp(Mathf.FloorToInt((Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - _z0) / Cell), _nz);
                for (int iz = iz0; iz <= iz1; iz++)
                    for (int ix = ix0; ix <= ix1; ix++)
                    {
                        int k = iz * _nx + ix;
                        if (_cells[k] == null) _cells[k] = new List<int>(8);
                        _cells[k].Add(t);
                    }
            }
        }

        static int Clamp(int v, int n) { return v < 0 ? 0 : v >= n ? n - 1 : v; }

        /// <summary>Nearest hit along o + d*t, 0 less than t less than maxT (d is unit length). n is the geometric normal turned to face the ray's origin.</summary>
        public bool Raycast(Vector3 o, Vector3 d, float maxT, out float hitT, out Vector3 n)
        {
            hitT = maxT; n = Vector3.up;
            _ray++;
            float ex = d.x * maxT, ez = d.z * maxT;   // the ground projection of the segment
            float px = o.x - _x0, pz = o.z - _z0;
            int ix = Mathf.FloorToInt(px / Cell), iz = Mathf.FloorToInt(pz / Cell);
            int stepX = ex > 0 ? 1 : -1, stepZ = ez > 0 ? 1 : -1;
            float tdx = Mathf.Abs(ex) < 1e-6f ? float.MaxValue : Cell / Mathf.Abs(ex), tdz = Mathf.Abs(ez) < 1e-6f ? float.MaxValue : Cell / Mathf.Abs(ez);
            float tmx = Mathf.Abs(ex) < 1e-6f ? float.MaxValue : ((stepX > 0 ? (ix + 1) * Cell - px : px - ix * Cell) / Mathf.Abs(ex));
            float tmz = Mathf.Abs(ez) < 1e-6f ? float.MaxValue : ((stepZ > 0 ? (iz + 1) * Cell - pz : pz - iz * Cell) / Mathf.Abs(ez));
            bool hit = false;
            float best = maxT;
            while (true)
            {
                if (ix >= 0 && iz >= 0 && ix < _nx && iz < _nz)
                {
                    List<int> l = _cells[iz * _nx + ix];
                    if (l != null)
                        for (int q = 0; q < l.Count; q++)
                        {
                            int t = l[q];
                            if (_stamp[t] == _ray) continue;
                            _stamp[t] = _ray;
                            float tt;
                            if (Tri(o, d, _v[t * 3], _v[t * 3 + 1], _v[t * 3 + 2], out tt) && tt > 0.0005f && tt < best)
                            {
                                best = tt; hit = true;
                                Vector3 nn = Vector3.Cross(_v[t * 3 + 1] - _v[t * 3], _v[t * 3 + 2] - _v[t * 3]).normalized;
                                n = Vector3.Dot(nn, d) > 0f ? -nn : nn;
                            }
                        }
                }
                float next = Mathf.Min(tmx, tmz);
                if (next >= 1f || (hit && next * maxT > best)) break;
                if (tmx < tmz) { ix += stepX; tmx += tdx; } else { iz += stepZ; tmz += tdz; }
                if (ix < -1 || iz < -1 || ix > _nx || iz > _nz) break;
            }
            hitT = best;
            return hit;
        }

        static bool Tri(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c, out float t)
        {
            t = 0f;
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (det > -1e-8f && det < 1e-8f) return false;
            float inv = 1f / det;
            Vector3 s = o - a;
            float u = Vector3.Dot(s, p) * inv; if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(s, e1);
            float v = Vector3.Dot(d, q) * inv; if (v < 0f || u + v > 1f) return false;
            t = Vector3.Dot(e2, q) * inv;
            return true;
        }

        /// <summary>True when nothing solid lies on the segment from a to b (the last <paramref name="slack"/> metres before b are ignored: the wall the sticker sits on).</summary>
        public bool Clear(Vector3 a, Vector3 b, float slack)
        {
            Vector3 d = b - a; float len = d.magnitude;
            if (len < slack + 0.01f) return true;
            d /= len;
            float t; Vector3 n;
            return !Raycast(a, d, len - slack, out t, out n);
        }
    }
}
