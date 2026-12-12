using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldTour.World.Tests
{
    /// <summary>Phase 8.4 stability: the occluder fade is smooth and never jumps, and no two flat ground pieces share a height where they overlap (that shimmers as z-fighting).</summary>
    public class StabilityTests
    {
        const string Scenes = "Assets/World/Scenes";

        [Test]
        public void Fade_TakesAtLeastAQuarterSecond_AndNeverJumps()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var bank = ScriptableObject.CreateInstance<FadeBank>();
            try
            {
                var r = go.GetComponent<MeshRenderer>();
                var src = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                var twin = new Material(src);
                bank.sources = new[] { src };
                bank.twins = new[] { twin };
                r.sharedMaterial = src;
                var fade = new OccluderFade(r, bank);
                Assert.IsTrue(fade.HasTwin);
                Assert.GreaterOrEqual(OccluderFade.Seconds, 0.25f);

                fade.Set(false);
                float dt = 1f / 60f, last = fade.Alpha, t = 0f, biggest = 0f;
                while (fade.Busy && t < 3f) { fade.Step(dt); t += dt; biggest = Mathf.Max(biggest, Mathf.Abs(last - fade.Alpha)); Assert.LessOrEqual(fade.Alpha, last + 1e-5f); last = fade.Alpha; }
                Assert.GreaterOrEqual(t, 0.25f - dt, "the fade out lasts at least 0.25 s");
                Assert.LessOrEqual(biggest, dt / (0.25f - dt) , "no frame changes the alpha by more than a 0.25 s fade would");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, r.shadowCastingMode, "gone = shadows only");
                Assert.IsTrue(fade.Applied);

                // turn round half way: it continues from where it is, with no jump
                fade.Set(true);
                for (int i = 0; i < 6; i++) fade.Step(dt);
                float mid = fade.Alpha;
                fade.Set(false);
                fade.Step(dt);
                Assert.Less(Mathf.Abs(fade.Alpha - mid), 0.2f, "reversing does not jump");
                fade.Set(true);
                t = 0f; while (fade.Busy && t < 3f) { fade.Step(dt); t += dt; }
                Assert.AreEqual(1f, fade.Alpha);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, r.shadowCastingMode);
                Assert.AreSame(src, r.sharedMaterial, "the original material is back");
                Assert.IsFalse(fade.Applied);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(bank); }
        }

        static bool IsOpaque(Material m) { return m != null && (!m.HasProperty("_Surface") || m.GetFloat("_Surface") < 0.5f); }

        // SPEED126: the mesh arrays are read once per mesh (Mesh.vertices and Mesh.triangles copy the whole array on every call), and each triangle carries its box and height range
        // so the sampling below only visits the triangles that can matter. What is checked is exactly as before.
        static readonly Dictionary<Mesh, KeyValuePair<Vector3[], int[]>> s_MeshData = new Dictionary<Mesh, KeyValuePair<Vector3[], int[]>>();

        /// <summary>The up-facing triangles of a flat piece in world space: (corner, corner, corner) with their height.</summary>
        static List<Vector3[]> TopTriangles(MeshRenderer r)
        {
            var list = new List<Vector3[]>();
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return list;
            Mesh mesh = mf.sharedMesh;
            KeyValuePair<Vector3[], int[]> data;
            if (!s_MeshData.TryGetValue(mesh, out data)) { data = new KeyValuePair<Vector3[], int[]>(mesh.vertices, mesh.triangles); s_MeshData[mesh] = data; }
            Vector3[] v = data.Key; int[] t = data.Value;
            Matrix4x4 m = r.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = m.MultiplyPoint3x4(v[t[i]]), b = m.MultiplyPoint3x4(v[t[i + 1]]), c = m.MultiplyPoint3x4(v[t[i + 2]]);
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                if (Mathf.Abs(n.y) > 0.9f) list.Add(new[] { a, b, c });
            }
            return list;
        }

        /// <summary>A piece's up-facing triangles filed in 1 m cells by their x-z boxes (in triangle order), so a sample point looks only at the few triangles of its own cell.
        /// A triangle that contains a point always has that point's cell in its range, so the first triangle found is the one the full list would have found first.</summary>
        sealed class TriGrid
        {
            const float Cell = 1f;
            readonly List<Vector3[]> _tris; readonly float _x0, _z0; readonly int _nx, _nz; readonly List<int>[] _cells;
            public readonly float Lo = float.MaxValue, Hi = float.MinValue;
            public TriGrid(List<Vector3[]> tris, Bounds b)
            {
                _tris = tris; _x0 = b.min.x; _z0 = b.min.z;
                _nx = Mathf.Max(1, Mathf.CeilToInt(b.size.x / Cell) + 1); _nz = Mathf.Max(1, Mathf.CeilToInt(b.size.z / Cell) + 1);
                _cells = new List<int>[_nx * _nz];
                for (int k = 0; k < tris.Count; k++)
                {
                    var t = tris[k];
                    Lo = Mathf.Min(Lo, Mathf.Min(t[0].y, Mathf.Min(t[1].y, t[2].y))); Hi = Mathf.Max(Hi, Mathf.Max(t[0].y, Mathf.Max(t[1].y, t[2].y)));
                    int ax = Cx(Mathf.Min(t[0].x, Mathf.Min(t[1].x, t[2].x))), bx = Cx(Mathf.Max(t[0].x, Mathf.Max(t[1].x, t[2].x)));
                    int az = Cz(Mathf.Min(t[0].z, Mathf.Min(t[1].z, t[2].z))), bz = Cz(Mathf.Max(t[0].z, Mathf.Max(t[1].z, t[2].z)));
                    for (int cx = ax; cx <= bx; cx++)
                        for (int cz = az; cz <= bz; cz++)
                        {
                            int c = cx * _nz + cz;
                            if (_cells[c] == null) _cells[c] = new List<int>();
                            _cells[c].Add(k);
                        }
                }
            }
            int Cx(float x) { return Mathf.Clamp(Mathf.FloorToInt((x - _x0) / Cell), 0, _nx - 1); }
            int Cz(float z) { return Mathf.Clamp(Mathf.FloorToInt((z - _z0) / Cell), 0, _nz - 1); }
            /// <summary>The height of the first triangle (in list order) that holds the point; false when none does.</summary>
            public bool At(float x, float z, out float y)
            {
                y = 0f;
                var cell = _cells[Cx(x) * _nz + Cz(z)];
                if (cell == null) return false;
                for (int k = 0; k < cell.Count; k++) if (Inside(_tris[cell[k]], x, z, out y)) return true;
                return false;
            }
        }

        static bool Inside(Vector3[] tri, float x, float z, out float y)
        {
            float d = (tri[1].z - tri[2].z) * (tri[0].x - tri[2].x) + (tri[2].x - tri[1].x) * (tri[0].z - tri[2].z);
            y = 0f;
            if (Mathf.Abs(d) < 1e-9f) return false;
            float l1 = ((tri[1].z - tri[2].z) * (x - tri[2].x) + (tri[2].x - tri[1].x) * (z - tri[2].z)) / d;
            float l2 = ((tri[2].z - tri[0].z) * (x - tri[2].x) + (tri[0].x - tri[2].x) * (z - tri[2].z)) / d;
            float l3 = 1f - l1 - l2;
            if (l1 < 0f || l2 < 0f || l3 < 0f) return false;
            y = l1 * tri[0].y + l2 * tri[1].y + l3 * tri[2].y;
            return true;
        }

        [Test]
        public void EveryPlace_NoTwoFlatGroundPiecesShareAHeight()
        {
            var report = new List<string>();
            s_MeshData.Clear();
            var total = System.Diagnostics.Stopwatch.StartNew(); double openSeconds = 0;
            foreach (string file in Directory.GetFiles(Scenes, "Place_*.unity"))
            {
                var open = System.Diagnostics.Stopwatch.StartNew();
                EditorSceneManager.OpenScene(file, OpenSceneMode.Single);
                openSeconds += open.Elapsed.TotalSeconds;
                string place = Path.GetFileNameWithoutExtension(file);
                var flat = new List<MeshRenderer>();
                var grids = new Dictionary<MeshRenderer, TriGrid>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!r.enabled || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly) continue;
                    Bounds b = r.bounds;
                    if (b.size.y > 0.1f || b.min.y > 0.5f || b.size.x < 0.2f || b.size.z < 0.2f) continue;
                    if (!IsOpaque(r.sharedMaterial)) continue;
                    var t = TopTriangles(r);
                    if (t.Count == 0) continue;
                    flat.Add(r); grids[r] = new TriGrid(t, b);
                }
                for (int i = 0; i < flat.Count; i++)
                    for (int j = i + 1; j < flat.Count; j++)
                    {
                        Bounds a = flat[i].bounds, b = flat[j].bounds;
                        float x0 = Mathf.Max(a.min.x, b.min.x), x1 = Mathf.Min(a.max.x, b.max.x), z0 = Mathf.Max(a.min.z, b.min.z), z1 = Mathf.Min(a.max.z, b.max.z);
                        if (x1 - x0 <= 0.05f || z1 - z0 <= 0.05f) continue;
                        // sample the shared box: a point in an up-facing triangle of both, within 12 mm in height, is two surfaces drawn at one height
                        // if the two pieces' heights are 12 mm or more apart no sample can match; otherwise each sample asks the two pieces' grids (the same answer, found sooner)
                        TriGrid ga = grids[flat[i]], gb = grids[flat[j]];
                        if (gb.Lo - ga.Hi >= 0.012f || ga.Lo - gb.Hi >= 0.012f) continue;
                        int bad = 0; float yy = 0f;
                        for (float x = x0 + 0.025f; x < x1; x += 0.05f)
                            for (float z = z0 + 0.025f; z < z1; z += 0.05f)
                            {
                                float ya, yb;
                                if (!ga.At(x, z, out ya)) continue;
                                if (gb.At(x, z, out yb) && Mathf.Abs(ya - yb) < 0.012f) { bad++; yy = ya; }
                            }
                        if (bad * 0.0025f > 0.2f) report.Add(place + ": " + flat[i].name + " and " + flat[j].name + " overlap by " + (bad * 0.0025f).ToString("0.00") + " m2 at height " + yy.ToString("0.000"));
                    }
            }
            Debug.Log("StabilityTests flat ground: " + total.Elapsed.TotalSeconds.ToString("0.0") + " s in all, " + openSeconds.ToString("0.0") + " s of it opening scenes");
            Assert.IsEmpty(report, string.Join("\n", report));
        }

        [Test]
        public void FadeBankAsset_AndStarRiffPrefabs_HaveNoMissingScripts()
        {
            // a class that shares its file with another binds to nothing (the asset or component is saved as a missing script), so the fade and the height lift would be inert
            var bank = AssetDatabase.LoadAssetAtPath<FadeBank>("Assets/World/Gameplay/Resources/FadeBank.asset");
            Assert.IsNotNull(bank, "FadeBank.asset loads as a FadeBank");
            Assert.Greater(bank.sources.Length, 0, "the bank has materials");
            foreach (string path in new[] { "Assets/World/Prefabs/Star.prefab", "Assets/World/Prefabs/Riff.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                int missing = 0;
                foreach (var t in prefab.GetComponentsInChildren<Transform>(true)) missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                Assert.AreEqual(0, missing, path + " has missing scripts");
                Assert.IsNotNull(prefab.GetComponentInChildren<StandOnHeight>(true), path + " carries a StandOnHeight");
            }
        }
    }
}
