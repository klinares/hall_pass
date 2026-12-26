using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: puts a new-look body on a live rig (the game's player or Riff) and hides the rig's old renderers (KayKit body parts, face decal, wardrobe parts),
    /// except anything named Blob or Shadow (12.0 also kept the old guitar; 12.1 draws its own). It re-hides when the rig's hierarchy changes (the old wardrobe adds parts on every look change) and follows
    /// the player's saved look (StarWardrobe.AppliedAvatar).
    /// Phase 12.1: first it reshapes the rig to the rest's body (bones moved to the body's proportions, the Animator given the reshaped humanoid avatar; the dog's
    /// model scaled), so the Star stands as an 11-year-old and Bellatrix at a shepherd's size. A dog that follows the player wears her saved dog look, and gets
    /// <see cref="Bella12Pose"/> (sit and look up at the Star, mouth open). A person who follows the player shows her guitar when the live wardrobe does.
    /// Phase 12 (LIVE12): on the player's Star it is the wardrobe's <see cref="IStarBody"/> (<see cref="StarWardrobe.NewBody"/>), so whatever reads her look
    /// (the catalogue sweep's checks) reads the new body. The live game puts it on the player and her dog in every scene at build time when the new characters
    /// are on (BuildWeb.Char12Default, Assets/Editor/BuildWebChar12.cs).
    /// </summary>
    public sealed class Char12Dresser : MonoBehaviour, IStarBody
    {
        [Tooltip("Set in a scene (Slice12Characters.Apply): what to build at start. Dress() sets these from code.")]
        public Char12Body.Kind kind = Char12Body.Kind.Human;
        public Rest12 rest;
        public Material material;
        [Tooltip("Follow the game's saved look (the player). Otherwise the look below is worn (crew).")]
        public bool followPlayer;
        public Look12 look = new Look12();
        [Tooltip("12.3 polish (POLA): build in Char12Queue's turn (one queued body a frame, after the Star's), as the venues' crew do.")]
        public bool queued;

        /// <summary>ART-L: a new saved look re-hides the old rig's parts at once. The wardrobe rebuilds them with the same count, so the count check below missed them (rings round her in the try-on). Off: false.</summary>
        public static bool HideNewParts = true;

        Char12Body _body;
        StarWardrobe _live;
        AvatarLook _last;
        int _count = -1, _seek, _sceneAt;
        bool _baker;   // POL34: she is in the bakery
        bool _told;
        readonly List<Renderer> _rs = new List<Renderer>(128);

        public Char12Body Body { get { return _body; } }

        // phase 12 (LIVE12): the wardrobe's adapter (people only)
        Renderer IStarBody.BodyRenderer { get { return _body != null ? _body.Renderer : null; } }
        bool IStarBody.BodyBuilt { get { return _body != null && _body.IsBuilt && (_live == null || ReferenceEquals(_live.AppliedAvatar, _last)); } }
        AvatarLook IStarBody.BodyLook { get { return _body != null ? _body.Applied : null; } }

        void OnDestroy()
        {
            if (_live != null && ReferenceEquals(_live.NewBody, this)) _live.NewBody = null;
        }

        public static Char12Body Dress(GameObject rig, Char12Body.Kind kind, Rest12 rest, Material mat)
        {
            if (rig == null || rest == null) return null;
            var d = rig.GetComponent<Char12Dresser>();
            if (d == null) d = rig.AddComponent<Char12Dresser>();
            d.kind = kind; d.rest = rest; d.material = mat; d.followPlayer = true;
            d.Make();
            return d._body;
        }

        void Start() { Make(); }

        void Make()
        {
            if (_body != null || rest == null) return;
            // phase 12 (FIN12): a live dog rig (Riff.prefab) still has its armature clips when it is dressed. Bella12Pose drops them in its Awake, and taking the
            // controller away rebinds the Animator, which writes back the bone positions it captured on load: added after the reshape, that undid it (in live play
            // Bellatrix stood on the old riff's skeleton under her new skin: thin tube legs with balls at the joints, the tail a stub). Drop the clips FIRST, as
            // Char12Builder does for the Riff12 prefab, then reshape.
            if (kind == Char12Body.Kind.Dog)
                foreach (var an in GetComponentsInChildren<Animator>(true))
                    if (an.runtimeAnimatorController != null) an.runtimeAnimatorController = null;
            rest.Reshape(transform);
            _body = gameObject.GetComponent<Char12Body>();
            if (_body == null) _body = gameObject.AddComponent<Char12Body>();
            _body.kind = kind;
            _body.rest = rest;
            _body.material = material;
            _body.look = look;
            _body.queued = queued;   // 12.3 polish (POLA)
            if (kind == Char12Body.Kind.Dog)
            {
                _body.bounds = new Bounds(new Vector3(0.05f, 0.5f, 0f), new Vector3(1.4f, 1.4f, 2.0f));
                if (GetComponent<Bella12Pose>() == null && GetComponent<DogFollower>() != null) gameObject.AddComponent<Bella12Pose>();
            }
            _body.Apply(look.ToAvatar());
        }

        void LateUpdate()
        {
            if (followPlayer && _live == null && (_seek++ % 5) == 0)   // LIVE12: every 5th frame (was 30): the live scenes add her StarWardrobe a frame or two after load, and her saved look should not wait half a second
            {
                _live = GetComponentInParent<StarWardrobe>();
                if (_live == null) { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) _live = pc.GetComponent<StarWardrobe>(); }
            }
            if (_live != null && kind == Char12Body.Kind.Human && _body != null && !ReferenceEquals(_live.NewBody, this)) _live.NewBody = this;   // LIVE12
            // POL34: she is carried into the bakery from the town (her own scene is then DontDestroyOnLoad), so it is the active scene that says where she is
            if (followPlayer && kind == Char12Body.Kind.Human && SceneManager.GetActiveScene().handle != _sceneAt)
            {
                _sceneAt = SceneManager.GetActiveScene().handle;
                bool baker = BakerOutfit.On && SceneManager.GetActiveScene().name == BakerOutfit.Scene;
                if (baker != _baker) { _baker = baker; _last = null; }
            }
            if (_live != null && _live.AppliedAvatar != null && !ReferenceEquals(_live.AppliedAvatar, _last) && _body != null)
            {
                _last = _live.AppliedAvatar;
                _body.Apply(_baker ? BakerOutfit.For(_last, BakerOutfit.Scene) : _last);   // POL34
                if (_baker) Debug.Log("WT_POL34_BAKER worn");
                if (HideNewParts) _count = -1;   // ART-L
            }
            if (_live != null && _body != null && kind == Char12Body.Kind.Human && _body.guitar != _live.GuitarShown) _body.ShowGuitar(_live.GuitarShown);
            if (!_told && followPlayer && _body != null && _body.IsBuilt && (_live == null || _last != null))
            {
                // LIVE12: the browser suites read which body draws her and Bellatrix (once, when the saved look is on)
                _told = true;
                SkinnedMeshRenderer smr = _body.Renderer;
                Shader sh = smr != null && smr.sharedMaterial != null ? smr.sharedMaterial.shader : null;
                Debug.Log("WT_CHAR12_LIVE who=" + (kind == Char12Body.Kind.Dog ? "dog" : "star") + " rig=" + name.Replace(' ', '_') + " body=" + (smr != null ? smr.name : "none")
                    + " verts=" + _body.Vertices + " mat=" + (smr != null && smr.sharedMaterial != null ? smr.sharedMaterial.name : "none") + " shader=" + (sh != null && sh.isSupported ? "ok" : "bad")
                    + " look=" + (_last != null ? (kind == Char12Body.Kind.Dog ? (_last.Dog != null ? _last.Dog.Id : "none") : _last.Top.Id + "," + _last.Hair.Id + ",hc" + _last.HairColor) : "default"));
            }
            int n = transform.hierarchyCount;
            if (n == _count) return;
            _count = n;
            _rs.Clear();
            GetComponentsInChildren(true, _rs);
            foreach (Renderer r in _rs)
            {
                if ((_body != null && r == _body.Renderer) || r.name == "Body12") continue;
                if (r.name.Contains("Blob") || r.name.Contains("Shadow")) continue;   // 12.1: the guitar is drawn in the new mesh now, so the old one hides too
                r.enabled = false;
            }
        }

        bool Under(Transform t, string name)
        {
            for (; t != null && t != transform; t = t.parent) if (t.name == name) return true;
            return false;
        }
    }
}
