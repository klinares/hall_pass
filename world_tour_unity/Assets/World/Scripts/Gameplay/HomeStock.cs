using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.World;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// The things the Home scene hands to HomeGame: the prefab of every piece (by id, built by InteriorHomeBuilder), the see-through green, red and yellow
    /// materials for the ghost and the footprint plate, and the plate itself. Only references: scene unload frees them.
    /// </summary>
    public sealed class HomeStock : MonoBehaviour
    {
        public HomePrefab[] pieces = new HomePrefab[0];
        public Material ok, bad, pick;
        public GameObject plate;

        Dictionary<string, GameObject> _map;

        /// <summary>Stage 12X gremlins: where a special piece's own prefab lives (Resources/HomeSpecial/furn_tree_topper.prefab, the art worker's star topper). Missing: <see cref="Fallback"/> is a gold star of cubes.</summary>
        public const string SpecialDir = "HomeSpecial/";
        readonly Dictionary<string, GameObject> _special = new Dictionary<string, GameObject>();

        GameObject Special(string id)
        {
            GameObject g;
            if (_special.TryGetValue(id, out g) && g != null) return g;
            g = Resources.Load<GameObject>(SpecialDir + id.Replace(':', '_'));
            if (g == null) g = Fallback(id);
            if (g != null) _special[id] = g;
            return g;
        }

        /// <summary>A plain gold star (two crossed cubes on a little cone-free base) that stands in for a special piece with no prefab yet: a template far below the room that Instantiate copies.</summary>
        GameObject Fallback(string id)
        {
            if (id != WorldTour.Core.Meta.HomeCatalogue.TreeTopperId) return null;
            Material donor = null;
            foreach (HomePrefab p in pieces)
            {
                if (p.prefab == null) continue;
                Renderer r = p.prefab.GetComponentInChildren<Renderer>(true);
                if (r != null && r.sharedMaterial != null) { donor = r.sharedMaterial; break; }
            }
            var root = new GameObject("furn_tree_topper_fallback");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(0f, -1000f, 0f);   // an active template far below the room (Instantiate copies it; HomeGame poses the copy)
            Material gold = null;
            if (donor != null) { gold = new Material(donor) { name = "topper_gold (runtime)" }; if (gold.HasProperty("_BaseColor")) gold.SetColor("_BaseColor", new Color(1f, 0.82f, 0.28f)); if (gold.HasProperty("_Color")) gold.SetColor("_Color", new Color(1f, 0.82f, 0.28f)); }
            for (int i = 0; i < 2; i++)
            {
                GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(root.transform, false);
                c.transform.localPosition = new Vector3(0f, 0.38f, 0f);
                c.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f);
                c.transform.localScale = new Vector3(0.3f, 0.3f, 0.08f);
                if (gold != null) c.GetComponent<Renderer>().sharedMaterial = gold;
            }
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root.transform, false);
            b.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            b.transform.localScale = new Vector3(0.14f, 0.16f, 0.14f);
            if (gold != null) b.GetComponent<Renderer>().sharedMaterial = gold;
            return root;
        }

        public GameObject PrefabOf(string id)
        {
            if (_map == null)
            {
                _map = new Dictionary<string, GameObject>();
                foreach (HomePrefab p in pieces) if (p.prefab != null) _map[p.id] = p.prefab;
            }
            GameObject g;
            if (id != null && _map.TryGetValue(id, out g)) return g;
            return id != null && id.StartsWith("furn:", StringComparison.Ordinal) ? Special(id) : null;
        }
    }
}
