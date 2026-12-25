using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.Core.Progress;
using WorldTour.Game;
using WorldTour.Game.Audio;
using WorldTour.Game.Ui;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;
using WorldTour.World.Dogs125;
using WorldTour.World.Gameplay;
using WorldTour.World.Graphics;
using WorldTour.World.Stickers125;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15D box 1 (STEAM15H): Brasswick gets people and things to find. Built at run time, when the place is up, from the main build only (the scene bundle is at its size limit and gains nothing):
    /// <list type="bullet">
    /// <item><b>Townspeople</b> (14, 9 on Lite): copies of the town's own Folk12_* and Crew12_* prefabs (carried by the <see cref="Steam15Set"/>), re-dressed in period clothes from the town's own wardrobe pieces
    /// (vests, long coats, caps, top hats, goggles, skirts, boots, overalls as the apron) in brass, brown and cream. They walk loops and streets (Town12Walker), sit on the benches (Town12Pose), stand and chat
    /// (Town12Chatter). A porter pushes a luggage cart (own cubes). Every path is checked against the place's walk mask; a person whose spot is not open is left out and the log says so.</item>
    /// <item><b>Dogs</b> (3, 2 on Lite): the town's dog code (Dogs125Dog, Dogs125Mesh, the same looks): two on a lead beside walkers, one sitting by a bench. E pets one: the happy dance, a few hearts, a pop. No card, no words.</item>
    /// <item><b>Lit windows</b>: a share of the houses' glass takes the warm window material the skyline already uses.</item>
    /// <item>(Behind <see cref="Steam15Text"/>, default off) <b>every townsperson's line</b> on E, the <b>Brasswick Outfitters</b> stall and the <b>noticeboard</b>, in the approved words (<see cref="Steam15Text.Table"/>).</item>
    /// </list>
    /// Log lines: S15_TOWN people= dogs= skipped= text=, S15_PERSON, S15_DOG, S15_TALK, S15_PET, S15_STALL, S15_BOARD, S15_BUY. Test hook (wt_test, through Steam15Host.Go): see <see cref="Command"/>.
    /// </summary>
    public sealed class Steam15Town : MonoBehaviour
    {
        public static Steam15Town Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Instance = null; }

        /// <summary>Called by the host once the place is up: makes the town in the place's scene.</summary>
        public static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("Steam15Town");
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetActiveScene());
            Instance = go.AddComponent<Steam15Town>();
        }

        // ------------------------------------------------------------------ the cast

        enum How { Walk, Pace, Sit, Stand }
        /// <summary>The pose a still figure is baked in (Lite, and the people who are not among the nearest few on Standard): standing, mid-step, or mid-gesture.</summary>
        enum Style { Stand, Step, Talk }

        sealed class Spec
        {
            public string Id, Prefab, Top, Bottom, Shoes, Hat, Glasses, Bag = "bag:none", Dog;
            public int Tc, Bc, Sc, Hc, Gc;
            public How How;
            public Vector2[] Pts;
            public float Speed = 1f, Pause, Start, Yaw, Along;
            public int Bench = -1;
            public bool Cart, Lite = true;
            public string Line;   // the id of its line in Steam15Text.Table
            // Lite (a still figure): where along the path it stands (0..1), whether it faces the way back, its pose, and a time offset into the clip (seconds) so no two are alike
            public float LiteF = 0.5f, Off; public bool Back; public Style Pose = Style.Stand;
        }

        // palette indices (AvatarCatalogue.PaletteNames): 2 navy 5 wine 8 honey 10 green 12 teal 18 chestnut 19 brown 20 white 21 cream 22 grey 23 black 24 espresso
        static Vector2[] V(params float[] xz) { var l = new Vector2[xz.Length / 2]; for (int i = 0; i < l.Length; i++) l[i] = new Vector2(xz[i * 2], xz[i * 2 + 1]); return l; }
        static Vector2[] Ring(float cx, float cz, float rx, float rz, int n, bool reverse)
        {
            var l = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = (reverse ? -i : i) * Mathf.PI * 2f / n; l[i] = new Vector2(cx + rx * Mathf.Cos(a), cz + rz * Mathf.Sin(a)); }
            return l;
        }

        static List<Spec> Cast()
        {
            var c = new List<Spec>();
            // the station: the porter with the luggage cart on the forecourt, the conductor on the right platform, a passenger on the left one, the ticket clerk at the hall door
            c.Add(new Spec { Id = "porter", Line = "T01", Prefab = "Folk12_Grandpa", Top = "top:vest", Tc = 19, Bottom = "bottom:cargo", Bc = 22, Shoes = "shoes:boots", Sc = 23, Hat = "hat:cap", Hc = 22, Glasses = "glasses:none", How = How.Pace, Pts = V(19.5f, 20.5f, 25f, 20.5f), Speed = 0.7f, Pause = 3f, Cart = true });
            c.Add(new Spec { Id = "conductor", Line = "T02", Prefab = "Crew12_Mint", Top = "top:stagecoat", Tc = 2, Bottom = "bottom:stagepants", Bc = 23, Shoes = "shoes:boots", Sc = 23, Hat = "hat:cap", Hc = 2, Glasses = "glasses:none", How = How.Pace, Pts = V(28.7f, 33f, 28.7f, 54f), Speed = 0.6f, Pause = 7f });
            c.Add(new Spec { Id = "clerk", Line = "T03", Prefab = "Folk12_Mom", Top = "top:vest", Tc = 5, Bottom = "bottom:pleated", Bc = 19, Shoes = "shoes:flats", Sc = 19, Hat = "hat:none", Hc = 0, Glasses = "glasses:round", Gc = 8, How = How.Stand, Pts = V(16.4f, 20.5f), Yaw = 90f });
            // the square: two strollers round the middle, one each way
            c.Add(new Spec { Id = "stroller1", Line = "T04", Prefab = "Folk12_Dad", Top = "top:stagecoat", Tc = 18, Bottom = "bottom:stagepants", Bc = 22, Shoes = "shoes:boots", Sc = 23, Hat = "hat:tophat", Hc = 23, Glasses = "glasses:none", How = How.Walk, Pts = Ring(25.5f, 2f, 9f, 8f, 24, false), Speed = 0.85f, Pause = 0f });
            c.Add(new Spec { Id = "stroller2", Line = "T05", Prefab = "Folk12_Grandma", Top = "top:cardigan", Tc = 5, Bottom = "bottom:pleated", Bc = 24, Shoes = "shoes:boots", Sc = 19, Hat = "hat:sunhat", Hc = 21, Glasses = "glasses:none", How = How.Walk, Pts = Ring(27f, 2.5f, 7f, 7f, 24, true), Speed = 0.7f });
            // the east street and the south street: dog walkers and others, to the end and back
            c.Add(new Spec { Id = "dogwalker_east", Line = "T06", Prefab = "Folk12_Boy", Top = "top:vest", Tc = 8, Bottom = "bottom:cargo", Bc = 19, Shoes = "shoes:hightops", Sc = 19, Hat = "hat:cap", Hc = 19, Glasses = "glasses:goggles", Gc = 8, How = How.Pace, Pts = V(38.5f, 9f, 75f, 9f), Speed = 0.95f, Pause = 2f, Dog = "golden" });
            c.Add(new Spec { Id = "walker_east", Lite = false, Line = "T07", Prefab = "Crew12_Orange", Top = "top:raincoat", Tc = 18, Bottom = "bottom:stagepants", Bc = 22, Shoes = "shoes:boots", Sc = 23, Hat = "hat:tophat", Hc = 19, Glasses = "glasses:round", Gc = 8, How = How.Pace, Pts = V(74f, 10.8f, 40f, 10.8f), Speed = 0.8f, Pause = 1.5f });
            c.Add(new Spec { Id = "dogwalker_south", Line = "T08", Prefab = "Folk12_Mom", Top = "top:vest", Tc = 12, Bottom = "bottom:skirt", Bc = 19, Shoes = "shoes:boots", Sc = 24, Hat = "hat:beret", Hc = 5, Glasses = "glasses:none", How = How.Pace, Pts = V(24.6f, -10f, 24.6f, -42f), Speed = 0.9f, Pause = 2f, Dog = "corgi" });
            c.Add(new Spec { Id = "apprentice", Lite = false, Line = "T09", Prefab = "Folk12_Kid", Top = "top:overalls", Tc = 8, Bottom = "bottom:jeans", Bc = 19, Shoes = "shoes:boots", Sc = 24, Hat = "hat:cap", Hc = 24, Glasses = "glasses:goggles", Gc = 8, How = How.Pace, Pts = V(23.2f, -40f, 23.2f, -12f), Speed = 1.1f, Pause = 1f });
            // the factory yard, the dock
            c.Add(new Spec { Id = "mechanic", Line = "T10", Prefab = "Crew12_Yellow", Top = "top:overalls", Tc = 22, Bottom = "bottom:cargo", Bc = 23, Shoes = "shoes:boots", Sc = 23, Hat = "hat:cap", Hc = 23, Glasses = "glasses:goggles", Gc = 8, How = How.Pace, Pts = V(-1.5f, 16f, 7.5f, 16f), Speed = 0.8f, Pause = 4f });
            c.Add(new Spec { Id = "airship_fan", Line = "T11", Prefab = "Folk12_Dad", Top = "top:bomber", Tc = 19, Bottom = "bottom:cargo", Bc = 18, Shoes = "shoes:boots", Sc = 19, Hat = "hat:beanie", Hc = 19, Glasses = "glasses:goggles", Gc = 8, How = How.Stand, Pts = V(54.6f, 50f), Yaw = 90f });
            // sitters on the benches (the benches are found in the scene)
            c.Add(new Spec { Id = "sitter1", Line = "T12", Prefab = "Folk12_Grandpa", Top = "top:vest", Tc = 21, Bottom = "bottom:stagepants", Bc = 22, Shoes = "shoes:boots", Sc = 24, Hat = "hat:tophat", Hc = 18, Glasses = "glasses:none", How = How.Sit, Bench = 0, Along = -0.4f, Dog = "puppy_a" });
            c.Add(new Spec { Id = "sitter2", Lite = false, Line = "T13", Prefab = "Folk12_Grandma", Top = "top:cardigan", Tc = 12, Bottom = "bottom:pleated", Bc = 19, Shoes = "shoes:flats", Sc = 24, Hat = "hat:sunhat", Hc = 8, Glasses = "glasses:none", How = How.Sit, Bench = 1, Along = 0f });
            // the still figures (Lite): each stands where the walker would be a little way along its path, in its own pose; the walkers at a mid-step, the others standing
            foreach (Spec s in c)
            {
                switch (s.Id)
                {
                    case "porter": s.LiteF = 0.15f; s.Pose = Style.Step; s.Off = 0.35f; break;
                    case "conductor": s.LiteF = 0.3f; s.Pose = Style.Stand; s.Off = 0.8f; s.Back = true; break;
                    case "clerk": s.Pose = Style.Talk; s.Off = 0.5f; break;
                    case "stroller1": s.LiteF = 0.55f; s.Pose = Style.Step; s.Off = 0.1f; break;
                    case "stroller2": s.LiteF = 0.2f; s.Pose = Style.Step; s.Off = 0.62f; break;
                    case "dogwalker_east": s.LiteF = 0.45f; s.Pose = Style.Step; s.Off = 0.45f; break;
                    case "dogwalker_south": s.LiteF = 0.3f; s.Pose = Style.Step; s.Off = 0.9f; s.Back = true; break;
                    case "mechanic": s.LiteF = 0.5f; s.Pose = Style.Stand; s.Off = 0.25f; break;
                    case "airship_fan": s.Pose = Style.Stand; s.Off = 0.7f; break;
                    case "outfitter": s.Pose = Style.Talk; s.Off = 0.3f; break;
                }
            }
            { string u = Application.absoluteURL ?? ""; if (LiteLevel.On && u.IndexOf("wt_test", System.StringComparison.OrdinalIgnoreCase) >= 0 && u.IndexOf("steam15drop=on", System.StringComparison.OrdinalIgnoreCase) >= 0) foreach (Spec s in c) if (s.Id == "dogwalker_east" || s.Id == "airship_fan") s.Lite = false; }   // TOWN3, tests only: the Lite cast without these two (a timing arm; the shipped cast keeps them unless this is made the default)
            return c;
        }

        /// <summary>The stall keeper stands behind the counter (made only with the text switch on, with the stall).</summary>
        static Spec Keeper()
        {
            return new Spec { Id = "outfitter", Line = "T14", Prefab = "Folk12_Dad", Top = "top:vest", Tc = 8, Bottom = "bottom:cargo", Bc = 19, Shoes = "shoes:boots", Sc = 24, Hat = "hat:none", Hc = 0, Glasses = "glasses:round", Gc = 8, How = How.Stand, Pts = V(30f, 17.9f), Yaw = 180f, Pose = Style.Talk, Off = 0.3f };
        }

        // ------------------------------------------------------------------ state

        /// <summary>How near she must be to talk to a person on a bench.</summary>
        public const float SitReach = 2.8f;

        sealed class Item
        {
            public string Key, Verb; public Transform T; public float Reach = 2.2f; public Action Act; public Func<bool> Live;
        }

        Steam15Place _place;
        Steam15Set _set;
        WorldGame _game;
        WorldUi _ui;
        Transform _root;
        readonly List<Item> _items = new List<Item>();
        readonly Dictionary<string, Transform> _people = new Dictionary<string, Transform>();
        readonly List<Folk> _folk = new List<Folk>();   // people first, then dogs
        float _nextCull;
        bool _cullOff;   // test hook: x:cull:off keeps everybody awake
        Mesh _blobMesh; GameObject _blobGo;   // Lite: one mesh with a contact shadow under each still figure (one draw call)
        struct Hop { public Transform T; public Vector3 Base; public float Until; }
        readonly List<Hop> _hops = new List<Hop>();   // a still dog's happy hop when she pets it
        readonly List<Dogs125Dog> _dogs = new List<Dogs125Dog>();
        readonly Dictionary<string, Dog125Model> _models = new Dictionary<string, Dog125Model>();
        readonly List<Transform> _benches = new List<Transform>();
        /// <summary>A bench as it really stands (15D, STEAM15N): where its seat is and which way it faces, found from the bench's own geometry, not from a fixed local axis.</summary>
        sealed class Seat
        {
            public Vector3 Centre;       // the middle of the seat on the floor (the bench's pivot)
            public Vector3 Front;        // flat, unit: the way a person on it looks (away from the backrest)
            public Vector3 Along;        // flat, unit: the bench's long way, left to right as seen from the front
            public float Length, Depth;  // metres
            public string How = "";      // how the front was found: open ground in front, or the mass of the model
        }
        readonly Dictionary<Transform, Seat> _seats = new Dictionary<Transform, Seat>();
        readonly Dictionary<string, Seat> _sitting = new Dictionary<string, Seat>();   // person id -> the seat they took
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        string _pinKey = "";
        int _skipped, _litCount;
        bool _done;
        readonly List<Heart> _hearts = new List<Heart>();
        struct Heart { public Transform T; public float Start; public Vector3 From; }

        public int PeopleCount { get { return _people.Count; } }
        public int DogCount { get { return _dogs.Count; } }

        IEnumerator Start()
        {
            // wait until the game and the place are up
            float w = 0f;
            while (w < 40f)
            {
                _game = WorldGame.Instance; _place = FindFirstObjectByType<Steam15Place>();
                if (_game != null && _game.Player != null && _place != null && _place.mask != null && _place.mask.Length > 0 && FindFirstObjectByType<WorldUi>() != null) break;
                w += Time.unscaledDeltaTime; yield return null;
            }
            if (_game == null || _place == null) { Debug.Log("S15_TOWN none (no game or place)"); yield break; }
            _ui = FindFirstObjectByType<WorldUi>();
            foreach (Steam15Set s in Resources.FindObjectsOfTypeAll<Steam15Set>()) { _set = s; break; }
            _root = new GameObject("Steam15TownRoot").transform;
            SceneManager.MoveGameObjectToScene(_root.gameObject, gameObject.scene);
            FindBenches();

            if (_set != null && _set.people != null && _set.people.Length > 0)
            {
                bool lite = LiteLevel.On;
                var cast = Cast();
                if (Steam15Text.On) cast.Add(Keeper());   // made with the others, so Lite's bake sees him too
                int n = 0;
                foreach (Spec sp in cast)
                {
                    if (lite && !sp.Lite) continue;
                    if (MakePerson(sp)) n++;
                    yield return null;   // one a frame
                }
                int guard = 0;
                while (Char12Queue.Waiting > 0 && guard++ < 900) yield return null;
                Char12Queue.ReleaseBuffers();
            }
            else Debug.Log("S15_TOWN no people prefabs in the set");

            yield return MakeDogs();

            if (Steam15Text.On) { BuildStall(); BuildBoard(); }
            if (LiteLevel.On) yield return BakeLite();   // Lite: every person and the dog become still figures (a baked mesh each, no skinning, no Animator)
            if (LitWindows) LightWindows();   // 15D review: the lit windows came out stark white and flat in the shots, so they are left out (switch kept for a better material later)
            _done = true;
            Debug.Log("S15_TOWN people=" + _people.Count + " dogs=" + _dogs.Count + " skipped=" + _skipped + " still=" + StillCount() + " lit=" + _litCount + " text=" + (Steam15Text.On ? 1 : 0) + " lite=" + (LiteLevel.On ? 1 : 0));
        }

        void OnDestroy()
        {
            Steam15CardClear.Restore(); Steam15CardClear.RestoreNear();   // ARTC (items 5, 25)
            if (Instance == this) Instance = null;
            if (_ui != null && _pinKey.Length > 0) _ui.SetPin(_pinKey, "", Vector2.zero, false);
            foreach (Dog125Model m in _models.Values) if (m.Mesh != null) Destroy(m.Mesh);   // the dogs' meshes belong to no scene
            _models.Clear();
            foreach (Folk f in _folk) foreach (Mesh m in f.StillM) if (m != null) Destroy(m);   // the baked figures' meshes belong to no scene either: none leaks from visit to visit
            _folk.Clear();
            if (_blobMesh != null) Destroy(_blobMesh);
            foreach (Mesh m in _joined) if (m != null) Destroy(m);
            _joined.Clear();
            foreach (Material m in _mats.Values) if (m != null) Destroy(m);
            _mats.Clear();
        }

        void FindBenches()
        {
            _benches.Clear();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t == null || !t.name.StartsWith("Bench_", StringComparison.Ordinal)) continue;
                if (t.parent != null && t.parent.name.StartsWith("Bench_", StringComparison.Ordinal)) continue;
                _benches.Add(t);
            }
            // the benches nearest the arrival first, so the square's sit first
            Vector3 a = new Vector3(22.5f, 0f, -3f);
            _benches.Sort((p, q) => Flat(p.position, a).CompareTo(Flat(q.position, a)));
            _seats.Clear();
            for (int i = 0; i < _benches.Count; i++) { Seat s = SeatOf(_benches[i]); if (s != null) { _seats[_benches[i]] = s; if (i < 4) Debug.Log("S15_BENCH " + i + " " + Fmt(s.Centre) + " front=" + Fmt(s.Front) + " length=" + s.Length.ToString("F2", CultureInfo.InvariantCulture) + " depth=" + s.Depth.ToString("F2", CultureInfo.InvariantCulture) + " by=" + s.How); } }
        }

        static string Fmt(Vector3 v) { return v.x.ToString("F2", CultureInfo.InvariantCulture) + "," + v.z.ToString("F2", CultureInfo.InvariantCulture); }

        /// <summary>
        /// Finds a bench's seat from what it is made of. 1) The bench's extent in its own frame (the meshes' bounds, which need no readable mesh): the longer flat side is its length, the shorter its depth; the seat is in the
        /// middle of both. 2) Which side of the depth axis is the front: the side whose ground is open to walk on (a bench has its back to a wall or a hedge and its front to the way), judged from the place's walk mask a
        /// step and two steps out along the length; when both or neither side is clearly open, the side the mass of the model leans away from (the backrest and arms sit on the back side, so the bounds' middle lies
        /// to the back of the pivot). Nothing here names a bench or a local axis.
        /// </summary>
        Seat SeatOf(Transform bench)
        {
            bool any = false; Vector3 lo = Vector3.zero, hi = Vector3.zero;
            foreach (MeshFilter mf in bench.GetComponentsInChildren<MeshFilter>(false))
            {
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds; Vector3 c = mb.center, e = mb.extents;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = c + new Vector3((k & 1) == 0 ? -e.x : e.x, (k & 2) == 0 ? -e.y : e.y, (k & 4) == 0 ? -e.z : e.z);
                    Vector3 q = bench.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (!any) { lo = hi = q; any = true; } else { lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); }
                }
            }
            if (!any) return null;
            Vector3 size = hi - lo, mid = (lo + hi) * 0.5f;
            bool lengthIsX = size.x >= size.z;
            Vector3 lenLocal = lengthIsX ? Vector3.right : Vector3.forward, depLocal = lengthIsX ? Vector3.forward : Vector3.right;
            Vector3 len = bench.TransformDirection(lenLocal); len.y = 0f; len.Normalize();
            Vector3 dep = bench.TransformDirection(depLocal); dep.y = 0f; dep.Normalize();
            float L = lengthIsX ? size.x : size.z, D = lengthIsX ? size.z : size.x;
            Vector3 centre = bench.position;
            // 2a: open ground on each side (the walk mask)
            int open = 0;
            for (int side = -1; side <= 1; side += 2)
                for (int j = -1; j <= 1; j++)
                    for (int dd = 0; dd < 2; dd++)
                    {
                        Vector3 p = centre + dep * (side * (D * 0.5f + 0.35f + dd * 0.6f)) + len * (j * L * 0.25f);
                        p.y = _place.GroundAt(p);
                        if (Standable(p, 0.2f)) open += side;
                    }
            Vector3 front; string how;
            if (Mathf.Abs(open) >= 3) { front = dep * Mathf.Sign(open); how = "open" + open; }
            else
            {   // 2b: the mass of the model lies to the back of the pivot (the backrest), so the front is the other way
                float lean = Vector3.Dot(bench.TransformPoint(mid) - bench.position, dep);
                if (Mathf.Abs(lean) > 0.02f) { front = -dep * Mathf.Sign(lean); how = "mass" + lean.ToString("F2", CultureInfo.InvariantCulture) + (open != 0 ? "/open" + open : ""); }
                else { front = open != 0 ? dep * Mathf.Sign(open) : dep; how = "weak/open" + open; }
            }
            // the long way runs left to right as seen from the front (front x up)
            Vector3 along = Vector3.Cross(Vector3.up, front); if (Vector3.Dot(along, len) < 0f) len = -len;
            return new Seat { Centre = centre, Front = front, Along = len, Length = L, Depth = D, How = how };
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0f; b.y = 0f; return Vector3.Distance(a, b); }

        // ------------------------------------------------------------------ people

        GameObject PrefabNamed(string n)
        {
            foreach (GameObject g in _set.people) if (g != null && g.name == n) return g;
            foreach (GameObject g in _set.people) if (g != null) return g;
            return null;
        }

        bool Standable(Vector3 p, float margin) { return _place.IsStandable(p, margin); }

        Vector3 Ground(float x, float z) { var p = new Vector3(x, 0f, z); p.y = _place.GroundAt(p); return p; }

        /// <summary>Lite: the spot a still figure stands at for a walker's path: a loop's point (Walk) or a point between the first two (Pace) at the spec's fraction; if that is not open, the nearest open one either side of it. Its way is along the path (or back).</summary>
        bool LitePoint(Spec sp, out Vector3 at, out float yaw)
        {
            at = Vector3.zero; yaw = sp.Yaw;
            Vector2[] P = sp.Pts; int n = P != null ? P.Length : 0;
            if (n < 2) return false;
            for (int k = 0; k < 14; k++)
            {
                float f = sp.LiteF + ((k + 1) / 2) * 0.05f * ((k & 1) == 1 ? 1f : -1f);
                Vector2 a, b, q;
                if (sp.How == How.Walk)
                {
                    float u = Mathf.Repeat(f, 1f) * n; int i = Mathf.FloorToInt(u) % n; float t = u - Mathf.Floor(u);
                    a = P[i]; b = P[(i + 1) % n]; q = Vector2.Lerp(a, b, t);
                }
                else { a = P[0]; b = P[1]; q = Vector2.Lerp(a, b, Mathf.Clamp01(f)); }
                Vector3 g = Ground(q.x, q.y);
                if (!Standable(g, 0.4f)) continue;
                Vector2 d = b - a; if (sp.Back) d = -d;
                if (d.sqrMagnitude > 1e-6f) yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                at = g; return true;
            }
            return false;
        }

        bool MakePerson(Spec sp)
        {
            GameObject pre = PrefabNamed(sp.Prefab);
            if (pre == null) { _skipped++; return false; }
            Vector3 at; float yaw = sp.Yaw; Vector3[] path = null;
            if (sp.How == How.Sit)
            {
                if (sp.Bench < 0 || sp.Bench >= _benches.Count) { _skipped++; Debug.Log("S15_PERSON skip " + sp.Id + " (no bench " + sp.Bench + ")"); return false; }
                Transform b = _benches[sp.Bench];
                Seat st; if (!_seats.TryGetValue(b, out st)) { _skipped++; Debug.Log("S15_PERSON skip " + sp.Id + " (bench has no shape)"); return false; }
                // on the seat (its middle, a little along), looking the way the bench faces; the feet on the floor the bench stands on
                at = st.Centre + st.Along * Mathf.Clamp(sp.Along, -st.Length * 0.35f, st.Length * 0.35f);
                yaw = Mathf.Atan2(st.Front.x, st.Front.z) * Mathf.Rad2Deg;
                _sitting[sp.Id] = st;
                Debug.Log("S15_SEAT " + sp.Id + " at " + Fmt(at) + " front=" + Fmt(st.Front) + " by=" + st.How);
            }
            else if (sp.How == How.Stand)
            {
                at = Ground(sp.Pts[0].x, sp.Pts[0].y);
                if (!Standable(at, 0.4f)) { _skipped++; Debug.Log("S15_PERSON skip " + sp.Id + " (spot not open)"); return false; }
            }
            else if (LiteLevel.On)
            {
                if (!LitePoint(sp, out at, out yaw)) { _skipped++; Debug.Log("S15_PERSON skip " + sp.Id + " (no open spot along its path)"); return false; }
            }
            else
            {
                var pts = new List<Vector3>();
                // a path point that is not open is dropped (the loop closes over it); a path with fewer than two points is dropped
                foreach (Vector2 q in sp.Pts)
                {
                    Vector3 g = Ground(q.x, q.y);
                    if (Standable(g, 0.4f)) pts.Add(g);
                }
                if (pts.Count < 2 || pts.Count < sp.Pts.Length * 0.8f) { _skipped++; Debug.Log("S15_PERSON skip " + sp.Id + " (path not open " + pts.Count + "/" + sp.Pts.Length + ")"); return false; }
                path = pts.ToArray(); at = path[0];
                Vector3 d = path[1] - path[0]; d.y = 0f; if (d.sqrMagnitude > 1e-4f) yaw = Quaternion.LookRotation(d.normalized).eulerAngles.y;
            }
            var holder = new GameObject("Person_" + sp.Id);
            holder.SetActive(false);   // dressed before it wakes: the body builds once, in its final look
            holder.transform.SetParent(_root, false);
            holder.transform.position = at; holder.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            GameObject body = Instantiate(pre, holder.transform);
            body.name = pre.name; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            foreach (Char12Body cb in body.GetComponentsInChildren<Char12Body>(true)) Dress(cb.look, sp);
            bool lite = LiteLevel.On;   // Lite: a still figure, so no walker and no chatter (the sitter keeps its pose code until it is baked)
            switch (sp.How)
            {
                case How.Walk:
                case How.Pace:
                {
                    if (lite) break;
                    var wk = holder.AddComponent<Town12Walker>();
                    wk.path = path; wk.loop = sp.How == How.Walk; wk.speed = sp.Speed; wk.pause = sp.Pause; wk.startAt = (_people.Count * 7.3f) % 12f;
                    break;
                }
                case How.Sit:
                {
                    var ps = holder.AddComponent<Town12Pose>(); ps.mode = Town12Pose.Mode.Sit; ps.seat = new Vector3(0f, 0.485f, -0.02f);
                    break;
                }
                case How.Stand: if (!lite) holder.AddComponent<Town12Chatter>(); break;
            }
            if (sp.Cart) MakeCart(holder.transform);
            holder.SetActive(true);
            _people[sp.Id] = holder.transform;
            _folk.Add(new Folk(sp.Id, holder.transform, body.transform) { Style = sp.Pose, Off = sp.Off });
            if (Steam15Text.On)
            {
                string key = "s15_p_" + sp.Id, id = sp.Id, line = sp.Line;
                bool keeper = sp.Id == "outfitter";
                // a sitter is behind the bench's own strip of blocked ground (she stops 1.6 to 1.8 m from the seat's middle), so its reach is longer
                float reach = keeper ? 3.0f : sp.How == How.Sit ? SitReach : 2.0f;
                _items.Add(new Item { Key = key, Verb = keeper ? "open stall" : "talk", T = holder.transform, Reach = reach, Act = keeper ? (Action)(() => OpenStall(line)) : () => Talk(id, line, holder.transform) });
            }
            Debug.Log("S15_PERSON " + sp.Id + " " + at.x.ToString("F1", CultureInfo.InvariantCulture) + " " + at.z.ToString("F1", CultureInfo.InvariantCulture) + " how=" + sp.How);
            return true;
        }

        static void Dress(Look12 l, Spec s)
        {
            l.top = s.Top; l.topColor = s.Tc; l.topPattern = 0;
            l.bottom = s.Bottom; l.bottomColor = s.Bc; l.bottomPattern = 0;
            l.shoes = s.Shoes; l.shoesColor = s.Sc;
            l.hat = s.Hat; l.hatColor = s.Hc;
            l.glasses = s.Glasses; l.glassesColor = s.Gc;
            l.bag = s.Bag; l.bagColor = 0;
        }

        // ------------------------------------------------------------------ own shapes

        Material Plain()
        {
            if (_set != null && _set.plain != null) return _set.plain;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r != null && r.sharedMaterial != null) return r.sharedMaterial;
            return null;
        }

        static Mesh _cylMesh;
        /// <summary>A 16-sided cylinder, radius 0.5 and height 2 like the built-in one (scaled by the caller); no collider needed.</summary>
        static Mesh CylinderMesh()
        {
            if (_cylMesh != null) return _cylMesh;
            const int N = 16; var v = new List<Vector3>(); var nrm = new List<Vector3>(); var tri = new List<int>();
            for (int i = 0; i < N; i++)
            {   // side: two verts per step, doubled at the seam
                float a = i * Mathf.PI * 2f / N, x = Mathf.Cos(a) * 0.5f, z = Mathf.Sin(a) * 0.5f; var n = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v.Add(new Vector3(x, -1f, z)); nrm.Add(n); v.Add(new Vector3(x, 1f, z)); nrm.Add(n);
            }
            for (int i = 0; i < N; i++) { int a = i * 2, b = ((i + 1) % N) * 2; tri.Add(a); tri.Add(a + 1); tri.Add(b); tri.Add(b); tri.Add(a + 1); tri.Add(b + 1); }
            for (int cap = 0; cap < 2; cap++)
            {
                float y = cap == 0 ? -1f : 1f; int c = v.Count; v.Add(new Vector3(0, y, 0)); nrm.Add(new Vector3(0, y, 0));
                for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2f / N; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f)); nrm.Add(new Vector3(0, y, 0)); }
                for (int i = 0; i < N; i++) { int p = c + 1 + i, q = c + 1 + (i + 1) % N; if (cap == 1) { tri.Add(c); tri.Add(q); tri.Add(p); } else { tri.Add(c); tri.Add(p); tri.Add(q); } }
            }
            _cylMesh = new Mesh { name = "Steam15_Cylinder" }; _cylMesh.SetVertices(v); _cylMesh.SetNormals(nrm); _cylMesh.SetTriangles(tri, 0); _cylMesh.RecalculateBounds();
            return _cylMesh;
        }

        static Mesh _cubeMesh;
        /// <summary>A unit cube with flat sides, readable (so boxes can be joined).</summary>
        static Mesh CubeMesh()
        {
            if (_cubeMesh != null) return _cubeMesh;
            var v = new List<Vector3>(); var nrm = new List<Vector3>(); var tri = new List<int>();
            foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, w = Vector3.Cross(n, u); int i = v.Count;
                v.Add((n - u - w) * 0.5f); v.Add((n + u - w) * 0.5f); v.Add((n + u + w) * 0.5f); v.Add((n - u + w) * 0.5f);
                for (int k = 0; k < 4; k++) nrm.Add(n);
                tri.Add(i); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i); tri.Add(i + 2); tri.Add(i + 3);
            }
            _cubeMesh = new Mesh { name = "Steam15_Cube" }; _cubeMesh.SetVertices(v); _cubeMesh.SetNormals(nrm); _cubeMesh.SetTriangles(tri, 0); _cubeMesh.RecalculateBounds();
            return _cubeMesh;
        }

        readonly List<KeyValuePair<GameObject, Color>> _boxes = new List<KeyValuePair<GameObject, Color>>();   // made since the last Join
        readonly List<Mesh> _joined = new List<Mesh>();

        GameObject Box(Transform parent, string name, Vector3 local, Vector3 size, Color c, PrimitiveType type = PrimitiveType.Cube)
        {
            // own meshes: the web build has no CapsuleCollider class (stripped), so CreatePrimitive(Cylinder) cannot be used, and nothing here needs a collider
            var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = type == PrimitiveType.Cylinder ? CylinderMesh() : CubeMesh(); go.AddComponent<MeshRenderer>();
            go.transform.SetParent(parent, false); go.transform.localPosition = local; go.transform.localScale = size;
            _boxes.Add(new KeyValuePair<GameObject, Color>(go, c));
            return go;
        }

        /// <summary>One plain material a colour (shared, so the pieces batch).</summary>
        Material Tinted(Color c)
        {
            string key = ColorUtility.ToHtmlStringRGB(c);
            Material m; if (_mats.TryGetValue(key, out m)) return m;
            Material plain = Plain(); if (plain == null) return null;
            m = new Material(plain) { name = "Steam15_" + key };
            m.SetColor("_BaseColor", c); m.SetColor("_Color", c);
            _mats[key] = m;
            return m;
        }

        /// <summary>The boxes made so far become one mesh a colour under <paramref name="root"/>: a stall, a board or a cart is a handful of draws, not one a box.</summary>
        void Join(Transform root)
        {
            var by = new Dictionary<Color, List<CombineInstance>>();
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (var kv in _boxes)
            {
                List<CombineInstance> l; if (!by.TryGetValue(kv.Value, out l)) by[kv.Value] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = kv.Key.GetComponent<MeshFilter>().sharedMesh, transform = toRoot * kv.Key.transform.localToWorldMatrix });
            }
            foreach (var kv in _boxes) DestroyImmediate(kv.Key);
            _boxes.Clear();
            foreach (var kv in by)
            {
                var mesh = new Mesh { name = "Steam15_Joined" }; mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds(); mesh.UploadMeshData(true); _joined.Add(mesh);
                var go = new GameObject("Part"); go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>(); Material m = Tinted(kv.Key); if (m != null) r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
        }

        static readonly Color Wood = new Color(0.50f, 0.32f, 0.18f), DarkWood = new Color(0.30f, 0.19f, 0.12f), Brass = new Color(0.82f, 0.62f, 0.20f), Iron = new Color(0.20f, 0.20f, 0.23f),
            Cream = new Color(0.93f, 0.88f, 0.74f), Wine = new Color(0.45f, 0.14f, 0.18f), Teal = new Color(0.14f, 0.36f, 0.36f);

        /// <summary>The luggage cart: a wooden bed on two brass-rimmed wheels with a handle, two cases and a hat box, in front of the porter (it moves with him).</summary>
        void MakeCart(Transform holder)
        {
            var cart = new GameObject("LuggageCart").transform; cart.SetParent(holder, false); cart.localPosition = new Vector3(0f, 0f, 1.0f);
            Box(cart, "Bed", new Vector3(0, 0.42f, 0), new Vector3(0.72f, 0.07f, 1.0f), Wood);
            Box(cart, "Rail", new Vector3(-0.34f, 0.52f, 0), new Vector3(0.04f, 0.14f, 1.0f), DarkWood);
            Box(cart, "Rail", new Vector3(0.34f, 0.52f, 0), new Vector3(0.04f, 0.14f, 1.0f), DarkWood);
            Box(cart, "Handle", new Vector3(0, 0.95f, -0.5f), new Vector3(0.74f, 0.05f, 0.05f), Iron);
            Box(cart, "HandlePost", new Vector3(-0.34f, 0.7f, -0.5f), new Vector3(0.04f, 0.5f, 0.04f), Iron);
            Box(cart, "HandlePost", new Vector3(0.34f, 0.7f, -0.5f), new Vector3(0.04f, 0.5f, 0.04f), Iron);
            foreach (float sx in new[] { -0.4f, 0.4f })
            {
                var wh = Box(cart, "Wheel", new Vector3(sx, 0.3f, 0.25f), new Vector3(0.6f, 0.04f, 0.6f), Brass, PrimitiveType.Cylinder);
                wh.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            Box(cart, "CaseA", new Vector3(-0.12f, 0.67f, -0.12f), new Vector3(0.46f, 0.36f, 0.3f), Wine);
            Box(cart, "CaseStrap", new Vector3(-0.12f, 0.67f, -0.12f), new Vector3(0.1f, 0.38f, 0.32f), Brass);
            Box(cart, "CaseB", new Vector3(0.1f, 0.62f, 0.3f), new Vector3(0.4f, 0.26f, 0.26f), Teal);
            Box(cart, "HatBox", new Vector3(-0.15f, 0.86f, -0.12f), new Vector3(0.3f, 0.2f, 0.3f), Cream, PrimitiveType.Cylinder);
            Join(cart);
        }

        // ------------------------------------------------------------------ dogs

        IEnumerator MakeDogs()
        {
            if (!Dogs125Switch.On) { Debug.Log("S15_DOG none (dog code is off in this build)"); yield break; }
            Material mat = Char12Live.Set != null ? Char12Live.Set.material : null;
            if (mat == null) { Debug.Log("S15_DOG none (no character material)"); yield break; }
            var build = new Build12(7000, 36000);
            var models = _models;
            int made = 0;
            foreach (Spec sp in Cast())
            {
                if (string.IsNullOrEmpty(sp.Dog)) continue;
                if (LiteLevel.On && (sp.How != How.Sit || made >= 1)) continue;   // Lite: one dog, the puppy on the bench (a still figure too)
                Transform owner; if (!_people.TryGetValue(sp.Id, out owner)) continue;
                DogLook l = Dogs125Looks.Get(sp.Dog);
                if (l == null) continue;
                Dog125Model m; if (!models.TryGetValue(l.Id, out m)) { m = Dogs125Mesh.Build(build, l); models[l.Id] = m; }
                var go = new GameObject("Dog_" + sp.Id); go.transform.SetParent(_root, false);
                var d = go.AddComponent<Dogs125Dog>();
                var e = new Dog125Entry { id = "b15_" + sp.Id, name = "dog", breed = l.Id, look = l.Id, place = sp.How == How.Sit ? "window" : "walk", line = "" };
                bool sits = sp.How == How.Sit;
                d.Setup(e, m, mat, sits ? Dogs125Dog.Role.Window : Dogs125Dog.Role.Lead);
                if (sits)
                {   // on the floor beside the bench: past the seat's end on the front side, so it is in plain view and not under the seat
                    Vector3 spot = owner.position; Quaternion face = owner.rotation;
                    Seat st; if (_sitting.TryGetValue(sp.Id, out st))
                    {
                        Vector3 best = Vector3.zero; bool found = false;
                        float away = Vector3.Dot(owner.position - st.Centre, st.Along) <= 0f ? 1f : -1f;   // the end the sitter is not at, so E by the sitter talks and E by the puppy pets
                        for (int k = 0; k < 4 && !found; k++)
                        {
                            float sgn = (k & 1) == 0 ? away : -away, reach = st.Length * 0.5f + 0.35f + (k >> 1) * 0.25f;
                            Vector3 c = st.Centre + st.Along * (sgn * reach) + st.Front * (st.Depth * 0.5f + 0.1f);
                            c.y = owner.position.y;
                            if (Standable(new Vector3(c.x, _place.GroundAt(c), c.z), 0.15f) || k == 3) { best = c; found = true; }
                        }
                        spot = best; face = Quaternion.LookRotation(st.Front, Vector3.up);
                    }
                    else spot = owner.position + owner.right * 0.9f + owner.forward * 0.6f;
                    spot.y = owner.position.y;
                    d.Home = spot; go.transform.position = spot; go.transform.rotation = face;
                }
                else
                {
                    d.Owner = owner; d.OwnerWalker = owner.GetComponent<Town12Walker>();
                    go.transform.position = owner.position + owner.right * 0.85f; go.transform.rotation = owner.rotation;
                }
                _dogs.Add(d); made++;
                Folk ownerFolk = FolkOf(sp.Id);
                var df = new Folk("dog_" + sp.Id, go.transform, null) { Dog = true, Owner = ownerFolk, Style = Style.Stand, Height = l.H };
                foreach (Transform c in go.transform) df.Rig.Add(c.gameObject);   // the dog's bones and body (Dogs125Rig.Populate made them)
                _folk.Add(df);
                int idx = _dogs.Count; string key = "s15_d_" + idx; var dd = d; var dgo = go;
                _items.Add(new Item { Key = key, Verb = "pet", T = go.transform, Reach = 2.0f, Act = () => Pet(df, dd, idx), Live = () => dgo != null });
                Debug.Log("S15_DOG " + idx + " look=" + l.Id + " with=" + sp.Id);
                yield return null;
            }
        }

        void Pet(Folk df, Dogs125Dog d, int idx)
        {
            if (df == null || df.T == null || _game == null) return;
            if (_game.Player != null) { _game.Player.StopWalking(); _game.Player.Face(df.T.position); }
            if (d != null && df.Mode == FMode.Live) d.Pet(3.2f);   // the animated dog does its happy dance
            else _hops.Add(new Hop { T = df.T, Base = df.T.position, Until = Time.time + 3.2f });   // a still dog (Lite, or one beyond the nearest few) hops in place instead
            Sfx.Play(SfxId.Pop);
            WorldTour.Game.Audio.Snd.PetDog();
            for (int i = 0; i < 4; i++) SpawnHeart(df.T.position + Vector3.up * (df.Height + 0.2f) + new Vector3((i - 1.5f) * 0.12f, 0, 0), i * 0.18f);
            Debug.Log("S15_PET " + idx + (d != null && df.Mode == FMode.Live ? "" : " still"));
        }

        void UpdateHops()
        {
            for (int i = _hops.Count - 1; i >= 0; i--)
            {
                Hop h = _hops[i];
                if (h.T == null) { _hops.RemoveAt(i); continue; }
                float left = h.Until - Time.time;
                if (left <= 0f) { h.T.position = h.Base; _hops.RemoveAt(i); continue; }
                float fade = Mathf.Clamp01(left / 0.5f);
                h.T.position = h.Base + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.07f * fade);
            }
        }

        void SpawnHeart(Vector3 from, float delay)
        {
            Sprite sp = Stickers125Switch.Art("stk125_club_nheart"); if (sp == null) sp = Stickers125Switch.Art("stk125_coffee_heartmug");
            if (sp == null || _set == null) return;
            var go = new GameObject("Heart15"); go.transform.SetParent(_root, false); go.transform.position = from; go.transform.localScale = Vector3.one * 0.0f;
            var r = go.AddComponent<SpriteRenderer>(); r.sprite = sp; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _hearts.Add(new Heart { T = go.transform, Start = Time.time + delay, From = from });
        }

        void UpdateHearts()
        {
            for (int i = _hearts.Count - 1; i >= 0; i--)
            {
                Heart h = _hearts[i];
                if (h.T == null) { _hearts.RemoveAt(i); continue; }
                float t = (Time.time - h.Start) / 1.3f;
                if (t < 0f) continue;
                if (t >= 1f) { Destroy(h.T.gameObject); _hearts.RemoveAt(i); continue; }
                h.T.position = h.From + Vector3.up * (t * 0.9f);
                h.T.localScale = Vector3.one * (0.22f * Mathf.Sin(Mathf.Min(1f, t * 3f) * Mathf.PI * 0.5f) * (1f - Mathf.Max(0f, (t - 0.7f) / 0.3f)));
                if (_game != null && _game.Cam != null) h.T.rotation = _game.Cam.transform.rotation;
            }
        }

        // ------------------------------------------------------------------ talk (text switch only)

        void Talk(string id, string line, Transform who)
        {
            if (_game == null || _ui == null || !_game.IsFree) return;
            if (_game.Player != null) { _game.Player.StopWalking(); _game.Player.Face(who.position); }
            _game.BeginCard();
            Steam15CardClear.Begin(_game.Cam, _game.Player != null ? _game.Player.transform.position : who.position, who.position);   // ARTC (item 5)
            Vector2? head = null;
            if (_game.Cam != null) { Vector3 s = _game.Cam.WorldToScreenPoint(who.position + Vector3.up * 1.7f); if (s.z > 0f) head = new Vector2(s.x, s.y); }
            var buttons = new List<DialogButton> { new DialogButton { Label = "bye", OnClick = EndTalk, OnEscape = EndTalk } };
            _ui.OpenDialog("", Steam15Text.T(line), "", buttons, head);   // no speaker's name: none is among the approved words
            Debug.Log("S15_TALK " + id);
        }

        void EndTalk() { if (_game != null) _game.EndCard(); }

        // ------------------------------------------------------------------ the Outfitters stall and the noticeboard (text switch only)

        public sealed class Outfit
        {
            public string Id, Name; public string[] Items; public int[] Colors; public int Price;
        }

        /// <summary>The six first steampunk pieces: the town's own wardrobe pieces in brass, brown and cream (a real steampunk line with new meshes comes after the adviser has seen this one).</summary>
        public static readonly Outfit[] Outfits =
        {
            new Outfit { Id = "goggles", Name = Steam15Text.T("O01"), Items = new[] { "glasses:goggles" }, Colors = new[] { 8 } },
            new Outfit { Id = "waistcoat", Name = Steam15Text.T("O02"), Items = new[] { "top:vest", "bottom:pleated" }, Colors = new[] { 19, 5 } },
            new Outfit { Id = "coat", Name = Steam15Text.T("O03"), Items = new[] { "top:raincoat" }, Colors = new[] { 18 } },
            new Outfit { Id = "boots", Name = Steam15Text.T("O04"), Items = new[] { "shoes:hightops" }, Colors = new[] { 19 } },
            new Outfit { Id = "tophat", Name = Steam15Text.T("O05"), Items = new[] { "hat:tophat" }, Colors = new[] { 24 } },
            new Outfit { Id = "tag", Name = Steam15Text.T("O06"), Items = new[] { "dog:collar" }, Colors = new[] { 8 } },
        };

        /// <summary>What the set costs her: the catalogue prices of the pieces she does not own yet.</summary>
        public static int PriceOf(SaveBlob s, Outfit o)
        {
            long t = 0;
            foreach (string id in o.Items) { AvatarItem it = AvatarCatalogue.ById(id); if (it != null && (s == null || !AvatarRules.Owns(s, id))) t += it.Price; }
            return (int)t;
        }

        public static bool Owned(SaveBlob s, Outfit o) { foreach (string id in o.Items) if (!AvatarRules.Owns(s, id)) return false; return true; }

        /// <summary>Buys (if she can pay) and wears an outfit. Returns "bought", "worn", "short" or "none". Coins go down by <see cref="PriceOf"/> once, the pieces are hers for good.</summary>
        public static string BuyAndWear(SaveBlob s, Outfit o)
        {
            if (s == null || o == null) return "none";
            bool owned = Owned(s, o);
            int price = PriceOf(s, o);
            if (!owned && !CoinRules.TrySpend(s, price)) return "short";
            AvatarLook look = AvatarRules.Look(s);
            for (int i = 0; i < o.Items.Length; i++)
            {
                AvatarItem it = AvatarCatalogue.ById(o.Items[i]); if (it == null) continue;
                AvatarRules.Grant(s, it.Id);
                look.Set(it.Slot, new AvatarPick(it.Id, AvatarCatalogue.TakesColor(it.Slot) ? o.Colors[i] : 0, 0));
            }
            AvatarRules.Wear(s, look);
            return owned ? "worn" : "bought";
        }

        Transform _stall, _board;

        void BuildStall()
        {
            var st = new GameObject("OutfittersStall").transform; st.SetParent(_root, false);
            st.position = Ground(30f, 16.6f); st.rotation = Quaternion.identity;   // the front faces south, toward the arrival
            _stall = st;
            Box(st, "Counter", new Vector3(0, 0.55f, 0), new Vector3(3.2f, 1.1f, 0.8f), DarkWood);
            Box(st, "CounterTop", new Vector3(0, 1.12f, 0), new Vector3(3.4f, 0.08f, 1.0f), Wood);
            Box(st, "PostL", new Vector3(-1.7f, 1.3f, 0.3f), new Vector3(0.12f, 2.6f, 0.12f), Iron);
            Box(st, "PostR", new Vector3(1.7f, 1.3f, 0.3f), new Vector3(0.12f, 2.6f, 0.12f), Iron);
            var aw = Box(st, "Awning", new Vector3(0, 2.7f, 0.05f), new Vector3(3.8f, 0.08f, 1.8f), Wine); aw.transform.localRotation = Quaternion.Euler(-12f, 0, 0);
            Box(st, "AwningTrim", new Vector3(0, 2.52f, -0.72f), new Vector3(3.8f, 0.14f, 0.05f), Brass);
            Box(st, "SignBoard", new Vector3(0, 3.1f, 0.1f), new Vector3(3.2f, 0.6f, 0.1f), DarkWood);
            Box(st, "Rack", new Vector3(-1.1f, 1.45f, 0.62f), new Vector3(0.9f, 0.05f, 0.05f), Brass);
            Box(st, "Gear", new Vector3(1.1f, 1.7f, -0.45f), new Vector3(0.5f, 0.05f, 0.5f), Brass, PrimitiveType.Cylinder).transform.localRotation = Quaternion.Euler(90f, 0, 0);
            Join(st);
            var sign = new GameObject("StallText"); sign.transform.SetParent(st, false); sign.transform.localPosition = new Vector3(0, 3.1f, -0.07f);
            var tmp = sign.AddComponent<TextMeshPro>();
            TMP_FontAsset font = Theme.Font(FontRole.Display); if (font != null) tmp.font = font;
            tmp.text = Steam15Text.Sign("SIGN"); tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 4f; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color32(0xf2, 0xd2, 0x7a, 255); tmp.rectTransform.sizeDelta = new Vector2(3.0f, 0.5f); tmp.textWrappingMode = TextWrappingModes.NoWrap;
            sign.transform.localRotation = Quaternion.identity;   // TMP reads from -z: the stall's front (south)
            foreach (float dx in new[] { -1.0f, 0f, 1.0f }) { var o = new GameObject("Block"); o.transform.SetParent(st, false); o.transform.localPosition = new Vector3(dx, 0, 0); var ob = o.AddComponent<Obstacle>(); ob.radius = 0.85f; }
            _items.Add(new Item { Key = "s15_stall", Verb = "open stall", T = st, Reach = 2.9f, Act = () => OpenStall("S01") });
            Debug.Log("S15_STALL at " + st.position.x.ToString("F1", CultureInfo.InvariantCulture) + " " + st.position.z.ToString("F1", CultureInfo.InvariantCulture));
        }

        void BuildBoard()
        {
            var b = new GameObject("Noticeboard").transform; b.SetParent(_root, false);
            b.position = Ground(34.2f, 4f); b.rotation = Quaternion.Euler(0, 90f, 0);   // the front (local -z) looks west, into the square
            _board = b;
            Box(b, "PostL", new Vector3(-0.9f, 1.0f, 0), new Vector3(0.1f, 2.0f, 0.1f), Iron);
            Box(b, "PostR", new Vector3(0.9f, 1.0f, 0), new Vector3(0.1f, 2.0f, 0.1f), Iron);
            Box(b, "Board", new Vector3(0, 1.55f, 0), new Vector3(2.0f, 1.1f, 0.08f), DarkWood);
            Box(b, "Frame", new Vector3(0, 1.55f, -0.02f), new Vector3(1.8f, 0.9f, 0.05f), Cream);
            // ARTC (item 9): the title sits on a dark-wood header plank fixed to the top of the board, in cream; its bounds are the board's width
            Box(b, "Header", HeaderCentre, HeaderSize, DarkWood);
            Box(b, "HeaderTrim", new Vector3(0f, HeaderCentre.y - HeaderSize.y * 0.5f + 0.02f, HeaderCentre.z - HeaderSize.z * 0.5f - 0.004f), new Vector3(HeaderSize.x - 0.06f, 0.03f, 0.012f), Brass);
            foreach (float bx in new[] { -0.9f, 0.9f }) Box(b, "HeaderBolt", new Vector3(bx, HeaderCentre.y, HeaderCentre.z - HeaderSize.z * 0.5f - 0.008f), new Vector3(0.06f, 0.06f, 0.02f), Brass);
            for (int i = 0; i < 3; i++)
            {
                if (!BoardRowOn(i)) continue;   // POLISH1: a row only for an activity that is on (the boxes are joined into one mesh right below, so an off row has to be left out here)
                float y = 1.85f - BoardSlot(i) * 0.3f;
                Box(b, "Line" + i, new Vector3(0.1f, y, -0.06f), new Vector3(1.2f, 0.06f, 0.02f), Wood);
                Box(b, "Tick" + i, new Vector3(-0.65f, y, -0.06f), new Vector3(0.14f, 0.14f, 0.02f), Brass);   // an empty box: the three are not built yet
            }
            var t = new GameObject("BoardText"); t.transform.SetParent(b, false); t.transform.localPosition = new Vector3(0f, HeaderCentre.y, HeaderCentre.z - HeaderSize.z * 0.5f - 0.02f);   // ARTC: on the header plank, not floating above the board
            var tmp = t.AddComponent<TextMeshPro>();
            Join(b);
            TMP_FontAsset font = Theme.Font(FontRole.Display); if (font != null) tmp.font = font;
            tmp.text = Steam15Text.Sign("B01"); tmp.enableAutoSizing = true; tmp.fontSizeMin = 1f; tmp.fontSizeMax = 3f; tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color32(0xf4, 0xe8, 0xcf, 255); tmp.rectTransform.sizeDelta = new Vector2(HeaderSize.x - 0.3f, HeaderSize.y - 0.06f); tmp.textWrappingMode = TextWrappingModes.NoWrap;   // ARTC: cream on the plank
            t.transform.localRotation = Quaternion.identity;
            foreach (float dz in new[] { -0.8f, 0f, 0.8f }) { var o = new GameObject("Block"); o.transform.SetParent(b, false); o.transform.localPosition = new Vector3(dz, 0, 0); var ob = o.AddComponent<Obstacle>(); ob.radius = 0.7f; }
            _items.Add(new Item { Key = "s15_board", Verb = "read notice", T = b, Reach = 2.6f, Act = ReadBoard });
            Debug.Log("S15_BOARD at " + b.position.x.ToString("F1", CultureInfo.InvariantCulture) + " " + b.position.z.ToString("F1", CultureInfo.InvariantCulture));
        }

        /// <summary>ARTC (item 9): the header plank of the 3D board, in the board's own frame (the board is 2.0 wide and its top edge is y 2.1): centre and size. Pure constants: the tests check the plank stands on the board's top, inside its width, and leaves the three rows alone.</summary>
        public static readonly Vector3 HeaderCentre = new Vector3(0f, 2.25f, -0.01f), HeaderSize = new Vector3(2.0f, 0.3f, 0.1f);
        /// <summary>ARTC (item 9): where the "day pass" gold tag hangs on the board (board frame) and its scale: below the third row (y 1.25), on the board's lower right edge, not over any row's line (x -0.5 to 0.7).</summary>
        public static readonly Vector3 PassTagAt = new Vector3(0.78f, 1.01f, -0.08f);
        public const float PassTagScale = 0.74f;

        /// <summary>POLISH1: row i of the 3D board (0 gear, 1 dispatcher, 2 airship, the order of ReadBoard and BoardMark) is drawn only when its activity is on; with none on all three stay, as ReadBoard prints them.</summary>
        public static bool BoardRowOn(int i)
        {
            bool g = Steam15GearSwitch.On, d = Steam15DispatchSwitch.On, a = Steam15AirshipSwitch.On;
            if (!g && !d && !a) return true;
            return i == 0 ? g : i == 1 ? d : a;
        }

        /// <summary>POLISH1: the slot (0 = top) of activity row i among the rows that are drawn, so a missing row leaves no gap; the done mark uses the same slot.</summary>
        public static int BoardSlot(int i)
        {
            int s = 0; for (int j = 0; j < i; j++) if (BoardRowOn(j)) s++;
            return s;
        }

        void ReadBoard()
        {
            if (_game == null || _ui == null || !_game.IsFree) return;
            _game.Player.StopWalking(); _game.Player.Face(_board.position);
            _game.BeginCard();
            Steam15CardClear.Begin(_game.Cam, _game.Player.transform.position, _board.position);   // ARTC (item 5)
            var buttons = new List<DialogButton> { new DialogButton { Label = "bye", OnClick = EndTalk, OnEscape = EndTalk } };
            // three jobs, each with its empty tick box (the activities are not built yet)
            // ACT2 (go-live 5b): a line only for an activity that is switched on, so a child never reads about one she cannot do; with none on, the three lines stay as they were
            var rows = new List<string>();
            if (Steam15GearSwitch.On) rows.Add(Steam15Gear.TickText() + Steam15Text.T("B02"));
            if (Steam15DispatchSwitch.On) rows.Add(Steam15Dispatch.TickText() + Steam15Text.T("B03"));
            if (Steam15AirshipSwitch.On) rows.Add(Steam15Airship.TickText() + Steam15Text.T("B04"));
            if (rows.Count == 0) { rows.Add(Steam15Gear.TickText() + Steam15Text.T("B02")); rows.Add(Steam15Dispatch.TickText() + Steam15Text.T("B03")); rows.Add(Steam15Airship.TickText() + Steam15Text.T("B04")); }
            _ui.OpenDialog(Steam15Text.T("B01"), string.Join("\n", rows.ToArray()), Steam15Airship.PassLine(), buttons, null, false, 700f);
            Debug.Log("S15_BOARD read");
        }

        /// <summary>The stall's card; <paramref name="hello"/> is the id of the first line on it (the keeper's own when she talks to him, the stall's welcome at the counter).</summary>
        void OpenStall(string hello)
        {
            if (_game == null || _ui == null || !_game.IsFree) return;
            _game.Player.StopWalking(); _game.Player.Face(_stall.position);
            _game.BeginCard();
            Steam15CardClear.Begin(_game.Cam, _game.Player.transform.position, _stall.position);   // ARTC (item 5)
            ShowStall(Steam15Text.T(hello));
            Debug.Log("S15_STALL open " + hello);
        }

        void ShowStall(string note)
        {
            SaveBlob s = Boot.Store != null ? Boot.Store.Blob : null;
            var buttons = new List<DialogButton>();
            for (int i = 0; i < Outfits.Length; i++)
            {
                int k = i; Outfit o = Outfits[i];
                string label = o.Name + (s != null && Owned(s, o) ? " (yours)" : " " + PriceOf(s, o));
                buttons.Add(new DialogButton { Label = label, Closes = false, OnClick = () => Choose(k) });
            }
            buttons.Add(new DialogButton { Label = "bye", Ghost = true, OnClick = EndTalk, OnEscape = EndTalk });
            _ui.OpenDialog(Steam15Text.T("SIGN"), note, "coins " + (s != null ? CoinRules.Coins(s) : 0), buttons, null, false, 760f, 2);   // two columns: seven buttons in one row ran into each other
        }

        void Choose(int k)
        {
            Outfit o = Outfits[k];
            SaveBlob s = Boot.Store != null ? Boot.Store.Blob : null;
            long before = s != null ? CoinRules.Coins(s) : 0;
            string r = BuyAndWear(s, o);
            if (r == "bought" || r == "worn")
            {
                ApplyLook(s);
                if (Boot.Store != null) Boot.Store.Save();
                if (_game != null) _game.FlushWorld();
            }
            Debug.Log("S15_BUY " + o.Id + " result=" + r + " coins " + before + " -> " + (s != null ? CoinRules.Coins(s) : 0));
            if (_ui != null) { _ui.CloseDialog(); ShowStall(r == "short" ? Steam15Text.T("S04") : r == "bought" ? Steam15Text.T("S02") : Steam15Text.T("S03")); }
        }

        /// <summary>Puts the saved look on her and Bellatrix now (the same rig the wardrobe uses).</summary>
        static void ApplyLook(SaveBlob s)
        {
            if (s == null) return;
            WorldShop shop = WorldShop.Instance;
            if (shop != null && shop.Rig != null) shop.Rig.Apply(AvatarRules.Look(s));
        }

        // ------------------------------------------------------------------ lit windows

        readonly List<KeyValuePair<Renderer, Material[]>> _litOrig = new List<KeyValuePair<Renderer, Material[]>>(), _litNew = new List<KeyValuePair<Renderer, Material[]>>();

        public const bool LitWindows = false;
        readonly List<Vector3> _litPos = new List<Vector3>();

        void LightWindows()
        {
            Material warm = null;
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>()) if (m != null && m.name == "Steam15_Window") { warm = m; break; }
            if (warm == null) return;
            int houses = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || r.gameObject.scene != gameObject.scene) continue;
                Material[] ms = r.sharedMaterials; bool change = false;
                for (int i = 0; i < ms.Length; i++)
                {
                    Material m = ms[i];
                    if (m == null || !m.name.StartsWith("Glass_", StringComparison.Ordinal)) continue;
                    Vector3 p = r.bounds.center;
                    if (Mathf.Abs(p.y) > 12f || p.x < -20f || p.x > 90f) continue;   // the town, not the skyline
                    int h = Mathf.RoundToInt(p.x * 0.37f) * 31 + Mathf.RoundToInt(p.z * 0.37f) * 17 + Mathf.RoundToInt(p.y * 0.9f) * 7;
                    if (((h % 5) + 5) % 5 > 1) continue;   // about two windows in five
                    if (!change) _litOrig.Add(new KeyValuePair<Renderer, Material[]>(r, r.sharedMaterials));
                    ms[i] = warm; change = true; _litCount++; _litPos.Add(p);
                }
                if (change) { r.sharedMaterials = ms; houses++; _litNew.Add(new KeyValuePair<Renderer, Material[]>(r, ms)); }
            }
            var c0 = new Vector3(24f, 1.5f, 0f); _litPos.Sort((a, b) => (a - c0).sqrMagnitude.CompareTo((b - c0).sqrMagnitude));
            for (int k = 0; k < _litPos.Count && k < 24; k++) Debug.Log("S15_LIT " + _litPos[k].x.ToString("F1", CultureInfo.InvariantCulture) + " " + _litPos[k].y.ToString("F1", CultureInfo.InvariantCulture) + " " + _litPos[k].z.ToString("F1", CultureInfo.InvariantCulture));
        }

        // ------------------------------------------------------------------ still figures and the distance switch (15D, STEAM15K)

        /// <summary>A person or a dog in one of three states. Live: animated (Animator, body code, walker, skinned mesh). Still: a baked figure (a plain mesh made once with SkinnedMeshRenderer.BakeMesh in the pose it had), nothing
        /// moves, nothing is skinned. Hidden: not drawn (far away). Lite: every person and the one dog are Still for good (the rig is destroyed once baked). Standard: beyond FarOff from her Hidden (back at NearOn), of the rest the
        /// nearest <see cref="AwakeMax"/> people are Live (their dogs with them) and the others Still until they come near, so at most that many are skinned at once.</summary>
        public const float FarOff = 32f, NearOn = 28f;
        public const int AwakeMax = 6;
        const float CullEvery = 0.3f;

        enum FMode { Live, Still, Hidden }

        sealed class Folk
        {
            public readonly string Id; public readonly Transform T;
            public Animator[] An; public Behaviour[] Body; public SkinnedMeshRenderer[] Sk; public Renderer[] Other; public Town12Walker Wk;
            public readonly List<GameObject> Rig = new List<GameObject>();   // what goes when a Lite figure is made (the body with its bones; the dog's rig and body)
            public readonly List<Renderer> StillR = new List<Renderer>();
            public readonly List<Mesh> StillM = new List<Mesh>();
            public FMode Mode = FMode.Live; public bool Gone;   // Gone: the rig is destroyed (Lite), only the baked figure is left
            public bool Dog; public Folk Owner; public float Height = 1.7f;
            public Style Style; public float Off; public float Dist; public bool Wanted;
            public Folk(string id, Transform t, Transform body)
            {
                Id = id; T = t; if (body != null) Rig.Add(body.gameObject);
                Refresh();
            }
            /// <summary>Collects the parts again (the body's skinned renderer may be made after the person is: Char12Body builds in a later frame).</summary>
            public void Refresh()
            {
                An = T.GetComponentsInChildren<Animator>(true); Wk = T.GetComponent<Town12Walker>();
                var sk = new List<SkinnedMeshRenderer>(); var ot = new List<Renderer>();
                foreach (Renderer r in T.GetComponentsInChildren<Renderer>(true))
                {
                    if (StillR.Contains(r)) continue;
                    var s = r as SkinnedMeshRenderer; if (s != null) sk.Add(s); else ot.Add(r);
                }
                Sk = sk.ToArray(); Other = ot.ToArray();
                var l = new List<Behaviour>();
                foreach (Char12Body b in T.GetComponentsInChildren<Char12Body>(true)) l.Add(b);
                foreach (Town12Pose p in T.GetComponentsInChildren<Town12Pose>(true)) l.Add(p);
                foreach (Town12Chatter c in T.GetComponentsInChildren<Town12Chatter>(true)) l.Add(c);
                foreach (Dogs125Dog d in T.GetComponentsInChildren<Dogs125Dog>(true)) l.Add(d);
                Body = l.ToArray();
            }
        }

        static readonly int SpeedHash = Animator.StringToHash("Speed"), TalkHash = Animator.StringToHash("Talk");

        Folk FolkOf(string id) { foreach (Folk f in _folk) if (!f.Dog && f.Id == id) return f; return null; }

        /// <summary>Makes the baked figure of a person or dog from its skinned mesh as it is posed now (one MeshRenderer per skinned renderer, the same materials). False when there is nothing to bake.</summary>
        bool BakeFolk(Folk f)
        {
            if (f.StillR.Count > 0) return true;
            f.Refresh();
            bool lite = LiteLevel.On;
            foreach (SkinnedMeshRenderer smr in f.Sk)
            {
                if (smr == null || smr.sharedMesh == null) continue;
                Mesh src = smr.sharedMesh;
                for (int i = 0; i < src.blendShapeCount; i++) smr.SetBlendShapeWeight(i, 0f);   // no blink caught half way
                var m = new Mesh { name = "Steam15_Still_" + f.Id };
                smr.BakeMesh(m, false);
                int vc = m.vertexCount;
                if (vc == 0) { Destroy(m); continue; }
                int colors = m.colors32 != null ? m.colors32.Length : 0, uvs = m.uv != null ? m.uv.Length : 0;
                if (src.isReadable)
                {   // whatever the bake leaves out of the source's own channels (the vertex colours carry the clothes' colours)
                    if (colors != vc && src.vertexCount == vc) { Color32[] c = src.colors32; if (c != null && c.Length == vc) { m.colors32 = c; colors = vc; } }
                    if (uvs != vc && src.vertexCount == vc) { Vector2[] u = src.uv; if (u != null && u.Length == vc) { m.uv = u; uvs = vc; } }
                }
                int from = vc;
                if (lite && vc > LiteKeepVerts) { Mesh d = Decimate(m, LiteTargetVerts); if (d != null) { Destroy(m); m = d; vc = m.vertexCount; colors = m.colors32 != null ? m.colors32.Length : 0; uvs = m.uv != null ? m.uv.Length : 0; } }
                m.RecalculateBounds();
                m.UploadMeshData(true);   // the copy in the heap goes; the figure is only ever drawn
                var go = new GameObject("Still_" + f.Id);
                Transform st = smr.transform;
                if (st == f.T) go.transform.SetParent(f.T, false);
                else
                {
                    go.transform.SetParent(st.parent, false);
                    go.transform.localPosition = st.localPosition; go.transform.localRotation = st.localRotation; go.transform.localScale = st.localScale;
                }
                go.layer = smr.gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = smr.sharedMaterials;
                mr.shadowCastingMode = lite ? UnityEngine.Rendering.ShadowCastingMode.Off : smr.shadowCastingMode;   // Lite has no sun shadows: a contact shadow under each figure instead
                mr.receiveShadows = !lite && smr.receiveShadows;
                if (lite)
                {   // a still figure needs no probe lookups, motion vectors or occlusion bookkeeping (CPU per drawn object)
                    mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    mr.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; mr.allowOcclusionWhenDynamic = false;
                }
                mr.enabled = false;   // SetMode shows it
                f.StillR.Add(mr); f.StillM.Add(m);
                Debug.Log("S15_BAKE " + f.Id + " verts=" + vc + " colors=" + colors + " uvs=" + uvs + " mats=" + mr.sharedMaterials.Length + " from=" + from);
            }
            return f.StillR.Count > 0;
        }

        // ------------------------------------------------------------------ Lite: cheap still figures (15D, STEAM15N)

        /// <summary>A Lite figure over this many vertices is thinned to about <see cref="LiteTargetVerts"/> (a person is some 20,000 after the bake; the dog's 3,800 stay).</summary>
        public const int LiteKeepVerts = 4200, LiteTargetVerts = 3200;

        static readonly Dictionary<long, int> _cl = new Dictionary<long, int>();

        /// <summary>Vertex clustering by a grid: one vertex stays of each cell and colour (the one nearest the cell's middle, with its own normal, colour and texture coordinates), triangles that fall into one point go. The cell
        /// size is searched so about <paramref name="target"/> vertices are left. Vertices of different colours never merge (the clothes keep their edges). Returns null when nothing can be done.</summary>
        public static Mesh Decimate(Mesh src, int target)
        {
            int vc = src.vertexCount; if (vc <= target) return null;
            Vector3[] pos = src.vertices, nrm = src.normals; Color32[] col = src.colors32; Vector4[] tan = src.tangents;
            Vector2[] uv0 = src.uv;
            bool hasN = nrm != null && nrm.Length == vc, hasC = col != null && col.Length == vc, hasT = tan != null && tan.Length == vc, hasU = uv0 != null && uv0.Length == vc;
            var extra = new List<Vector4>[3];
            for (int ch = 1; ch <= 3; ch++)
                if (src.HasVertexAttribute((UnityEngine.Rendering.VertexAttribute)((int)UnityEngine.Rendering.VertexAttribute.TexCoord0 + ch))) { var l = new List<Vector4>(); src.GetUVs(ch, l); if (l.Count == vc) extra[ch - 1] = l; }
            Vector3 lo = pos[0], hi = pos[0];
            for (int i = 1; i < vc; i++) { lo = Vector3.Min(lo, pos[i]); hi = Vector3.Max(hi, pos[i]); }
            var map = new int[vc];
            float a = 0.004f, b = Mathf.Max(hi.x - lo.x, hi.y - lo.y, hi.z - lo.z) / 8f;
            int n = ClusterCount(pos, col, hasC, lo, b, map);
            if (n > target) return null;   // cannot be thinned this far
            for (int it = 0; it < 12; it++)
            {   // the smallest cell that leaves at most `target` vertices
                float mid = (a + b) * 0.5f;
                if (ClusterCount(pos, col, hasC, lo, mid, map) <= target) b = mid; else a = mid;
            }
            n = ClusterCount(pos, col, hasC, lo, b, map);
            // the vertex nearest each cluster's middle stands for it
            var sum = new Vector3[n]; var cnt = new int[n];
            for (int i = 0; i < vc; i++) { sum[map[i]] += pos[i]; cnt[map[i]]++; }
            var rep = new int[n]; var rd = new float[n];
            for (int k = 0; k < n; k++) { rep[k] = -1; rd[k] = float.MaxValue; sum[k] /= Mathf.Max(1, cnt[k]); }
            for (int i = 0; i < vc; i++) { float d = (pos[i] - sum[map[i]]).sqrMagnitude; if (d < rd[map[i]]) { rd[map[i]] = d; rep[map[i]] = i; } }
            // the triangles (every submesh), the corners renamed; then only the clusters still used are kept
            int subs = src.subMeshCount; var tris = new List<int>[subs]; var used = new int[n]; for (int k = 0; k < n; k++) used[k] = -1;
            int outN = 0;
            for (int s = 0; s < subs; s++)
            {
                int[] t = src.GetTriangles(s); var o = new List<int>(t.Length / 2);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int x = map[t[i]], y = map[t[i + 1]], z = map[t[i + 2]];
                    if (x == y || y == z || x == z) continue;
                    if (used[x] < 0) used[x] = outN++; if (used[y] < 0) used[y] = outN++; if (used[z] < 0) used[z] = outN++;
                    o.Add(used[x]); o.Add(used[y]); o.Add(used[z]);
                }
                tris[s] = o;
            }
            if (outN < 16) return null;
            var P = new Vector3[outN]; var N = hasN ? new Vector3[outN] : null; var C = hasC ? new Color32[outN] : null; var T = hasT ? new Vector4[outN] : null; var U = hasU ? new Vector2[outN] : null;
            var X = new List<Vector4>[3]; for (int e = 0; e < 3; e++) if (extra[e] != null) { X[e] = new List<Vector4>(outN); for (int i = 0; i < outN; i++) X[e].Add(Vector4.zero); }
            for (int k = 0; k < n; k++)
            {
                int j = used[k]; if (j < 0) continue; int r = rep[k];
                P[j] = pos[r]; if (hasN) N[j] = nrm[r]; if (hasC) C[j] = col[r]; if (hasT) T[j] = tan[r]; if (hasU) U[j] = uv0[r];
                for (int e = 0; e < 3; e++) if (extra[e] != null) X[e][j] = extra[e][r];
            }
            var m = new Mesh { name = src.name + "_lite" };
            if (outN > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(P); if (hasN) m.SetNormals(N); if (hasT) m.SetTangents(T); if (hasC) m.SetColors(C); if (hasU) m.SetUVs(0, U);
            for (int e = 0; e < 3; e++) if (X[e] != null) m.SetUVs(e + 1, X[e]);
            m.subMeshCount = subs;
            for (int s = 0; s < subs; s++) m.SetTriangles(tris[s], s, false);
            return m;
        }

        /// <summary>Fills <paramref name="map"/> (vertex -> cluster number) for a grid of this cell size, vertices of another colour in another cluster; returns the number of clusters.</summary>
        static int ClusterCount(Vector3[] pos, Color32[] col, bool hasC, Vector3 lo, float cell, int[] map)
        {
            _cl.Clear(); float inv = 1f / cell;
            for (int i = 0; i < pos.Length; i++)
            {
                int cx = Mathf.Clamp((int)((pos[i].x - lo.x) * inv), 0, 1023), cy = Mathf.Clamp((int)((pos[i].y - lo.y) * inv), 0, 1023), cz = Mathf.Clamp((int)((pos[i].z - lo.z) * inv), 0, 1023);
                long cq = hasC ? ((col[i].r >> 4) << 8) | ((col[i].g >> 4) << 4) | (col[i].b >> 4) : 0;
                long key = ((((long)cx * 1024 + cy) * 1024 + cz) << 12) | cq;
                int id; if (!_cl.TryGetValue(key, out id)) { id = _cl.Count; _cl[key] = id; }
                map[i] = id;
            }
            return _cl.Count;
        }

        int _bakesThisPass;

        /// <summary>Puts a person or dog in a state. Idempotent. A bake is made when a Still is wanted for the first time (at most two a pass; the rest wait for the next).</summary>
        void SetMode(Folk f, FMode m)
        {
            if (f == null || f.T == null || f.Mode == m || f.Gone) return;
            if (f.Sk.Length == 0) f.Refresh();   // the body's skinned renderer may have been made after the person
            if (m == FMode.Still && f.StillR.Count == 0)
            {
                if (_bakesThisPass >= 2) return;
                _bakesThisPass++;
                if (!BakeFolk(f)) m = FMode.Live;   // nothing to bake: it stays as it is
                if (f.Mode == m) return;
            }
            f.Mode = m;
            bool live = m == FMode.Live;
            foreach (Animator a in f.An) if (a != null) { a.enabled = live; if (live && f.Wk != null && a.runtimeAnimatorController != null) a.SetFloat(SpeedHash, f.Wk.Moving ? f.Wk.animSpeed : 0f); }
            foreach (Behaviour b in f.Body) if (b != null) b.enabled = live;
            if (f.Wk != null) f.Wk.enabled = m != FMode.Still;   // a still figure stays where it is; a hidden one keeps walking, so it is where it should be when she comes near
            foreach (SkinnedMeshRenderer r in f.Sk) if (r != null) r.forceRenderingOff = !live;
            foreach (Renderer r in f.StillR) if (r != null) r.enabled = m == FMode.Still;
            foreach (Renderer r in f.Other) if (r != null) r.forceRenderingOff = m == FMode.Hidden;
            if (!f.Dog) foreach (Folk d in _folk) if (d.Dog && d.Owner == f) SetMode(d, m);
        }

        public int AwakeCount() { int n = 0; foreach (Folk f in _folk) if (!f.Dog && f.Mode == FMode.Live) n++; return n; }
        public int StillCount() { int n = 0; foreach (Folk f in _folk) if (!f.Dog && f.Mode == FMode.Still) n++; return n; }

        readonly List<Folk> _rank = new List<Folk>();

        /// <summary>Standard: every CullEvery seconds. In range (28 m in, 32 m out) people: the nearest AwakeMax are Live (one that is Live now counts 3 m nearer, so two at the same distance do not swap), the rest Still; out of range Hidden.</summary>
        void CullStep(Vector3 pp)
        {
            if (LiteLevel.On || _cullOff || Time.time < _nextCull) return;
            _nextCull = Time.time + CullEvery; _bakesThisPass = 0;
            _rank.Clear();
            foreach (Folk f in _folk)
            {
                if (f.Dog || f.T == null || f.Gone) continue;
                f.Dist = Flat(pp, f.T.position);
                bool inRange = f.Mode == FMode.Hidden ? f.Dist < NearOn : f.Dist < FarOff;
                f.Wanted = false;
                if (inRange) _rank.Add(f); else SetMode(f, FMode.Hidden);
            }
            _rank.Sort((p, q) => (p.Dist - (p.Mode == FMode.Live ? 3f : 0f)).CompareTo(q.Dist - (q.Mode == FMode.Live ? 3f : 0f)));
            // the ones that go still first (frees a skinned body), then the ones that wake
            for (int i = AwakeMax; i < _rank.Count; i++) SetMode(_rank[i], FMode.Still);
            for (int i = 0; i < _rank.Count && i < AwakeMax; i++) { Folk f = _rank[i]; if (f.Mode != FMode.Live && AwakeCount() >= AwakeMax) continue; SetMode(f, FMode.Live); }   // never more than AwakeMax skinned
            foreach (Folk d in _folk) if (d.Dog && d.Owner != null) SetMode(d, d.Owner.Mode);   // a dog follows its person (also when its bake had to wait)
        }

        // ------------------------------------------------------------------ Lite: the still figures

        /// <summary>Lite, once every body has built: each person is posed from its own animation (standing, mid-step or mid-gesture, a different moment in each clip), baked into a plain mesh one a frame at the frame's end, and its
        /// skinned body, Animator and code are destroyed. The dog is baked as it sits. Then one mesh of contact shadows under all of them.</summary>
        IEnumerator BakeLite()
        {
            yield return null; yield return null;   // the animators have started, the poses are applied
            foreach (Folk f in _folk)
            {
                if (f.Dog) continue;
                Animator a = null; foreach (Animator x in f.An) if (x != null && x.runtimeAnimatorController != null) { a = x; break; }
                if (a == null) continue;
                a.SetFloat(SpeedHash, f.Style == Style.Step ? 2f : 0f);
                if (f.Style == Style.Talk) a.SetTrigger(TalkHash);
                a.Update(0.35f + f.Off); a.Update(0.25f);   // the first moves on into the state, the second a little further
            }
            yield return null;   // the late updates (the calm walk, the seat) put the finished pose on the bones
            int made = 0;
            foreach (Folk f in _folk)
            {
                yield return new WaitForEndOfFrame();
                if (f.T == null) continue;
                if (BakeFolk(f)) { MakeStill(f); made++; }
                else Debug.Log("S15_BAKE none " + f.Id);
            }
            yield return new WaitForSecondsRealtime(1.2f);   // contact shadows made in the load frames did not draw in the web build (GfxRunner's note)
            MakeBlobs();
            Debug.Log("S15_STILL figures=" + made + " blobs=" + (_blobMesh != null ? 1 : 0));
        }

        /// <summary>The baked figure stays as a child of the holder; the rig, the Animator and the code go.</summary>
        void MakeStill(Folk f)
        {
            foreach (Renderer r in f.StillR) if (r != null) { r.transform.SetParent(f.T, true); r.enabled = true; }
            foreach (Behaviour b in f.Body) if (b != null) { b.enabled = false; Destroy(b); }
            foreach (Animator a in f.An) if (a != null) { a.enabled = false; Destroy(a); }
            foreach (GameObject g in f.Rig) if (g != null) Destroy(g);
            f.Sk = new SkinnedMeshRenderer[0]; f.An = new Animator[0]; f.Body = new Behaviour[0]; f.Wk = null;
            f.Gone = true; f.Mode = FMode.Still;
        }

        void MakeBlobs()
        {
            Material mat = GfxAssets.Disc(false);
            if (mat == null) { Debug.Log("S15_BLOB none (no contact shadow material)"); return; }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var nrm = new List<Vector3>(); var tri = new List<int>();
            foreach (Folk f in _folk)
            {
                if (f.T == null || !f.Gone) continue;
                float h = f.Dog ? 0.42f : 0.62f; Vector3 p = f.T.position; p.y += 0.035f;
                int i = v.Count;
                v.Add(p + new Vector3(-h, 0, -h)); v.Add(p + new Vector3(h, 0, -h)); v.Add(p + new Vector3(-h, 0, h)); v.Add(p + new Vector3(h, 0, h));
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1));
                for (int k = 0; k < 4; k++) nrm.Add(Vector3.up);
                tri.Add(i); tri.Add(i + 2); tri.Add(i + 1); tri.Add(i + 2); tri.Add(i + 3); tri.Add(i + 1);
            }
            if (v.Count == 0) return;
            _blobMesh = new Mesh { name = "Steam15_Blobs" };
            _blobMesh.SetVertices(v); _blobMesh.SetUVs(0, uv); _blobMesh.SetNormals(nrm); _blobMesh.SetTriangles(tri, 0); _blobMesh.RecalculateBounds();
            _blobGo = GfxAssets.Drawn("Steam15Blobs", _root, _blobMesh, mat);
        }

        // ------------------------------------------------------------------ every frame

        float _liteNext;
        void Update()
        {
            UpdateHearts(); UpdateHops();
            Steam15CardClear.Tick(_game == null || _game.IsFree);   // ARTC (item 5): the hidden props come back the frame the card is closed (any way it closes)
            if (_done && _game != null) Steam15CardClear.NearTick(_game.Cam, Time.unscaledTime);   // ARTC (item 25): a street gear within 2.5 m of the lens is out of the picture
            if (!_done || _game == null || _game.Player == null || _game.Cam == null || _ui == null) return;
            if (LiteLevel.On)
            {   // TOWN3 (Lite): with nothing of the town in her reach (no prompt up) the scan runs 20 times a second; with a prompt up, every frame as before (so the E key is read every frame)
                float now = Time.unscaledTime;
                if (_pinKey.Length == 0 && now < _liteNext) return;
                _liteNext = now + 0.05f;
            }
            Vector3 pp = _game.Player.transform.position;
            CullStep(pp);
            Item best = null; float bd = float.MaxValue, br = float.MaxValue;
            foreach (Item it in _items)
            {
                if (it.T == null || (it.Live != null && !it.Live())) continue;
                float d = Flat(pp, it.T.position);
                if (d > it.Reach + 2.5f) continue;
                float rank = d <= it.Reach ? d : d + 100f;   // one she can reach comes before a nearer one she cannot
                if (rank < br) { br = rank; bd = d; best = it; }
            }
            string want = best != null ? best.Key : "";
            if (_pinKey.Length > 0 && _pinKey != want) { _ui.SetPin(_pinKey, "", Vector2.zero, false); _pinKey = ""; }
            if (best == null || !_game.IsFree) return;
            Vector3 sp = _game.Cam.WorldToScreenPoint(best.T.position + Vector3.up * 2.0f);
            bool show = sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
            if (!show && sp.z > 0f && sp.y >= Screen.height - 110f)
            {   // a camera looking down (the lens guard by a wall) puts the point over a head past the top while they are in view: keep the prompt at the top of its window
                Vector3 body = _game.Cam.WorldToScreenPoint(best.T.position + Vector3.up);
                if (body.z > 0f && body.x > 100f && body.x < Screen.width - 100f && body.y > 60f && body.y < Screen.height) { sp.y = Screen.height - 111f; show = sp.x > 100f && sp.x < Screen.width - 100f; }
            }
            bool inReach = bd <= best.Reach;
            if (inReach) WorldInput.OfferE(best.Key, bd, best.Verb, new Vector2(sp.x, sp.y), false);
            _ui.SetPin(best.Key, inReach ? WorldInput.EText(best.Key, best.Verb) : best.Verb, sp, show);
            _pinKey = best.Key;
            var kb = Keyboard.current;
            if (inReach && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins(best.Key)) best.Act();
        }

        // ------------------------------------------------------------------ the stickers' floor heights

        /// <summary>The ten floor stickers of this place sit on the walking surface (the platforms and the dock are above the ground). Called by the place when it starts, before the sticker code puts its decals out.</summary>
        public static void FixStickerHeights(Steam15Place place)
        {
            if (place == null) return;
            Stickers125Data d = Stickers125Hunt.Data; if (d == null) return;
            S125Area a = d.Area("steam15"); if (a == null) return;
            foreach (S125Sticker s in a.Stickers) s.Y = place.GroundAt(new Vector3(s.X, 0f, s.Z));
        }

        /// <summary>The sticker book shows a generic name until the text switch is on; then the approved names.</summary>
        public static void NameStickers()
        {
            if (!Steam15Text.On) return;
            Stickers125Data d = Stickers125Hunt.Data; if (d == null) return;
            S125Area a = d.Area("steam15"); if (a == null) return;
            foreach (S125Sticker s in a.Stickers) d.DesignNames[s.Design] = Steam15Text.T("N" + s.N);
        }

        // ------------------------------------------------------------------ test hook

        /// <summary>Test hook: a spot 1.3 to 1.6 m from a person or dog where it is the nearest thing she could talk to or pet (so E does what the test means) and the ground is open; the old spot (1.5 m south) when nothing better.</summary>
        Vector3 SpotBeside(Transform at)
        {
            Vector3 fallback = at.position + new Vector3(0f, 0f, -1.5f), best = fallback; float bestScore = -999f;
            float reach = 2f; foreach (Item it in _items) if (it.T == at) reach = it.Reach;
            float[] radii = { 1.5f, 1.3f, 1.8f, 2.1f, 2.4f };
            for (int k = 0; k < radii.Length * 16; k++)
            {
                float ang = k * Mathf.PI * 2f / 16f, r = radii[k / 16];
                if (r > reach - 0.15f) continue;
                Vector3 c = at.position + new Vector3(Mathf.Sin(ang) * r, 0f, Mathf.Cos(ang) * r);
                c.y = _place.GroundAt(c);
                if (!Standable(c, 0.46f)) continue;   // the margin the walk push-out keeps: she stays where she is put
                float mine = Flat(c, at.position), other = float.MaxValue;
                foreach (Item it in _items) if (it.T != null && it.T != at && (it.Live == null || it.Live())) other = Mathf.Min(other, Flat(c, it.T.position));
                float score = other - mine; if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        /// <summary>wt_test only (through Steam15Host.Go): "town" logs the cast, "near:&lt;id&gt;" puts her 1.5 m from a person or "dog:&lt;n&gt;" / "stall" / "board", "buy:&lt;k&gt;" buys and wears outfit k like the stall's button, "coins" logs her coins.</summary>
        static GameObject _xSr, _xSh;
        public static void Command(string cmd)
        {
            var t = Instance; var g = WorldGame.Instance;
            if (cmd == "coins") { SaveBlob s = Boot.Store != null ? Boot.Store.Blob : null; Debug.Log("S15_COINS " + (s != null ? CoinRules.Coins(s).ToString() : "none")); return; }
            if (t == null || g == null || g.Player == null) { Debug.Log("S15_TOWN_CMD none"); return; }
            if (cmd == "town")
            {
                var sb = new System.Text.StringBuilder();
                foreach (var kv in t._people) sb.Append(kv.Key + "@" + kv.Value.position.x.ToString("F1", CultureInfo.InvariantCulture) + "," + kv.Value.position.z.ToString("F1", CultureInfo.InvariantCulture) + " ");
                foreach (Folk fk in t._folk) if (fk.Dog && fk.T != null) sb.Append("dog:" + fk.Id + "@" + fk.T.position.x.ToString("F1", CultureInfo.InvariantCulture) + "," + fk.T.position.z.ToString("F1", CultureInfo.InvariantCulture) + " ");
                Debug.Log("S15_TOWN_NOW done=" + (t._done ? 1 : 0) + " awake=" + t.AwakeCount() + " still=" + t.StillCount() + " people=" + t._people.Count + " dogs=" + t._dogs.Count + " items=" + t._items.Count + " " + sb);
                return;
            }
            if (cmd.StartsWith("buy:", StringComparison.Ordinal))
            {
                int k; if (!int.TryParse(cmd.Substring(4), out k) || k < 0 || k >= Outfits.Length) return;
                t.Choose(k); return;
            }
            if (cmd.StartsWith("x:", StringComparison.Ordinal))
            {   // test only: switch a part off and on to see what it costs in frame time ("x:people:off", "x:dogs:off", "x:windows:off")
                string[] f = cmd.Split(':'); bool on = f.Length > 2 && f[2] == "on";
                if (f[1] == "shadows") { foreach (Folk fk in t._folk) { foreach (Renderer r in fk.Sk) if (r != null) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; foreach (Renderer r in fk.StillR) if (r != null) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; } }
                else if (f[1] == "logic") { foreach (Folk fk in t._folk) { foreach (Animator a in fk.An) if (a != null) a.enabled = on; foreach (Behaviour b in fk.Body) if (b != null) b.enabled = on; } }
                else if (f[1] == "cull") { t._cullOff = !on; if (!on) { t._bakesThisPass = -99; foreach (Folk fk in t._folk) t.SetMode(fk, FMode.Live); } }
                else if (f[1] == "blobs") { if (t._blobGo != null) t._blobGo.SetActive(on); }
                else if (f[1] == "figs") { foreach (Folk fk in t._folk) if (fk.T != null) fk.T.gameObject.SetActive(on); }
                else if (f[1] == "people") foreach (var kv in t._people) { if (kv.Value != null) kv.Value.gameObject.SetActive(on); }
                else if (f[1] == "dogs") { foreach (Folk fk in t._folk) if (fk.Dog && fk.T != null) fk.T.gameObject.SetActive(on); }
                else if (f[1] == "stickers") { if (_xSr == null) _xSr = GameObject.Find("Stickers125Root"); if (_xSr != null) _xSr.SetActive(on); }   // TOWN2 test hooks: what the stickers, their script, or this script cost
                else if (f[1] == "hunt") { if (_xSh == null) _xSh = GameObject.Find("Stickers125"); if (_xSh != null) foreach (MonoBehaviour mb in _xSh.GetComponents<MonoBehaviour>()) mb.enabled = on; }
                else if (f[1] == "town") { t.enabled = on; }
                else if (f[1] == "windows") { var src = on ? t._litNew : t._litOrig; foreach (var kv in src) if (kv.Key != null) kv.Key.sharedMaterials = kv.Value; }
                Debug.Log("S15_X " + f[1] + " " + (on ? "on" : "off")); return;
            }
            if (cmd == "close") { if (t._ui != null) t._ui.CloseDialog(); g.EndCard(); return; }
            Transform at = null;
            if (cmd.StartsWith("near:", StringComparison.Ordinal))
            {
                string w = cmd.Substring(5);
                if (w == "stall") at = t._stall; else if (w == "board") at = t._board;
                else if (w.StartsWith("dog:", StringComparison.Ordinal)) { int n; if (int.TryParse(w.Substring(4), out n) && n >= 1) { int k = 0; foreach (Folk fk in t._folk) if (fk.Dog && fk.T != null && ++k == n) { at = fk.T; break; } } }   // the dog's holder (a still dog has no Dogs125Dog any more)
                else t._people.TryGetValue(w, out at);
            }
            if (at == null) { Debug.Log("S15_TOWN_CMD no target " + cmd); return; }
            Vector3 p = cmd.Contains("stall") || cmd.Contains("board") ? at.position + at.rotation * new Vector3(0f, 0f, cmd.Contains("stall") ? -2.3f : -1.8f) : t.SpotBeside(at);
            p.y = 0f;
            g.Player.Place(p);
            var place = UnityEngine.Object.FindFirstObjectByType<Steam15Place>(); if (place != null) place.SnapHeight(p);   // ART-J
            Debug.Log("S15_NEAR " + cmd + " player " + p.x.ToString("F1", CultureInfo.InvariantCulture) + " " + p.z.ToString("F1", CultureInfo.InvariantCulture));
        }
    }
}
