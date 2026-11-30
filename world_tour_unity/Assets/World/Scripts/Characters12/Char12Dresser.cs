using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: puts a new-look body on a live rig (the game's player or Riff) and hides the rig's old renderers (KayKit body parts, face decal, wardrobe parts),
    /// except a guitar and anything named Blob or Shadow. It re-hides when the rig's hierarchy changes (the old wardrobe adds parts on every look change) and follows
    /// the player's saved look (StarWardrobe.AppliedAvatar).
    /// </summary>
    public sealed class Char12Dresser : MonoBehaviour
    {
        [Tooltip("Set in a scene (Slice12Characters.Apply): what to build at start. Dress() sets these from code.")]
        public Char12Body.Kind kind = Char12Body.Kind.Human;
        public Rest12 rest;
        public Material material;
        [Tooltip("Follow the game's saved look (the player). Otherwise the look below is worn (crew).")]
        public bool followPlayer;
        public Look12 look = new Look12();

        Char12Body _body;
        StarWardrobe _live;
        AvatarLook _last;
        int _count = -1, _seek;
        readonly List<Renderer> _rs = new List<Renderer>(128);

        public Char12Body Body { get { return _body; } }

        public static Char12Body Dress(GameObject rig, Char12Body.Kind kind, Rest12 rest, Material mat)
        {
            if (rig == null || rest == null) return null;
            var d = rig.GetComponent<Char12Dresser>();
            if (d == null) d = rig.AddComponent<Char12Dresser>();
            d.kind = kind; d.rest = rest; d.material = mat; d.followPlayer = kind == Char12Body.Kind.Human;
            d.Make();
            return d._body;
        }

        void Start() { Make(); }

        void Make()
        {
            if (_body != null || rest == null) return;
            _body = gameObject.GetComponent<Char12Body>();
            if (_body == null) _body = gameObject.AddComponent<Char12Body>();
            _body.kind = kind;
            _body.rest = rest;
            _body.material = material;
            _body.look = look;
            if (kind == Char12Body.Kind.Dog) _body.bounds = new Bounds(new Vector3(0.07f, 0.55f, 0f), new Vector3(1.6f, 1.6f, 2.2f));
            if (kind == Char12Body.Kind.Human) _body.Apply(look.ToAvatar()); else _body.Rebuild();
        }

        void LateUpdate()
        {
            if (followPlayer && _live == null && (_seek++ % 30) == 0)
            {
                _live = GetComponentInParent<StarWardrobe>();
                if (_live == null) { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) _live = pc.GetComponent<StarWardrobe>(); }
            }
            if (_live != null && _live.AppliedAvatar != null && !ReferenceEquals(_live.AppliedAvatar, _last) && _body != null)
            {
                _last = _live.AppliedAvatar;
                _body.Apply(_last);
            }
            int n = transform.hierarchyCount;
            if (n == _count) return;
            _count = n;
            _rs.Clear();
            GetComponentsInChildren(true, _rs);
            foreach (Renderer r in _rs)
            {
                if ((_body != null && r == _body.Renderer) || r.name == "Body12") continue;
                if (r.name.Contains("Blob") || r.name.Contains("Shadow") || Under(r.transform, "Guitar")) continue;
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
