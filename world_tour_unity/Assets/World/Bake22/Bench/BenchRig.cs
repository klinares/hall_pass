using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WorldTour.Game.Audio;
using WorldTour.Game.Prefs;
using WorldTour.Game.Ui;

namespace WorldTour.World.Bake22.Bench
{
    /// <summary>Named sound events. Only those with a fitting sound already in the game make a noise; the rest are silent.</summary>
    public static class BenchSound
    {
        public static Action<string> Heard;   // tests, and whoever adds the real sounds
        public static void Event(string name)
        {
            if (Heard != null) Heard(name);
            if (!Application.isPlaying) return;
            if (name == "pop") Sfx.Play(SfxId.Pop, 0.8f);
            else if (name == "tap") Sfx.Play(SfxId.Tap, 0.6f);
            else if (name == "scoop" || name == "pour") Snd.Play("cafe.cup");
            else if (name == "golden") Snd.Play("cafe.oven");
            else if (name == "oven" || name == "arrive") Snd.Play("door");
            else if (name == "serve") Snd.Play("cafe.bell");
        }
        public static void Scoop() { Event("scoop"); }
        public static void Pour() { Event("pour"); }
        public static void Knead() { Event("knead"); }
        public static void Fold() { Event("fold"); }
        public static void Cut() { Event("cut"); }
        public static void Oven() { Event("oven"); }
        public static void Pop() { Event("pop"); }
        public static void Tap() { Event("tap"); }
        public static void Golden() { Event("golden"); }
        public static void Arrive() { Event("arrive"); }
        public static void Serve() { Event("serve"); }
    }

    /// <summary>What one bake carries from step to step (how baked, the slashes, the toppings).</summary>
    public static class BakeSession
    {
        public static string Recipe = "";
        public static BenchLook Look = new BenchLook();
        static bool s_past;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { Recipe = ""; Look = new BenchLook(); s_past = false; }

        public static void Enter(StepSpec spec)
        {
            OvenTray.Note(spec);   // POL33
            bool prep = spec.Kind < StepKind.Bake;
            if (spec.RecipeId != Recipe || spec.Kind == StepKind.Measure || (prep && s_past)) { Reset(); Recipe = spec.RecipeId; }
            if (!prep) s_past = true;
        }
    }

    public sealed class BenchButton
    {
        public string Id;
        public RectTransform Rt;
        public Image Back;
        public TextMeshProUGUI Text;
        public Vector2 At, Size;   // canvas units, origin at the middle of the bottom edge
        public bool Shown = true, Enabled = true;
        public Color Colour;
        public bool Contains(Vector2 p) { return Shown && Mathf.Abs(p.x - At.x) <= Size.x * 0.5f && Mathf.Abs(p.y - At.y) <= Size.y * 0.5f; }
        public void Show(bool on) { if (Shown == on) return; Shown = on; Rt.gameObject.SetActive(on); }
        public void Enable(bool on) { if (Enabled == on) return; Enabled = on; Back.color = on ? Colour : new Color(Colour.r, Colour.g, Colour.b, 0.35f); }
    }

    /// <summary>Everything a step draws with: a root on the bench, a screen overlay, the camera, small effects. Destroyed as one.</summary>
    public sealed class BenchRig
    {
        /// <summary>The bench eases the camera to its own views; set false if the room does that.</summary>
        public static bool MovesCamera = true;
        /// <summary>The bench writes the step's line above the bench itself; set false if the room does.</summary>
        public static bool ShowsHeader = true;
        /// <summary>Tests only: a screen size when there is no screen.</summary>
        public static Vector2 ScreenOverride;

        public static readonly Color Cream = new Color(1f, 0.97f, 0.91f, 0.97f), Ink = new Color(0.23f, 0.17f, 0.13f), Coral = new Color(0.94f, 0.52f, 0.42f),
            Sage = new Color(0.56f, 0.73f, 0.55f), Blue = new Color(0.66f, 0.80f, 0.83f), Gold = new Color(1f, 0.82f, 0.30f), Orange = new Color(0.85f, 0.45f, 0.10f), Green = new Color(0.20f, 0.52f, 0.25f);

        public readonly BakeBenchPlace Place;
        public readonly Func<string, string> Line;
        public readonly IBakeMeshes Meshes;
        public readonly bool Still;
        public readonly Transform Root;
        public readonly List<BenchButton> Buttons = new List<BenchButton>(16);

