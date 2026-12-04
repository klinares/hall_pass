using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// 12 (CAMWARD): with the closer camera on, nothing low (a parapet, a bench, a planter, a low wall) may stand between the wardrobe close-up's lens and her or
    /// Bellatrix. The wall grid and Hub12Walk see walls at lens height or the walk mask only; this tests the real renderer bounds between 0.3 and 1.0 m.
    /// <see cref="Pick"/> turns the camera side to the smallest turn whose strip is clear; <see cref="HideBlockers"/> hides what is still in the way while the panel is open.
    /// Only used when <see cref="Cam12.On"/>; Cam12 off never reaches this class.
    /// </summary>
    public static class Cam12CloseClear
    {
        static readonly List<Renderer> s_Low = new List<Renderer>();
        static readonly List<Renderer> s_Hidden = new List<Renderer>();
        static readonly List<Vector3> s_Tris = new List<Vector3>();   // world triangles (3 points each) of merged meshes, 0.3 m up and above, near her
        static readonly List<Vector3> s_V = new List<Vector3>();
        static readonly List<int> s_I = new List<int>();

        /// <summary>The low props of the scene (a top under 1.2 m, over 0.3 m tall, not ground, not the Star, Riff or the wardrobe).</summary>
        public static void Gather(Vector3 star)
        {
            s_Low.Clear(); s_Tris.Clear();
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                Bounds b = r.bounds;
                if (b.max.y < 0.3f) continue;
                string root = r.transform.root.name;
                if (root == "Player" || root == "Riff" || FollowCamera.InWardrobe(r)) continue;
                if (b.max.y <= 1.2f && b.size.y >= 0.3f && b.size.x <= 30f && b.size.z <= 30f) { s_Low.Add(r); continue; }
                // a merged mesh (the roof with its parapet): its low triangles within 8 m of her, when the mesh can be read
                Vector3 c = b.ClosestPoint(star);
                if ((c - star).sqrMagnitude > 64f) continue;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh m = mf != null ? mf.sharedMesh : null;
                if (m == null || !m.isReadable || m.vertexCount > 65000 || m.subMeshCount < 1) continue;
                s_V.Clear(); s_I.Clear();
                m.GetVertices(s_V);
                Matrix4x4 l2w = r.localToWorldMatrix;
                for (int i = 0; i < s_V.Count; i++) s_V[i] = l2w.MultiplyPoint3x4(s_V[i]);
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    s_I.Clear(); m.GetTriangles(s_I, sm);
                    for (int i = 0; i + 2 < s_I.Count; i += 3)
                    {
                        Vector3 a = s_V[s_I[i]], bb = s_V[s_I[i + 1]], cc = s_V[s_I[i + 2]];
                        float top = Mathf.Max(a.y, Mathf.Max(bb.y, cc.y)), bot = Mathf.Min(a.y, Mathf.Min(bb.y, cc.y));
                        if (top < 0.3f || bot > 1.2f) continue;
                        if (top - bot < 0.05f && top > 1.2f) continue;
                        Vector3 mid = (a + bb + cc) / 3f;
                        if ((mid - star).sqrMagnitude > 100f) continue;
                        s_Tris.Add(a); s_Tris.Add(bb); s_Tris.Add(cc);
                    }
                }
            }
        }

        static bool SegTri(Vector3 o, Vector3 d, float len, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(d, e2);
            float det = Vector3.Dot(e1, p);
            if (det > -1e-6f && det < 1e-6f) return false;
            float inv = 1f / det;
            Vector3 t = o - a;
            float u = Vector3.Dot(t, p) * inv; if (u < 0f || u > 1f) return false;
            Vector3 q = Vector3.Cross(t, e1);
            float v = Vector3.Dot(d, q) * inv; if (v < 0f || u + v > 1f) return false;
            float dist = Vector3.Dot(e2, q) * inv;
            return dist > 0f && dist < len - 0.2f;
        }

        static bool TrisBlock(Vector3 lens, Vector3 target)
        {
            Vector3 d = target - lens; float len = d.magnitude;
            if (len < 0.01f) return false;
            d /= len;
            for (int i = 0; i + 2 < s_Tris.Count; i += 3) if (SegTri(lens, d, len, s_Tris[i], s_Tris[i + 1], s_Tris[i + 2])) return true;
            return false;
        }

        static readonly float[] Heights = { 0.3f, 0.6f, 1.0f };

        static bool Blocks(Bounds b, Vector3 lens, Vector3 target)
        {
            if (b.Contains(target)) return false;
            Vector3 d = target - lens; float len = d.magnitude;
            if (len < 0.01f) return false;
            if (b.Contains(lens)) return true;
            return b.IntersectRay(new Ray(lens, d / len), out float dist) && dist < len - 0.2f;
        }

        /// <summary>The low renderers between the lens and her (a 0.3 m hand to each side) and Bellatrix, appended to <paramref name="into"/> when it is not null; the count.</summary>
        public static int Blockers(Vector3 star, Vector3 dir, float dist, List<Renderer> into)
        {
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 lens = star + dir * dist; lens.y = 1.5f;
            Vector3 dog; Quaternion dr; WorldShop.DogPose(star, dir, 0f, out dog, out dr);
            int n = 0;
            if (s_Tris.Count > 0)
            {
                bool tb = false;
                foreach (float h in Heights)
                {
                    if (tb) break;
                    tb = TrisBlock(lens, star + Vector3.up * h) || TrisBlock(lens, star + right * 0.3f + Vector3.up * h) || TrisBlock(lens, star - right * 0.3f + Vector3.up * h)
                      || (h < 0.8f && (TrisBlock(lens, dog + Vector3.up * h) || TrisBlock(lens, dog + dir * 0.3f + Vector3.up * h)));
                }
                if (tb) n++;
            }
            foreach (Renderer r in s_Low)
            {
                if (r == null) continue;
                Bounds b = r.bounds;
                bool hit = false;
                foreach (float h in Heights)
                {
                    if (hit) break;
                    hit = Blocks(b, lens, star + Vector3.up * h) || Blocks(b, lens, star + right * 0.3f + Vector3.up * h) || Blocks(b, lens, star - right * 0.3f + Vector3.up * h)
                       || (h < 0.8f && (Blocks(b, lens, dog + Vector3.up * h) || Blocks(b, lens, dog + dir * 0.3f + Vector3.up * h)));
                }
                if (hit) { n++; if (into != null) into.Add(r); }
            }
            return n;
        }

        /// <summary>The given direction when its strip is clear, else the clear one with the smallest turn (up to 180 degrees) that also keeps the lens out of a wall; else the given one.</summary>
        public static Vector3 Pick(Vector3 star, Vector3 dir, float dist, Vector3 spot, string scene)
        {
            Gather(star);
            // Rooftop (lead, after CAMWARD): the trunk stands by the south parapet, which is part of the merged, non-readable roof mesh this test cannot see;
            // the play camera's side always looks through it, so the close-up comes from the deck side (lens north of her, the skyline behind her).
            bool roof = scene != null && scene.Contains("Rooftop");
            if (!roof && Blockers(star, dir, dist, null) == 0) return dir;
            Cam12Set.ClearGrid grid = Cam12.Grid(scene);
            float[] turns = roof
                ? new[] { 180f, 160f, -160f, 140f, -140f, 120f, -120f, 100f, -100f }
                : new[] { 20f, -20f, 40f, -40f, 60f, -60f, 80f, -80f, 100f, -100f, 120f, -120f, 140f, -140f, 160f, -160f, 180f };
            Vector3 fallback = dir; bool haveFallback = false;
            foreach (float a in turns)
            {
                Vector3 d = Quaternion.Euler(0f, a, 0f) * dir; d.y = 0f; d.Normalize();
                Vector3 lens = star + d * dist;
                if (grid != null && grid.Solid(lens.x, lens.z)) continue;
                // (lead, go-live) WorldShop.TrunkInTheWay flags a trunk within 1.9 m to her side for almost every direction (she stands beside it),
                // so it rejected every rooftop turn; this asks only whether the trunk stands in front of her, between her and the lens.
                if (TrunkBetween(star, d, dist, spot)) continue;
                // the roof's parapet is invisible to Blockers: the first wall-clear deck-side turn is better than the parapet side
                if (roof && !haveFallback) { fallback = d; haveFallback = true; }
                if (Blockers(star, d, dist, null) == 0) { Debug.Log("WT_CAMWARD pick turn=" + a); return d; }
            }
            Debug.Log("WT_CAMWARD pick none roof=" + roof + " fallback=" + haveFallback);
            return fallback;
        }

        /// <summary>The trunk with its rack (about 2.6 m wide) stands between her and a lens <paramref name="dist"/> along <paramref name="d"/>.</summary>
        static bool TrunkBetween(Vector3 star, Vector3 d, float dist, Vector3 spot)
        {
            Vector3 v = spot - star; v.y = 0f;
            float along = Vector3.Dot(v, d);
            if (along < 0.4f || along > dist) return false;
            return (v - d * along).magnitude < 1.3f;
        }

        /// <summary>Hides what still stands between the lens and her or Bellatrix (restored by <see cref="Restore"/> when the panel closes).</summary>
        public static void HideBlockers(Vector3 star, Vector3 dir, float dist)
        {
            Restore();
            var hit = new List<Renderer>();
            Blockers(star, dir, dist, hit);
            foreach (Renderer r in hit) { r.enabled = false; s_Hidden.Add(r); }
            if (hit.Count > 0) Debug.Log("WT_CAMWARD hid " + hit.Count + " low blocker(s)");
        }

        public static void Restore()
        {
            foreach (Renderer r in s_Hidden) if (r != null) r.enabled = true;
            s_Hidden.Clear();
        }
    }
}
