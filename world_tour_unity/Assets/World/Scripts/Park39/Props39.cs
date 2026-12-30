using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>Lamps, benches, bins, bollards and the railing's stone posts, with proper profiles. Footprints and heights as before.</summary>
    public static class Props39
    {
        static Part39 Find(List<Part39> parts, string mat) { foreach (var p in parts) if (p.Material == mat) return p; return null; }

        static void Span(IEnumerable<Part39> parts, out Vector3 lo, out Vector3 hi)
        {
            lo = Vector3.one * 1e9f; hi = -lo;
            foreach (var p in parts) foreach (var v in p.P) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
        }

        public static Dress39.Result Lamp(List<Part39> parts)
        {
            var glass = Find(parts, "t12_lantern"); var iron = Find(parts, "t12_iron");
            if (glass == null || iron == null || parts.Count != 2) return null;
            Span(new[] { glass }, out var g0, out var g1); Span(parts, out var lo, out _);
            var i = new Part39("t12_iron");
            G39.Lathe(i, Vector3.zero, new[] { 0.01f, 0f, 0.27f, 0f, 0.27f, 0.09f, 0.2f, 0.14f, 0.165f, 0.42f, 0.12f, 0.5f, 0.092f, 0.56f, 0.075f, 1.02f, 0.105f, 1.07f, 0.105f, 1.13f, 0.066f, 1.18f, 0.05f, 3.02f, 0.085f, 3.08f, 0.055f, 3.16f, 0.1f, 3.34f, 0.165f, 3.44f, 0.165f, 3.5f, 0.01f, 3.5f }, 10);
            var l = new Part39("t12_lantern");
            G39.Lathe(l, Vector3.zero, new[] { 0.135f, 3.5f, 0.2f, 3.96f }, 6);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f;
                G39.Tube(i, new[] { G39.Yaw(G39.V(0.142f, 3.49f, 0), a), G39.Yaw(G39.V(0.208f, 3.97f, 0), a) }, 0.014f, 0.014f, 4, new Rect(0, 0, 0.1f, 0.5f));
            }
            G39.Lathe(i, Vector3.zero, new[] { 0.01f, 3.96f, 0.3f, 3.96f, 0.3f, 3.995f, 0.22f, 4.06f, 0.1f, 4.2f, 0.045f, 4.23f, 0.03f, 4.27f, 0.055f, 4.31f, 0.01f, 4.37f }, 10);
            var r = new Dress39.Result { Shared = "lamp", At = G39.V((g0.x + g1.x) * 0.5f, lo.y, (g0.z + g1.z) * 0.5f) };
            foreach (var p in parts) r.Parts.Add(p.Material == "t12_iron" ? i : l);
            return r;
        }

        public static Dress39.Result Bench(List<Part39> parts)
        {
            var wood = Find(parts, "t12_wood"); var iron = Find(parts, "t12_iron");
            if (wood == null || iron == null || parts.Count != 2) return null;
            Vector3 seat = Vector3.zero, back = Vector3.zero; int ns = 0, nb = 0;
            foreach (var c in G39.Components(wood)) if (c.Center.y - MinY(iron) > 0.55f) { back += c.Center; nb++; } else { seat += c.Center; ns++; }
            if (ns == 0 || nb == 0) return null;
            seat /= ns; back /= nb;
            Vector3 f = seat - back; f.y = 0f; f.Normalize();
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            Vector3 at = seat - f * 0.03f; at.y = MinY(iron);

            var w = new Part39("t12_wood");
            float[] sz = { 0.215f, 0.092f, -0.031f, -0.150f }, sy = { 0.452f, 0.466f, 0.462f, 0.466f };
            for (int k = 0; k < 4; k++) G39.Box(w, G39.V(0, sy[k], sz[k]), G39.V(1.74f, 0.038f, 0.108f), 0f, 0.014f);
            for (int k = 0; k < 3; k++) G39.Box(w, G39.V(0, 0.595f + k * 0.128f, -0.205f - k * 0.026f), G39.V(1.74f, 0.1f, 0.036f), 0f, 0.014f);
            var i = new Part39("t12_iron");
            var uv = new Rect(0, 0, 0.2f, 1f);
            foreach (float x in new[] { -0.76f, 0.76f })
            {
                // front leg with a curved foot, into the curled arm
                G39.Tube(i, new[] { G39.V(x, 0f, 0.33f), G39.V(x, 0.1f, 0.24f), G39.V(x, 0.3f, 0.2f), G39.V(x, 0.44f, 0.24f), G39.V(x, 0.6f, 0.25f) }, 0.033f, 0.028f, 6, uv);
                G39.Tube(i, new[] { G39.V(x, 0.63f, -0.22f), G39.V(x, 0.645f, 0.1f), G39.V(x, 0.63f, 0.26f), G39.V(x, 0.575f, 0.3f), G39.V(x, 0.555f, 0.25f) }, 0.031f, 0.022f, 6, uv);
                // back leg and upright in one sweep
                G39.Tube(i, new[] { G39.V(x, 0f, -0.34f), G39.V(x, 0.2f, -0.23f), G39.V(x, 0.45f, -0.19f), G39.V(x, 0.75f, -0.235f), G39.V(x, 1.03f, -0.3f) }, 0.036f, 0.022f, 6, uv);
                G39.Tube(i, new[] { G39.V(x, 0.425f, -0.2f), G39.V(x, 0.425f, 0.24f) }, 0.028f, 0.028f, 6, uv);
                G39.Tube(i, new[] { G39.V(x, 0.2f, -0.23f), G39.V(x, 0.3f, 0f), G39.V(x, 0.2f, 0.22f) }, 0.015f, 0.015f, 5, uv);
            }
            var r = new Dress39.Result { Shared = "bench", At = at, Yaw = yaw };
            foreach (var p in parts) r.Parts.Add(p.Material == "t12_wood" ? w : i);
            return r;
        }

        static float MinY(Part39 p) { float y = 1e9f; foreach (var v in p.P) y = Mathf.Min(y, v.y); return y; }

        public static Dress39.Result Bin(List<Part39> parts)
        {
            var green = Find(parts, "t12_green"); var iron = Find(parts, "t12_iron");
            if (green == null || iron == null || parts.Count != 2) return null;
            Span(new[] { green }, out var lo, out var hi);
            var g = new Part39("t12_green");
            // a fluted body: ribs round a tapering drum
            const int N = 36;
            float[] ys = { 0.07f, 0.84f };
            int first = g.P.Count;
            for (int k = 0; k < 2; k++)
                for (int j = 0; j < N; j++)
                {
                    float a = j / (float)N * 360f, rib = j % 3 == 0 ? -0.028f : 0f, r = (k == 0 ? 0.265f : 0.3f) + rib;
                    g.Vert(G39.Yaw(G39.V(r, ys[k], 0), a), G39.Yaw(G39.V(1f, 0, j % 3 == 1 ? 0.45f : j % 3 == 2 ? -0.45f : 0f), a).normalized);
                }
            for (int j = 0; j < N; j++) g.Quad(first + j, first + (j + 1) % N, first + N + (j + 1) % N, first + N + j);
            var i = new Part39("t12_iron");
            G39.Lathe(i, Vector3.zero, new[] { 0.01f, 0f, 0.26f, 0f, 0.28f, 0.08f, 0.25f, 0.09f }, 14);
            G39.Lathe(i, Vector3.zero, new[] { 0.29f, 0.83f, 0.335f, 0.85f, 0.335f, 0.9f, 0.3f, 0.91f }, 14);
            G39.Lathe(i, Vector3.zero, new[] { 0.3f, 0.91f, 0.27f, 0.99f, 0.15f, 1.04f, 0.045f, 1.05f, 0.05f, 1.08f, 0.01f, 1.09f }, 14);
            var res = new Dress39.Result { Shared = "bin", At = G39.V((lo.x + hi.x) * 0.5f, lo.y, (lo.z + hi.z) * 0.5f) };
            foreach (var p in parts) res.Parts.Add(p.Material == "t12_green" ? g : i);
            return res;
        }

        public static Dress39.Result Bollard(List<Part39> parts)
        {
            if (parts.Count != 1 || parts[0].Material != "t12_iron") return null;   // banded bollards (Pol35) stay
            Span(parts, out var lo, out var hi);
            var i = new Part39("t12_iron");
            G39.Lathe(i, Vector3.zero, new[] { 0.01f, 0f, 0.14f, 0f, 0.14f, 0.07f, 0.125f, 0.11f, 0.118f, 0.16f, 0.09f, 0.66f, 0.122f, 0.69f, 0.122f, 0.73f, 0.082f, 0.76f, 0.078f, 0.85f, 0.115f, 0.9f, 0.112f, 0.95f, 0.07f, 1.0f, 0.01f, 1.025f }, 12);
            var r = new Dress39.Result { Shared = "bollard", At = G39.V((lo.x + hi.x) * 0.5f, lo.y, (lo.z + hi.z) * 0.5f) };
            r.Parts.Add(i);
            return r;
        }

        /// <summary>The railing's pillars: a plinth, a shaft and a neck; a stepped coping; a turned finial instead of the ball.</summary>
        public static Part39 Posts(Part39 old)
        {
            var m = new Part39(old.Material);
            foreach (var c in G39.Components(old))
            {
                Vector3 s = c.Size, mid = c.Center;
                bool square = Mathf.Abs(s.x - s.z) < 0.02f && s.x >= 0.25f && s.x <= 1.0f;
                if (square && s.y > 1.7f && s.y < 2.6f)
                {
                    float w = s.x, y = c.Min.y;
                    G39.Box(m, G39.V(mid.x, y + 0.11f, mid.z), G39.V(w + 0.12f, 0.22f, w + 0.12f), 0f, 0.035f);
                    G39.Box(m, G39.V(mid.x, y + s.y * 0.5f, mid.z), G39.V(w - 0.07f, s.y - 0.06f, w - 0.07f), 0f, 0.03f);
                    G39.Box(m, G39.V(mid.x, y + s.y - 0.2f, mid.z), G39.V(w + 0.02f, 0.07f, w + 0.02f), 0f, 0.02f);
                }
                else if (square && s.y <= 0.2f && c.Min.y > 1.6f && s.x >= 0.5f)
                {
                    float w = s.x, y = c.Min.y;
                    G39.Box(m, G39.V(mid.x, y + 0.04f, mid.z), G39.V(w, 0.08f, w), 0f, 0.015f);
                    float h = w * 0.48f * 0.96f;
                    Vector3 a = G39.V(mid.x - h, y + 0.08f, mid.z - h), b = G39.V(mid.x + h, y + 0.08f, mid.z - h), d = G39.V(mid.x + h, y + 0.08f, mid.z + h), e = G39.V(mid.x - h, y + 0.08f, mid.z + h);
                    Vector3 top = G39.V(mid.x, y + 0.08f + w * 0.24f, mid.z), inside = G39.V(mid.x, y, mid.z);
                    m.Flat(a, b, top, inside); m.Flat(b, d, top, inside); m.Flat(d, e, top, inside); m.Flat(e, a, top, inside);
                }
                else if (square && Mathf.Abs(s.y - s.x) < 0.03f && c.Min.y > 1.8f && s.x < 0.6f && c.Count < 150)
                {
                    float r = s.x;
                    var prof = new[] { 0.22f, 0f, 0.2f, 0.08f, 0.1f, 0.18f, 0.34f, 0.34f, 0.46f, 0.54f, 0.36f, 0.76f, 0.13f, 0.88f, 0.08f, 1.0f, 0.11f, 1.08f, 0.01f, 1.18f };
                    for (int i = 0; i < prof.Length; i++) prof[i] *= r;
                    G39.Lathe(m, G39.V(mid.x, c.Min.y, mid.z), prof, 10);
                }
                else Plants39.Keep(m, old, c);
            }
            return m;
        }
    }
}
