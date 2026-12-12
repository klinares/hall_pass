using UnityEngine;
using UnityEngine.Scripting;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Steam15
{
    /// <summary>Stage 15B: our own slow spinner for the wall gears (the pack's Rotate.cs is not used). Turns about a local axis; stands still when reduced motion is on.</summary>
    [Preserve]
    public sealed class Steam15Spin : MonoBehaviour
    {
        public Vector3 axis = Vector3.forward;
        public float degreesPerSecond = 8f;
        Quaternion _start;
        float _angle;
        void Awake() { _start = transform.localRotation; }
        void Update()
        {
            if (GameSettings.ReducedMotion) return;
            _angle += degreesPerSecond * Time.deltaTime;
            if (_angle > 360f) _angle -= 360f; else if (_angle < -360f) _angle += 360f;
            transform.localRotation = _start * Quaternion.AngleAxis(_angle, axis);
        }
    }
}
