using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WorldTour.Core.Meta;
using WorldTour.World.Characters12;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.XmasPeople
{
    /// <summary>
    /// 12X.1 polish (XMASPEOPLE): scarves and earmuffs for the CHAR12 bodies, in the same shape language as the bodies themselves (Build12 and Kit12 rings, the knit and fur cloth
    /// materials, per-vertex colours), skinned wholly to one bone (the chest for the scarf, the head for the earmuffs) of the person's own rig, so they move with the body.
    /// The geometry comes from the body's landmarks (<see cref="Prop12"/>, the torso's own profile), so one scarf fits a kid, a man or an elder. One mesh per rest and colours,
    /// shared by everyone who wears it; <see cref="Release"/> destroys them with the season.
    /// </summary>
    public static class Xmas12Wear
    {
        static readonly Dictionary<string, Mesh> s_Meshes = new Dictionary<string, Mesh>();
        static readonly List<Ring> s_Rings = new List<Ring>(64), s_Tmp = new List<Ring>(64);
        static Build12 s_B;

        public static int MeshCount { get { return s_Meshes.Count; } }
        public static long Vertices { get { long n = 0; foreach (var m in s_Meshes.Values) if (m != null) n += m.vertexCount; return n; } }

        public static void Release()
        {
            foreach (var m in s_Meshes.Values) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); }
            s_Meshes.Clear();
            s_B = null;
        }

        static Color Pal(int c) { return AvatarColors.Palette(c); }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        /// <summary>Hangs a scarf (and earmuffs when asked) on a person: one skinned renderer "Xmas12Wear" under the body's root. Returns it (or null when the rig is missing).</summary>
        public static SkinnedMeshRenderer Attach(Char12Body body, WinterSpec spec)
        {
            if (body == null || body.rest == null || body.rest.bind == null || body.rest.bind.Length == 0) return null;
            Transform old = body.transform.Find("Xmas12Wear");
            if (old != null) { if (Application.isPlaying) Object.Destroy(old.gameObject); else Object.DestroyImmediate(old.gameObject); }
            Mesh mesh = Get(body.rest, spec);
            if (mesh == null) return null;
            var g = new GameObject("Xmas12Wear");
            g.transform.SetParent(body.transform, false);
            var smr = g.AddComponent<SkinnedMeshRenderer>();
            smr.bones = body.rest.Find(body.transform);
            smr.rootBone = body.transform;
            smr.sharedMesh = mesh;
            smr.sharedMaterial = body.material;
            smr.shadowCastingMode = ShadowCastingMode.On;
            smr.receiveShadows = true;
            smr.updateWhenOffscreen = false;
            smr.localBounds = body.bounds;
            smr.quality = SkinQuality.Bone1;
            return smr;
        }

        /// <summary>The shared mesh for this rest and colours (built the first time).</summary>
        public static Mesh Get(Rest12 rest, WinterSpec spec)
        {
            if (rest == null) return null;
            string key = rest.GetInstanceID() + "|" + spec.Scarf + "," + spec.Stripe + "|" + (spec.Muffs ? spec.MuffColor : -1);
            Mesh m;
            if (s_Meshes.TryGetValue(key, out m) && m != null) return m;
            m = Make(rest, spec);
            m.name = "Xmas12_Wear_" + (spec.Muffs ? "ScarfMuffs" : "Scarf") + "_" + key.Replace('|', '_');
            s_Meshes[key] = m;
            return m;
        }

        static Mesh Make(Rest12 rest, WinterSpec spec)
        {
            if (s_B == null) s_B = new Build12(4096, 24576);
            Build12 b = s_B;
            b.Clear();
            b.UvScale = 1.35f;
            var rig = new Human12.Rig(rest);
            Prop12 p = rig.Pr;
            Human12.TorsoKeys(p);
            float H = p.H;
            Color sc = Pal(spec.Scarf), st = Pal(spec.Stripe);
            Mat12 mScarf = Mat12.Knitted(sc, 0), mStripe = Mat12.Knitted(st, 0);

            // ---- the scarf: two wraps round the neck (the lower one follows the torso's shoulder slope) and two hanging ends with stripes
            int from = b.Count;
            float nb = p.NeckBase, nr = p.NeckR * H;
            float tube = 0.026f * H, tubeUp = 0.017f * H;
            {
                float y1 = nb - 0.004f * H;
                Vector3 t1 = Human12.TorsoAt(y1);
                Kit12.Torus(b, s_Tmp, V(0f, y1, t1.z), Vector3.up, Vector3.right, t1.x + tube * 0.85f, t1.y + tube * 0.85f, tube, tubeUp, mScarf, 36, 10);
                float y2 = nb + 0.017f * H;
                Vector3 t2 = Human12.TorsoAt(nb + 0.004f * H);
                Kit12.Torus(b, s_Tmp, V(0f, y2, t2.z), Vector3.up, Vector3.right, nr + tube * 0.8f, nr * 0.95f + tube * 0.8f, tube * 0.9f, tubeUp, mScarf, 32, 10);
            }
            Tail(b, p, H, 0.034f * H, nb + 0.01f * H, Mathf.Lerp(p.ChestY, p.WaistY, 0.45f), mScarf, mStripe);
            Tail(b, p, H, 0.066f * H, nb + 0.008f * H, Mathf.Lerp(p.ChestY, p.WaistY, 0.15f), mScarf, mStripe);
            b.Rigid(from, rig.Chest);

            // ---- earmuffs: a band over the crown and two fur cups on the ears
            if (spec.Muffs)
            {
                int f2 = b.Count;
                float hh = p.HeadH, hx = p.HeadR.x * rig.HeadS, hy = hh * 0.5f;
                Vector3 hc = V(0f, p.Chin + hy, p.HeadZ + 0.008f * H);
                Color mc = Pal(spec.MuffColor);
                float rx = hx * 1.27f, ry = hy * 1.13f, z = hc.z - 0.01f * H;
                var pts = new Vector3[11];
                for (int i = 0; i < pts.Length; i++)
                {
                    float a = Mathf.Lerp(-0.18f, Mathf.PI + 0.18f, i / (float)(pts.Length - 1));
                    pts[i] = V(rx * Mathf.Cos(a) * -1f, hc.y + ry * Mathf.Sin(a) * 0.92f - hy * 0.05f, z);
                }
                s_Rings.Clear();
                float bw = 0.015f * H, bt = 0.0095f * H;
                Kit12.Path(s_Rings, pts, 18, Vector3.forward, t => new Vector2(bw, bt), Mat12.Gloss(AvatarColors.Shade(mc, 0.55f), 0.5f), true, true, 1f, null, 3);
                Kit12.Sweep(b, s_Rings, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    s_Rings.Clear();
                    Vector3 c = V(s * (rx * 0.99f), hc.y - hy * 0.1f - hy * 0.05f, z - 0.004f * H);
                    float cup = 0.17f * hh;
                    Kit12.Ellipsoid(s_Rings, c, V(s, 0f, 0f), Vector3.forward, 0.026f * H, cup, cup * 1.06f, Mat12.Fur(mc, 0.3f), 9);
                    Kit12.Sweep(b, s_Rings, 14);
                }
                b.Rigid(f2, rig.Head);
            }

            var mesh = new Mesh();
            b.ToMesh(mesh, rest.bind);
            b.Clear();
            return mesh;
        }

        /// <summary>One hanging end of the scarf, down the chest from the neck; stripes near the tip.</summary>
        static void Tail(Build12 b, Prop12 p, float H, float x, float yTop, float yBottom, Mat12 main, Mat12 stripe)
        {
            float lift = 0.014f * H;
            Vector3 P(float y, float xx) { return V(xx, y, Human12.SurfZ(y, xx) + lift); }
            float ym = Mathf.Lerp(yTop, yBottom, 0.5f);
            var pts = new[] { P(yTop, x * 0.8f), P(Mathf.Lerp(yTop, ym, 0.5f), x * 0.95f), P(ym, x), P(yBottom, x * 1.08f) };
            s_Rings.Clear();
            Kit12.Path(s_Rings, pts, 14, Vector3.right, t => new Vector2(0.021f * H * (1f + 0.25f * t), 0.0085f * H), main, false, true, 1f, null, 2);
            var rings = s_Rings;
            Kit12.Sweep(b, rings, 8, null, (int r, float a, Vector3 pp, ref Mat12 m) =>
            {
                float t = rings[r].T;
                if ((t > 0.74f && t < 0.82f) || t > 0.9f) m = stripe;
            });
        }
    }
}
