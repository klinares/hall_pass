using UnityEngine;
using WorldTour.Game.Prefs;
using WorldTour.World.Characters12;

namespace WorldTour.World.Bake22
{
    /// <summary>POL31: keeps the customer's two palms where the food is, after the clips and the body's own corrections. Only on the one customer who holds it.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class BakeHoldArms : MonoBehaviour
    {
        BakeHandOver.Arms _a; BakeHandOver.Pose _pose; float _w;

        public void Hold(BakeHandOver.Arms arms, BakeHandOver.Pose pose) { _a = arms; _pose = pose; _w = GameSettings.ReducedMotion ? 1f : 0f; }

        void LateUpdate()
        {
            if (!_a.Ok) return;
            _w = Mathf.MoveTowards(_w, 1f, Time.deltaTime / 0.25f);
            Reach(_a.UpperL, _a.LowerL, _a.PalmL, _pose.Left, -1f);
            Reach(_a.UpperR, _a.LowerR, _a.PalmR, _pose.Right, 1f);
        }

        void Reach(Transform upper, Transform lower, Transform palm, Vector3 at, float side)
        {
            Vector3 elbow = upper.position + transform.TransformDirection(new Vector3(0.3f * side, -0.6f, -0.2f));
            Ik12.TwoBone(upper, lower, palm, transform.TransformPoint(at), elbow, _w);
        }
    }
}
