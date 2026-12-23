using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using WorldTour.Game.Prefs;
using WorldTour.World.Gameplay;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// STEAM15L: the Gear Works machine itself, built at run time in the factory yard of Brasswick from our own meshes (no CreatePrimitive, no collider class, nothing in the scene bundle): a back board with a row of six meshing gears on it (teeth 12 16 12 20 12 16,
    /// module 0.09, so the pitch circles touch), a lectern for the child to stand at, a lamp on it. The row stands in the yard at x = 2.4, z = 6.5 to 13.5, facing east, so it is in view through the yard gate (x = 9.6, z = 3 to 7) from the square and
    /// from the street. Everything is one plain material tinted by a property block (the town's own method). <see cref="Steam15GearTurner"/> turns the gears at the speeds their teeth say.
    /// </summary>
    public sealed class Steam15GearWorld
    {
        public static readonly int[] TeethRow = { 12, 16, 12, 20, 12, 16 };
        /// <summary>ART-G switch: the back board in lighter wood (the pack's bench wood, already loaded) with plank seams (not on Lite). False = the dark board of before.</summary>
        public static bool PlankBoard = true;
        /// <summary>BUILD25 switch: the back board in a pale flat colour, so the gears, their teeth and the turn arrows read against it (the wood was too dark, worst on Lite). False = the wood of before.</summary>
        public static bool LightBoard = true;
        public static readonly Color PaleBoard = new Color(1.6f, 1.45f, 1.15f);   // above 1 on purpose: the board faces away from the light
        static Material s_Board, s_BoardFrom;

        static Material BoardWood()
        {
            Material src = Steam15Skin.CurrentTier == Steam15Skin.Tier.Off ? null : Steam15Skin.For(Steam15Skin.Role.DarkWood);
            if (src == null) return null;
            if (s_Board != null && s_BoardFrom == src) return s_Board;
            s_BoardFrom = src; s_Board = new Material(src) { name = "Steam15Skin_Board" };
            if (s_Board.HasProperty("_BaseColor"))
            {
                Color c = src.GetColor("_BaseColor"), t = Steam15Skin.TintOf(Steam15Skin.Role.DarkWood);
                s_Board.SetColor("_BaseColor", new Color(c.r / t.r * 1.15f, c.g / t.g * 1.05f, c.b / t.b * 0.95f, 1f));
            }
            return s_Board;
        }
        public const float Module = 0.09f, Thick = 0.14f, ZigZag = 0.8f;
        /// <summary>Where the row's centre stands in the yard, and where the lectern stands (candidates; the first one the walk mask calls standable is used).</summary>
        public static readonly Vector3 FrameAt = new Vector3(2.4f, 0f, 10.0f);
        public static readonly Vector2[] LecternSpots = { new Vector2(5.8f, 9.5f), new Vector2(6.2f, 8.4f), new Vector2(5.6f, 10.8f), new Vector2(7.0f, 9.5f), new Vector2(6.5f, 12.0f) };

        public Transform Root, Frame, Lectern;
        public Steam15GearTurner Turner;
        public Vector3 LecternPos;
        public float RowLength;
        readonly List<Renderer> _lamps = new List<Renderer>();
        MaterialPropertyBlock _pb;
        Material _plain;

        static readonly Color Iron = new Color(0.20f, 0.20f, 0.23f), DarkWood = new Color(0.30f, 0.19f, 0.12f), Brass = new Color(0.82f, 0.62f, 0.20f), Copper = new Color(0.72f, 0.42f, 0.22f),
            Steel = new Color(0.56f, 0.58f, 0.62f), Wine = new Color(0.45f, 0.14f, 0.18f), Red = new Color(0.78f, 0.16f, 0.12f), Green = new Color(0.30f, 0.80f, 0.35f);

        /// <summary>The row's gear centres in the frame's own plane (u along the row, v up), the pitch circles touching, the row going up and down by <see cref="ZigZag"/>. Pure function: the edit-mode tests check that every neighbour pair is exactly one pitch-radius sum apart and that the row fits the yard.</summary>
        public static Vector2[] RowCentres(int[] teeth, float module, float zigzag, float vBase)
        {
            var c = new Vector2[teeth.Length]; float u = 0f;
            for (int i = 0; i < teeth.Length; i++)
            {
                float v = vBase + (i % 2 == 0 ? 0f : zigzag);
                if (i > 0)
                {
                    float s = Steam15GearMeshes.PitchRadius(teeth[i - 1], module) + Steam15GearMeshes.PitchRadius(teeth[i], module), dv = v - c[i - 1].y;
                    u += Mathf.Sqrt(Mathf.Max(0.0001f, s * s - dv * dv));
                }
                c[i] = new Vector2(u, v);
            }
            float mid = (c[0].x + c[c.Length - 1].x) * 0.5f;
            for (int i = 0; i < c.Length; i++) c[i].x -= mid;   // centred on the frame
            return c;
        }

        /// <summary>The turning angle (radians) of each gear at rest so that the teeth of neighbours mesh (tooth of one in the gap of the next): the rule derived in the design: theta_j = alpha + pi - p_j (1/2 - phi_i), phi_i = ((alpha - theta_i) / p_i) mod 1.</summary>
        public static float[] MeshPhases(int[] teeth, Vector2[] c)
        {
            var th = new float[teeth.Length];
            th[0] = 0f;
            for (int i = 1; i < teeth.Length; i++)
            {
                Vector2 d = c[i] - c[i - 1]; float alpha = Mathf.Atan2(d.y, d.x);
                float pi = Mathf.PI * 2f / teeth[i - 1], pj = Mathf.PI * 2f / teeth[i];
                float phi = Mathf.Repeat((alpha - th[i - 1]) / pi, 1f);
                th[i] = alpha + Mathf.PI - pj * (0.5f - phi);
            }
            return th;
        }

        public static Steam15GearWorld Build(Transform parent, Material plain, Steam15Place place)
        {
            var w = new Steam15GearWorld { _plain = plain, _pb = new MaterialPropertyBlock() };
            var root = new GameObject("Steam15GearWorks").transform; root.SetParent(parent, false); w.Root = root;
            Vector3 f = FrameAt; f.y = place != null ? place.GroundAt(f) : 0f;
            var frame = new GameObject("GearFrame").transform; frame.SetParent(root, false); frame.position = f; frame.rotation = Quaternion.Euler(0f, 90f, 0f);   // local +x runs south, local +z faces east
            w.Frame = frame;
            // the back board, a top beam, two end posts, two pipes
            var back = w.Part(frame, "Board", Steam15GearMeshes.Cube(), new Vector3(0f, 2.2f, -0.16f), new Vector3(6.9f, 3.6f, 0.12f), DarkWood);
            if (PlankBoard)
            {
                Material wood = LightBoard ? null : BoardWood(); var br = back.GetComponent<Renderer>();
                if (LightBoard) w.Tint(br, PaleBoard);
                else if (wood != null) { br.SetPropertyBlock(null); br.sharedMaterial = wood; } else w.Tint(br, new Color(0.52f, 0.36f, 0.22f));
                if (!LiteLevel.On)
                    for (int i = 1; i < 9; i++) w.Part(frame, "Seam" + i, Steam15GearMeshes.Cube(), new Vector3(-3.45f + i * 6.9f / 9f, 2.2f, -0.095f), new Vector3(0.035f, 3.6f, 0.012f), DarkWood);
            }
            w.Part(frame, "TopBeam", Steam15GearMeshes.Cube(), new Vector3(0f, 4.06f, -0.1f), new Vector3(7.1f, 0.16f, 0.3f), Brass);
            w.Part(frame, "BottomBeam", Steam15GearMeshes.Cube(), new Vector3(0f, 0.34f, -0.1f), new Vector3(7.1f, 0.16f, 0.3f), Iron);
            w.Part(frame, "PostL", Steam15GearMeshes.Cube(), new Vector3(-3.5f, 2.2f, -0.1f), new Vector3(0.18f, 3.9f, 0.3f), Iron);
            w.Part(frame, "PostR", Steam15GearMeshes.Cube(), new Vector3(3.5f, 2.2f, -0.1f), new Vector3(0.18f, 3.9f, 0.3f), Iron);
            var pipe = w.Part(frame, "Pipe", Steam15GearMeshes.Cylinder(), new Vector3(0f, 4.35f, -0.1f), new Vector3(0.16f, 0.16f, 7.0f), Copper); pipe.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // the gears, on axles
            Vector2[] c = RowCentres(TeethRow, Module, ZigZag, 1.5f); float[] ph = MeshPhases(TeethRow, c);
            var gears = new Transform[TeethRow.Length]; var turn = frame.gameObject.AddComponent<Steam15GearTurner>();
            Color[] cols = { Brass, Copper, Steel, Brass, Copper, Steel };
            for (int i = 0; i < TeethRow.Length; i++)
            {
                var axle = w.Part(frame, "Axle" + i, Steam15GearMeshes.Cylinder(), new Vector3(c[i].x, c[i].y, -0.02f), new Vector3(0.14f, 0.14f, 0.4f), Iron);
                var g = w.Part(frame, "Gear" + i + "_" + TeethRow[i], Steam15GearMeshes.Gear(TeethRow[i], Module, Thick), new Vector3(c[i].x, c[i].y, 0.06f), Vector3.one, cols[i]);
                var hub = w.Part(g, "Hub", Steam15GearMeshes.Cylinder(), new Vector3(0f, 0f, 0.09f), new Vector3(0.22f, 0.22f, 0.06f), Iron);
                g.localRotation = Quaternion.Euler(0f, 0f, ph[i] * Mathf.Rad2Deg); gears[i] = g;
            }
            w.RowLength = c[c.Length - 1].x - c[0].x + Steam15GearMeshes.PitchRadius(TeethRow[0], Module) + Steam15GearMeshes.PitchRadius(TeethRow[TeethRow.Length - 1], Module);
            turn.Setup(gears, TeethRow, ph);
            w.Turner = turn;
            // blockers along the board so she does not walk through it
            for (int i = 0; i < 4; i++)
            {
                var o = new GameObject("Block"); o.transform.SetParent(frame, false); o.transform.localPosition = new Vector3(-2.7f + i * 1.8f, 0f, 0f);
                var ob = o.AddComponent<Obstacle>(); ob.radius = 1.0f;
            }
            // the lectern: a post, a slanted desk, a lamp
            Vector2 spot = LecternSpots[0];
            if (place != null) foreach (Vector2 s in LecternSpots) if (place.IsStandable(new Vector3(s.x, 0f, s.y), 0.6f)) { spot = s; break; }
            Vector3 lp = new Vector3(spot.x, 0f, spot.y); lp.y = place != null ? place.GroundAt(lp) : 0f; w.LecternPos = lp;
            var lec = new GameObject("GearLectern").transform; lec.SetParent(root, false); lec.position = lp; lec.rotation = Quaternion.Euler(0f, -90f, 0f); w.Lectern = lec;   // its front faces the gate (east): local -z looks east
            w.Part(lec, "Foot", Steam15GearMeshes.Cube(), new Vector3(0f, 0.08f, 0f), new Vector3(0.9f, 0.16f, 0.7f), Iron);
            w.Part(lec, "Post", Steam15GearMeshes.Cube(), new Vector3(0f, 0.55f, 0f), new Vector3(0.28f, 0.9f, 0.28f), Brass);
            var desk = w.Part(lec, "Desk", Steam15GearMeshes.Cube(), new Vector3(0f, 1.06f, 0f), new Vector3(0.95f, 0.08f, 0.7f), DarkWood); desk.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            w.Part(lec, "Lever", Steam15GearMeshes.Cylinder(), new Vector3(0.25f, 1.25f, 0.05f), new Vector3(0.06f, 0.06f, 0.3f), Iron).localRotation = Quaternion.Euler(-60f, 0f, 0f);
            w.Part(lec, "Knob", Steam15GearMeshes.Cube(), new Vector3(0.25f, 1.42f, 0.18f), new Vector3(0.12f, 0.12f, 0.12f), Wine);
            var lamp = w.Part(lec, "Lamp", Steam15GearMeshes.Cube(), new Vector3(-0.25f, 1.2f, 0.1f), new Vector3(0.16f, 0.16f, 0.16f), Red); w._lamps.Add(lamp.GetComponent<Renderer>());
            var lob = new GameObject("Block"); lob.transform.SetParent(lec, false); var lo = lob.AddComponent<Obstacle>(); lo.radius = 0.5f;
            return w;
        }

        /// <summary>A mesh part: filter, renderer with the plain material tinted by a property block, no collider, no shadows (the town's own choice for runtime parts).</summary>
        internal Transform Part(Transform parent, string name, Mesh mesh, Vector3 local, Vector3 scale, Color c)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = local; go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); if (_plain != null) r.sharedMaterial = _plain;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            Material skin = Steam15Skin.Pick(c, Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z)));   // ARTC: brass, iron, wood, copper and steel take the pack's material (when it is loaded)
            if (skin != null) r.sharedMaterial = skin; else Tint(r, c);
            return go.transform;
        }

        void Tint(Renderer r, Color c) { if (_plain != null && r.sharedMaterial != _plain) r.sharedMaterial = _plain; _pb.Clear(); _pb.SetColor("_BaseColor", c); _pb.SetColor("_Color", c); r.SetPropertyBlock(_pb); }

        /// <summary>The lamp on the lectern: red while the machine is stopped, green while it runs.</summary>
        public void SetLamp(bool running) { foreach (Renderer r in _lamps) if (r != null) Tint(r, running ? Green : Red); }

        public void Destroy() { if (Root != null) Object.Destroy(Root.gameObject); Root = null; }
    }

    /// <summary>
    /// STEAM15L: turns the Gear Works' gears at the speeds their teeth say (gear j turns T0/Tj times as fast as gear 0, the other way from its neighbour). <see cref="Show"/> says how many gears are in the machine (the others are hidden; each new one pops in), <see cref="Run"/> whether the row turns.
    /// Stands still while reduced motion is on. Six transforms: free on every device.
    /// </summary>
    [Preserve]
    public sealed class Steam15GearTurner : MonoBehaviour
    {
        Transform[] _g = new Transform[0]; int[] _teeth = new int[0]; float[] _phase = new float[0], _pop = new float[0];
        float _angle, _speed = 24f; bool _run; int _shown;
        public const float PopSeconds = 0.35f;
        public int Shown { get { return _shown; } }
        public bool Running { get { return _run; } }

        public void Setup(Transform[] gears, int[] teeth, float[] phase)
        {
            _g = gears; _teeth = teeth; _phase = phase; _pop = new float[gears.Length];
            for (int i = 0; i < _pop.Length; i++) _pop[i] = -1f;
            Show(gears.Length);
        }

        /// <summary>Gears 0 to n-1 are in the machine; a gear that was not there pops in.</summary>
        public void Show(int n)
        {
            n = Mathf.Clamp(n, 0, _g.Length);
            for (int i = 0; i < _g.Length; i++)
            {
                if (_g[i] == null) continue;
                bool on = i < n;
                if (on && !_g[i].gameObject.activeSelf) { _pop[i] = Time.time; _g[i].localScale = Vector3.zero; }
                _g[i].gameObject.SetActive(on);
            }
            _shown = n;
        }

        public void Run(bool on, float degreesPerSecond = 24f) { _run = on; _speed = degreesPerSecond; }

        /// <summary>The angle of gear i in degrees at the turner's own clock (the edit-mode tests and the browser test read it).</summary>
        public float AngleOf(int i)
        {
            if (i < 0 || i >= _teeth.Length) return 0f;
            float sign = (i % 2 == 0) ? 1f : -1f;
            return _phase[i] * Mathf.Rad2Deg + sign * (_teeth[0] / (float)_teeth[i]) * _angle;
        }

        void Update()
        {
            if (_g.Length == 0) return;
            bool still = GameSettings.ReducedMotion;
            if (_run && !still) { _angle += _speed * Time.deltaTime; if (_angle > 36000f) _angle -= 36000f; }
            for (int i = 0; i < _g.Length; i++)
            {
                var t = _g[i]; if (t == null || !t.gameObject.activeSelf) continue;
                if (_run && !still) t.localRotation = Quaternion.Euler(0f, 0f, AngleOf(i));
                if (_pop[i] >= 0f)
                {   // a gear that was just fitted: a short pop with a little overshoot
                    float k = (Time.time - _pop[i]) / PopSeconds;
                    if (k >= 1f) { _pop[i] = -1f; t.localScale = Vector3.one; }
                    else t.localScale = Vector3.one * Mathf.Clamp01(k < 0.7f ? k / 0.7f * 1.12f : 1.12f - (k - 0.7f) / 0.3f * 0.12f);
                }
            }
        }
    }
}
