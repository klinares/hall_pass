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

        static Mesh s_Disc;
        /// <summary>DOG16B: the rosette's disc, a 16-sided cylinder (diameter 1, height 2) made in code, no collider.</summary>
        static Mesh RosetteDisc()
        {
            if (s_Disc != null) return s_Disc;
            const int n = 16; var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n; int b = v.Count;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f), p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                v.Add(p0 + Vector3.down); v.Add(p0 + Vector3.up); v.Add(p1 + Vector3.up); v.Add(p1 + Vector3.down);
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            for (int cap = 0; cap < 2; cap++)
            {
                float y = cap == 0 ? 1f : -1f; int c = v.Count; v.Add(new Vector3(0f, y, 0f));
                for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f)); }
                for (int i = 0; i < n; i++) { int a = c + 1 + i, b = c + 1 + (i + 1) % n; if (cap == 0) t.AddRange(new[] { c, b, a }); else t.AddRange(new[] { c, a, b }); }
            }
            s_Disc = new Mesh { name = "rosette_disc" }; s_Disc.SetVertices(v); s_Disc.SetTriangles(t, 0); s_Disc.RecalculateNormals();
            return s_Disc;
        }

        /// <summary>A plain gold star (two crossed cubes on a little cone-free base) that stands in for a special piece with no prefab yet: a template far below the room that Instantiate copies.</summary>
        GameObject Fallback(string id)
        {
            bool trophy = id != null && id.StartsWith(WorldTour.Core.Meta.HomeCatalogue.TrophyPrefix, StringComparison.Ordinal);   // 13: the boss trophies share this gold stand-in (a cup of cubes) until the art worker makes their own
            bool rosette = id == WorldTour.Core.Meta.HomeCatalogue.Dog16RosetteId;   // DOG16B: the dog club's wall rosette (a disc and two tails of cubes) until it has art
            if (id != WorldTour.Core.Meta.HomeCatalogue.TreeTopperId && !trophy && !rosette) return null;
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
            if (rosette)
            {
                Material blue = null;
                if (donor != null) { blue = new Material(donor) { name = "rosette_blue (runtime)" }; if (blue.HasProperty("_BaseColor")) blue.SetColor("_BaseColor", new Color(0.30f, 0.52f, 0.80f)); if (blue.HasProperty("_Color")) blue.SetColor("_Color", new Color(0.30f, 0.52f, 0.80f)); }
                GameObject disc = new GameObject("rosette_disc");   // a cylinder mesh in code: CreatePrimitive(Cylinder) adds a CapsuleCollider, which the web build lacks
                disc.AddComponent<MeshFilter>().sharedMesh = RosetteDisc(); disc.AddComponent<MeshRenderer>();
                disc.transform.SetParent(root.transform, false); disc.transform.localPosition = new Vector3(0f, 0.62f, 0f); disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); disc.transform.localScale = new Vector3(0.5f, 0.03f, 0.5f);
                if (gold != null) disc.GetComponent<Renderer>().sharedMaterial = gold;
                for (int t = 0; t < 2; t++)
                {
                    GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(tail.GetComponent<Collider>());
                    tail.transform.SetParent(root.transform, false); tail.transform.localPosition = new Vector3(t == 0 ? -0.1f : 0.1f, 0.2f, 0.02f); tail.transform.localRotation = Quaternion.Euler(0f, 0f, t == 0 ? 8f : -8f); tail.transform.localScale = new Vector3(0.12f, 0.45f, 0.03f);
                    if (blue != null) tail.GetComponent<Renderer>().sharedMaterial = blue;
                }
                return root;
            }
            for (int i = 0; i < (trophy ? 1 : 2); i++)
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

        // ---- 12.4 (HOMEROOM): the new-look pieces. With the switch on (Home12.Active) a regular piece (one of the 55 of HomeCatalogue.All) is looked for first
        // in Resources/Furn12/furn12_<key>.prefab; a missing one falls back to today's map and is logged once (WT_FURN12 missing=<key>).
        readonly Dictionary<string, GameObject> _furn12 = new Dictionary<string, GameObject>();
        static HashSet<string> s_Regular;
        int _furn12Asked, _furn12Hits;
        /// <summary>Where the new pieces live (Resources); a test points it at an empty folder to see the fall-back.</summary>
        public string furn12Dir = Home12.FurnDir;

        /// <summary>How many different regular pieces were asked for while the new look was on, and how many of them came from Furn12 (the WT_HOME12 log).</summary>
        public int Furn12Asked { get { return _furn12Asked; } }
        public int Furn12Hits { get { return _furn12Hits; } }

        static bool IsRegular(string id)
        {
            if (s_Regular == null)
            {
                s_Regular = new HashSet<string>();
                foreach (WorldTour.Core.Meta.HomePiece p in WorldTour.Core.Meta.HomeCatalogue.All) s_Regular.Add(p.Id);
            }
            return id != null && s_Regular.Contains(id);
        }

        GameObject Furn12(string id)
        {
            GameObject g;
            if (_furn12.TryGetValue(id, out g)) return g;
            g = Resources.Load<GameObject>(Home12.FurnPath(id, furn12Dir));
            _furn12[id] = g;
            _furn12Asked++;
            if (g != null) _furn12Hits++;
            else Debug.Log("WT_FURN12 missing=" + id.Substring(id.IndexOf(':') + 1));
            return g;
        }

        public GameObject PrefabOf(string id)
        {
            if (id != null && Home12.Active && IsRegular(id))
            {
                GameObject n = Furn12(id);
                if (n != null) return n;
            }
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
