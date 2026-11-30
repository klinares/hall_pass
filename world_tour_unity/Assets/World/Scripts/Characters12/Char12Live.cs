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
            return stars + dogs;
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
