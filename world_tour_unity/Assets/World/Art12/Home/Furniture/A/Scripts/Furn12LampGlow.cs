using UnityEngine;

namespace WorldTour.World.Art12.HomeFurnA
{
    /// <summary>
    /// 12.4 (FURNA): a new-look lamp glows without a real-time light (the shipped pipeline renders no additional lights): an emissive shade, a soft additive halo and a floor pool of light.
    /// While the piece is held as a ghost (HomeView swaps every renderer's materials for the green or red tint) the halo and the pool would show as tinted squares, so they are switched off then.
    /// </summary>
    public sealed class Furn12LampGlow : MonoBehaviour
    {
        public Renderer body;
        public Renderer[] glow;
        Material _own;

        void Awake() { if (body != null) _own = body.sharedMaterial; }

        void LateUpdate()
        {
            if (body == null || glow == null) return;
            bool normal = body.sharedMaterial == _own;
            for (int i = 0; i < glow.Length; i++) if (glow[i] != null && glow[i].enabled != normal) glow[i].enabled = normal;
        }
    }
}
