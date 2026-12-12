using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Scripting;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15D: the small living things of the steampunk place, all cheap and all visual only. The airship bobs on its mooring, a few birds circle over the square, pennants sway, the cloud band drifts.
    /// The Lite level skips every one of them and the place's own post-processing volume (LiteLevel.On). Test only: ?s15off=ship,birds,flags,clouds,shafts,haze,steam,probes,film switches a group off, so the cost of each can be read.
    /// </summary>
    [Preserve]
    public sealed class Steam15Fx : MonoBehaviour
    {
        [Serializable] public struct Bird { public Transform body, wingL, wingR; public Vector2 centre; public float radius, height, speed, phase; }
        public Transform airship;
        public Bird[] birds = new Bird[0];
        public Transform[] flags = new Transform[0];
        public Renderer clouds; public float cloudSpeed = 0.004f;
        public GameObject shafts, haze, birdsRoot, flagsRoot, extraSteam;
        public ReflectionProbe[] probes = new ReflectionProbe[0];
        public Volume film;
        Vector3 _ship0; Quaternion _shipQ0; Material _cloudMat; bool _lite, _inited; bool _offShip, _offBirds, _offFlags, _offClouds;

        void Start()
        {
            if (airship != null) { _ship0 = airship.position; _shipQ0 = airship.rotation; }
            if (clouds != null) _cloudMat = clouds.material;
            string u = Application.absoluteURL ?? ""; int i = u.IndexOf("s15off=", StringComparison.Ordinal);
            string off = i >= 0 ? u.Substring(i + 7) : ""; int e = off.IndexOfAny(new[] { '&', '#' }); if (e >= 0) off = off.Substring(0, e);
            _offShip = off.Contains("ship"); _offBirds = off.Contains("birds"); _offFlags = off.Contains("flags"); _offClouds = off.Contains("clouds");
            Set(shafts, !off.Contains("shafts")); Set(haze, !off.Contains("haze")); Set(extraSteam, !off.Contains("steam"));
            foreach (var p in probes) if (p != null && off.Contains("probes")) p.enabled = false;
            if (film != null && off.Contains("film")) film.enabled = false;
            Set(birdsRoot, !_offBirds); Set(flagsRoot, !_offFlags); if (clouds != null && _offClouds) clouds.gameObject.SetActive(false);
            Debug.Log("S15FX off=[" + off + "] film=" + (film != null ? film.enabled.ToString() : "null") + " probes=" + probes.Length + " haze=" + (haze != null) + " shafts=" + (shafts != null) + " clouds=" + (clouds != null)); _inited = true; ApplyLite();
        }

        static void Set(GameObject g, bool on) { if (g != null) g.SetActive(on); }

        void ApplyLite()
        {
            _lite = LiteLevel.On; bool on = !_lite;
            if (_lite) { Set(shafts, false); Set(haze, false); Set(extraSteam, false); Set(birdsRoot, false); Set(flagsRoot, false); if (clouds != null) clouds.gameObject.SetActive(false); if (film != null) film.enabled = false; foreach (var pr in probes) if (pr != null) pr.enabled = false; }
            else { if (film != null && !film.enabled && (Application.absoluteURL ?? "").IndexOf("s15off=", StringComparison.Ordinal) < 0) film.enabled = true; }
        }

        void Update()
        {
            if (!_inited) return;
            if (_lite != LiteLevel.On) ApplyLite();
            if (_lite) return;
            float t = Time.time;
            if (airship != null && !_offShip)
            {
                airship.position = _ship0 + new Vector3(0f, Mathf.Sin(t * 0.8f) * 0.16f, 0f);
                airship.rotation = _shipQ0 * Quaternion.Euler(Mathf.Sin(t * 0.55f) * 0.5f, 0f, Mathf.Sin(t * 0.7f + 1f) * 0.4f);
            }
            if (!_offBirds)
                for (int i = 0; i < birds.Length; i++)
                {
                    var b = birds[i]; if (b.body == null) continue;
                    float a = t * b.speed / Mathf.Max(1f, b.radius) + b.phase;
                    Vector3 p = new Vector3(b.centre.x + Mathf.Cos(a) * b.radius, b.height + Mathf.Sin(a * 2.3f) * 1.2f, b.centre.y + Mathf.Sin(a) * b.radius);
                    Vector3 fwd = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                    b.body.position = p; b.body.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                    float fl = Mathf.Sin(t * 9f + b.phase * 5f) * 38f;
                    if (b.wingL != null) b.wingL.localRotation = Quaternion.Euler(0, 0, fl); if (b.wingR != null) b.wingR.localRotation = Quaternion.Euler(0, 0, -fl);
                }
            if (!_offFlags)
                for (int i = 0; i < flags.Length; i++) { var f = flags[i]; if (f == null) continue; f.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 1.7f + i) * 14f + 10f, 0f); f.localScale = new Vector3(1f + Mathf.Sin(t * 3.1f + i * 2f) * 0.08f, 1f, 1f); }
            if (_cloudMat != null && !_offClouds) _cloudMat.mainTextureOffset = new Vector2((t * cloudSpeed) % 1f, 0f);
        }

        void OnDestroy() { if (_cloudMat != null) Destroy(_cloudMat); }
    }
}
