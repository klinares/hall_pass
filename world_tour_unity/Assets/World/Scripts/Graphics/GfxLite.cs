using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Graphics
{
    /// <summary>
    /// Stage 18 (LITECORE): the parts of the Lite level that touch the scene, kept apart from <see cref="GfxQuality"/> (which owns the level, the pipeline asset and the
    /// volumes). Everything here is undone when the level goes back up. <see cref="Apply"/> runs when the level changes; <see cref="Poll"/> (GfxRunner, every 2 s, and
    /// after each place loads) catches what a place makes later (a camera, a lamp, a battle light).
    ///   - additional lights (point and spot) are switched off, the sun stays;
    ///   - a camera whose far plane is longer than <see cref="FarMetres"/> gets that far plane, and the scene gets linear fog that ends at it (the place's own fog colour when
    ///     it has fog, else a pale haze), so the edge of the world is a soft fade and not a cut;
    ///   - every second ambient walker (a Town12Walker with no Townsperson on it) is not shown. The talkable townspeople stay.
    /// </summary>
    public static class GfxLite
    {
        public const float FarMetres = 80f;
        static readonly Color Haze = new Color(0.74f, 0.80f, 0.88f, 1f);

        static bool s_On;
        static readonly HashSet<int> s_Seen = new HashSet<int>();      // walkers already judged (a walker is thinned once, not again at the next look)
        static readonly List<Light> s_LightsOff = new List<Light>();
        static readonly Dictionary<Camera, float> s_Far = new Dictionary<Camera, float>();
        static readonly List<GameObject> s_Thinned = new List<GameObject>();
        static bool s_FogSaved, s_FogWas;
        static FogMode s_FogMode;
        static Color s_FogColor;
        static float s_FogStart, s_FogEnd, s_FogDensity;
        static int s_LightsSeen, s_CamerasCut, s_Thin;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            s_On = false; s_Seen.Clear(); s_Pinned.Clear(); s_LightsOff.Clear(); s_Far.Clear(); s_Thinned.Clear(); s_FogSaved = false;
            s_LightsSeen = 0; s_CamerasCut = 0; s_Thin = 0;
        }

        public static void Apply(bool on)
        {
            if (on == s_On && !on) return;
            s_On = on;
            LiteLevel.Pin = on ? (System.Func<GameObject, bool>)Pin : null;
            if (on) Poll(true);
            else Restore();
            Debug.Log("WT_GFX_LITE on=" + (on ? 1 : 0) + " lights_off=" + s_LightsOff.Count + " cameras_cut=" + s_Far.Count + " fog=" + (RenderSettings.fog ? 1 : 0) + " walkers_hidden=" + s_Thinned.Count);
        }

        /// <summary>While Lite is on: switch off lights and shorten cameras that appeared since the last look. <paramref name="thin"/> also hides every second ambient walker.</summary>
        public static void Poll(bool thin)
        {
            if (!s_On) return;
            Light[] lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || l.type == LightType.Directional || !l.enabled) continue;
                l.enabled = false;
                s_LightsOff.Add(l);
            }
            Camera[] cams = Camera.allCameras;
            bool cut = false;
            for (int i = 0; i < cams.Length; i++)
            {
                Camera c = cams[i];
                if (c == null || c.cameraType != CameraType.Game || c.targetTexture != null) continue;
                if (s_Far.ContainsKey(c)) { if (c.farClipPlane > FarMetres + 0.5f) { s_Far.Remove(c); } else continue; }
                if (c.farClipPlane <= FarMetres + 0.5f) continue;
                s_Far[c] = c.farClipPlane;
                c.farClipPlane = FarMetres;
                cut = true;
            }
            if (cut || (s_Far.Count > 0 && !RenderSettings.fog)) Fog();
            if (thin) Thin();
        }

        static void Fog()
        {
            if (!s_FogSaved)
            {
                s_FogSaved = true; s_FogWas = RenderSettings.fog; s_FogMode = RenderSettings.fogMode; s_FogColor = RenderSettings.fogColor;
                s_FogStart = RenderSettings.fogStartDistance; s_FogEnd = RenderSettings.fogEndDistance; s_FogDensity = RenderSettings.fogDensity;
            }
            if (!RenderSettings.fog) RenderSettings.fogColor = HazeColor();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = FarMetres * 0.45f;
            RenderSettings.fogEndDistance = FarMetres * 0.97f;
        }

        static Color HazeColor()
        {
            Camera m = Camera.main;
            if (m != null && m.clearFlags == CameraClearFlags.SolidColor) return m.backgroundColor;
            return Haze;
        }

        static void Thin()
        {
            var live = new List<GameObject>();
            foreach (GameObject g in LiteLevel.Walkers) if (g != null) live.Add(g);
            LiteLevel.Walkers.Clear(); LiteLevel.Walkers.AddRange(live);
            live.RemoveAll(g => !g.activeInHierarchy || s_Seen.Contains(g.GetInstanceID()) || g.GetComponentInChildren<Townsperson>(true) != null || g.GetComponentInParent<Townsperson>() != null);
            if (live.Count == 0) return;
            foreach (GameObject g in live) s_Seen.Add(g.GetInstanceID());
            live.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            for (int k = 1; k < live.Count; k += 2) { live[k].SetActive(false); s_Thinned.Add(live[k]); }
        }

        static readonly HashSet<int> s_Pinned = new HashSet<int>();   // walkers kept shown for good (lead dogs' owners)

        /// <summary>
        /// Keeps this walker shown (the owner of a lead dog must not be one of the hidden ones). If the thinning had hidden it, it is shown again and one other walker that is
        /// shown, not pinned and not a talkable townsperson is hidden in its place, so Lite does not draw more figures. Returns true when the walker is shown afterwards.
        /// </summary>
        public static bool Pin(GameObject g)
        {
            if (!s_On || g == null) return g != null && g.activeInHierarchy;
            s_Pinned.Add(g.GetInstanceID()); s_Seen.Add(g.GetInstanceID());
            if (!s_Thinned.Contains(g)) return g.activeInHierarchy;
            s_Thinned.Remove(g); g.SetActive(true);
            GameObject sub = null;
            foreach (GameObject w in LiteLevel.Walkers)
            {
                if (w == null || w == g || !w.activeInHierarchy || s_Pinned.Contains(w.GetInstanceID())) continue;
                if (w.GetComponentInChildren<Townsperson>(true) != null || w.GetComponentInParent<Townsperson>() != null) continue;
                if (sub == null || string.CompareOrdinal(w.name, sub.name) > 0) sub = w;
            }
            if (sub != null) { sub.SetActive(false); s_Thinned.Add(sub); s_Seen.Add(sub.GetInstanceID()); }
            Debug.Log("WT_GFX_LITE pin walker=" + g.name + " swapped_with=" + (sub != null ? sub.name : "none"));
            return true;
        }

        static void Restore()
        {
            foreach (Light l in s_LightsOff) if (l != null) l.enabled = true;
            s_LightsOff.Clear();
            foreach (var kv in s_Far) if (kv.Key != null) kv.Key.farClipPlane = kv.Value;
            s_Far.Clear();
            foreach (GameObject g in s_Thinned) if (g != null) g.SetActive(true);
            s_Thinned.Clear(); s_Seen.Clear(); s_Pinned.Clear();
            if (s_FogSaved)
            {
                RenderSettings.fog = s_FogWas; RenderSettings.fogMode = s_FogMode; RenderSettings.fogColor = s_FogColor;
                RenderSettings.fogStartDistance = s_FogStart; RenderSettings.fogEndDistance = s_FogEnd; RenderSettings.fogDensity = s_FogDensity;
                s_FogSaved = false;
            }
        }
    }
}