        readonly Canvas _canvas, _fx;
        RectTransform _ring, _ghost, _hintPanel;
        TextMeshProUGUI _hintText;
        readonly Image[] _puffs = new Image[14];
        readonly float[] _puffAge = new float[14];
        readonly Vector2[] _puffVel = new Vector2[14];
        int _nextPuff, _sw, _sh;
        float _scale = 1f, _clock;

        static Sprite s_disc, s_ring, s_undo;
        static Mesh s_box;

        static BenchRig s_current;
        /// <summary>A card of the game is up (or gone): the bench's screen pieces are under the card's canvas order, so they step out of its way.</summary>
        public static void Cover(bool covered)
        {
            if (s_current == null || s_current._canvas == null) return;
            s_current._canvas.enabled = !covered;
            if (s_current._fx != null) s_current._fx.enabled = !covered;   // the ring and finger are a canvas of their own, which stayed up over the card
        }

        public BenchRig(BakeBenchPlace place, Func<string, string> line)
        {
            s_current = this;
            Place = place; Line = line ?? (id => "[" + id + "]");
            Meshes = BakeWire.Meshes;
            Still = GameSettings.ReducedMotion;
            var root = new GameObject("Bake22Bench");
            if (place.gameObject.scene.IsValid() && place.gameObject.scene.isLoaded) SceneManager.MoveGameObjectToScene(root, place.gameObject.scene);
            Root = root.transform;
            Transform b = place.bench != null ? place.bench : place.transform;
            Root.SetPositionAndRotation(b.position, b.rotation);
            _canvas = NewCanvas("Ui", Root, 40);
            _fx = NewCanvas("Fx", _canvas.transform, 41);
            Resize();
            for (int i = 0; i < _puffs.Length; i++) { _puffs[i] = Image((RectTransform)_fx.transform, "Puff", Disc(), new Color(1f, 0.98f, 0.93f, 0f), Vector2.zero, new Vector2(30f, 30f)); _puffs[i].gameObject.SetActive(false); _puffAge[i] = 9f; }
            _ring = Image((RectTransform)_fx.transform, "Ring", RingSprite(), Gold, Vector2.zero, new Vector2(120f, 120f)).rectTransform;
            _ghost = Image((RectTransform)_fx.transform, "Finger", Disc(), new Color(1f, 1f, 1f, 0.75f), Vector2.zero, new Vector2(56f, 56f)).rectTransform;
            _ring.gameObject.SetActive(false); _ghost.gameObject.SetActive(false);
        }

        public void Destroy() { Kill(Root != null ? Root.gameObject : null); Buttons.Clear(); }

        public static void Kill(GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go);
        }

        // ---- screen and bench

        public float ScreenW { get { return ScreenOverride.x > 0f ? ScreenOverride.x : Screen.width; } }
        public float ScreenH { get { return ScreenOverride.y > 0f ? ScreenOverride.y : Screen.height; } }
        public float Top { get { return ScreenH / _scale; } }
        public float HalfWidth { get { return ScreenW * 0.5f / _scale; } }
        public Vector2 Units(Vector2 screen) { return BenchLayout.ToUnits(screen, ScreenW, ScreenH); }

        public void Resize()
        {
            int w = (int)ScreenW, h = (int)ScreenH;
            if (w == _sw && h == _sh) return;
            _sw = w; _sh = h;
            _scale = BenchLayout.Scale(w, h);
            _canvas.scaleFactor = _scale;
        }

        /// <summary>The point of the bench (x right, z away, metres) under a screen point, on a level plane <paramref name="height"/> above it.</summary>
        public bool TryBench(Vector2 screen, float height, out Vector2 p)
        {
            p = Vector2.zero;
            if (Place.cam == null) return false;
            Ray ray = Place.cam.ScreenPointToRay(screen);
            var plane = new Plane(Root.up, Root.position + Root.up * height);
            float t;
            if (!plane.Raycast(ray, out t)) return false;
            Vector3 l = Quaternion.Inverse(Root.rotation) * (ray.GetPoint(t) - Root.position);
            p = new Vector2(l.x, l.z);
            return true;
        }

