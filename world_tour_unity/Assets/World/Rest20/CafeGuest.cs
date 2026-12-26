using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World.Characters12;

namespace WorldTour.World.Rest20
{
    /// <summary>
    /// POL34: the cafe's guest is a person, not the grey-box loop's coloured block. The block stays as what the room moves and measures (unseen); a copy of a person
    /// already standing in the room (the cook), on one of the crew's adult bodies and in one of the crew's looks, follows it. No new asset. With no person to copy
    /// (the new characters off) the block stays as it was. Off: <see cref="On"/> = false.
    /// </summary>
    public sealed class CafeGuest : MonoBehaviour
    {
        public static bool On = true;
        /// <summary>The block's middle stands this high over the floor (Rest20Room).</summary>
        public const float BoxLift = 0.9f;

        Transform _box;
        Vector3 _face;
        Animator _anim;
        Char12Body _body;

        public Char12Body Body { get { return _body; } }

        /// <summary>Which of <paramref name="count"/> things the guest number <paramref name="guest"/> takes; neighbours differ.</summary>
        public static int Pick(int guest, int count, int step) { return count <= 0 ? 0 : ((guest * step + 1) % count + count) % count; }

        /// <summary>Puts a person on the block; <paramref name="face"/> is where the guest looks when standing. Null (the block kept) when off or nobody to copy.</summary>
        public static CafeGuest Dress(GameObject box, int guest, Scene scene, Vector3 face)
        {
            if (!On || box == null || !scene.IsValid()) return null;
            Char12Body from = Someone(scene);
            if (from == null) return null;
            var holder = new GameObject("CafeGuest");
            SceneManager.MoveGameObjectToScene(holder, scene);
            holder.SetActive(false);   // so the copy wakes with its own body and look already set
            Vector3 p = box.transform.position; p.y -= BoxLift;
            holder.transform.position = p;
            GameObject go = Instantiate(from.gameObject, holder.transform);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            var body = go.GetComponent<Char12Body>();
            Char12LiveSet set = Char12Live.Set;
            if (set != null && set.crew != null && set.crew.Length > 0 && set.crew[Pick(guest, set.crew.Length, 1)] != null) body.rest = set.crew[Pick(guest, set.crew.Length, 1)];
            Look12[] looks = Char12Live.CrewLooks;
            body.look = looks[Pick(guest, looks.Length, 3)];
            body.queued = false; body.shareMesh = false; body.guitar = false;
            var g = holder.AddComponent<CafeGuest>();
            g._box = box.transform; g._face = face; g._body = body;
            holder.SetActive(true);
            g._anim = go.GetComponentInChildren<Animator>();
            var r = box.GetComponent<Renderer>(); if (r != null) r.enabled = false;
            Debug.Log("WT_POL34_GUEST n=" + guest + " rest=" + (body.rest != null ? body.rest.name : "none"));
            return g;
        }

        /// <summary>A person standing in the scene who is not her.</summary>
        static Char12Body Someone(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Char12Body b in root.GetComponentsInChildren<Char12Body>(false))
                    if (b.kind == Char12Body.Kind.Human && b.GetComponent<Char12Dresser>() == null && b.GetComponentInParent<PlayerController>() == null && b.GetComponentInParent<CafeGuest>() == null) return b;
            return null;
        }

        void Update()   // before the body's late update, so its planted feet see where she is now
        {
            if (_box == null) { Destroy(gameObject); return; }
            Vector3 to = _box.position; to.y -= BoxLift;
            Vector3 step = to - transform.position; step.y = 0f;
            bool walking = step.sqrMagnitude > 1e-6f;
            transform.position = to;
            Vector3 look = walking ? step : _face - to; look.y = 0f;
            if (look.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), 1f - Mathf.Exp(-9f * Time.deltaTime));
            if (_anim != null && _anim.isActiveAndEnabled) AnimSafe.Float(_anim, "Speed", walking ? 2f : 0f);
        }
    }
}
