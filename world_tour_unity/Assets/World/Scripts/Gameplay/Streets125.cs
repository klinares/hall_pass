using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Data;

namespace WorldTour.World.Gameplay
{
    /// <summary>One place in a scene: ground position (metres) and a yaw in degrees (0 = +Z).</summary>
    [Serializable]
    public sealed class Street125Pose
    {
        public float x, z, yaw;
        public Vector3 Position { get { return new Vector3(x, 0f, z); } }
        public bool IsSet { get { return x != 0f || z != 0f; } }
    }

    /// <summary>A small thing to do in a street: a notice board ("poster", reads a line) or a photo spot ("photo": snap, then a line). x, z = where it stands (the pin and E are within 2.4 m of it).</summary>
    [Serializable]
    public sealed class Street125Spot
    {
        public string kind, title, line;
        public float x, z;
        /// <summary>FIX3: true = the line is out of season at Christmas, so the spot is not offered then.</summary>
        public bool notAtChristmas;
        public Vector3 Position { get { return new Vector3(x, 0f, z); } }
    }

    /// <summary>One street's entry in streets125.json. See unity_team notes (scratchbuild/streeta/FORMAT.md) for what each field means.</summary>
    [Serializable]
    public sealed class Street125Entry
    {
        public string venue, scene, label;
        public Street125Pose gate = new Street125Pose(), back = new Street125Pose(), arrive = new Street125Pose(), leave = new Street125Pose();
        public Street125Spot[] spots = new Street125Spot[0];
        /// <summary>Optional: who Crew_1 and Crew_2 are in this street ("the baker"): shown on their pin and talk card instead of the venue crew's role.</summary>
        public string[] crew = new string[0];
    }

    [Serializable]
    sealed class Street125File { public int version; public Street125Entry[] streets; }

    /// <summary>
    /// Phase 12.5 (STREETA): the extra street at each venue (Street125_&lt;venue&gt;.unity, one small scene each, entered through a signposted gate at the venue's edge and left by a gate back
    /// to the same venue spot). This file is the plain rules and the data: <c>StreamingAssets/streets125.json</c> parsed into <see cref="Street125Entry"/> objects (a bad entry is skipped and
    /// listed in <see cref="Problems"/>, never a crash), the scene and interior names, and <see cref="SceneOf"/>. The run-time part is <see cref="Streets125Host"/>.
    /// A street exists only when its scene is in the build (the build switch, BuildWeb.Streets125Default / -streets125) AND its entry is valid: with the switch off no scene is in the build,
    /// so no gate is ever made.
    /// </summary>
    public sealed class Streets125
    {
        public const string ScenePrefix = "Street125_", InteriorPrefix = "street125_", DataFile = "streets125.json";
        public const float MaxLabel = 24f, MinGateToBack = 2.2f, MinArriveToLeave = 2.5f;

        /// <summary>FIX3: hide out-of-season notices (the season switch: Season12). Off: false.</summary>
        public static bool SeasonNotices = true;
        public static bool Offered(Street125Spot s, bool christmas) { return !(SeasonNotices && christmas && s.notAtChristmas); }

        public readonly List<Street125Entry> Streets = new List<Street125Entry>();
        public readonly List<string> Problems = new List<string>();

        public static string SceneNameOf(string venue) { return ScenePrefix + venue; }
        public static string InteriorOf(string venue) { return InteriorPrefix + venue; }
        public static bool IsInterior(string interior) { return !string.IsNullOrEmpty(interior) && interior.StartsWith(InteriorPrefix, StringComparison.Ordinal); }
        public static string VenueOfInterior(string interior) { return IsInterior(interior) ? interior.Substring(InteriorPrefix.Length) : ""; }

        /// <summary>The street crew's own name for crew number <paramref name="index"/> (0 = Crew_1) in the street scene <paramref name="interior"/> (street125_&lt;venue&gt;); null when there is none, so the caller keeps the usual role.</summary>
        public static string CrewName(string interior, int index)
        {
            if (!IsInterior(interior) || Streets125Host.Data == null || index < 0) return null;
            Street125Entry e = Streets125Host.Data.Find(VenueOfInterior(interior));
            if (e == null || e.crew == null || index >= e.crew.Length || string.IsNullOrEmpty(e.crew[index]) || e.crew[index].Length > 24) return null;
            return e.crew[index];
        }

        public Street125Entry Find(string venue)
        {
            foreach (Street125Entry e in Streets) if (e.venue == venue) return e;
            return null;
        }

        /// <summary>Reads the file text. Null or broken text gives an empty set and a problem line.</summary>
        public static Streets125 Parse(string json)
        {
            var d = new Streets125();
            if (string.IsNullOrEmpty(json)) { d.Problems.Add(DataFile + " is empty or missing"); return d; }
            Street125File f;
            try { f = JsonUtility.FromJson<Street125File>(json); }
            catch (Exception e) { d.Problems.Add(DataFile + " does not parse: " + e.Message); return d; }
            if (f == null || f.streets == null) { d.Problems.Add(DataFile + " has no streets"); return d; }
            foreach (Street125Entry e in f.streets)
            {
                string why = Check(e);
                if (why.Length > 0 || d.Find(e.venue) != null) { d.Problems.Add((e != null && e.venue != null ? e.venue : "?") + ": " + (why.Length > 0 ? why : "listed twice")); continue; }
                d.Streets.Add(e);
            }
            return d;
        }

        /// <summary>Why an entry is not usable, or "" when it is.</summary>
        public static string Check(Street125Entry e)
        {
            if (e == null) return "empty entry";
            if (string.IsNullOrEmpty(e.venue) || !Venues.Exists(e.venue)) return "unknown venue";
            if (e.scene != SceneNameOf(e.venue)) return "scene must be " + SceneNameOf(e.venue);
            if (string.IsNullOrEmpty(e.label) || e.label.Length > MaxLabel) return "label missing or longer than 24 characters";
            if (e.gate == null || e.back == null || e.arrive == null || e.leave == null || !e.gate.IsSet || !e.back.IsSet || !e.arrive.IsSet || !e.leave.IsSet) return "gate, back, arrive and leave are all needed";
            if (Flat(e.gate.Position, e.back.Position) < MinGateToBack) return "back is too close to the gate";
            if (Flat(e.arrive.Position, e.leave.Position) < MinArriveToLeave) return "leave is too close to arrive";
            if (e.spots != null)
                foreach (Street125Spot sp in e.spots)
                    if (sp == null || (sp.kind != "poster" && sp.kind != "photo") || string.IsNullOrEmpty(sp.title) || string.IsNullOrEmpty(sp.line) || sp.title.Length > 28 || sp.line.Length > 100) return "a spot needs kind poster or photo, a title up to 28 and a line up to 100 characters";
            return "";
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        /// <summary>The street's scene name when it is in the build and valid in <paramref name="data"/>; null otherwise (and always null in the editor and the edit-mode tests).</summary>
        public static string SceneOf(Streets125 data, string venue)
        {
            if (data == null || string.IsNullOrEmpty(venue) || Application.isEditor) return null;
            Street125Entry e = data.Find(venue);
            return e != null && PlaceBundles.Can(e.scene) ? e.scene : null;
        }

        /// <summary>True when the build holds at least one street scene (the host does nothing at all otherwise).</summary>
        public static bool AnyInBuild()
        {
            foreach (Venue v in Venues.All) if (PlaceBundles.Can(SceneNameOf(v.Id))) return true;
            return false;
        }
    }
}
