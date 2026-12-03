using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12 (LIVE12): the new characters in live play. When the build carries a <see cref="Char12LiveSet"/> (only when BuildWeb.Char12Default is on),
    /// every scene that loads gets, before its first Start: a <see cref="Char12Dresser"/> on the player's Star rig (the PlayerController's Animator with a
    /// "hips" bone; Rest12_Human, follows her saved look through StarWardrobe.AppliedAvatar) and a dog Char12Dresser on the DogFollower that follows her
    /// (Rest12_Riff, her saved dog look, Bella12Pose), exactly what Slice12Characters.Apply put in the 12.0 slice scene; plus the 1.50 m Star's click marker
    /// and follow distance. Rigs that already wear a new body (a dresser or a Char12Body: the slice, the town's dogs) are left alone. Without the set nothing
    /// happens: the live game as it was. Logs WT_CHAR12_LIVE_DRESS scene= star= dog= once per scene.
    /// </summary>
    public static class Char12Live
    {
        static Char12LiveSet s_Set;

        /// <summary>The set the build carries, or null (the new characters are off).</summary>
        public static Char12LiveSet Set { get { return s_Set; } }

        // no static reset: a preloaded asset may be enabled before the SubsystemRegistration callbacks run, and in the Editor Use is never called
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
            if (s_Set == null && !Application.isEditor)   // the preloaded set, if its OnEnable came before this class was ready
                foreach (Char12LiveSet x in Resources.FindObjectsOfTypeAll<Char12LiveSet>())
                    if (x.human != null && x.dog != null && x.material != null) { Use(x); break; }
        }

        /// <summary>Switches the new characters on for this run (the preloaded set's OnEnable) and dresses what is already loaded.</summary>
        public static void Use(Char12LiveSet set)
        {
            if (set == null || s_Set == set) return;
            s_Set = set;
            for (int i = 0; i < SceneManager.sceneCount; i++) { Scene sc = SceneManager.GetSceneAt(i); if (sc.isLoaded) Dress(sc, set); }
        }

        static void OnLoaded(Scene scene, LoadSceneMode mode) { if (s_Set != null) Dress(scene, s_Set); }

        /// <summary>Dresses the scene's player Star(s) and her following dog(s). Returns how many it dressed.</summary>
        public static int Dress(Scene scene, Char12LiveSet set)
        {
            int stars = 0, dogs = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PlayerController pc in root.GetComponentsInChildren<PlayerController>(true))
                {
                    GameObject rig = RigOf(pc);
                    if (rig == null) continue;
                    pc.markerSize = set.markerSize;
                    if (rig.GetComponent<Char12Dresser>() != null || rig.GetComponent<Char12Body>() != null) continue;
                    Put(rig, Char12Body.Kind.Human, set.human, set.material);
                    stars++;
                }
                foreach (DogFollower d in root.GetComponentsInChildren<DogFollower>(true))
                {
                    // only HER dog: the one following the player (the town's run dogs are Riff prefabs too, following no one, already new bodies)
                    if (d.target == null || d.target.GetComponentInParent<PlayerController>() == null) continue;
                    if (d.GetComponentInChildren<Char12Body>(true) != null || d.GetComponent<Char12Dresser>() != null) continue;
                    d.followDistance = set.dogFollow;
                    Put(d.gameObject, Char12Body.Kind.Dog, set.dog, set.material);
                    dogs++;
                }
            }
            if (stars + dogs > 0) Debug.Log("WT_CHAR12_LIVE_DRESS scene=" + scene.name + " star=" + stars + " dog=" + dogs);
            int crew = DressCrew(scene, set);
            return stars + dogs + crew;
        }

        // ---------------------------------------------------------------- 12.3 polish (POLA): the venues' crew

        /// <summary>
        /// 12.3 polish (POLA): the crew's looks: working clothes in the catalogue's ids and palette colours (stage hands, a sound tech, a manager, a runner). Each
        /// venue takes three in a row from its own starting point, so the same face is never twice in one place and neighbouring venues differ.
        /// </summary>
        public static readonly Look12[] CrewLooks =
        {
            new Look12 { top = "top:hoodie", topColor = 11, bottom = "bottom:cargo", bottomColor = 22, shoes = "shoes:sneakers", shoesColor = 20, hair = "hair:fringe", hairColor = 23, hat = "hat:cap", hatColor = 12, face = "face:bigsmile", skin = 4 },
            new Look12 { top = "top:zipjacket", topColor = 6, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:boots", shoesColor = 19, hair = "hair:curls", hairColor = 19, face = "face:smile", skin = 6 },
            new Look12 { top = "top:sweater", topColor = 7, bottom = "bottom:pleated", bottomColor = 2, shoes = "shoes:flats", shoesColor = 23, hair = "hair:bun", hairColor = 23, face = "face:happy", skin = 2, glasses = "glasses:round", glassesColor = 18 },
            new Look12 { top = "top:polo", topColor = 13, bottom = "bottom:joggers", bottomColor = 22, shoes = "shoes:hightops", shoesColor = 14, hair = "hair:spikes", hairColor = 20, face = "face:bigsmile", skin = 5 },
            new Look12 { top = "top:vest", topColor = 3, bottom = "bottom:jeans", bottomColor = 22, shoes = "shoes:boots", shoesColor = 23, hair = "hair:ponytail", hairColor = 18, hat = "hat:beret", hatColor = 2, face = "face:smile", skin = 1 },
            new Look12 { top = "top:tee", topColor = 23, bottom = "bottom:cargo", bottomColor = 8, shoes = "shoes:sneakers", shoesColor = 22, hair = "hair:curls", hairColor = 23, hat = "hat:cap", hatColor = 4, face = "face:smile", skin = 7, bag = "bag:waistbag", bagColor = 23 },
            new Look12 { top = "top:cardigan", topColor = 9, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:flats", shoesColor = 19, hair = "hair:bob", hairColor = 19, face = "face:happy", skin = 3, glasses = "glasses:square", glassesColor = 23 },
            new Look12 { top = "top:raincoat", topColor = 12, bottom = "bottom:joggers", bottomColor = 2, shoes = "shoes:boots", shoesColor = 19, hair = "hair:fringe", hairColor = 22, face = "face:bigsmile", skin = 0 },
            new Look12 { top = "top:sweatshirt", topColor = 16, bottom = "bottom:cargo", bottomColor = 22, shoes = "shoes:hightops", shoesColor = 23, hair = "hair:pigtails", hairColor = 23, face = "face:freckles", skin = 2 },
            new Look12 { top = "top:hoodie", topColor = 4, bottom = "bottom:jeans", bottomColor = 22, shoes = "shoes:sneakers", shoesColor = 14, hair = "hair:spikes", hairColor = 19, face = "face:smile", skin = 6, glasses = "glasses:round", glassesColor = 23 },
        };

        /// <summary>
        /// 12.3 polish (POLA): the crew (the scene's Crew_1..Crew_3, the old KayKit rigs WorldGame talks to) put on new adult bodies, like the Star: a
        /// <see cref="Char12Dresser"/> on each rig (reshaped to the rest, old renderers hidden, the Animator and its Talk clip kept), queued so they build one a frame
        /// after hers. A Crew_n that already holds a new body is left alone. Logs WT_CHAR12_CREW scene= n= once per scene when any were dressed.
        /// </summary>
        static int DressCrew(Scene scene, Char12LiveSet set)
        {
            if (set.crew == null || set.crew.Length == 0) return 0;
            int off = 0;
            foreach (char ch in scene.name) off += ch;
            int n = 0;
            var who = new System.Text.StringBuilder();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string nm = t.name;
                    if (nm.Length != 6 || !nm.StartsWith("Crew_") || nm[5] < '1' || nm[5] > '3') continue;
                    int k = nm[5] - '1';
                    if (t.GetComponentInChildren<Char12Body>(true) != null || t.GetComponentInChildren<Char12Dresser>(true) != null) continue;
                    GameObject rig = null;
                    foreach (Animator a in t.GetComponentsInChildren<Animator>(true))
                        if (HasHips(a.transform)) { rig = a.gameObject; break; }
                    if (rig == null) continue;
                    Rest12 rest = set.crew[(k + off) % set.crew.Length];
                    if (rest == null) continue;
                    var d = rig.AddComponent<Char12Dresser>();
                    d.kind = Char12Body.Kind.Human; d.rest = rest; d.material = set.material; d.followPlayer = false; d.queued = true;
                    d.look = CrewLooks[(off * 3 + k) % CrewLooks.Length];
                    Vector3 at = rig.transform.position;   // where they stand (x:z), for the suites' crew close-ups
                    who.Append(' ').Append(nm).Append('=').Append(rest.name).Append('@').Append(at.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)).Append(':').Append(at.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
                    n++;
                }
            if (n > 0) Debug.Log("WT_CHAR12_CREW scene=" + scene.name + " n=" + n + who);
            return n;
        }

        static GameObject RigOf(PlayerController pc)
        {
            if (pc.animator != null && HasHips(pc.animator.transform)) return pc.animator.gameObject;
            foreach (Animator a in pc.GetComponentsInChildren<Animator>(true))
                if (HasHips(a.transform)) return a.gameObject;
            return null;
        }

        static bool HasHips(Transform t)
        {
            foreach (Transform b in t.GetComponentsInChildren<Transform>(true)) if (b.name == "hips") return true;
            return false;
        }

        static void Put(GameObject g, Char12Body.Kind kind, Rest12 rest, Material mat)
        {
            // added on an inactive holder would wait; the rigs are active scene objects, so Awake runs now and Start before the scene's first frame
            var d = g.AddComponent<Char12Dresser>();
            d.kind = kind; d.rest = rest; d.material = mat; d.followPlayer = true;
            d.look = kind == Char12Body.Kind.Dog ? new Look12 { dog = "dog:none" } : new Look12();
        }
    }
}
