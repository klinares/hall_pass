using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;
using WorldTour.Core.Meta;

[assembly: InternalsVisibleTo("WorldTour.World.Characters12.Tests")]

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.1 r4 (CHAR12d): what many characters share, so a crowd (the town's 40-odd people) costs about what one body costs. Replaces the town's
    /// reflection on Char12Body's private fields (TOWN12b's Town12People).
    /// <list type="bullet">
    /// <item><b>One set of build buffers for every body.</b> Builds run one at a time on the main thread, so all bodies build into <see cref="Builder"/>
    /// (about 6 MB, made once at full size); no body keeps buffers of its own. <see cref="ReleaseBuffers"/> lets them go (the next build makes them again).</item>
    /// <item><b>Builds wait their turn.</b> A body with <see cref="Char12Body.queued"/> builds only when the frame still has room: at most <see cref="PerFrame"/> queued
    /// builds a frame (and none in a frame where an unqueued body, the Star or Bellatrix, built). In WebGL the collector only runs between frames, so this
    /// keeps each frame's garbage to one build's (about 0.3 MB).</item>
    /// <item><b>Bodies with the same look share one mesh.</b> A body with <see cref="Char12Body.shareMesh"/> takes the mesh of any body with the same rest, look and
    /// guitar instead of building (counted per user; the last user destroys it). Skinning and blinking stay per renderer.</item>
    /// </list>
    /// The town calls nothing: the Crew12_* and Folk12_* prefabs are saved with queued and shareMesh on. It may read <see cref="Waiting"/> (0 = everyone is built),
    /// <see cref="Built"/>, <see cref="Reused"/>, <see cref="SharedMeshes"/> for its log, and call <see cref="ReleaseBuffers"/> once <see cref="Waiting"/> is 0.
    /// </summary>
    public static class Char12Queue
    {
        /// <summary>Queued builds allowed per frame (default 1).</summary>
        public static int PerFrame = 1;

        /// <summary>Queued bodies that have not built yet.</summary>
        public static int Waiting { get; internal set; }
        /// <summary>Builds since the game started (every body, queued or not).</summary>
        public static int Built { get; internal set; }
        /// <summary>Times a body took another body's mesh instead of building.</summary>
        public static int Reused { get; internal set; }
        /// <summary>Meshes currently shared (one per distinct rest + look in use by a shareMesh body).</summary>
        public static int SharedMeshes { get { return s_Meshes.Count; } }
        /// <summary>Bytes the shared build buffers hold now (0 after <see cref="ReleaseBuffers"/>).</summary>
        public static long BufferBytes { get { return s_B != null ? s_B.Bytes : 0L; } }

        static Build12 s_B;
        static int s_Frame = -1, s_Used;

        /// <summary>The build buffers every body builds into (made on first use).</summary>
        public static Build12 Builder { get { if (s_B == null) s_B = new Build12(); return s_B; } }

        /// <summary>Lets the shared build buffers go (for the collector); the next build makes new ones.</summary>
        public static void ReleaseBuffers() { s_B = null; }

        /// <summary>Whether a body may build now. Unqueued bodies always may (and use up the frame); queued ones while the frame has room.</summary>
        internal static bool Take(bool queued)
        {
            int f = Time.frameCount;
            if (f != s_Frame) { s_Frame = f; s_Used = 0; }
            if (!queued) { s_Used += PerFrame; return true; }
            if (s_Used >= PerFrame) return false;
            s_Used++;
            return true;
        }

        /// <summary>12.1 r5: edit-mode tests only (the frame count does not move there): the next Take starts a new frame.</summary>
        internal static void TestNextFrame() { s_Frame = int.MinValue; }

        // ---------------------------------------------------------------- shared meshes

        sealed class Entry { public Mesh Mesh; public int Users, Tris; }
        static readonly Dictionary<string, Entry> s_Meshes = new Dictionary<string, Entry>();
        static readonly StringBuilder s_Key = new StringBuilder(256);

        static void Pick(AvatarPick p)
        {
            if (p == null) { s_Key.Append("-|"); return; }
            s_Key.Append(p.Id).Append(',').Append(p.Color).Append(',').Append(p.Pattern).Append('|');
        }

        /// <summary>The sharing key of a look on a rest (people: the whole look; the dog: its dog slot).</summary>
        internal static string Key(Rest12 rest, bool dog, AvatarLook l, bool guitar)
        {
            s_Key.Length = 0;
            s_Key.Append(rest != null ? rest.GetInstanceID() : 0).Append(dog ? "D|" : "H|");
            if (dog) Pick(l.Dog);
            else
            {
                Pick(l.Top); Pick(l.Bottom); Pick(l.Shoes); Pick(l.Hair); Pick(l.Hat); Pick(l.Face); Pick(l.Glasses); Pick(l.Bag); Pick(l.Extra);
                if (guitar) Pick(l.Guitar);
                s_Key.Append(l.Skin).Append(',').Append(l.HairColor).Append(guitar ? ",g" : "");
            }
            return s_Key.ToString();
        }

        internal static bool TryUse(string key, out Mesh mesh, out int tris)
        {
            Entry e;
            if (key != null && s_Meshes.TryGetValue(key, out e) && e.Mesh != null) { e.Users++; mesh = e.Mesh; tris = e.Tris; Reused++; return true; }
            mesh = null; tris = 0;
            return false;
        }

        internal static void Put(string key, Mesh mesh, int tris)
        {
            if (key == null || mesh == null) return;
            Entry e;
            if (s_Meshes.TryGetValue(key, out e)) { e.Users++; return; }
            s_Meshes.Add(key, new Entry { Mesh = mesh, Users = 1, Tris = tris });
        }

        /// <summary>A body stops using a shared mesh; the last user destroys it.</summary>
        internal static void Release(string key)
        {
            Entry e;
            if (key == null || !s_Meshes.TryGetValue(key, out e)) return;
            if (--e.Users > 0) return;
            s_Meshes.Remove(key);
            if (e.Mesh != null) { if (Application.isPlaying) Object.Destroy(e.Mesh); else Object.DestroyImmediate(e.Mesh); }
        }
    }
}
