using System;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Shared switches between the walking code and the gameplay layer (phase 8.1), so the world stays free of any UI
    /// reference. While <see cref="Paused"/> is true the player does not move and no click or key walks her anywhere.
    /// </summary>
    public static class WorldInput
    {
        /// <summary>A talk, gig, show or travel card is open: the world takes no input.</summary>
        public static bool Paused;

        /// <summary>Given the click position in screen pixels, true when the click landed on a UI control (it must not also walk her).</summary>
        public static Func<Vector2, bool> ClickIsOnUi;

        /// <summary>Given the click position, true when the gameplay layer used the click itself (a click on a crew member).</summary>
        public static Func<Vector2, bool> ClickUsed;

        /// <summary>12.5 part 2 (kept as a generic seam in part 3): a source whose click can be taken registers a probe, given the click position, returning the screen
        /// distance to what its click would take (float.MaxValue when none). A handler that runs earlier leaves the click alone when another source's probe is nearer
        /// than its own pick (a sticker on a wall above a napping dog is still the sticker's).</summary>
        static readonly System.Collections.Generic.Dictionary<string, Func<Vector2, float>> ClickProbes = new System.Collections.Generic.Dictionary<string, Func<Vector2, float>>();
        public static void SetClickProbe(string id, Func<Vector2, float> probe) { if (probe == null) ClickProbes.Remove(id); else ClickProbes[id] = probe; }
        /// <summary>The nearest click distance of any registered source except <paramref name="exceptId"/>.</summary>
        public static float NearestClickOf(Vector2 screen, string exceptId)
        {
            float best = float.MaxValue;
            foreach (var kv in ClickProbes) { if (kv.Key == exceptId) continue; float d = kv.Value(screen); if (d < best) best = d; }
            return best;
        }

        /// <summary>BUILD39: the screen distance from a click to the townsperson HubGame would take with it (float.MaxValue when none). Doors, desks and dogs have wide
        /// click circles and their handlers run before HubGame's: a tap on a person walking past one of them is the person's, not the door's.</summary>
        public static Func<Vector2, float> PersonProbe;
        /// <summary>Test only (?wt_test): say where each world click went (WT_TAP).</summary>
        public static bool TapLog;
        public static bool PersonNearer(Vector2 screen, float ownDistance) { return PersonProbe != null && PersonProbe(screen) < ownDistance; }

        /// <summary>12.5 part 3: the one E arbiter. Each E source calls <see cref="OfferE"/> every frame it has a target in reach, acts on a press only when
        /// <see cref="EWins"/> says it won the last completed frame, and draws <see cref="EText"/> over its target.</summary>
        public static readonly EArbiter E = new EArbiter();

        public static void OfferE(string id, float dist, string verb, Vector2 anchor, bool battle) { E.Offer(Time.frameCount, id, dist, verb, anchor, battle); }
        public static bool EWins(string id) { return E.Wins(Time.frameCount, id); }
        public static string EText(string id, string plain) { string t = E.Text(Time.frameCount, id, plain); return TouchMode.On ? TouchMath.PinText(t) : t; }   // ART-B: no "E: " on a touch device
        public static bool EOtherWithin(string id, float dist) { return E.OtherWithin(Time.frameCount, id, dist); }

        // ---- 12.5 part 3 (EPROMPT): the keep-out lane between her and the dog she faces within talk range (set each frame by Dogs125Host). A walker (Townsperson,
        // Town12Walker) inside it does not rest or wait for her: it walks on, so nobody parks between her and the dog she is about to pet or click (the Pip click).
        static Vector3 _laneA, _laneB; static float _laneW; static int _laneFrame = -100;
        public static void SetLane(Vector3 a, Vector3 b, float halfWidth) { _laneA = a; _laneB = b; _laneW = halfWidth; _laneFrame = Time.frameCount; }
        public static void ClearLane() { _laneFrame = -100; }
        /// <summary>True when <paramref name="p"/> lies in the lane set this frame or the last.</summary>
        public static bool InLane(Vector3 p)
        {
            if (Time.frameCount - _laneFrame > 2) return false;
            Vector2 a = new Vector2(_laneA.x, _laneA.z), b = new Vector2(_laneB.x, _laneB.z), q = new Vector2(p.x, p.z), ab = b - a;
            float l2 = ab.sqrMagnitude;
            float t = l2 > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - a, ab) / l2) : 0f;
            return (q - (a + ab * t)).sqrMagnitude <= _laneW * _laneW;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Paused = false; ClickIsOnUi = null; ClickUsed = null; PersonProbe = null; TapLog = false; ClickProbes.Clear(); E.Clear(); E.WinnerChanged = null; }
    }

    /// <summary>Sets Animator parameters only when the controller really has them (the placeholder figures have no Animator at all).</summary>
    public static class AnimSafe
    {
        static readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<int, AnimatorControllerParameterType>> Cache =
            new System.Collections.Generic.Dictionary<int, System.Collections.Generic.Dictionary<int, AnimatorControllerParameterType>>();

        static bool Has(Animator a, string name, AnimatorControllerParameterType type)
        {
            if (a == null || a.runtimeAnimatorController == null) return false;
            int id = a.GetInstanceID();
            System.Collections.Generic.Dictionary<int, AnimatorControllerParameterType> map;
            if (!Cache.TryGetValue(id, out map))
            {
                map = new System.Collections.Generic.Dictionary<int, AnimatorControllerParameterType>();
                foreach (var p in a.parameters) map[p.nameHash] = p.type;
                Cache[id] = map;
            }
            AnimatorControllerParameterType t;
            return map.TryGetValue(Animator.StringToHash(name), out t) && t == type;
        }

        public static void Float(Animator a, string name, float v) { if (Has(a, name, AnimatorControllerParameterType.Float)) a.SetFloat(name, v); }
        public static void Bool(Animator a, string name, bool v) { if (Has(a, name, AnimatorControllerParameterType.Bool)) a.SetBool(name, v); }
        public static void Trigger(Animator a, string name) { if (Has(a, name, AnimatorControllerParameterType.Trigger)) a.SetTrigger(name); }
    }
}
