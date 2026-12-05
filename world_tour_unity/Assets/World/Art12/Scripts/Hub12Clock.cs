using System.Collections;
using UnityEngine;
using WorldTour.World.Graphics;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2 (HUB12): the time of day in the new neighborhood (scene Hub12). One source of truth: the game's clock (<see cref="GameClock"/>, 20 minutes a
    /// day, the same clock the old hub's day cycle read; ?wt_test&amp;wt_time= and SendMessage("WorldGfx", "TestTime", ...) fix it) picks the time, and the
    /// town's own <see cref="Town12Lighting"/> shows it with its baked sets: morning and afternoon are "day", then "sunset", then "night". GfxRunner runs no
    /// day cycle here (the scene is not "Hub" and has no DayCycle), so nothing else touches the sun, the sky or the lamps. A set changes halfway through the
    /// clock's blend into the next part. The quality tiers stay GfxQuality's (Town12Lighting follows them). Logs WT_HUB12_TIME.
    /// On arrival (behind the bus ride's card) every set is shown for one frame, so its lightmaps upload and its materials' shaders link then, not as a
    /// hitch when the clock first reaches sunset or night (WT_HUB12_WARM).
    /// </summary>
    public sealed class Hub12Clock : MonoBehaviour
    {
        public Town12Lighting lighting;

        static readonly string[] Sets = { "day", "day", "sunset", "night" };
        string _shown;
        float _next;

        bool _warm;

        IEnumerator Start()
        {
            _warm = true;
            yield return null;   // after Town12Lighting.Start
            // 12X.1: in the season the town opens at an early winter dusk (SeasonDusk starts the clock in its night part and lifts it); off, nothing here changes
            float seasonWait = 0f;
            while (!Season12.Resolved && seasonWait < 2f) { seasonWait += Time.unscaledDeltaTime; yield return null; }
            SeasonDusk.Begin(gameObject);
            float t0 = Time.realtimeSinceStartup;
            if (lighting != null)
                foreach (string s in new[] { "night", "sunset", "day" })
                {
                    SetSet(s);
                    yield return new WaitForEndOfFrame();
                    yield return null;
                }
            Debug.Log("WT_HUB12_WARM sets=3 ms=" + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f));
            _warm = false;
            _shown = null;
            Tick();
        }

        // 12.2 (HUB12b): the follow camera fades the town's Fade12_ trees and props, and Town12Lighting swaps those renderers' materials for every time of day and
        // quality tier: the camera lets go of its fades first (FollowCamera.ResetFades, by message: this assembly does not see the camera's), then the swap,
        // then the camera takes the new materials. Subscribed in Awake, before Town12Lighting's Start, so on a quality change this runs before its swap.
        void Awake() { GfxQuality.Changed += OnGfx; }
        void OnDestroy() { GfxQuality.Changed -= OnGfx; }
        void OnGfx() { ReleaseFades(); }

        static void ReleaseFades()
        {
            Camera cam = Camera.main;
            if (cam != null) cam.SendMessage("ResetFades", SendMessageOptions.DontRequireReceiver);
        }

        void SetSet(string s)
        {
            ReleaseFades();
            lighting.SetTime(s);
        }

        void Update()
        {
            if (!_warm && Time.unscaledTime >= _next) Tick();
        }

        void Tick()
        {
            _next = Time.unscaledTime + 0.5f;
            if (lighting == null) return;
            float p = GameClock.Parts;
            int part = Mathf.FloorToInt(p);
            if (p - part > GameClock.Hold + (1f - GameClock.Hold) * 0.5f) part++;
            string want = Sets[((part % 4) + 4) % 4];
            if (want == _shown) return;
            _shown = want;
            SetSet(want);
            Debug.Log("WT_HUB12_TIME part=" + (((part % 4) + 4) % 4) + " set=" + want + (GameClock.IsFixed ? " fixed" : ""));
        }
    }
}
