using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Characters12;

namespace WorldTour.World.XmasPeople
{
    /// <summary>
    /// 12X.1 polish (XMASPEOPLE): winter clothes for every townsperson of the hub while the season is on. Lives only in Xmas12People.prefab (under Xmas12Root in the additive
    /// Hub12_Xmas scene), so with the season off nothing of this is loaded and the town is as it was.
    /// <para>How: the hub's people are CHAR12 bodies (<see cref="Char12Body"/>, one skinned mesh built from a look). Every active human body that is not the player's is given the
    /// winter version of its own look (<see cref="Xmas12Wardrobe"/>: coat, long trousers, boots, a beanie or earmuffs) by <see cref="Char12Body.Apply"/>. Bodies that have not built yet
    /// build straight into the winter look; bodies of one prefab still share one mesh. Once a body has built its winter mesh a scarf (and the earmuffs) from <see cref="Xmas12Wear"/>
    /// are hung on its rig. People who wake or arrive later (the scan runs for a while) are dressed the same way. The town code is not touched.</para>
    /// </summary>
    public sealed class Xmas12Winter : MonoBehaviour
    {
        public static Xmas12Winter Current { get; private set; }

        [Tooltip("Seconds between scans for people who have not been dressed yet.")]
        public float scanEvery = 0.4f;
        [Tooltip("How long the scan runs after the season's overlay loads.")]
        public float scanFor = 120f;

        sealed class Item { public Char12Body Body; public WinterSpec Spec; public int Applies0; public bool Worn; }
        readonly List<Item> _items = new List<Item>(64);
        readonly HashSet<int> _seen = new HashSet<int>();
        bool _released, _logged;

        public int Dressed { get { return _items.Count; } }
        public int Worn { get { int n = 0; foreach (var i in _items) if (i.Worn) n++; return n; } }
        public int Muffs { get { int n = 0; foreach (var i in _items) if (i.Spec.Muffs) n++; return n; } }

        void Awake() { Current = this; }

        void Start() { StartCoroutine(Run()); }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            Xmas12Wear.Release();
        }

        IEnumerator Run()
        {
            float end = Time.time + scanFor;
            Scan();
            while (Time.time < end)
            {
                yield return new WaitForSeconds(scanEvery);
                Scan();
                Finish();
                if (!_logged && Pending() == 0 && Char12Queue.Waiting == 0 && _items.Count > 0) { _logged = true; Log(); }
                if (Pending() == 0 && Char12Queue.Waiting == 0 && !_released && _items.Count > 0) { _released = true; Char12Queue.ReleaseBuffers(); }
            }
            Log();
        }

        int Pending() { int n = 0; foreach (var i in _items) if (!i.Worn && i.Body != null) n++; return n; }

        /// <summary>Whether this body is a townsperson who should be dressed (a human CHAR12 body that is not the player's).</summary>
        public static bool IsTownsperson(Char12Body b)
        {
            if (b == null || b.kind != Char12Body.Kind.Human || b.rest == null || b.rest.body < 0) return false;
            if (b.name.StartsWith("Star12")) return false;
            if (b.GetComponentInParent<PlayerController>() != null) return false;
            var d = b.GetComponent<Char12Dresser>();
            if (d != null && d.followPlayer) return false;
            return true;
        }

        /// <summary>One scan: dress every active townsperson not seen yet. Returns how many were dressed.</summary>
        public int Scan()
        {
            int n = 0;
            foreach (Char12Body b in FindObjectsByType<Char12Body>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!IsTownsperson(b) || _seen.Contains(b.GetInstanceID())) continue;
                Dress(b);
                n++;
            }
            return n;
        }

        /// <summary>Gives one body its winter look now (also for people the season layer spawns itself).</summary>
        public void Dress(Char12Body b)
        {
            if (b == null || !_seen.Add(b.GetInstanceID())) return;
            AvatarLook src = b.Applied != null ? b.Applied : (b.look != null ? b.look.ToAvatar() : AvatarLook.Default());
            WinterSpec spec = Xmas12Wardrobe.Winter(src, (Body12)b.rest.body, Xmas12Wardrobe.WhoOf(b.name));
            var item = new Item { Body = b, Spec = spec, Applies0 = b.Applies };
            _items.Add(item);
            b.Apply(spec.Look);
            _released = false;
            if (!Application.isPlaying) Finish();   // edit mode builds at once
        }

        /// <summary>Hangs scarves and earmuffs on the bodies that have built their winter look.</summary>
        public void Finish()
        {
            foreach (var i in _items)
            {
                if (i.Worn || i.Body == null) continue;
                if (!i.Body.IsBuilt || i.Body.Applies <= i.Applies0) continue;
                Xmas12Wear.Attach(i.Body, i.Spec);
                i.Worn = true;
            }
        }

        /// <summary>Townspeople in the loaded scenes still in summer clothes (bare arms or legs by their applied look).</summary>
        public static int SummerLeft()
        {
            int n = 0;
            foreach (Char12Body b in FindObjectsByType<Char12Body>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (IsTownsperson(b) && b.IsBuilt && Xmas12Wardrobe.IsSummer(b.Applied)) n++;
            return n;
        }

        void Log()
        {
            int people = 0;
            foreach (Char12Body b in FindObjectsByType<Char12Body>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (IsTownsperson(b)) people++;
            Debug.Log("WT_XMAS12_PEOPLE people=" + people + " dressed=" + Dressed + " worn=" + Worn + " muffs=" + Muffs + " summer=" + SummerLeft()
                + " wear_meshes=" + Xmas12Wear.MeshCount + " wear_verts=" + Xmas12Wear.Vertices + " waiting=" + Char12Queue.Waiting + " shared_meshes=" + Char12Queue.SharedMeshes
                + " carolers=" + Xmas12Caroler.Count + " skaters=" + Xmas12ParkFolk.Skaters + " sledders=" + Xmas12ParkFolk.Sledders);
        }
    }
}
