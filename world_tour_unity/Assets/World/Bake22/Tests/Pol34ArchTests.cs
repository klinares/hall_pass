using NUnit.Framework;
using UnityEngine;

namespace WorldTour.World.Bake22.Tests
{
    /// <summary>POL34: the oven arch's salmon stones take the pale stone of the oven's lips.</summary>
    public sealed class Pol34ArchTests
    {
        [Test] public void SalmonStonesTakeThePaleStone()
        {
            var root = new GameObject("Room");
            var salmon = new Material(Shader.Find("Universal Render Pipeline/Lit")); var dark = new Material(salmon); var plain = new Material(salmon);
            try
            {
                Renderer a = Make(root, OvenArch.Salmon, salmon), b = Make(root, "d1_bake22_Room_d1_bake_brick_lm", plain);
                Make(root, "d1_bake22_Room_d1_bake_stone_lm", dark);
                Assert.IsTrue(OvenArch.Tone(new[] { root }));
                Assert.AreSame(dark, a.sharedMaterial);
                Assert.AreSame(plain, b.sharedMaterial);
                Assert.IsFalse(OvenArch.Tone(new GameObject[0]));
            }
            finally { Object.DestroyImmediate(root); Object.DestroyImmediate(salmon); Object.DestroyImmediate(dark); Object.DestroyImmediate(plain); }
        }

        static Renderer Make(GameObject root, string name, Material m)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m;
            return r;
        }
    }
}
