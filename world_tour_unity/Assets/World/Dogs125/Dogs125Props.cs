using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Characters12;

namespace WorldTour.World.Dogs125
{
    /// <summary>The small things dogs bring: a ball, a heart, a lead, a basket and a cushion. Built in code with the same Build12 / Kit12 parts and the Char12 material (one draw call each).</summary>
    public static class Dogs125Props
    {
        static readonly List<Ring> R = new List<Ring>(32);
        static Mesh s_Ball, s_Heart, s_Lead, s_Basket, s_Cushion;
        public static void Forget() { s_Ball = s_Heart = s_Lead = s_Basket = s_Cushion = null; }

        static Mesh Make(string name, System.Action<Build12> draw)
        {
            var b = new Build12(2048, 9000);
            b.Clear();
            draw(b);
            var m = new Mesh { name = name };
            b.ToStaticMesh(m);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>A red ball with a pale stripe, 7 cm across.</summary>
        public static Mesh Ball
        {
            get
            {
                return s_Ball ?? (s_Ball = Make("Dog125Ball", b =>
                {
                    R.Clear();
                    Kit12.Ellipsoid(R, Vector3.zero, Vector3.up, Vector3.right, 0.07f, 0.07f, 0.07f, Mat12.Gloss(new Color(0.9f, 0.2f, 0.2f), 0.7f), 10);
                    Kit12.Sweep(b, R, 14, null, (int r, float a, Vector3 p, ref Mat12 m) => { if (Mathf.Abs(p.y) < 0.012f) m.C = new Color(1f, 0.93f, 0.8f); });
                }));
            }
        }

        /// <summary>A pink heart in the XY plane (faces -z), about 12 cm across.</summary>
        public static Mesh Heart
        {
            get
            {
                return s_Heart ?? (s_Heart = Make("Dog125Heart", b =>
                {
                    Mat12 pink = Mat12.Glow(new Color(1f, 0.38f, 0.55f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        R.Clear();
                        Kit12.Ellipsoid(R, new Vector3(s * 0.034f, 0.03f, 0f), new Vector3(s * 0.45f, 1f, 0f), Vector3.forward, 0.046f, 0.03f, 0.034f, pink, 8);
                        Kit12.Sweep(b, R, 10);
                    }
                    R.Clear();
                    Kit12.Path(R, new[] { new Vector3(0f, 0.045f, 0f), new Vector3(0f, -0.06f, 0f) }, 4, Vector3.forward, t => new Vector2(Mathf.Lerp(0.03f, 0.005f, t), Mathf.Lerp(0.07f, 0.005f, t)), pink, false, true, 1f, null, 2);
                    Kit12.Sweep(b, R, 10);
                }));
            }
        }

        /// <summary>A lead: a thin tan bar one metre long along +z from the origin (scaled to length).</summary>
        public static Mesh Lead
        {
            get
            {
                return s_Lead ?? (s_Lead = Make("Dog125Lead", b =>
                {
                    R.Clear();
                    Kit12.Path(R, new[] { Vector3.zero, new Vector3(0f, 0f, 1f) }, 2, Vector3.right, t => new Vector2(0.007f, 0.007f), Mat12.Leather(new Color(0.78f, 0.3f, 0.32f)), false, false);
                    Kit12.Sweep(b, R, 6);
                }));
            }
        }

        /// <summary>A wicker basket for a bike's handlebars: an open drum 30 cm wide, with a rim.</summary>
        public static Mesh Basket
        {
            get
            {
                return s_Basket ?? (s_Basket = Make("Dog125Basket", b =>
                {
                    Mat12 straw = Mat12.Cloth(new Color(0.78f, 0.58f, 0.34f), 0, 0.2f);
                    R.Clear();
                    Kit12.Path(R, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0.2f, 0f) }, 4, Vector3.right, t => { float r = Mathf.Lerp(0.14f, 0.19f, t); return new Vector2(r, r); }, straw, true, false);
                    Kit12.Sweep(b, R, 16);
                    Kit12.Torus(b, R, new Vector3(0f, 0.2f, 0f), Vector3.up, Vector3.right, 0.19f, 0.19f, 0.014f, 0.014f, straw, 20, 6);
                }));
            }
        }

        /// <summary>A round pet bed cushion: 70 cm wide, 10 cm high.</summary>
        public static Mesh Cushion
        {
            get
            {
                return s_Cushion ?? (s_Cushion = Make("Dog125Cushion", b =>
                {
                    R.Clear();
                    Kit12.Ellipsoid(R, new Vector3(0f, 0.04f, 0f), Vector3.up, Vector3.right, 0.07f, 0.34f, 0.34f, Mat12.Cloth(new Color(0.55f, 0.62f, 0.9f), 0, 0.2f), 8);
                    Kit12.Sweep(b, R, 20);
                }));
            }
        }
    }
}
