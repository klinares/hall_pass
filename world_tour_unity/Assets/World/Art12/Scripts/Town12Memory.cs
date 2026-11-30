using System;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (TOWN12b): what fills the heap in the town preview (Town12_Preview only). Reads Unity's memory counters that release players keep
    /// (Total Used / Reserved, GC, Gfx, System) and sums the loaded meshes and textures by hand (count, CPU-readable bytes, estimated GPU bytes, the
    /// largest ones), so a WebGL scratch build can say where its wasm heap goes. Logs one line WT_TOWN12_MEM tag=.. {json} three seconds after the
    /// scene starts and on SendMessage("Town12Mem", "Report", tag). Reads only; changes nothing.
    /// </summary>
    public sealed class Town12Memory : MonoBehaviour
    {
        static readonly string[] Counters = { "Total Used Memory", "Total Reserved Memory", "GC Used Memory", "GC Reserved Memory", "Gfx Used Memory", "Gfx Reserved Memory", "System Used Memory" };
        readonly List<ProfilerRecorder> _rec = new List<ProfilerRecorder>();
        float _at;

        void Awake() { gameObject.name = "Town12Mem"; }

        void OnEnable()
        {
            foreach (string c in Counters) _rec.Add(ProfilerRecorder.StartNew(ProfilerCategory.Memory, c));
            _at = Time.unscaledTime + 3f;
        }

        void OnDisable()
        {
            foreach (ProfilerRecorder r in _rec) r.Dispose();
            _rec.Clear();
        }

        void Update()
        {
            if (_at > 0f && Time.unscaledTime >= _at) { _at = 0f; Report("arrived"); }
        }

        static long MB10(long b) { return b * 10 / 1048576; }
        static string Mb(long b) { long t = MB10(b); return (t / 10) + "." + (t % 10); }

        /// <summary>SendMessage("Town12Mem", "Report", "after tour"): logs the counters and the mesh and texture sums now.</summary>
        public void Report(string tag)
        {
            var sb = new StringBuilder();
            sb.Append("WT_TOWN12_MEM tag=").Append(string.IsNullOrEmpty(tag) ? "now" : tag.Replace(' ', '_')).Append(" {");
            for (int i = 0; i < _rec.Count; i++)
            {
                ProfilerRecorder r = _rec[i];
                sb.Append('"').Append(Counters[i]).Append("\":").Append(r.Valid ? Mb(r.LastValue) : "null").Append(',');
            }
            sb.Append("\"allocated\":").Append(Mb(Profiler.GetTotalAllocatedMemoryLong()))
              .Append(",\"reserved\":").Append(Mb(Profiler.GetTotalReservedMemoryLong()))
              .Append(",\"unusedReserved\":").Append(Mb(Profiler.GetTotalUnusedReservedMemoryLong()))
              .Append(",\"monoHeap\":").Append(Mb(Profiler.GetMonoHeapSizeLong()))
              .Append(",\"monoUsed\":").Append(Mb(Profiler.GetMonoUsedSizeLong()))
              .Append(",\"texCurrent\":").Append(Mb((long)Texture.currentTextureMemory))
              .Append(",\"texTotal\":").Append(Mb((long)Texture.totalTextureMemory));

            // meshes: vertex + index bytes, split by readable (a readable mesh keeps a CPU copy in the heap)
            Mesh[] meshes = Resources.FindObjectsOfTypeAll<Mesh>();
            long all = 0, readable = 0, town = 0, townReadable = 0; int nRead = 0, nTown = 0, verts = 0, blend = 0;
            var top = new List<KeyValuePair<long, string>>();
            foreach (Mesh m in meshes)
            {
                if (m == null) continue;
                long b = 0;
                for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
                long idx = 0;
                for (int s = 0; s < m.subMeshCount; s++) idx += (long)m.GetIndexCount(s);
                b += idx * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2);
                all += b; verts += m.vertexCount; blend += m.blendShapeCount;
                bool t = m.name.StartsWith("t12_", StringComparison.Ordinal);
                if (t) { town += b; nTown++; }
                if (m.isReadable) { readable += b; nRead++; if (t) townReadable += b; }
                top.Add(new KeyValuePair<long, string>(b, m.name + (m.isReadable ? "*" : "") + ":" + m.vertexCount));
            }
            top.Sort((a, c) => c.Key.CompareTo(a.Key));
            sb.Append(",\"meshes\":").Append(meshes.Length).Append(",\"meshMB\":").Append(Mb(all)).Append(",\"meshVerts\":").Append(verts)
              .Append(",\"readable\":").Append(nRead).Append(",\"readableMB\":").Append(Mb(readable))
              .Append(",\"townMeshes\":").Append(nTown).Append(",\"townMB\":").Append(Mb(town)).Append(",\"townReadableMB\":").Append(Mb(townReadable))
              .Append(",\"blendShapes\":").Append(blend);
            sb.Append(",\"topMeshes\":\"");
            for (int i = 0; i < Mathf.Min(6, top.Count); i++) sb.Append(top[i].Value).Append('=').Append(Mb(top[i].Key)).Append(i < 5 ? " " : "");
            sb.Append('"');

            // textures: estimated GPU bytes from size and format (mips included), and how many keep a CPU copy
            Texture[] texs = Resources.FindObjectsOfTypeAll<Texture>();
            long tb = 0, tRead = 0; int nTex = 0, nTexRead = 0;
            var ttop = new List<KeyValuePair<long, string>>();
            foreach (Texture t in texs)
            {
                if (t == null || t is RenderTexture) continue;
                long b = 0;
                try
                {
                    GraphicsFormat f = t.graphicsFormat;
                    int w = t.width, h = t.height, faces = t.dimension == UnityEngine.Rendering.TextureDimension.Cube ? 6 : 1;
                    for (int mip = 0; mip < Mathf.Max(1, t.mipmapCount); mip++)
                    {
                        b += (long)GraphicsFormatUtility.ComputeMipmapSize(Mathf.Max(1, w), Mathf.Max(1, h), f) * faces;
                        w >>= 1; h >>= 1;
                    }
                }
                catch (Exception) { b = 0; }
                tb += b; nTex++;
                if (t.isReadable) { tRead += b; nTexRead++; }
                ttop.Add(new KeyValuePair<long, string>(b, t.name + (t.isReadable ? "*" : "") + ":" + t.width));
            }
            ttop.Sort((a, c) => c.Key.CompareTo(a.Key));
            sb.Append(",\"textures\":").Append(nTex).Append(",\"texMB\":").Append(Mb(tb)).Append(",\"texReadable\":").Append(nTexRead).Append(",\"texReadableMB\":").Append(Mb(tRead));
            sb.Append(",\"topTex\":\"");
            for (int i = 0; i < Mathf.Min(5, ttop.Count); i++) sb.Append(ttop[i].Value).Append('=').Append(Mb(ttop[i].Key)).Append(i < 4 ? " " : "");
            sb.Append("\",\"renderers\":").Append(FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            sb.Append(",\"objects\":").Append(Resources.FindObjectsOfTypeAll<UnityEngine.Object>().Length).Append('}');
            Debug.Log(sb.ToString());
        }
    }
}