        public Vector2 BenchToUnits(float x, float y, float z) { return WorldToUnits(Root.position + Root.rotation * new Vector3(x, y, z)); }
        public Vector2 WorldToUnits(Vector3 world)
        {
            if (Place.cam == null) return new Vector2(0f, Top * 0.5f);
            return Units(Place.cam.WorldToScreenPoint(world));
        }

        public void EaseCamera(Transform view, float dt)
        {
            if (!MovesCamera || view == null || Place.cam == null) return;
            Transform c = Place.cam.transform;
            float k = Still ? 1f : 1f - Mathf.Exp(-6f * dt);
            c.SetPositionAndRotation(Vector3.Lerp(c.position, view.position, k), Quaternion.Slerp(c.rotation, view.rotation, k));
        }

        // ---- the things on the bench

        public Material Mat(Material m) { return m != null ? m : Place.dough; }

        public static Mesh Box()
        {
            if (s_box != null) return s_box;
            var v = new Vector3[24]; var n = new Vector3[24]; var uv = new Vector2[24]; var t = new int[36];
            Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            for (int f = 0; f < 6; f++)
            {
                Vector3 d = dirs[f], a = new Vector3(d.y, d.z, d.x), b = Vector3.Cross(d, a);
                int o = f * 4;
                v[o] = (d - a - b) * 0.5f; v[o + 1] = (d + a - b) * 0.5f; v[o + 2] = (d + a + b) * 0.5f; v[o + 3] = (d - a + b) * 0.5f;
                for (int i = 0; i < 4; i++) n[o + i] = d;
                uv[o] = Vector2.zero; uv[o + 1] = Vector2.right; uv[o + 2] = Vector2.one; uv[o + 3] = Vector2.up;
                int q = f * 6;
                t[q] = o; t[q + 1] = o + 1; t[q + 2] = o + 2; t[q + 3] = o; t[q + 4] = o + 2; t[q + 5] = o + 3;
            }
            s_box = new Mesh { name = "Bake22Box", hideFlags = HideFlags.DontSave };
            s_box.vertices = v; s_box.normals = n; s_box.uv = uv; s_box.triangles = t; s_box.RecalculateBounds();
            return s_box;
        }

