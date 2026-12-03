using System.Collections.Generic;
using System.Text;
using UnityEngine;
using WorldTour.Core.Meta;

namespace WorldTour.World.Wardrobe
{
    /// <summary>
    /// Phase 11A (catalogue sweep): what is wrong with the Star after an item went on. Shared by the editor sweep (AvatarSweep, contact sheets), the edit-mode test
    /// (AvatarSweepTests) and the browser hook (<see cref="AvatarSweepHook"/>, the real WebGL build), so all three judge an item the same way.
    /// A fault is a short word and the part it is about: no_parts, no_mesh, no_material, error_shader, pink, hidden, far (the part sits away from the head, body,
    /// legs or feet it belongs to), leftover (a part no slot owns: the previous item is still on her), hair_color.
    /// </summary>
    public static class AvatarSweepCheck
    {
        /// <summary>The slots the sweep puts on one item at a time, in contact-sheet order.</summary>
        public static readonly string[] Slots =
        {
            AvatarCatalogue.Hair, AvatarCatalogue.Hat, AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes,
            AvatarCatalogue.Face, AvatarCatalogue.Guitar,
        };

        static readonly string[] PartSlots =
        {
            AvatarCatalogue.Top, AvatarCatalogue.Bottom, AvatarCatalogue.Shoes, AvatarCatalogue.Hair, AvatarCatalogue.Hat, AvatarCatalogue.Glasses, AvatarCatalogue.Bag, AvatarCatalogue.Face,
        };

        /// <summary>Items that draw no parts of their own by design: "none"; the bob (the head's own painted hair); the tank and the boots (painted into her body and boots).</summary>
        public static bool DrawsNothing(string id) { return id == null || id.EndsWith(":none") || id == "hair:bob" || id == "top:tank" || id == "shoes:boots"; }

        /// <summary>The part of her body an item belongs to: head, torso, legs, feet or all (the guitar).</summary>
        public static string Region(string slot)
        {
            switch (slot)
            {
                case AvatarCatalogue.Hair: case AvatarCatalogue.Hat: case AvatarCatalogue.Glasses: case AvatarCatalogue.Face: return "head";
                case AvatarCatalogue.Top: case AvatarCatalogue.Bag: return "torso";
                case AvatarCatalogue.Bottom: return "legs";
                case AvatarCatalogue.Shoes: return "feet";
            }
            return "all";
        }

        /// <summary>The world bounds of her own body (the skinned parts) for a region.</summary>
        public static Bounds BodyBounds(StarWardrobe w, string region)
        {
            bool any = false;
            var b = new Bounds();
            var all = new Bounds();
            bool anyAll = false;
            foreach (SkinnedMeshRenderer r in w.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.name == "FaceDecal") continue;
                Bounds rb = r.bounds;
                if (!anyAll) { all = rb; anyAll = true; } else all.Encapsulate(rb);
                bool take;
                switch (region)
                {
                    case "head": take = r.name.Contains("_Head"); break;
                    case "torso": take = r.name.Contains("_Body") || r.name.Contains("_Arm"); break;
                    case "legs": case "feet": take = r.name.Contains("_Leg"); break;
                    default: take = true; break;
                }
                if (!take) continue;
                if (!any) { b = rb; any = true; } else b.Encapsulate(rb);
            }
            if (!any) b = all;
            if (region == "feet")
            {
                Vector3 mn = b.min, mx = b.max;
                mx.y = mn.y + (mx.y - mn.y) * 0.4f;
                b.SetMinMax(mn, mx);
            }
            return b;
        }

        /// <summary>Her height (world units), from the skinned parts.</summary>
        public static float Height(StarWardrobe w) { return Mathf.Max(0.01f, BodyBounds(w, "all").size.y); }

        /// <summary>The renderers that draw a slot now (the guitar's parts for the guitar slot).</summary>
        public static List<Renderer> Renderers(StarWardrobe w, string slot)
        {
            var l = new List<Renderer>();
            if (w.NewBody != null)   // phase 12 (LIVE12): one mesh draws every slot
            {
                AvatarPick p = w.AppliedAvatar != null ? w.AppliedAvatar.Get(slot) : null;
                if (w.NewBody.BodyRenderer != null && (slot == AvatarCatalogue.Guitar ? w.GuitarShown : !DrawsNothing(p != null ? p.Id : null))) l.Add(w.NewBody.BodyRenderer);
                return l;
            }
            if (slot == AvatarCatalogue.Guitar)
            {
                if (w.Guitar != null) l.AddRange(w.Guitar.GetComponentsInChildren<Renderer>(true));
                return l;
            }
            foreach (GameObject g in w.PartsOf(slot))
            {
                if (g == null) continue;
                Renderer r = g.GetComponent<Renderer>();
                if (r != null) l.Add(r);
            }
            return l;
        }

