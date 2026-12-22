using System.Collections.Generic;
using UnityEngine;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ARTC (ARTDIR1 item 8): the Brasswick activity props (gear machine, station desk, clock and signal board, chart table, airship) were flat tints on one plain material,
    /// standing next to the pack's textured brass, iron and wood. This gives each material ROLE (brass, iron, dark wood, copper, steel) a material made at run time from a
    /// pack material that is ALREADY in the Brasswick scene bundle (found by name among the loaded materials; nothing is added to the bundle, no texture is loaded):
    /// a copy of Trim_Sheet_01 (brass, steel), Lamppost (iron) and Bench (wood) whose _BaseMap_ST picks a clean swatch of the pack's atlas, so the part shows real brass, iron
    /// or wood grain. Signal colours (green, red, wine, cream, gold, white, sky, blue, smoke) stay flat tints on the plain material, as before.
    /// Lite takes the cheapest option: only brass, iron and dark wood, only on parts at least <see cref="LiteMinSize"/> m long, the same shared materials (no property block, so the
    /// SRP batcher takes them) and no keyword change (a changed keyword set could need a shader variant the build stripped). When no pack material is found (a test scene) the
    /// caller keeps the plain material, exactly as before.
    /// </summary>
    public static class Steam15Skin
    {
        public enum Role { None, Brass, Iron, DarkWood, Copper, Steel }
        public enum Tier { Off, Lite, Full }

        /// <summary>Test and rollback switch: Auto picks Lite or Full from <see cref="LiteLevel"/>; Off keeps every part flat.</summary>
        public static bool Enabled = true;
        public const float LiteMinSize = 0.30f;

        // the kit's own colour constants (the same in Steam15ActKit and Steam15GearWorld); a part tinted with one of them is that role
        static readonly Color[] RoleColors = {
            new Color(0.82f, 0.62f, 0.20f), new Color(0.20f, 0.20f, 0.23f), new Color(0.30f, 0.19f, 0.12f), new Color(0.72f, 0.42f, 0.22f), new Color(0.56f, 0.58f, 0.62f) };
        static readonly Role[] RoleOrder = { Role.Brass, Role.Iron, Role.DarkWood, Role.Copper, Role.Steel };

        /// <summary>The role a tint stands for (the kit's constants, within 0.01 a channel), else None. Pure.</summary>
        public static Role RoleOf(Color c)
        {
            for (int i = 0; i < RoleColors.Length; i++)
            {
                Color k = RoleColors[i];
                if (Mathf.Abs(c.r - k.r) < 0.01f && Mathf.Abs(c.g - k.g) < 0.01f && Mathf.Abs(c.b - k.b) < 0.01f) return RoleOrder[i];
            }
            return Role.None;
        }

        /// <summary>The pack material (by its name in the scene bundle) a role is copied from. Pure.</summary>
        public static string PackName(Role r)
        {
            switch (r) { case Role.Brass: case Role.Copper: case Role.Steel: return "Trim_Sheet_01"; case Role.Iron: return "Lamppost"; case Role.DarkWood: return "Bench"; default: return ""; }
        }

        /// <summary>The swatch of the pack's 2048 square atlas as a UV rectangle (x, y from the bottom, width, height); each is a clean region of plain brass, steel, iron or smooth wood (looked at in the atlas). Pure.</summary>
        public static Rect Swatch(Role r)
        {
            switch (r)
            {
                case Role.Brass: case Role.Copper: return new Rect(0.05f, 0.345f, 0.40f, 0.06f);
                case Role.Steel: return new Rect(0.05f, 0.575f, 0.40f, 0.07f);
                case Role.Iron: return new Rect(0.53f, 0.06f, 0.07f, 0.14f);
                case Role.DarkWood: return new Rect(0.195f, 0.32f, 0.05f, 0.30f);
                default: return new Rect(0f, 0f, 1f, 1f);
            }
        }

        /// <summary>The multiplier on the swatch (white = as drawn): copper is the brass swatch pulled to orange, dark wood is the bench's wood made darker. Pure.</summary>
        public static Color TintOf(Role r)
        {
            switch (r) { case Role.Copper: return new Color(1.00f, 0.60f, 0.46f); case Role.DarkWood: return new Color(0.62f, 0.52f, 0.48f); case Role.Iron: return new Color(0.9f, 0.9f, 0.95f); default: return Color.white; }
        }

        /// <summary>Whether a part of this role and longest side (m) takes the pack material in this tier. Pure.</summary>
        public static bool Takes(Tier tier, Role r, float longestSide)
        {
            if (tier == Tier.Off || r == Role.None) return false;
            if (tier == Tier.Full) return true;
            return (r == Role.Brass || r == Role.Iron || r == Role.DarkWood) && longestSide >= LiteMinSize;
        }

        public static Tier CurrentTier { get { return !Enabled ? Tier.Off : LiteLevel.On ? Tier.Lite : Tier.Full; } }

        // ---------------------------------------------------------------- the run-time materials

        static readonly Dictionary<Role, Material> s_Mats = new Dictionary<Role, Material>();
        static readonly Dictionary<string, Material> s_Pack = new Dictionary<string, Material>();
        static bool s_Scanned;

        /// <summary>The material for a role, copied once from the pack material and cached; null when the pack material is not loaded (the caller then keeps the plain one).</summary>
        public static Material For(Role r)
        {
            if (r == Role.None) return null;
            Material m; if (s_Mats.TryGetValue(r, out m) && m != null) return m;
            Material src = Pack(PackName(r)); if (src == null) return null;
            m = new Material(src) { name = "Steam15Skin_" + r };
            Rect sw = Swatch(r);
            m.SetTextureScale("_BaseMap", new Vector2(sw.width, sw.height)); m.SetTextureOffset("_BaseMap", new Vector2(sw.x, sw.y));
            m.SetTextureScale("_MainTex", new Vector2(sw.width, sw.height)); m.SetTextureOffset("_MainTex", new Vector2(sw.x, sw.y));
            Color baseCol = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white, t = TintOf(r);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(baseCol.r * t.r, baseCol.g * t.g, baseCol.b * t.b, 1f));
            s_Mats[r] = m; return m;
        }

        /// <summary>The loaded pack material called <paramref name="name"/> (one scan of the loaded materials, not of the renderers; cached).</summary>
        static Material Pack(string name)
        {
            if (name.Length == 0) return null;
            Material m;
            if (s_Pack.TryGetValue(name, out m)) { if (m != null) return m; s_Pack.Clear(); s_Scanned = false; }   // the scene it came from is gone: look again
            if (!s_Scanned)
            {
                s_Scanned = true;
                foreach (Material x in Resources.FindObjectsOfTypeAll<Material>())
                    if (x != null && IsWanted(x.name) && !s_Pack.ContainsKey(x.name) && x.shader != null && x.HasProperty("_BaseMap") && x.GetTexture("_BaseMap") != null) s_Pack[x.name] = x;
            }
            s_Pack.TryGetValue(name, out m); return m;
        }

        static bool IsWanted(string n) { return n == "Trim_Sheet_01" || n == "Lamppost" || n == "Bench"; }

        /// <summary>The material for a part of this tint and longest side in the current tier, or null to keep the flat tint.</summary>
        public static Material Pick(Color tint, float longestSide)
        {
            Role r = RoleOf(tint);
            return Takes(CurrentTier, r, longestSide) ? For(r) : null;
        }

        /// <summary>Frees the run-time materials (they belong to no scene); the next place builds them again. Called with the activity meshes.</summary>
        public static void Clear()
        {
            foreach (Material m in s_Mats.Values) if (m != null) { if (Application.isPlaying) Object.Destroy(m); else Object.DestroyImmediate(m); }
            s_Mats.Clear(); s_Pack.Clear(); s_Scanned = false;
        }

        public static int Count { get { return s_Mats.Count; } }
    }
}