        /// <summary>A holder at <paramref name="at"/> (bench metres, bottom middle) with the mesh inside fitted to <paramref name="size"/>, whatever its own size and pivot. A null mesh is a box.</summary>
        /// <param name="keepAspect">Tools: one scale for all three ways, the largest that stays inside <paramref name="size"/>.</param>
        /// <param name="ownColour">Use <paramref name="mat"/> even when the mesh carries its own colours.</param>
        public Transform Part(string name, Mesh mesh, Material mat, Vector3 at, Vector3 size, Transform parent = null, bool keepAspect = false, bool ownColour = false)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent != null ? parent : Root, false);
            holder.localPosition = at;
            var child = new GameObject("Mesh");
            child.transform.SetParent(holder, false);
            if (mesh == null) mesh = Box();
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = child.AddComponent<MeshRenderer>();
            // the room's meshes carry their colours in the vertices: drawn with the food material they come with
            Material food = !ownColour && mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) ? Place.food : null;
            r.sharedMaterial = food != null ? food : Mat(mat);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Bounds bb = mesh.bounds;
            var s = new Vector3(size.x / Mathf.Max(1e-4f, bb.size.x), size.y / Mathf.Max(1e-4f, bb.size.y), size.z / Mathf.Max(1e-4f, bb.size.z));
            if (keepAspect) { float m = Mathf.Min(s.x, Mathf.Min(s.y, s.z)); s = new Vector3(m, m, m); }
            child.transform.localScale = s;
            child.transform.localPosition = new Vector3(-bb.center.x * s.x, -(bb.center.y - bb.extents.y) * s.y, -bb.center.z * s.z);
            return holder;
        }

        public Mesh Tool(string id) { return Meshes != null ? Meshes.Tool(id) : null; }
        // BAKES31: the dog biscuit is flour, pumpkin and egg: its dough is pumpkin orange and no butter stands on the table
        bool _dog, _pumpkin;
        public void ForDogs(StepSpec spec) { _dog = spec.RecipeId == "dog_biscuit"; _pumpkin = _dog && spec.Kind != StepKind.Measure; }   // the measured heap is flour
        public Mesh Ball() { return _pumpkin ? Tool("pumpkin_ball") : Meshes != null ? Meshes.DoughBall() : null; }
        public Mesh Sheet(float w, float d, int layers) { return _pumpkin ? Tool(w > 0.5f ? "pumpkin_sheet" : "pumpkin_piece") : Meshes != null ? Meshes.DoughSheet(w, d, layers) : null; }
        public Mesh Tri() { return Meshes != null ? Meshes.Triangle() : null; }

        /// <summary>The bounds of everything under <paramref name="t"/>, in the space of <paramref name="space"/>.</summary>
        public static Bounds LocalBounds(Transform t, Transform space)
        {
            var filters = t.GetComponentsInChildren<MeshFilter>();
            var b = new Bounds(); bool any = false;
            Matrix4x4 to = space.worldToLocalMatrix;
            foreach (var f in filters)
            {
                if (f.sharedMesh == null) continue;
                Matrix4x4 m = to * f.transform.localToWorldMatrix;
                Bounds mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>A pastry under its own holder; <paramref name="pastry"/> gets the object to hand to SetBake. Fitted with <see cref="Fit"/>.</summary>
        public Transform Pastry(string recipeId, string look, float bake, Transform parent, out GameObject pastry)
        {
            var holder = new GameObject("PastryHolder").transform;
            holder.SetParent(parent != null ? parent : Root, false);
            pastry = Meshes != null ? Meshes.Pastry(recipeId, look, bake, holder) : null;
            if (pastry == null) pastry = Part("Plain", null, Place.dough, Vector3.zero, new Vector3(0.4f, 0.12f, 0.2f), holder).gameObject;
            return holder;
        }

        /// <summary>Scales the holder so the pastry is at most w by d, stood on <paramref name="at"/>. Call with no yaw set.</summary>
        public static void Fit(Transform holder, Vector3 at, float w, float d)
        {
            holder.localScale = Vector3.one; holder.localRotation = Quaternion.identity; holder.localPosition = Vector3.zero;
            Bounds b = LocalBounds(holder, holder);
            float s = Mathf.Min(w / Mathf.Max(1e-4f, b.size.x), d / Mathf.Max(1e-4f, b.size.z));
            holder.localScale = new Vector3(s, s, s);
            holder.localPosition = at - new Vector3(b.center.x * s, (b.center.y - b.extents.y) * s, b.center.z * s);
        }

        // ---- the overlay

        static Canvas NewCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order; }
            else
            {
                c.overrideSorting = true; c.sortingOrder = order;
                var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            return c;
        }

        public RectTransform Ui { get { return (RectTransform)_canvas.transform; } }

        static Sprite Circle(float inner)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                    float a = Mathf.Clamp01(31.5f - r) * Mathf.Clamp01(r - inner + 1f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            s.hideFlags = HideFlags.DontSave;
            return s;
        }

        public static Sprite Disc() { if (s_disc == null) s_disc = Circle(0f); return s_disc; }
        static Sprite RingSprite() { if (s_ring == null) s_ring = Circle(26f); return s_ring; }

        public static Image Image(RectTransform parent, string name, Sprite sprite, Color colour, Vector2 at, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var i = go.AddComponent<Image>(); i.sprite = sprite; i.color = colour; i.raycastTarget = false;
            return i;
        }

        public TextMeshProUGUI Label(RectTransform parent, string text, Vector2 at, Vector2 size, float font, Color colour)
        {
            var go = new GameObject("Label", typeof(RectTransform)); go.layer = 5;
            var rt = (RectTransform)go.transform; rt.SetParent(parent != null ? parent : Ui, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at; rt.sizeDelta = size;
            var t = go.AddComponent<TextMeshProUGUI>();
            Theme.ApplyFont(t, FontRole.BodyBold);
            t.fontSize = font; t.alignment = TextAlignmentOptions.Midline; t.raycastTarget = false; t.color = colour;
            t.enableAutoSizing = true; t.fontSizeMax = font; t.fontSizeMin = Mathf.Min(font, 16f);
            t.text = text;
            return t;
        }

        /// <summary>A label parented to another graphic, filling it.</summary>
        public TextMeshProUGUI LabelIn(Image panel, string text, float font, Color colour)
        {
            var t = Label(panel.rectTransform, text, Vector2.zero, Vector2.zero, font, colour);
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(8f, 4f); rt.offsetMax = new Vector2(-8f, -4f);
            return t;
        }

        public BenchButton Button(string id, string text, Vector2 at, Vector2 size, Color colour)
        {
            size = new Vector2(Mathf.Max(size.x, BenchLayout.Button), Mathf.Max(size.y, BenchLayout.Button));
            var img = Image(Ui, id, null, colour, at, size);
            var b = new BenchButton { Id = id, Rt = img.rectTransform, Back = img, At = at, Size = size, Colour = colour };
            if (!string.IsNullOrEmpty(text)) b.Text = LabelIn(img, text, 26f, Ink);
            Buttons.Add(b);
            return b;
        }

        public BenchButton ButtonAt(Vector2 units)
        {
            for (int i = 0; i < Buttons.Count; i++) if (Buttons[i].Contains(units) && Buttons[i].Enabled) return Buttons[i];
            return null;
        }

        /// <summary>A line with its {name} places filled in.</summary>
        public string Fill(string lineId, string name, string value) { return Line(lineId).Replace("{" + name + "}", value); }

        /// <summary>An arrow curling back, for undo: no word needed.</summary>
        public void UndoIcon(BenchButton b)
        {
            Image(b.Rt, "Undo", UndoSprite(), Ink, new Vector2(0f, b.Size.y * 0.5f), new Vector2(64f, 64f));
        }

        /// <summary>Three quarters of a ring, open at the top left, with its head there pointing back the way it came.</summary>
        static Sprite UndoSprite()
        {
            if (s_undo != null) return s_undo;
            const int n = 64;
            const float cx = 32f, cy = 29f, mid = 18f, half = 4f, end = 150f * Mathf.Deg2Rad;
            // the head: its base across the ring at the open end, its tip on along the ring
            var radial = new Vector2(Mathf.Cos(end), Mathf.Sin(end));
            var tangent = new Vector2(-radial.y, radial.x);
            var foot = new Vector2(cx, cy) + radial * mid;
            Vector2 a = foot + radial * 11f, c = foot - radial * 11f, tip = foot + tangent * 17f;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cover = 0f;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            var p = new Vector2(x + (sx + 0.5f) / 3f, y + (sy + 0.5f) / 3f);
                            float dx = p.x - cx, dy = p.y - cy, r = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                            bool ring = Mathf.Abs(r - mid) <= half && !(ang > 60f && ang < 150f);
                            float d1 = Side(p, a, c), d2 = Side(p, c, tip), d3 = Side(p, tip, a);
                            bool head = !((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f));
                            if (ring || head) cover += 1f / 9f;
                        }
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(cover) * 255f));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            s_undo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            s_undo.hideFlags = HideFlags.DontSave;
            return s_undo;
        }

        static float Side(Vector2 p, Vector2 a, Vector2 b) { return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y); }

        /// <summary>A few of a baker's things at the edges of the marble, out of the way of her hands: different ones at different steps.</summary>
        public void Worktop(StepKind kind)
        {
            switch (kind)
            {
                case StepKind.Measure:   // BAKES31: the dog's egg stands where the number card does not cover it
                    Prop("rolling_pin", -0.84f, 0.13f, 84f, 0.50f); Prop("cloth", -0.72f, 0.39f, 8f, 0.25f);
                    if (_dog) Prop("egg", 0.02f, 0.39f, 0f, 0.13f); else Prop("butter_dish", 0.70f, 0.39f, 0f, 0.21f);
                    break;
                case StepKind.Knead: Prop("flour", 0.02f, 0.34f, 0f, 0.34f); Prop("flour", -0.46f, -0.12f, 30f, 0.24f); Prop("rolling_pin", 0.80f, 0.06f, 96f, 0.56f); Prop("cloth", -0.72f, 0.36f, -10f, 0.25f); break;
                case StepKind.Fold: Prop("flour", -0.30f, 0.38f, 0f, 0.34f); Prop("rolling_pin", -0.82f, 0.02f, 86f, 0.52f); Prop("butter_dish", 0.76f, 0.35f, 0f, 0.21f); break;
                case StepKind.Cut: Prop("flour", 0.34f, 0.37f, 0f, 0.34f); Prop("rolling_pin", -0.82f, 0.02f, 93f, 0.52f); break;
                case StepKind.Shape: Prop("flour", -0.02f, 0.43f, 0f, 0.34f); Prop("cloth", 0.77f, 0.38f, -12f, 0.24f); Prop("rolling_pin", -0.86f, -0.04f, 90f, 0.46f); break;
                case StepKind.Decorate: Prop("cloth", -0.72f, 0.34f, 10f, 0.25f); Prop("butter_dish", 0.73f, 0.34f, 0f, 0.20f); break;
            }
        }

        void Prop(string id, float x, float z, float yaw, float width)
        {
            Mesh m = Tool(id);
            if (m == null) return;
            float depth = width * m.bounds.size.z / Mathf.Max(1e-4f, m.bounds.size.x);
            float height = width * m.bounds.size.y / Mathf.Max(1e-4f, m.bounds.size.x);
            var t = Part("Prop_" + id, m, Place.paper, new Vector3(x, 0f, z), new Vector3(width, height, depth), null, true);
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>The instruction line across the top.</summary>
        public void Header(string lineId)
        {
            if (!ShowsHeader || string.IsNullOrEmpty(lineId)) return;
            var p = Image(Ui, "Header", null, Cream, new Vector2(0f, Top - 52f), new Vector2(760f, 76f));
            LabelIn(p, Line(lineId), 32f, Ink);
        }

        public void ShowHint(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return;
            if (_hintPanel == null)
            {
                var p = Image(Ui, "Hint", null, new Color(1f, 0.90f, 0.62f, 0.97f), new Vector2(0f, Top - 128f), new Vector2(660f, 64f));
                _hintPanel = p.rectTransform; _hintText = LabelIn(p, "", 26f, Ink);
            }
            _hintText.text = Line(lineId);
            _hintPanel.gameObject.SetActive(true);
        }

        public void HideHint() { if (_hintPanel != null) _hintPanel.gameObject.SetActive(false); }

        // ---- small effects

        public void Puff(Vector2 at, int n)
        {
            if (Still) return;
            for (int k = 0; k < n; k++)
            {
                int i = _nextPuff; _nextPuff = (_nextPuff + 1) % _puffs.Length;
                float a = (i * 137 % 360) * Mathf.Deg2Rad;
                _puffAge[i] = 0f;
                _puffVel[i] = new Vector2(Mathf.Cos(a), Mathf.Abs(Mathf.Sin(a))) * 90f;
                _puffs[i].rectTransform.anchoredPosition = at;
                _puffs[i].gameObject.SetActive(true);
            }
        }

        /// <summary>The highlight on what to touch next, and after a quiet spell the demo finger moving from one point to the other.</summary>
        public void Guide(bool show, Vector2 from, Vector2 to, bool demo, float dt)
        {
            _clock += dt;
            if (_ring.gameObject.activeSelf != show) _ring.gameObject.SetActive(show);
            if (_ghost.gameObject.activeSelf != (show && demo)) _ghost.gameObject.SetActive(show && demo);
            if (show)
            {
                _ring.anchoredPosition = from;
                // BAKES31: on a button with a long label (almond flour) the ring is stretched round the words, never across them
                var around = new Vector2(120f, 120f);
                for (int i = 0; i < Buttons.Count; i++) { var b = Buttons[i]; if (b.Shown && b.At == from && b.Text != null && b.Text.preferredWidth > 96f) around.x = b.Text.preferredWidth + 90f; }
                if (_ring.sizeDelta != around) _ring.sizeDelta = around;
                float s = Still ? 1f : 1f + 0.08f * Mathf.Sin(_clock * 4f);
                _ring.localScale = new Vector3(s, s, 1f);
                if (demo)
                {
                    float t = Still ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Repeat(_clock, 1.6f) / 1.1f));
                    _ghost.anchoredPosition = Vector2.Lerp(from, to, t);
                }
            }
            for (int i = 0; i < _puffs.Length; i++)
            {
                if (_puffAge[i] > 0.5f) continue;
                _puffAge[i] += dt;
                if (_puffAge[i] > 0.5f) { _puffs[i].gameObject.SetActive(false); continue; }
                _puffs[i].rectTransform.anchoredPosition += _puffVel[i] * dt;
                _puffs[i].color = new Color(1f, 0.98f, 0.93f, 0.8f * (1f - _puffAge[i] * 2f));
            }
        }
    }
}
