using System;
using UnityEngine;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12 (TOWN12): the town preview's camera (Town12_Preview only). Named postcard views (match_day, aerial, street, park, plaza ...), chosen with
    /// ?wt_test&amp;wt_shot=name or SendMessage("Town12Shots", "Shot", name); "Tour" flies between the views for the frame-rate probe. The game's own
    /// canvases (HUD, hints, fades) are hidden while the preview is open, so the stills are clean. Logs WT_TOWN12_SHOT.
    /// </summary>
    public sealed class Town12Shots : MonoBehaviour
    {
        [Serializable]
        public sealed class Pose
        {
            public string name;
            public Vector3 pos;
            public Vector3 euler;
            public float fov = 40f;
            public float shadow = 60f;
        }

        public Camera cam;
        public Town12Lighting lighting;
        public Pose[] poses = new Pose[0];

        float _hideUntil, _tourEnd, _tourStart;
        bool _tour;

        void Awake() { gameObject.name = "Town12Shots"; }

        void Start()
        {
            string url = Application.absoluteURL ?? "";
            string shot = url.IndexOf("wt_test", StringComparison.OrdinalIgnoreCase) >= 0 ? Slice12Goto.Query(url, "wt_shot") : null;
            Shot(string.IsNullOrEmpty(shot) ? (poses.Length > 0 ? poses[0].name : "") : shot);
            _hideUntil = Time.unscaledTime + 30f;
            HideUi();
        }

        /// <summary>SendMessage("Town12Shots", "Shot", "aerial_day"): the camera takes that view (and its shadow distance).</summary>
        public void Shot(string name)
        {
            _tour = false;
            foreach (Pose p in poses)
                if (string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase))
                {
                    Place(p.pos, Quaternion.Euler(p.euler), p.fov, p.shadow);
                    Debug.Log("WT_TOWN12_SHOT name=" + p.name + " pos=" + p.pos + " fov=" + p.fov);
                    HideUi();
                    return;
                }
            Debug.Log("WT_TOWN12_SHOT unknown=" + name);
        }

        /// <summary>SendMessage("Town12Shots", "Tour", "20"): the camera glides through every view for that many seconds (frame-rate probe).</summary>
        public void Tour(string seconds)
        {
            float s;
            if (!float.TryParse(seconds, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out s)) s = 20f;
            _tour = poses.Length > 1;
            _tourStart = Time.unscaledTime;
            _tourEnd = _tourStart + s;
            Debug.Log("WT_TOWN12_SHOT tour=" + s);
        }

        void Place(Vector3 pos, Quaternion rot, float fov, float shadow)
        {
            if (cam == null) return;
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = fov;
            if (lighting != null) lighting.SetShadowDistance(shadow);
        }

        void Update()
        {
            if (Time.unscaledTime < _hideUntil && Time.frameCount % 15 == 0) HideUi();
            if (!_tour) return;
            float t = Time.unscaledTime;
            if (t >= _tourEnd) { _tour = false; Debug.Log("WT_TOWN12_SHOT tour=done"); return; }
            float u = (t - _tourStart) / (_tourEnd - _tourStart) * (poses.Length - 1);
            int i = Mathf.Min(poses.Length - 2, Mathf.FloorToInt(u));
            float f = Mathf.SmoothStep(0f, 1f, u - i);
            Pose a = poses[i], b = poses[i + 1];
            if (cam != null)
            {
                cam.transform.SetPositionAndRotation(Vector3.Lerp(a.pos, b.pos, f), Quaternion.Slerp(Quaternion.Euler(a.euler), Quaternion.Euler(b.euler), f));
                cam.fieldOfView = Mathf.Lerp(a.fov, b.fov, f);
            }
        }

        void HideUi()
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.gameObject.scene != gameObject.scene && c.enabled) c.enabled = false;
        }
    }
}
