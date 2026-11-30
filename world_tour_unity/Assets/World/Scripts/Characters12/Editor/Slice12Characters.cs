// Phase 12.0 (CHAR12): the hook ENV12's Slice12CoffeeBuilder calls after it has made Place_Coffee12, so the characters stay CHAR12's code.
//   WorldTour.World.Characters12.EditorTools.Slice12Characters.Apply(UnityEngine.SceneManagement.Scene scene)
// It dresses the scene's own character roots in the new look, in place (no prefab swapped, so ENV12's ContactShadow12 children and the light probes keep working):
//   "Player"  -> the Star under it gets a Char12Dresser (follows her saved look; the old body, face decal and wardrobe parts are hidden at run time, a guitar stays)
//   "Riff"    -> Char12Dresser (dog)
//   "Crew_1".."Crew_3" -> the crew figure under each gets a Char12Dresser with its slice look (mint, orange, yellow)
// Needs the character assets (Char12Builder.BuildAll); without them it logs a warning and changes nothing. Marks the scene dirty; the caller saves it.
// 12.1: the dresser reshapes each rig at run time (the Star to an 11-year-old, the crew to adults, Riff to Bellatrix's size) and the dog follows the saved dog look.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.Core.Meta;

namespace WorldTour.World.Characters12.EditorTools
{
    public static class Slice12Characters
    {
        public static readonly Look12[] CrewLooks =
        {
            new Look12 { top = "top:hoodie", topColor = 11, bottom = "bottom:cargo", bottomColor = 22, shoes = "shoes:sneakers", shoesColor = 20, hair = "hair:fringe", hairColor = AvatarCatalogue.Black, hat = "hat:cap", hatColor = 12, face = "face:bigsmile", skin = 4 },
            new Look12 { top = "top:zipjacket", topColor = 6, bottom = "bottom:jeans", bottomColor = 2, shoes = "shoes:boots", shoesColor = AvatarCatalogue.Brown, hair = "hair:curls", hairColor = AvatarCatalogue.Brown, face = "face:smile", skin = 6 },
            new Look12 { top = "top:sweater", topColor = 7, bottom = "bottom:skirt", bottomColor = 2, bottomPattern = 4, shoes = "shoes:flats", shoesColor = AvatarCatalogue.Black, hair = "hair:bun", hairColor = AvatarCatalogue.Black, face = "face:happy", skin = 2 },
        };

        public static void Apply(Scene scene)
        {
            var human = AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.HumanRestPath);
            var dog = AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.RiffRestPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Char12Builder.MatPath);
            if (human == null || dog == null || mat == null) { Debug.LogWarning("WT_C12_SLICE skipped: run Char12Builder.BuildAll first (rest poses or Char12.mat missing)"); return; }
            int n = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    string nm = t.name;
                    if (nm == "Player") n += Dress(Rig(t), Char12Body.Kind.Human, human, mat, true, new Look12()) ? 1 : 0;
                    else if (nm == "Riff") n += Dress(DogRoot(t), Char12Body.Kind.Dog, dog, mat, true, Char12Builder.StarDefault()) ? 1 : 0;
                    else if (nm == "Crew_1" || nm == "Crew_2" || nm == "Crew_3")
                    {
                        int k = nm[5] - '1';
                        var cr = AssetDatabase.LoadAssetAtPath<Rest12>(Char12Builder.RestPath(Char12Builder.CrewBodies[k]));
                        n += Dress(Rig(t), Char12Body.Kind.Human, cr != null ? cr : human, mat, false, CrewLooks[k]) ? 1 : 0;
                    }
                }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("WT_C12_SLICE dressed=" + n + " scene=" + scene.path);
        }

        /// <summary>The object under <paramref name="t"/> (or itself) that holds a humanoid rig: the one with an Animator and a "hips" bone below it.</summary>
        static GameObject Rig(Transform t)
        {
            foreach (Animator a in t.GetComponentsInChildren<Animator>(true))
                foreach (Transform b in a.GetComponentsInChildren<Transform>(true))
                    if (b.name == "hips") return a.gameObject;
            return null;
        }

        static GameObject DogRoot(Transform t)
        {
            var d = t.GetComponentInChildren<DogFollower>(true);
            return d != null ? d.gameObject : null;
        }

        static bool Dress(GameObject g, Char12Body.Kind kind, Rest12 rest, Material mat, bool follow, Look12 look)
        {
            if (g == null) return false;
            var d = g.GetComponent<Char12Dresser>();
            if (d == null) d = Undo.AddComponent<Char12Dresser>(g);
            d.kind = kind; d.rest = rest; d.material = mat; d.followPlayer = follow; d.look = look;
            EditorUtility.SetDirty(d);
            return true;
        }
    }
}
