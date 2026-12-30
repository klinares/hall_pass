using System.Collections.Generic;
using UnityEngine;

namespace WorldTour.World.Park39
{
    /// <summary>Soft shade where things meet the ground: one mesh of flat patches over one small texture, drawn after the ground. Off in Lite.</summary>
    public static class Shade39
    {
        public const string Material = "p39_shade";
        public const float Strength = 0.42f, Lift = 0.006f;

        /// <summary>The patch texture: black, clearest at the rim.</summary>
        public static Color32[] Texture(int size)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f, f = Mathf.Clamp01(1f - (u * u + v * v));
                    px[y * size + x] = new Color32(20, 16, 24, (byte)Mathf.RoundToInt(255f * Strength * f * Mathf.Sqrt(f)));
                }
            return px;
        }

        static bool Stands(string name)
        {
            foreach (var p in new[] { "Fade12_Tree_", "Fade12_Lamp_", "Fade12_Bench_", "Fade12_Bin_", "Fade12_Bollard_", "Fade12_Planter_", "Fade12_Bike", "Fade12_Bikes" })
                if (name.StartsWith(p)) return true;
            return false;
        }

        /// <summary>The shade under one object of the town (its old bounds say how big and where), and nothing for objects that do not stand on the ground.</summary>
        public static void Under(Part39 m, string name, Vector3 lo, Vector3 hi)
        {
            if (!Stands(name) || lo.y > 0.7f || lo.y < -0.3f) return;
            var mid = (lo + hi) * 0.5f;
            if (name.StartsWith("Fade12_Tree_")) Patch(m, mid.x, lo.y, mid.z, 1.35f, 1.35f);
            else if (name.StartsWith("Fade12_Lamp_")) Patch(m, mid.x, lo.y, mid.z, 0.55f, 0.55f);
            else Patch(m, mid.x, lo.y, mid.z, Mathf.Min(1.6f, (hi.x - lo.x) * 0.5f + 0.3f), Mathf.Min(1.6f, (hi.z - lo.z) * 0.5f + 0.3f));
        }

        /// <summary>The strips along the foot of the shop fronts and of the park wall beside the arrival square.</summary>
        public static void Walls(Part39 m)
        {
            foreach (var s in Front39.Shops) Strip(m, new Vector3(s.X - s.W / 2f, Front39.Kerb, Front39.RowZ - 0.05f), new Vector3(s.X + s.W / 2f, Front39.Kerb, Front39.RowZ - 0.05f), Vector3.back, 0.85f);
            Strip(m, new Vector3(-6f, 0f, -24f), new Vector3(-6f, 0f, 7f), Vector3.right, 0.6f);
        }

        public static void Patch(Part39 m, float x, float y, float z, float rx, float rz)
        {
            y += Lift;
            int a = m.Vert(new Vector3(x - rx, y, z - rz), Vector3.up, new Vector2(0, 0)), b = m.Vert(new Vector3(x + rx, y, z - rz), Vector3.up, new Vector2(1, 0)),
                c = m.Vert(new Vector3(x + rx, y, z + rz), Vector3.up, new Vector2(1, 1)), d = m.Vert(new Vector3(x - rx, y, z + rz), Vector3.up, new Vector2(0, 1));
            m.Quad(a, b, c, d);
        }

        static void Strip(Part39 m, Vector3 from, Vector3 to, Vector3 outward, float wide)
        {
            var up = Vector3.up * Lift; var mid = new Vector2(0.5f, 0.5f); var rim = new Vector2(0.5f, 1f);
            int a = m.Vert(from + up, Vector3.up, mid), b = m.Vert(to + up, Vector3.up, mid), c = m.Vert(to + up + outward * wide, Vector3.up, rim), d = m.Vert(from + up + outward * wide, Vector3.up, rim);
            m.Quad(a, b, c, d);
        }
    }
}