        static bool BadShader(Shader s) { return s == null || s.name.Contains("InternalErrorShader") || s.name == "Hidden/InternalErrorShader" || !s.isSupported; }

        static bool Pink(Material m)
        {
            if (m == null || !m.HasProperty("_BaseColor")) return false;
            Color c = m.GetColor("_BaseColor");
            return c.r > 0.95f && c.g < 0.06f && c.b > 0.95f;
        }

        /// <summary>
        /// The faults of one slot as she wears <paramref name="look"/> now (an empty list is a pass). <paramref name="others"/> also checks every other slot for leftovers
        /// (parts under her bone frames that no slot owns).
        /// </summary>
        public static List<string> Check(StarWardrobe w, string slot, AvatarLook look, bool others = true)
        {
            if (w.NewBody != null) return CheckNewBody(w, slot, look);
            var f = new List<string>();
            AvatarPick p = look != null ? look.Get(slot) : null;
            string id = p != null ? p.Id : null;
            List<Renderer> rs = Renderers(w, slot);
            if (rs.Count == 0 && !DrawsNothing(id)) f.Add("no_parts");
            float h = Height(w);
            Bounds region = BodyBounds(w, Region(slot));
            float grow = Region(slot) == "head" ? 0.35f : (Region(slot) == "feet" ? 0.18f : 0.28f);
            region.Expand(2f * grow * h);
            Color hair = AvatarParts.HairTone(AvatarColors.Palette(look != null ? look.HairColor : 0));
            foreach (Renderer r in rs)
            {
                if (r == null) { f.Add("no_renderer"); continue; }
                string n = r.name;
                var mf = r.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : (r is SkinnedMeshRenderer ? ((SkinnedMeshRenderer)r).sharedMesh : null);
                if (mesh == null || mesh.vertexCount == 0) f.Add("no_mesh:" + n);
                Material m = r.sharedMaterial;
                if (m == null) f.Add("no_material:" + n);
                else
                {
                    if (BadShader(m.shader)) f.Add("error_shader:" + n + ":" + (m.shader != null ? m.shader.name : "null"));
                    if (Pink(m)) f.Add("pink:" + n);
                    if (slot == AvatarCatalogue.Hair && !n.StartsWith("Tie") && m.HasProperty("_BaseColor"))
                    {
                        Color c = m.GetColor("_BaseColor");
                        if (Mathf.Abs(c.r - hair.r) + Mathf.Abs(c.g - hair.g) + Mathf.Abs(c.b - hair.b) > 0.05f) f.Add("hair_color:" + n);
                    }
                }
                bool guitarOff = slot == AvatarCatalogue.Guitar && w.Guitar != null && !w.Guitar.activeSelf;
                if (!guitarOff && (!r.gameObject.activeInHierarchy || !r.enabled)) f.Add("hidden:" + n);
                if (mesh != null && mesh.vertexCount > 0 && r.gameObject.activeInHierarchy && !region.Contains(r.bounds.center)) f.Add("far:" + n);
            }
            if (others) f.AddRange(Leftovers(w));
            return f;
        }

