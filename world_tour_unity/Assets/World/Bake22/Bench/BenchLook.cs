using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>One placed topping: kind letter and quantised place (0..63 each way). See LOOK_FORMAT.md.</summary>
    public struct LookTopping
    {
        public char Kind; public int X, Z;
        public float U { get { return BenchLook.Unq(X); } }
        public float V { get { return BenchLook.Unq(Z); } }
        public float Yaw { get { return (X * 37 + Z * 91) % 360; } }
    }

    /// <summary>One baguette slash: place along the loaf and angle, both 0..63.</summary>
    public struct LookSlash
    {
        public int P, A;
        public float U { get { return BenchLook.Unq(P); } }
        public float Degrees { get { return A / 63f * 180f - 90f; } }
    }

    /// <summary>The saved pastry: encode and decode are pure and never throw.</summary>
    public sealed class BenchLook
    {
        public const int MaxSlashes = 5, MaxToppings = 60, MaxLength = 400, NotBaked = -1;
        public const string Kinds = "cgksrmp";
        public static readonly string[] MeshIds = { "cream", "glaze", "choc", "strawberry", "raspberry", "mint", "sugar" };
        const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        public int Bake = NotBaked;
        public readonly List<LookSlash> Slashes = new List<LookSlash>();
        public readonly List<LookTopping> Toppings = new List<LookTopping>();

        public static int Q(float u) { if (!(u >= -1f)) u = -1f; if (u > 1f) u = 1f; return (int)System.Math.Floor((u + 1f) * 0.5f * 63f + 0.5f); }
        public static float Unq(int q) { return q / 63f * 2f - 1f; }
        public static int QAngle(float degrees) { float a = degrees; while (a > 90f) a -= 180f; while (a < -90f) a += 180f; return (int)System.Math.Floor((a + 90f) / 180f * 63f + 0.5f); }
        public static int KindIndex(char k) { return Kinds.IndexOf(k); }
        public static string MeshId(char k) { int i = KindIndex(k); return i < 0 ? "" : MeshIds[i]; }

        public bool AddTopping(char kind, float u, float v)
        {
            if (Toppings.Count >= MaxToppings || KindIndex(kind) < 0) return false;
            Toppings.Add(new LookTopping { Kind = kind, X = Q(u), Z = Q(v) });
            return true;
        }

        public bool AddSlash(float u, float degrees)
        {
            if (Slashes.Count >= MaxSlashes) return false;
            Slashes.Add(new LookSlash { P = Q(u), A = QAngle(degrees) });
            return true;
        }

        public string Encode()
        {
            var b = new StringBuilder(200);
            b.Append("1|");
            if (Bake >= 0) b.Append(Bake.ToString(CultureInfo.InvariantCulture));
            b.Append('|');
            for (int i = 0; i < Slashes.Count && i < MaxSlashes; i++) b.Append(Chars[Slashes[i].P & 63]).Append(Chars[Slashes[i].A & 63]);
            b.Append('|');
            for (int i = 0; i < Toppings.Count && i < MaxToppings; i++) b.Append(Toppings[i].Kind).Append(Chars[Toppings[i].X & 63]).Append(Chars[Toppings[i].Z & 63]);
            return b.ToString();
        }

        public static BenchLook Decode(string s)
        {
            var look = new BenchLook();
            if (string.IsNullOrEmpty(s) || s.Length > MaxLength) return look;
            string[] p = s.Split('|');
            if (p.Length != 4 || p[0] != "1") return look;
            int bake;
            if (int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out bake)) look.Bake = bake > 150 ? 150 : bake;
            for (int i = 0; i + 1 < p[2].Length && look.Slashes.Count < MaxSlashes; i += 2)
            {
                int a = Chars.IndexOf(p[2][i]), c = Chars.IndexOf(p[2][i + 1]);
                if (a >= 0 && c >= 0) look.Slashes.Add(new LookSlash { P = a, A = c });
            }
            for (int i = 0; i + 2 < p[3].Length && look.Toppings.Count < MaxToppings; i += 3)
            {
                int x = Chars.IndexOf(p[3][i + 1]), z = Chars.IndexOf(p[3][i + 2]);
                if (KindIndex(p[3][i]) >= 0 && x >= 0 && z >= 0) look.Toppings.Add(new LookTopping { Kind = p[3][i], X = x, Z = z });
            }
            return look;
        }
    }
}
