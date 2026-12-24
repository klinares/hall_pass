using UnityEngine;
using UnityEngine.SceneManagement;

namespace WorldTour.World.Dog16
{
    /// <summary>
    /// ART-J: above the dog club's hedge was the room kit's far backdrop wall, a flat dark brown band. The club is outdoors, so that wall is not drawn and the
    /// pale sky the camera already clears to (Dog16Room.RingSky) shows. Off: Dog16Room.OpenSky = false.
    /// </summary>
    public static class Dog16Sky
    {
        public const string Backdrop = "d1_backdrop";

        /// <summary>Turns off the renderers that wear the backdrop material; returns how many.</summary>
        public static int HideBackdrop(Scene s)
        {
            int n = 0;
            foreach (GameObject root in s.GetRootGameObjects())
                foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (r.enabled && r.sharedMaterial != null && r.sharedMaterial.name == Backdrop) { r.enabled = false; n++; }
            return n;
        }
    }
}
