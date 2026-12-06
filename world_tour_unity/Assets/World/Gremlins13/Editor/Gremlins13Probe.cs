using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorldTour.World;

namespace WorldTour.World.Gremlins13.Editor
{
    /// <summary>
    /// Stage 13 (BATTLE13), editor only: reads where she can walk in one place's scene without playing it, the way the game does at run time: the Obstacle circles, the KeepOutBox rectangles (and the
    /// CrowdArea box the game turns into one), and for the hub the Hub12Walk raster (plus the Christmas overlay's blockers, so a spot is open with the season on too). It answers
    /// <see cref="Blocked"/> (the game's IsBlocked) and <see cref="Reachable"/> (the click walk's own path finder, PathGrid, from PlayerSpawn). Used by the spot proposer
    /// (<see cref="Gremlins13Spots"/>) and by the tests that every spot in gremlins13.json is open, reachable and off the walk line. Nothing is saved or changed.
    /// </summary>
    public sealed class Gremlins13Probe
    {
        public const string ScenesDir = "Assets/World/Scenes/";
        public const string XmasOverlay = "Assets/World/Season/Christmas/Hub12_Xmas.unity";

        /// <summary>The scene file of a place id: the hub is Hub12, the venues are Place_&lt;Name&gt;12 (the new look the live game uses).</summary>
        public static string ScenePathOf(string place)
        {
            if (place == "hub") return ScenesDir + "Hub12.unity";
            return ScenesDir + "Place_" + char.ToUpperInvariant(place[0]) + place.Substring(1) + "12.unity";
        }

        public string Place;
        public float Bounds = 13.5f;
        public Vector3 Spawn;
        public Vector3? Stage, Exit;
        public readonly List<Vector3> Crew = new List<Vector3>();
        readonly List<Vector3> _circles = new List<Vector3>();   // x, z, radius
        readonly List<Rect> _boxes = new List<Rect>();
        byte[] _raster; float _rx0, _rz0, _rcell; int _rw, _rh;

        /// <summary>Opens the place's scene(s) additively, reads them, closes them again.</summary>
        public static Gremlins13Probe Read(string place)
        {
            var p = new Gremlins13Probe { Place = place };
            var opened = new List<Scene>();
            try
            {
                opened.Add(EditorSceneManager.OpenScene(ScenePathOf(place), OpenSceneMode.Additive));
                if (place == "hub" && System.IO.File.Exists(XmasOverlay)) opened.Add(EditorSceneManager.OpenScene(XmasOverlay, OpenSceneMode.Additive));
                foreach (Scene s in opened) p.Scan(s);
            }
            finally { foreach (Scene s in opened) if (s.IsValid()) EditorSceneManager.CloseScene(s, true); }
            return p;
        }

        void Scan(Scene s)
        {
            foreach (GameObject root in s.GetRootGameObjects())
            {
                foreach (Obstacle o in root.GetComponentsInChildren<Obstacle>(false))
                    if (o.enabled) _circles.Add(new Vector3(o.transform.position.x, o.transform.position.z, o.radius));
                foreach (KeepOutBox k in root.GetComponentsInChildren<KeepOutBox>(false)) _boxes.Add(BoxOf(k.transform));
                foreach (PlayerController pc in root.GetComponentsInChildren<PlayerController>(false)) Bounds = pc.bounds;
                foreach (Hub12Walk w in root.GetComponentsInChildren<Hub12Walk>(false))
                    if (w.data != null && w.width > 0) { _raster = w.data.bytes; _rx0 = w.x0; _rz0 = w.z0; _rcell = w.cell; _rw = w.width; _rh = w.height; }
                foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
                {
                    switch (t.name)
                    {
                        case "PlayerSpawn": Spawn = t.position; break;
                        case "StageSpot": Stage = t.position; break;
                        case "ExitSpot": Exit = t.position; break;
                        case "Crew_1": case "Crew_2": case "Crew_3": Crew.Add(t.position); break;
                        case "CrowdArea": _boxes.Add(BoxOf(t)); break;   // WorldGame adds a keep-out zone to it when the place loads
                    }
                }
            }
        }

        static Rect BoxOf(Transform t)
        {
            Vector3 c = t.position, sc = t.lossyScale;
            float hx = Mathf.Abs(sc.x) / 2f, hz = Mathf.Abs(sc.z) / 2f;
            return new Rect(c.x - hx, c.z - hz, hx * 2f, hz * 2f);
        }

        float RasterDist(int i, int j)
        {
            if (i < 0 || j < 0 || i >= _rw || j >= _rh) return 0f;
            return _raster[i + j * _rw] * 0.01f;
        }

        /// <summary>Metres from a ground point to the nearest thing she cannot walk through (the hub's raster, bilinear as Hub12Walk reads it, and the circles and boxes everywhere). 99 when nothing is near.</summary>
        public float Clearance(Vector3 p)
        {
            float best = 99f;
            if (_raster != null)
            {
                float fx = (p.x - _rx0) / _rcell - 0.5f, fz = (p.z - _rz0) / _rcell - 0.5f;
                int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz);
                float tx = fx - i, tz = fz - j;
                float a = Mathf.Lerp(RasterDist(i, j), RasterDist(i + 1, j), tx), b = Mathf.Lerp(RasterDist(i, j + 1), RasterDist(i + 1, j + 1), tx);
                best = Mathf.Lerp(a, b, tz);
            }
            foreach (Vector3 c in _circles) best = Mathf.Min(best, Mathf.Max(0f, Mathf.Sqrt((p.x - c.x) * (p.x - c.x) + (p.z - c.y) * (p.z - c.y)) - c.z));
            foreach (Rect r in _boxes)
            {
                float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax), dz = Mathf.Max(r.yMin - p.z, 0f, p.z - r.yMax);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        /// <summary>The game's IsBlocked: a point closer than <paramref name="margin"/> to a blocker.</summary>
        public bool Blocked(Vector3 p, float margin) { return Clearance(p) < margin; }

        /// <summary>Whether the click walk (PathGrid.FindEscaping with the player's own margins) gets from PlayerSpawn to <paramref name="goal"/>.</summary>
        public bool Reachable(Vector3 goal)
        {
            bool reached;
            PathGrid.FindEscaping(Spawn, goal, Bounds, Blocked, PlayerController.PlanMargin, PlayerController.TightMargin, out reached);
            return reached;
        }

        /// <summary>Shortest distance from a ground point to the walk lines of the place: spawn to the exit and the stage and each crew member (the hub: the main street band z 9 to 16, x -58 to 50).</summary>
        public float WalkLineDistance(Vector3 p)
        {
            float best = 99f;
            var targets = new List<Vector3>(Crew);
            if (Stage.HasValue) targets.Add(Stage.Value);
            if (Exit.HasValue) targets.Add(Exit.Value);
            foreach (Vector3 t in targets) best = Mathf.Min(best, SegDist(p, Spawn, t));
            if (Exit.HasValue && Stage.HasValue) best = Mathf.Min(best, SegDist(p, Exit.Value, Stage.Value));
            if (Place == "hub")
            {
                float dz = p.z < 9f ? 9f - p.z : p.z > 16f ? p.z - 16f : 0f;
                if (p.x > -58f && p.x < 50f) best = Mathf.Min(best, dz);
            }
            return best;
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector2 pa = new Vector2(p.x - a.x, p.z - a.z), ba = new Vector2(b.x - a.x, b.z - a.z);
            float h = ba.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * h).magnitude;
        }
    }
}
