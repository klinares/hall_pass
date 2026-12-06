using UnityEngine;
using WorldTour.World.Gremlins;

namespace WorldTour.World.Gremlins13
{
    /// <summary>
    /// Stage 13 (BATTLE13): one gremlin's body in a battle. The real look is GREMSET's prefab (Resources "Grem13/grem13_fuzz|wire_s|m|l" or "Grem13/grem13_boss_&lt;venue&gt;", a
    /// <see cref="Gremlin13Look"/>); it already shrinks on a hit, so the root is never scaled. If a prefab is missing the Gremlin12 stand-in (resized and without the Santa hat) takes its
    /// place and one line says so (<c>WT_GREM13 fallback</c>). Everything the battle and the hunt need goes through here, so they do not care which one it is.
    /// </summary>
    public sealed class G13Body
    {
        public const string PrefabDir = "Grem13/";

        public readonly GameObject Go;
        readonly Gremlin13Look _look;
        readonly Gremlin12Actor _old;
        bool _gone;

        G13Body(GameObject go, Gremlin13Look look, Gremlin12Actor old) { Go = go; _look = look; _old = old; }

        /// <summary>Whether the real look is in use (false: the stand-in).</summary>
        public bool Real { get { return _look != null; } }
        public Transform transform { get { return Go.transform; } }
        public GameObject gameObject { get { return Go; } }
        public Vector3 Position { get { return Go.transform.position; } }
        public bool Gone { get { return _gone || (_old != null && _old.Gone); } }

        public static string PrefabName(bool boss, string venue, bool wire, G13Size size)
        {
            if (boss) return PrefabDir + "grem13_boss_" + venue;
            return PrefabDir + "grem13_" + (wire ? "wire" : "fuzz") + "_" + (size == G13Size.Small ? "s" : size == G13Size.Medium ? "m" : "l");
        }

        /// <summary>Makes the body at a ground point facing <paramref name="yaw"/> degrees; <paramref name="standInScale"/> is only for the fallback.</summary>
        public static G13Body Create(bool boss, string venue, bool wire, G13Size size, int color, Vector3 at, float yaw, Transform parent, float standInScale)
        {
            string name = PrefabName(boss, venue, wire, size);
            GameObject prefab = Resources.Load<GameObject>(name);
            if (prefab != null)
            {
                GameObject go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), parent);
                go.name = "Gremlin13_" + (boss ? venue : (wire ? "wire" : "fuzz"));
                Gremlin13Look look = go.GetComponent<Gremlin13Look>();
                if (look != null)
                {
                    look.SetColorIndex(color);
                    look.Idle();
                    return new G13Body(go, look, null);
                }
                Object.Destroy(go);
            }
            Debug.Log("WT_GREM13 fallback prefab=" + name + " (stand-in look)");
            Gremlin12Actor a = Gremlin12Actor.Spawn(1 + (color % 6), at, parent);
            a.transform.localScale = Vector3.one * standInScale;
            a.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Gremlin12Look l12 = a.GetComponentInChildren<Gremlin12Look>(true);
            if (l12 != null && l12.hat != null) l12.hat.gameObject.SetActive(false);
            return new G13Body(a.gameObject, null, a);
        }

        public void LookAt(Transform t) { if (_look != null) _look.lookAt = t; else if (_old != null) _old.LookAt(t); }
        public void Bounce() { if (_gone) return; if (_look != null) _look.Bounce(); else if (_old != null) _old.Bounce(); }
        public void Hit(float strength) { if (_gone) return; if (_look != null) _look.Hit(strength); else if (_old != null) _old.Hit(strength); }
        public void Cheeky() { if (_gone) return; if (_look != null) _look.Cheeky(); else if (_old != null) _old.Cheeky(); }

        /// <summary>The bark: it is stunned for a moment (the real look shows its dizzy or static face; the stand-in just wobbles).</summary>
        public void Stun() { if (_gone) return; if (_look != null) _look.Stun(); else if (_old != null) _old.Cheeky(); }

        /// <summary>A boss ducks out of sight (true) and comes back (false). Only the real look has the move.</summary>
        public void Hide(bool on) { if (_look != null) _look.Hide(on); }

        /// <summary>It is beaten: confetti and gone.</summary>
        public void Pop()
        {
            if (_gone) return;
            _gone = true;
            if (_look != null) _look.Pop(); else if (_old != null) _old.Pop();
        }
    }
}