        /// <summary>
        /// Phase 12 (LIVE12): the faults of one slot when the new body draws her (<see cref="StarWardrobe.NewBody"/>): the body's one renderer must be on, have a mesh
        /// and a good material, be built, and have been built with this slot's item, colour and pattern (and the hair colour). The old rig's parts are hidden then, so
        /// the old checks (parts per slot, leftovers, hair under hats) do not apply; the new body's own edit-mode tests cover its shapes.
        /// </summary>
        public static List<string> CheckNewBody(StarWardrobe w, string slot, AvatarLook look)
        {
            var f = new List<string>();
            IStarBody b = w.NewBody;
            Renderer r = b.BodyRenderer;
            if (r == null) { f.Add("no_parts"); return f; }
            var smr = r as SkinnedMeshRenderer;
            Mesh mesh = smr != null ? smr.sharedMesh : null;
            if (mesh == null || mesh.vertexCount == 0) f.Add("no_mesh:" + r.name);
            Material m = r.sharedMaterial;
            if (m == null) f.Add("no_material:" + r.name);
            else
            {
                if (BadShader(m.shader)) f.Add("error_shader:" + r.name + ":" + (m.shader != null ? m.shader.name : "null"));
                if (Pink(m)) f.Add("pink:" + r.name);
            }
            if (!r.gameObject.activeInHierarchy || !r.enabled) f.Add("hidden:" + r.name);
            if (!b.BodyBuilt) f.Add("not_built");
            AvatarLook built = b.BodyLook;
            AvatarPick want = look != null ? look.Get(slot) : null, got = built != null ? built.Get(slot) : null;
            if (want != null && (got == null || got.Id != want.Id || (AvatarCatalogue.TakesColor(slot) && got.Color != want.Color) || (AvatarCatalogue.TakesPattern(slot) && got.Pattern != want.Pattern)))
                f.Add("not_worn:" + (got != null ? got.Id : "none"));
            if (slot == AvatarCatalogue.Hair && look != null && built != null && built.HairColor != look.HairColor) f.Add("hair_color:" + r.name);
            return f;
        }

        /// <summary>Renderers under her bone frames that no slot's list owns (an item that stayed on after a change).</summary>
        public static List<string> Leftovers(StarWardrobe w)
        {
            if (w.NewBody != null) return new List<string>();   // phase 12 (LIVE12): the old parts are all hidden under the new body
            var owned = new HashSet<GameObject>();
            foreach (string s in PartSlots) foreach (GameObject g in w.PartsOf(s)) if (g != null) owned.Add(g);
            var f = new List<string>();
            foreach (string fn in StarWardrobe.FrameNames)
            {
                Transform t = w.FrameOf(fn);
                if (t == null) continue;
                foreach (Renderer r in t.GetComponentsInChildren<Renderer>(false))
                    if (!owned.Contains(r.gameObject)) f.Add("leftover:" + fn + "/" + r.name);
            }
            return f;
        }

