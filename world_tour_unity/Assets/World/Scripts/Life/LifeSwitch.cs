using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World
{
    /// <summary>LIFE1: one static switch per item. false = as before. ?life=off in the page address turns everything off.</summary>
    public static class LifeSwitch
    {
        public static bool On = true;
        /// <summary>Her animation eases in and out of the run, and she leans a little into it (where she walks and how fast is unchanged).</summary>
        public static bool StartStop = true;
        public static bool PlayerIdles = true;
        public static bool HeadLooks = true;
        public static bool HappyMove = true;
        /// <summary>Townspeople: looks, weight shifts, idles out of step, walkers easing into their pause.</summary>
        public static bool People = true;
        /// <summary>Her dog and the town dogs: tail, head tilt, happy hops.</summary>
        public static bool Dogs = true;
        /// <summary>Town dogs step as fast as they travel.</summary>
        public static bool DogSteps = true;
        /// <summary>Awnings, bunting, pennants, tree crowns.</summary>
        public static bool Scenery = true;
        public static bool Pigeons = true;
        /// <summary>Brasswick: the locomotive's breathing steam and the far airship's drift.</summary>
        public static bool Brasswick = true;

        /// <summary>The reduce-motion setting, copied here by LifeDirector (this assembly cannot read the settings).</summary>
        public static bool Reduced;

        public static bool Live(bool item) { return On && item && !Reduced; }
    }

    /// <summary>LIFE1: who and what the director knows about. Filled by the characters and stickers as they are made; no scene searches.</summary>
    public static class LifeRoster
    {
        public static readonly List<Transform> Humans = new List<Transform>();
        public static readonly List<Transform> Dogs = new List<Transform>();
        /// <summary>Things worth a glance that must not be moved (stickers).</summary>
        public static readonly List<Transform> Interests = new List<Transform>();
        /// <summary>Goes up when <see cref="Interests"/> changes.</summary>
        public static int InterestVersion { get; private set; }
        /// <summary>Goes up at every right answer.</summary>
        public static int HappyCount { get; private set; }

        public static void AddBody(Transform t, bool dog)
        {
            if (t == null) return;
            List<Transform> l = dog ? Dogs : Humans;
            if (!l.Contains(t)) l.Add(t);
        }

        public static void AddInterest(Transform t) { if (t != null) { Interests.Add(t); InterestVersion++; } }

        /// <summary>PREP27: the last right answer already plays a clip on her (a gig): no added arms or hop, the dog still joins in.</summary>
        public static bool OwnClip { get; private set; }

        public static void Happy(bool ownClip = false) { HappyCount++; OwnClip = ownClip; }

        /// <summary>Drops the destroyed ones (a place was left).</summary>
        public static void Prune()
        {
            for (int i = Humans.Count - 1; i >= 0; i--) if (Humans[i] == null) Humans.RemoveAt(i);
            for (int i = Dogs.Count - 1; i >= 0; i--) if (Dogs[i] == null) Dogs.RemoveAt(i);
            for (int i = Interests.Count - 1; i >= 0; i--) if (Interests[i] == null) { Interests.RemoveAt(i); InterestVersion++; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Humans.Clear(); Dogs.Clear(); Interests.Clear(); InterestVersion = 0; HappyCount = 0; OwnClip = false; }
    }
}
