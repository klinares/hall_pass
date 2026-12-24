using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// LIFE1: Brasswick's standing locomotive breathes steam (a copy of one of the place's own steam vents) and the far airship drifts a little. The wall gears,
    /// the near airship's bob, pennants and birds are already there (Steam15Spin, Steam15Fx). Off on Lite and with reduce motion.
    /// </summary>
    [Preserve]
    public sealed class LifeBrasswick : MonoBehaviour
    {
        ParticleSystem _puff;
        Transform _far;
        Vector3 _far0;
        Steam15Fx _fx;
        float _wait = 3f;
        bool _off;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Make()
        {
            if (!LifeSwitch.On || !LifeSwitch.Brasswick) return;
            var go = new GameObject("Life1Brasswick");
            DontDestroyOnLoad(go);
            go.AddComponent<LifeBrasswick>();
        }

        void OnEnable() { SceneManager.sceneLoaded += Loaded; }
        void OnDisable() { SceneManager.sceneLoaded -= Loaded; }
        void Loaded(Scene s, LoadSceneMode m) { _wait = 3f; }

        void Find()
        {
            _fx = FindFirstObjectByType<Steam15Fx>();
            if (_fx == null) return;
            var far = GameObject.Find("AirshipFar");
            if (far != null && far.transform != _far) { _far = far.transform; _far0 = _far.position; }
            var loco = GameObject.Find("Steam_Locomotive");
            if (_puff != null || loco == null || _fx.extraSteam == null) return;
            var vent = _fx.extraSteam.GetComponentInChildren<ParticleSystem>(true);
            if (vent == null) return;
            var b = new Bounds(); bool any = false;
            foreach (Renderer r in loco.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return;
            _puff = Instantiate(vent, new Vector3(b.center.x, b.max.y + 0.1f, b.min.z + b.size.z * 0.8f), vent.transform.rotation, loco.transform.parent);
            _puff.name = "Life1_LocoBreath";
            _puff.gameObject.SetActive(true);
            Debug.Log("WT_LIFE loco steam at " + _puff.transform.position);
        }

        void Update()
        {
            if (_wait >= 0f) { _wait -= Time.unscaledDeltaTime; if (_wait < 0f) Find(); return; }
            if (_fx == null) return;
            bool off = LiteLevel.On || !LifeSwitch.On || LifeSwitch.Reduced;
            if (off != _off)
            {
                _off = off;
                if (off && _far != null) _far.position = _far0;
            }
            if (_puff != null && _puff.gameObject.activeSelf == off) { _puff.gameObject.SetActive(!off); if (!off) _puff.Play(); }
            if (off) return;
            float t = Time.time;
            if (_puff != null)
            {
                // a breath every 3.2 seconds: out, then quiet
                float k = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI / 3.2f));
                var e = _puff.emission; e.rateOverTimeMultiplier = 1f + 11f * k * k;
            }
            if (_far != null) _far.position = _far0 + new Vector3(Mathf.Sin(t * 0.09f) * 3f, Mathf.Sin(t * 0.5f) * 0.25f, Mathf.Sin(t * 0.06f) * 1.2f);
        }
    }
}