        /// <summary>The world bounds of what a slot draws (empty bounds at her centre when nothing).</summary>
        public static Bounds SlotBounds(StarWardrobe w, string slot)
        {
            bool any = false; var b = new Bounds(w.transform.position, Vector3.zero);
            foreach (Renderer r in Renderers(w, slot))
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>
        /// Hair with a hat on: "poke:part" when a hair part rises above the crown of a crown-covering hat inside its outline (it shows through the top), "vanish" when a style that draws
        /// parts without a hat draws none under one, and (any hat) "hat_hidden" when half or more of the hat's parts sit inside a hair part (a bow or cat ears swallowed by a big puff).
        /// </summary>
        public static List<string> HairUnderHat(StarWardrobe w, AvatarLook look, int partsWithoutHat)
        {
            var f = new List<string>();
            if (w.NewBody != null) return f;   // phase 12 (LIVE12): the new body shapes hair under a hat itself (Hair12.Hat)
            string hat = AvatarCatalogue.Key(look.Hat.Id);
            if (hat == "none") return f;
            List<Renderer> hairs = Renderers(w, AvatarCatalogue.Hair);
            List<Renderer> hats = Renderers(w, AvatarCatalogue.Hat);
            int hidden = 0, counted = 0;
            foreach (Renderer t in hats)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                counted++;
                Bounds tb = t.bounds;
                foreach (Renderer r in hairs)
                {
                    if (r == null || !r.gameObject.activeInHierarchy) continue;
                    Bounds b = r.bounds;
                    if (b.Contains(tb.center) && tb.max.y <= b.max.y && b.size.sqrMagnitude > tb.size.sqrMagnitude) { hidden++; break; }
                }
            }
            if (counted > 0 && hidden * 2 >= counted) f.Add("hat_hidden");
            if (!AvatarParts.CrownHat(hat)) return f;
            if (partsWithoutHat > 0 && hairs.Count == 0) f.Add("vanish");
            Bounds hb = SlotBounds(w, AvatarCatalogue.Hat);
            if (hb.size == Vector3.zero) return f;
            float h = Height(w);
            foreach (Renderer r in hairs)
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                Bounds b = r.bounds;
                bool inside = Mathf.Abs(b.center.x - hb.center.x) < hb.extents.x && Mathf.Abs(b.center.z - hb.center.z) < hb.extents.z;
                if (inside && b.max.y > hb.max.y + 0.01f * h) f.Add("poke:" + r.name);
            }
            return f;
        }

        /// <summary>One line of faults ("ok" when none).</summary>
        public static string Join(List<string> faults)
        {
            if (faults == null || faults.Count == 0) return "ok";
            var sb = new StringBuilder();
            for (int i = 0; i < faults.Count; i++) { if (i > 0) sb.Append(','); sb.Append(faults[i]); }
            return sb.ToString();
        }

        // ------------------------------------------------------------------ faces (11A builder FACE)

        /// <summary>
        /// The face window in KayKit head-mesh space (the numbers of AvatarArtBuilder.FaceHalfWidth, FaceY0 and FaceHeight, and its face texture: 0.96 by 0.6 face units): the decal's
        /// texture u runs from x = +0.48 to -0.48, v from y = 0.02 to 0.62, and the face looks along +z (the eyes sit at about (0.165, 0.38, 0.4)). The Star's head and every crew head share it.
        /// </summary>
        public const float FaceHalfWidth = 0.48f, FaceY0 = 0.02f, FaceHeight = 0.6f, FaceFrontZ = 0.4f;

        /// <summary>The part of the face (decal texture u, v) whose average is judged: between the cheeks, from under the mouth to under the brows (skin, the eyes and the mouth).</summary>
        public static readonly Rect FaceSampleUv = new Rect(0.25f, 0.15f, 0.5f, 0.6f);

        /// <summary>The skin of a KayKit head texture: palette cell 24 (column 0, top row of the 8 x 4 grid), the cell the face decal's triangles come from (AvatarArtBuilder.SkinCell).</summary>
        public static readonly Rect SkinCellUv = new Rect(0.02f, 0.78f, 0.085f, 0.19f);

        /// <summary>Limits of the face judge (see <see cref="FaceFaults"/>). Set on every face texture over every skin tone in three lights (a dark skin with bright
        /// features reads up to 2.6 times its skin); a black face reads 0.06, an opaque decal 0.05 to 0.5 of the bare head.</summary>
        public const float FaceLumLow = 0.45f, FaceLumHigh = 3f, FaceChroma = 0.15f, DecalLow = 0.6f, DecalHigh = 2.5f, LitFloor = 0.01f;

        public static float Lum(Color c) { return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b; }

        static Color Div(Color a, Color b) { return new Color(a.r / Mathf.Max(b.r, 1e-3f), a.g / Mathf.Max(b.g, 1e-3f), a.b / Mathf.Max(b.b, 1e-3f), 1f); }

        static string F2(float v) { return v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>How far apart two colours are in hue and saturation, whatever their brightness: the largest difference of their normalised r, g, b shares (0 = same).</summary>
        public static float Chroma(Color a, Color b)
        {
            float sa = Mathf.Max(a.r + a.g + a.b, 1e-4f), sb = Mathf.Max(b.r + b.g + b.b, 1e-4f);
            return Mathf.Max(Mathf.Abs(a.r / sa - b.r / sb), Mathf.Max(Mathf.Abs(a.g / sa - b.g / sb), Mathf.Abs(a.b / sa - b.b / sb)));
        }

        /// <summary>
        /// The face judge. Four averages over the same pixels of one face (sRGB, as read off the screen or a texture): <paramref name="face"/> the face as drawn (head and decal),
        /// <paramref name="head"/> the same without the decal, <paramref name="white"/> the same with the head drawn plain white (the light falling on it: sun, ambient, time of day,
        /// SSAO, grading), and <paramref name="skin"/> the skin tone it should be. Dividing by the white render takes the light out, so a night face and a noon face are judged alike.
        /// Faults: "unlit" (the white head reads black: nothing to judge), "skin" (the head without its decal is not the skin tone: a wrong palette cell or a black head),
        /// "face" (the face as drawn is far from the skin tone: the advisor's check), "decal_dark" / "decal_bright" (the decal alone changes the face too much: an opaque or
        /// black decal). An empty list is a pass; <paramref name="numbers"/> is the measurement for the log.
        /// </summary>
        public static List<string> FaceFaults(Color face, Color head, Color white, Color skin, out string numbers)
        {
            var f = new List<string>();
            Color fl = face.linear, hl = head.linear, wl = white.linear, sl = skin.linear;
            Color rf = Div(fl, wl), rh = Div(hl, wl);
            float ls = Mathf.Max(Lum(sl), 1e-3f);
            float qf = Lum(rf) / ls, qh = Lum(rh) / ls, cf = Chroma(rf, sl), ch = Chroma(rh, sl);
            float decal = Lum(fl) / Mathf.Max(Lum(hl), 1e-4f);
            numbers = "q=" + F2(qf) + " c=" + F2(cf) + " qhead=" + F2(qh) + " chead=" + F2(ch) + " decal=" + F2(decal) + " lit=" + Lum(wl).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
            if (Lum(wl) < LitFloor) { f.Add("unlit"); return f; }
            if (qh < FaceLumLow || qh > FaceLumHigh || ch > FaceChroma) f.Add("skin");
            if (qf < FaceLumLow || qf > FaceLumHigh || cf > FaceChroma) f.Add("face");
            if (decal < DecalLow) f.Add("decal_dark");
            else if (decal > DecalHigh) f.Add("decal_bright");
            return f;
        }

        /// <summary>The average colour of a rectangle (texture u, v; 0, 0 at the bottom left) of a pixel block stored as Unity stores textures (rows from the bottom).</summary>
        public static Color CellAverage(Color32[] px, int w, int h, Rect uv)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(uv.xMin * w), 0, w - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(uv.xMax * w), x0 + 1, w);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(uv.yMin * h), 0, h - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(uv.yMax * h), y0 + 1, h);
            double r = 0, g = 0, b = 0; int n = 0;
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++) { Color32 c = px[y * w + x]; r += c.r; g += c.g; b += c.b; n++; }
            return n == 0 ? Color.black : new Color((float)(r / n / 255.0), (float)(g / n / 255.0), (float)(b / n / 255.0), 1f);
        }

        /// <summary>One face to judge: whose (a path from the scene root), the head renderer, the decal (null: none drawn), the skin tone it should be, and whether it is the Star.</summary>
        public sealed class FaceSubject
        {
            public string Name;
            public Renderer Head, Decal;
            public Color Skin;
            public bool Star;
        }

        /// <summary>The head renderer next to a crew FaceDecal (the decal is made beside the head, on the same bones: AvatarArtBuilder.CrewFaces).</summary>
        public static SkinnedMeshRenderer HeadBeside(Renderer decal)
        {
            Transform p = decal.transform.parent;
            if (p == null) return null;
            foreach (SkinnedMeshRenderer r in p.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r != decal && r.name != "FaceDecal" && r.name.Contains("_Head")) return r;
            return null;
        }

        /// <summary>The Star's head renderer.</summary>
        public static SkinnedMeshRenderer HeadOf(StarWardrobe w)
        {
            foreach (SkinnedMeshRenderer r in w.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.name.Contains("_Head") && r.name != "FaceDecal") return r;
            return null;
        }

        /// <summary>"Crew_1/Crew_Orange", "Townspeople/Folk_03_crossing_guard": the scene root and the child under it that holds the renderer (spaces as underscores, one word for the log).</summary>
        public static string PathName(Transform t)
        {
            Transform root = t, below = null;
            while (root.parent != null) { below = root; root = root.parent; }
            return (below != null ? root.name + "/" + below.name : root.name).Replace(' ', '_');
        }

        /// <summary>
        /// Every face in the loaded scenes: each Star (her "face" part on her head; skin from her look) and every crew model with a FaceDecal (crew, townspeople, keepers,
        /// shopkeepers; <see cref="FaceSubject.Skin"/> left black, the caller reads it off the head's texture with <see cref="SkinCellUv"/>). Inactive ones are skipped.
        /// </summary>
        public static List<FaceSubject> FaceSubjects()
        {
            var l = new List<FaceSubject>();
            foreach (StarWardrobe w in Object.FindObjectsByType<StarWardrobe>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
            {
                SkinnedMeshRenderer head = HeadOf(w);
                if (head == null || !head.gameObject.activeInHierarchy || !head.enabled) continue;
                Renderer decal = null;
                foreach (GameObject g in w.PartsOf(AvatarCatalogue.Face))
                    if (decal == null && g != null && g.activeInHierarchy && g.GetComponent<Renderer>() != null && g.GetComponent<Renderer>().enabled) decal = g.GetComponent<Renderer>();
                AvatarLook look = w.AppliedAvatar;
                l.Add(new FaceSubject { Name = "Star:" + PathName(w.transform), Head = head, Decal = decal, Skin = AvatarColors.Skin(look != null ? look.Skin : 0), Star = true });
            }
            foreach (SkinnedMeshRenderer d in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
            {
                if (d.name != "FaceDecal") continue;
                SkinnedMeshRenderer head = HeadBeside(d);
                if (head == null || !head.gameObject.activeInHierarchy || !head.enabled) continue;
                l.Add(new FaceSubject { Name = PathName(d.transform), Head = head, Decal = d.enabled ? d : null, Skin = Color.black });
            }
            return l;
        }

        /// <summary>
        /// 12.3 polish (POLA, advisor 2026-12-02 07:40 point 1): every old-style body still drawn in a phase-12 scene (a loaded scene whose name has "12": the
        /// Place_*12 venues, Hub12, the Interior12 shops). Old means a KayKit chibi part (a Knight_, Mage_, Rogue_ or Barbarian_ mesh, or a crew FaceDecal) whose
        /// renderer is on, or a crowd figure (<see cref="CrowdFigure"/>) not drawn with the Char12 shader. The Char12 people hide their old rigs (Char12Dresser),
        /// so a name here is a character the new look missed. One entry per scene root/child (<see cref="PathName"/>), with the scene in front.
        /// </summary>
        public static List<string> OldBodies()
        {
            var l = new List<string>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                string sc = r.gameObject.scene.name;
                if (string.IsNullOrEmpty(sc) || sc.IndexOf("12", System.StringComparison.Ordinal) < 0 || !IsOldBody(r)) continue;
                Material m0 = r.sharedMaterial; var sk = r as SkinnedMeshRenderer; var mf = r.GetComponent<MeshFilter>();
                Mesh me = sk != null ? sk.sharedMesh : (mf != null ? mf.sharedMesh : null);
                string n = sc + ":" + PathName(r.transform) + "(" + r.name + "|" + (me != null ? me.name : "-") + "|" + (m0 != null && m0.shader != null ? m0.shader.name : "-") + ")";
                if (!l.Contains(n)) l.Add(n);
            }
            return l;
        }

        static readonly string[] OldParts = { "Knight_", "Mage_", "Rogue_", "Barbarian_" };

        static bool IsOldBody(Renderer r)
        {
            var s = r as SkinnedMeshRenderer;
            if (s != null)
            {
                if (r.name == "FaceDecal") return true;
                string m = s.sharedMesh != null ? s.sharedMesh.name : "";
                foreach (string p in OldParts) if (m.StartsWith(p, System.StringComparison.Ordinal) || r.name.StartsWith(p, System.StringComparison.Ordinal)) return true;
                return false;
            }
            if (r.GetComponent<CrowdFigure>() == null) return false;   // the figure's own body (its props, such as the rooftop aunt's camcorder, are children)
            foreach (Material m in r.sharedMaterials) if (m == null || m.shader == null || m.shader.name != "WorldTour/Char12") return true;
            return false;
        }

        /// <summary>Head-mesh space to world for a skinned head: through its "head" bone and that bone's bind pose (exact for the rigid KayKit head, in any pose), else the renderer's transform.</summary>
        public static Matrix4x4 HeadMatrix(Renderer head)
        {
            var s = head as SkinnedMeshRenderer;
            if (s != null && s.sharedMesh != null)
            {
                Transform[] bones = s.bones;
                Matrix4x4[] bind = s.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < bind.Length; i++)
                    if (bones[i] != null && bones[i].name == "head") return bones[i].localToWorldMatrix * bind[i];
            }
            return head.transform.localToWorldMatrix;
        }

        /// <summary>A point of the face window (decal texture u, v) in head-mesh space.</summary>
        public static Vector3 FacePoint(float u, float v) { return new Vector3(FaceHalfWidth - u * 2f * FaceHalfWidth, FaceY0 + v * FaceHeight, FaceFrontZ); }

        /// <summary>
        /// Points a perspective camera straight at a face (along the head's own forward), the face window a little under half the screen high; anything standing in front of the
        /// face (nearer than half a face) is clipped by the near plane. Returns the screen rectangle (pixels from the bottom left) of <see cref="FaceSampleUv"/>.
        /// </summary>
        public static Rect FrameFace(Camera cam, Renderer head)
        {
            Matrix4x4 m = HeadMatrix(head);
            Vector3 centre = m.MultiplyPoint3x4(FacePoint(0.5f, 0.45f));
            Vector3 fwd = m.MultiplyVector(Vector3.forward);
            if (fwd.sqrMagnitude < 1e-8f) fwd = head.transform.forward;
            fwd.Normalize();
            float faceH = Mathf.Max(0.02f, (m.MultiplyPoint3x4(FacePoint(0.5f, 1f)) - m.MultiplyPoint3x4(FacePoint(0.5f, 0f))).magnitude);
            const float fov = 30f;
            float dist = faceH / (0.42f * 2f * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
            Vector3 up = m.MultiplyVector(Vector3.up).normalized;
            if (Mathf.Abs(Vector3.Dot(up, fwd)) > 0.9f) up = Vector3.up;
            cam.orthographic = false;
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(centre + fwd * dist, Quaternion.LookRotation(-fwd, up));
            cam.nearClipPlane = Mathf.Max(0.01f, dist - faceH * 0.5f);
            cam.farClipPlane = Mathf.Max(cam.nearClipPlane + 1f, dist + faceH * 60f);
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            Rect s = FaceSampleUv;
            foreach (Vector2 uv in new[] { new Vector2(s.xMin, s.yMin), new Vector2(s.xMax, s.yMin), new Vector2(s.xMin, s.yMax), new Vector2(s.xMax, s.yMax) })
            {
                Vector3 p = cam.WorldToScreenPoint(m.MultiplyPoint3x4(FacePoint(uv.x, uv.y)));
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
            }
            x0 = Mathf.Clamp(x0, 0f, cam.pixelWidth - 2f); y0 = Mathf.Clamp(y0, 0f, cam.pixelHeight - 2f);
            x1 = Mathf.Clamp(x1, x0 + 1f, cam.pixelWidth); y1 = Mathf.Clamp(y1, y0 + 1f, cam.pixelHeight);
            return Rect.MinMaxRect(Mathf.Floor(x0), Mathf.Floor(y0), Mathf.Ceil(x1), Mathf.Ceil(y1));
        }

        // ------------------------------------------------------------------ framing the camera on her

        /// <summary>The contact-sheet views of a slot, as turns round her (degrees; 0 is her front, 35 three-quarter, 145 the back three-quarter).</summary>
        public static float[] Views(string slot)
        {
            if (slot == AvatarCatalogue.Bag) return new[] { 0f, 145f };
            if (slot == AvatarCatalogue.Hair) return new[] { 0f, 35f, 145f };
            return new[] { 0f, 35f };
        }

        /// <summary>Points an orthographic camera at a region of her from a turn round her (the near and far planes hug her, so the place behind does not show).</summary>
        public static void Frame(Camera cam, StarWardrobe w, string slot, float turn)
        {
            Bounds all = BodyBounds(w, "all");
            float h = all.size.y;
            float cy, size;
            switch (Region(slot))
            {
                case "head": cy = all.min.y + h * 0.8f; size = h * 0.34f; break;
                case "torso": cy = all.min.y + h * 0.5f; size = h * 0.36f; break;
                case "legs": cy = all.min.y + h * 0.2f; size = h * 0.21f; break;
                case "feet": cy = all.min.y + h * 0.09f; size = h * 0.14f; break;
                default: cy = all.min.y + h * 0.5f; size = h * 0.58f; break;
            }
            Transform t = w.transform;
            Vector3 fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Vector3 dir = Quaternion.AngleAxis(-turn, Vector3.up) * fwd;
            Vector3 target = new Vector3(all.center.x, cy, all.center.z);
            float dist = h * 2f;
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.transform.position = target + dir * dist + Vector3.up * h * 0.05f;
            cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up);
            cam.nearClipPlane = Mathf.Max(0.01f, dist - h * 0.75f);
            cam.farClipPlane = dist + h * 0.75f;
        }
    }
}
