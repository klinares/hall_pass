using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Meta;
using WorldTour.World.Wardrobe;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: the hook for the slice scene (Place_Coffee12). Drop the prefab Art12/Characters/Prefabs/SliceCast12 into the scene and move its child spots:
    /// "Cast_Star", "Cast_Riff", "Cast_Crew_0", "Cast_Crew_1", "Cast_Crew_2" get the new-look Star, Riff and crew (Crew12_Mint, Crew12_Orange, Crew12_Yellow) at start;
    /// a spot that is missing or switched off gets nobody. With <see cref="dressPlayer"/> / <see cref="dressRiff"/> the game's own player and Riff (PlayerController,
    /// DogFollower) are dressed in the new look instead (their old renderers are hidden; the player follows the saved look as it changes). Nothing else is touched.
    /// </summary>
    public sealed class SliceCast : MonoBehaviour
    {
        public GameObject star, riff;
        public GameObject[] crew = new GameObject[0];
        [Tooltip("Dress the game's player (PlayerController) in the new look, following her saved look.")]
        public bool dressPlayer;
        [Tooltip("Dress the game's Riff (DogFollower) in the new look.")]
        public bool dressRiff;
        public Rest12 humanRest, riffRest;
        public Material material;

        public readonly List<GameObject> Spawned = new List<GameObject>();

        void Start()
        {
            Spawn("Cast_Star", star);
            Spawn("Cast_Riff", riff);
            for (int i = 0; i < crew.Length; i++) Spawn("Cast_Crew_" + i, crew[i]);
            if (dressPlayer) { var pc = FindFirstObjectByType<PlayerController>(); if (pc != null) Char12Dresser.Dress(pc.gameObject, Char12Body.Kind.Human, humanRest, material); }
            if (dressRiff) { var d = FindFirstObjectByType<DogFollower>(); if (d != null) Char12Dresser.Dress(d.gameObject, Char12Body.Kind.Dog, riffRest, material); }
            Debug.Log("WT_C12_CAST spawned=" + Spawned.Count + " player=" + dressPlayer + " riff=" + dressRiff);
        }

        void Spawn(string spot, GameObject prefab)
        {
            Transform t = transform.Find(spot);
            if (t == null || prefab == null || !t.gameObject.activeSelf) return;
            GameObject g = Instantiate(prefab, t.position, t.rotation);
            g.name = prefab.name;
            Spawned.Add(g);
        }
    }
}
