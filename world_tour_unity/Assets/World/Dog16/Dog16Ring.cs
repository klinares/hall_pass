using System;
using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Dog16
{
    public enum RingKind { DownBack, Triangle, AgilityCalm, AgilityTimed }

    /// <summary>DOG16B: one walk in the ring area: the stations on the ground in order (x, z in the club scene), whether each one asks a question, and for the timed run its time limit.
    /// Ring ids are the ribbon ids kept in the save.</summary>
    public sealed class RingCourse
    {
        public RingKind Kind; public string Id = "", Name = "", Ribbon = "";
        public Vector2[] Stations = new Vector2[0];
        public bool Questions; public float Limit;   // Limit 0 = calm
        public bool Agility { get { return Kind == RingKind.AgilityCalm || Kind == RingKind.AgilityTimed; } }
    }

    /// <summary>DOG16B: the ring walk's rules, apart from the scene so that edit-mode tests can check them: the courses (down and back, triangle, a four-obstacle agility run calm or timed), the stations, reaching a station, the timer and the ribbon each one earns.</summary>
    public static class Dog16Ring
    {
        /// <summary>How close to a station's pin she must stand (metres, flat).</summary>
        public const float Reach = 1.2f;
        /// <summary>The gentle timer of the timed agility run, seconds. Nobody fails: out of time just offers the calm run.</summary>
        public const float AgilityLimit = 45f;
        public static readonly string[] RibbonIds = { "db", "tri", "agc", "agt" };
        /// <summary>The ring area of the club scene: x -9.2..9.2, z -1..11.3; every station lies inside it with room to spare.</summary>
        public static readonly Rect Area = new Rect(-9f, -0.8f, 18f, 11f);

        public static RingCourse Make(RingKind k)
        {
            switch (k)
            {
                case RingKind.DownBack:
                    return new RingCourse { Kind = k, Id = "db", Name = "[down and back]", Ribbon = "db", Questions = true, Stations = new[] { new Vector2(-4.2f, 8.4f), new Vector2(-4.2f, 3.6f) } };
                case RingKind.Triangle:
                    return new RingCourse { Kind = k, Id = "tri", Name = "[triangle]", Ribbon = "tri", Questions = true, Stations = new[] { new Vector2(-6.4f, 8.0f), new Vector2(-2.0f, 8.0f), new Vector2(-4.2f, 3.6f) } };
                case RingKind.AgilityCalm:   // tunnel, jump, A-frame, weave poles: a pin beside each obstacle
                    return new RingCourse { Kind = k, Id = "agc", Name = "[agility, calm]", Ribbon = "agc", Questions = false, Stations = new[] { new Vector2(5.0f, 1.7f), new Vector2(7.0f, 5.0f), new Vector2(7.6f, 8.8f), new Vector2(1.0f, 6.9f) } };
                default:
                    return new RingCourse { Kind = k, Id = "agt", Name = "[agility, timed]", Ribbon = "agt", Questions = false, Limit = AgilityLimit, Stations = new[] { new Vector2(5.0f, 1.7f), new Vector2(7.0f, 5.0f), new Vector2(7.6f, 8.8f), new Vector2(1.0f, 6.9f) } };
            }
        }

        public static RingKind? KindOf(string id)
        {
            foreach (RingKind k in Enum.GetValues(typeof(RingKind))) if (Make(k).Id == id) return k;
            return null;
        }

        public static string[] Words() { return new[] { "[down and back]", "[triangle]", "[agility, calm]", "[agility, timed]" }; }
    }

    /// <summary>DOG16B: one walk in progress. Pure: the room feeds it her flat position and the time.</summary>
    public sealed class RingRun
    {
        public readonly RingCourse Course;
        public int Next;            // index of the station she goes to now
        public float Elapsed;       // seconds since the walk began
        public bool TimedOut;
        public readonly List<int> Results = new List<int>();   // per station: 0 first try, 1 with a hint, 2 missed (question courses)
        public RingRun(RingCourse c) { Course = c; }

        public bool Done { get { return Next >= Course.Stations.Length; } }
        public Vector2 Target { get { return Course.Stations[Math.Min(Next, Course.Stations.Length - 1)]; } }

        /// <summary>Whether she stands at the current station's pin.</summary>
        public bool AtStation(Vector2 flat) { return !Done && !TimedOut && Vector2.Distance(flat, Target) <= Dog16Ring.Reach; }

        /// <summary>The station is done (its question answered, or none): on to the next. True when that was the last.</summary>
        public bool Advance(int result = -1) { if (Done) return true; if (result >= 0) Results.Add(result); Next++; return Done; }

        /// <summary>Time passes; a timed run that runs out stops (never a failure: the ribbon is just not given).</summary>
        public void Tick(float dt) { if (Done || TimedOut) return; Elapsed += dt; if (Course.Limit > 0f && Elapsed > Course.Limit) TimedOut = true; }

        public float Left { get { return Course.Limit > 0f ? Math.Max(0f, Course.Limit - Elapsed) : 0f; } }

        /// <summary>The ribbon id this walk earns, "" when it earns none (an unfinished or timed-out walk).</summary>
        public string RibbonEarned { get { return Done && !TimedOut ? Course.Ribbon : ""; } }
    }
}
