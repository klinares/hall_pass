using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>PEOPLE38: motion after the Animator: a fuller arm swing and a quiet breathing idle. Play mode only; nothing accumulates (the Animator rewrites the bones).</summary>
    public sealed partial class Char12Body
    {
        float Swing38 { get { return People38.Motion ? Mathf.Max(armSwing, People38.ArmSwing) : armSwing; } }
        float SwingLimit38 { get { return People38.Motion ? People38.ArmLimit : 0.45f; } }

        void Breathe38()
        {
            if (!People38.Motion || !Application.isPlaying || _walkW > 0.01f || guitar) return;
            if (_an == null || !_an.isActiveAndEnabled || _an.runtimeAnimatorController == null || _an.speed <= 0f || _spine == null || _head == null) return;
            float t = Time.time * 1.7f + (GetInstanceID() & 63) * 0.4f;   // people do not breathe in step
            Vector3 right = transform.right;
            _spine.rotation = Quaternion.AngleAxis(Mathf.Sin(t) * 0.9f, right) * _spine.rotation;
            _head.rotation = Quaternion.AngleAxis(-Mathf.Sin(t) * 0.9f + Mathf.Sin(t * 0.37f) * 1.6f, right) * Quaternion.AngleAxis(Mathf.Sin(t * 0.23f) * 3f, Vector3.up) * _head.rotation;
        }
    }
}
