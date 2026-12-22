using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ARTC (ARTDIR1 item 5): while a Brasswick talk, stall or noticeboard card is open the camera must not look through a pillar or a cart. The Cam12CloseClear pattern (find the props
    /// whose bounds stand between the lens and her or the speaker, hide them, give them back when the card closes), kept small and local to Brasswick: no camera move, no wall grid,
    /// only the props that stand in the way. <see cref="Begin"/> is called by the town as the card opens; <see cref="Tick"/> gives everything back the frame the game is free again, however
    /// the card closed (Bye, Escape, the test command), and <see cref="Restore"/> on destroy. Cost: one scan of the loaded mesh renderers when a card opens, nothing per frame.
    /// <see cref="NearTick"/> (item 25, Brasswick part) keeps the pack's street gears out of the picture when the lens is within 2.5 m of one.
    /// A hook for the activity cards (gear yard, desk) is one call to <see cref="Begin"/> in Steam15ActBase.Card; it is not made here (another box owns that file) and is not wanted for the airship flight (its camera moves).
    /// </summary>
    public static class Steam15CardClear
    {
        public const float MinHeight = 0.3f, MaxSpan = 8f, ScanRange = 16f;
        public const int MaxHidden = 12;
        public static readonly float[] Heights = { 0.4f, 1.0f, 1.5f };

        static readonly List<Renderer> s_Hidden = new List<Renderer>();
        static bool s_Begun;
        public static int HiddenCount { get { return s_Hidden.Count; } }
        public static bool Active { get { return s_Begun; } }

        /// <summary>Whether a renderer's bounds may be hidden at all: a prop (0.3 m tall or more, off the floor slab, at most 8 m across), not a ground slab, a wall run or the town in one mesh. Pure.</summary>
        public static bool IsProp(Bounds b)
        {
            if (b.max.y < MinHeight || b.size.y < MinHeight) return false;
            return Mathf.Max(b.size.x, b.size.z) <= MaxSpan;
        }

        /// <summary>Whether the box stands between the lens and the target point: the lens inside it, or the ray from the lens to the target enters it at least 0.2 m before the target. A box that holds the target is not in the way (it is the thing talked to). Pure.</summary>
        public static bool Blocks(Bounds b, Vector3 lens, Vector3 target)
        {
            if (b.Contains(target)) return false;
            Vector3 d = target - lens; float len = d.magnitude;
            if (len < 0.01f) return false;
            if (b.Contains(lens)) return true;
            return b.IntersectRay(new Ray(lens, d / len), out float dist) && dist < len - 0.2f;
        }

        /// <summary>Whether a prop with these bounds is in the way of the lens to a person standing at <paramref name="foot"/> (checked at <see cref="Heights"/>, and a hand to each side). Pure.</summary>
        public static bool InTheWay(Bounds b, Vector3 lens, Vector3 foot)
        {
            Vector3 d = foot - lens; d.y = 0f;
            Vector3 side = d.sqrMagnitude > 0.0001f ? Vector3.Cross(Vector3.up, d.normalized) * 0.3f : Vector3.right * 0.3f;
            foreach (float h in Heights)
            {
                Vector3 p = foot + Vector3.up * h;
                if (Blocks(b, lens, p) || Blocks(b, lens, p + side) || Blocks(b, lens, p - side)) return true;
            }
            return false;
        }

        /// <summary>Hides the props between <paramref name="cam"/> and the two feet (hers and the speaker's; either may equal the other). Safe to call with no camera.</summary>
        public static void Begin(Camera cam, Vector3 playerFoot, Vector3 speakerFoot)
        {
            Restore();
            s_Begun = true;
            if (cam == null) return;
            Vector3 lens = cam.transform.position;
            float r2 = ScanRange * ScanRange;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (s_Hidden.Count >= MaxHidden) break;
                if (r == null || !r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                Bounds b = r.bounds;
                if ((b.ClosestPoint(lens) - lens).sqrMagnitude > r2 || !IsProp(b)) continue;
                string root = r.transform.root.name;
                if (root == "Player" || root == "Riff") continue;
                if (!InTheWay(b, lens, playerFoot) && !InTheWay(b, lens, speakerFoot)) continue;
                if (r.GetComponent<TMPro.TMP_Text>() != null) continue;   // a sign's letters are not a prop
                r.enabled = false; s_Hidden.Add(r);
            }
            Debug.Log("S15_CARDCLEAR hid " + s_Hidden.Count);
        }

        /// <summary>Every frame from the town: gives the props back once the game is free again.</summary>
        public static void Tick(bool free) { if (free && s_Begun) Restore(); }

        public static void Restore()
        {
            foreach (Renderer r in s_Hidden) if (r != null) r.enabled = true;
            s_Hidden.Clear(); s_Begun = false;
        }

        // ------------------------------------------------------------------ item 25 (Brasswick part): the street gears near the lens

        public const float NearRadius = 2.5f, NearBack = 0.6f, NearEvery = 0.25f;
        static readonly List<Renderer> s_Floor = new List<Renderer>();
        static readonly List<bool> s_FloorHidden = new List<bool>();
        static bool s_FloorGathered; static float s_NextNear;

        /// <summary>A pack gear lying on the street (named Gear_nn, its top under a metre): the ring that cut across the bottom of the arrival view. The wall gears that turn up on the buildings are not touched. Pure.</summary>
        public static bool IsFloorGear(string name, string parentName, Bounds b)
        {
            bool gear = (name != null && name.StartsWith("Gear_", System.StringComparison.Ordinal)) || (parentName != null && parentName.StartsWith("Gear_", System.StringComparison.Ordinal));
            return gear && b.max.y <= 1.0f && b.size.y <= 1.0f && Mathf.Max(b.size.x, b.size.z) <= MaxSpan;
        }

        /// <summary>Whether a box this near the lens is out of the picture: inside <see cref="NearRadius"/> it goes, and it stays gone until it is <see cref="NearBack"/> farther (no flicker). Pure.</summary>
        public static bool NearHide(Bounds b, Vector3 lens, bool alreadyHidden)
        {
            float d = (b.ClosestPoint(lens) - lens).magnitude;
            return d <= (alreadyHidden ? NearRadius + NearBack : NearRadius);
        }

        /// <summary>Every frame from the town (it steps 4 times a second): street gears closer than 2.5 m to the lens are switched off, and back on once the lens has moved away. The first call gathers the few gears once.</summary>
        public static void NearTick(Camera cam, float now)
        {
            if (cam == null || now < s_NextNear) return;
            s_NextNear = now + NearEvery;
            if (!s_FloorGathered)
            {
                s_FloorGathered = true;
                foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (r != null && IsFloorGear(r.name, r.transform.parent != null ? r.transform.parent.name : null, r.bounds)) { s_Floor.Add(r); s_FloorHidden.Add(false); }
                Debug.Log("S15_NEARCLEAR gears=" + s_Floor.Count);
            }
            Vector3 lens = cam.transform.position;
            for (int i = 0; i < s_Floor.Count; i++)
            {
                Renderer r = s_Floor[i]; if (r == null) continue;
                bool was = s_FloorHidden[i];
                if (!was && !r.enabled) continue;   // switched off by something else: not ours to bring back
                bool hide = NearHide(r.bounds, lens, was);
                if (hide == was) continue;
                r.enabled = !hide; s_FloorHidden[i] = hide;
                if (hide) Debug.Log("S15_NEARCLEAR hid " + r.name);
            }
        }

        /// <summary>Gives the street gears back (the town is going away) and forgets the list.</summary>
        public static void RestoreNear()
        {
            for (int i = 0; i < s_Floor.Count; i++) if (s_Floor[i] != null && s_FloorHidden[i]) s_Floor[i].enabled = true;
            s_Floor.Clear(); s_FloorHidden.Clear(); s_FloorGathered = false; s_NextNear = 0f;
        }
        public static int NearHiddenCount { get { int n = 0; foreach (bool h in s_FloorHidden) if (h) n++; return n; } }
    }
}
