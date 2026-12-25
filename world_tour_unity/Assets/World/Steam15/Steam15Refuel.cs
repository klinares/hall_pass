using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.InputSystem;
using WorldTour.Game.Audio;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// Stage 15B: one refuel station (pipes, gear, hydrant, a tank). E through the one arbiter ("E: refuel") makes a short steam puff and a soft hiss, and nothing else yet.
    /// The puff is a ParticleSystem child (the pack's Steam prefab, played once); the hiss is a clip made in code the first time it is needed.
    /// </summary>
    [Preserve]
    public sealed class Steam15Refuel : MonoBehaviour
    {
        public string stationId = "s1";
        public ParticleSystem puff;
        public float reach = 2.6f;
        public int count;
        static AudioClip s_Hiss;
        AudioSource _src;
        WorldUi _ui;

        public static AudioClip Hiss()
        {
            if (s_Hiss != null) return s_Hiss;
            const int sr = 22050; int n = (int)(sr * 0.7f); var d = new float[n]; uint seed = 12345u; float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                seed = seed * 1664525u + 1013904223u; float w = ((seed >> 8) & 0xFFFF) / 32768f - 1f;
                float t = i / (float)n; float env = Mathf.Min(1f, t * 14f) * Mathf.Pow(1f - t, 1.6f);
                lp += (w - lp) * 0.35f; d[i] = (lp * 0.8f + w * 0.2f) * env * 0.5f;
            }
            s_Hiss = AudioClip.Create("s15_hiss", n, 1, sr, false); s_Hiss.SetData(d, 0);
            return s_Hiss;
        }

        public float Distance()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null) return float.MaxValue;
            Vector3 a = g.Player.transform.position, b = transform.position; a.y = 0; b.y = 0;
            return Vector3.Distance(a, b);
        }

        public void Activate()
        {
            count++;
            if (puff != null) { puff.gameObject.SetActive(true); puff.Clear(); puff.Play(true); }
            if (Sfx.Unlocked && Sfx.EffectsVolume > 0f)
            {
                if (_src == null) { _src = gameObject.AddComponent<AudioSource>(); _src.playOnAwake = false; _src.spatialBlend = 0f; }
                if (!WorldTour.Game.Audio.Snd.Override("brass.refuel") && WorldTour.Game.Audio.Snd.OldHiss) _src.PlayOneShot(Hiss(), Sfx.EffectsVolume * 0.6f);
            }
            Debug.Log("S15_REFUEL station=" + stationId + " count=" + count);
        }

        void Update()
        {
            var g = WorldGame.Instance; if (g == null || g.Player == null || g.Cam == null) return;
            float d = Distance();
            if (_ui == null) _ui = FindFirstObjectByType<WorldUi>();
            string key = "s15_" + stationId;
            if (d > reach + 3f || !g.IsFree) { if (_ui != null && d > reach + 3f) _ui.SetPin(key, "", Vector2.zero, false); if (!g.IsFree) return; if (d > reach + 3f) return; }
            Vector3 sp = g.Cam.WorldToScreenPoint(transform.position + Vector3.up * 2.6f);
            bool show = d <= reach + 3f && sp.z > 0f && sp.x > 100f && sp.x < Screen.width - 100f && sp.y > 60f && sp.y < Screen.height - 110f;
            if (d <= reach) WorldInput.OfferE(key, d, "refuel", new Vector2(sp.x, sp.y), false);
            if (_ui != null) _ui.SetPin(key, d <= reach ? WorldInput.EText(key, "refuel station") : "refuel station", sp, show);
            var kb = Keyboard.current;
            if (d <= reach && kb != null && kb.eKey.wasPressedThisFrame && WorldInput.EWins(key)) Activate();
        }

        void OnDisable() { if (_ui != null) _ui.SetPin("s15_" + stationId, "", Vector2.zero, false); }
    }
}
