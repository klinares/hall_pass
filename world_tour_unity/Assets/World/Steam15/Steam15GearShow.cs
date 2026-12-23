using System;
using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Data;
using WorldTour.Core.Maths;
using WorldTour.Core.Maths.Gen;
using WorldTour.Game.Prefs;

namespace WorldTour.World.Steam15
{
    /// <summary>
    /// ART-G: the Gear Works board agrees with the question on the card. Seen from the front, gear 1 is on the left and the count goes right; before the answer the board shows only what the question states (all gears still; a turning arrow on gear 1 when its direction is stated; an output gear that is the answer is not there);
    /// after the right answer the gears turn the true way at the true speeds. Stated tooth counts are built tooth by tooth from the Gear Works' own cube and cylinder meshes (no new mesh). False = the six-gear machine of before.
    /// </summary>
    public sealed class Steam15GearShow : MonoBehaviour
    {
        public static bool On = true;

        public sealed class Cog
        {
            public int Teeth; public bool Counted;      // Counted: the question states the number of teeth
            public float U, V;                          // as the reader sees it: U to the right, V up
            public int Plane;                           // 1 = in front (the second gear on a shaft, and what it drives)
            public bool Shaft;                          // on the same shaft as the gear before (else it meshes with it)
            public float Speed;                         // gear 1 = 1; positive = clockwise from the front; 0 = still
            public int Arrow;                           // +1 clockwise, -1 counterclockwise, 0 none
        }

        public const float PlaneStep = 0.15f, MidV = 2.2f, ArrowSpeed = 40f;
        static float R(int teeth) { return Steam15GearMeshes.PitchRadius(teeth, Steam15GearWorld.Module); }

        static int I(JsonValue c, string k) { return (int)c[k].Number; }

        /// <summary>The gears the board shows for a question (null = an op this does not know: the machine is left as it is). Pure.</summary>
        public static List<Cog> Plan(GearQuestion q, bool answered)
        {
            if (q == null || q.calc == null) return null;
            JsonValue c = q.calc; string op = c["op"] != null ? c["op"].String : "";
            var teeth = new List<int>(); var shaft = new List<bool>(); bool counted = false; int first = 1; bool stated = false;
            Action<int, bool> add = (t, s) => { teeth.Add(t); shaft.Add(s); };
            switch (op)
            {
                case "chain_dir":
                {
                    first = c["first"].String == "ccw" ? -1 : 1; stated = true;
                    var links = new List<string>(); foreach (JsonValue l in c["links"].Items) links.Add(l.String);
                    bool shared = links.Contains("axle");
                    add(links.Count < 5 ? 16 : 12, false);
                    for (int i = 0; i < links.Count; i++) add(shared ? (i == 0 ? 16 : 12) : links.Count < 5 ? 16 : 12, links[i] == "axle");
                    break;
                }
                case "count_same":
                case "pick_idler":
                {
                    int n = I(c, "n"); if (op == "pick_idler" && answered) n += (int)Steam15GearMath.Parse(Steam15GearMath.Compute(q)).N;
                    for (int i = 0; i < n; i++) add(n <= 5 ? (n <= 4 ? 16 : 12) : 12, false);
                    break;
                }
                case "faster": case "times": case "frac": case "turns": case "turns_back":
                    counted = true; add(I(c, "drive"), false); add(I(c, "driven"), false); break;
                case "compound_times": case "compound_turns":
                    counted = true; add(c["stages"][0][0].Int, false); add(c["stages"][0][1].Int, false); add(c["stages"][1][0].Int, true); add(c["stages"][1][1].Int, false); break;
                case "pick_driven": case "pick_turns":
                    counted = true; add(I(c, "drive"), false); if (answered) add((int)Steam15GearMath.Parse(Steam15GearMath.Compute(q)).N, false); break;
                default: return null;
            }
            var l2 = new List<Cog>();
            float zig = teeth.Count > 5 ? Steam15GearWorld.ZigZag : 0f;
            for (int i = 0; i < teeth.Count; i++)
            {
                var g = new Cog { Teeth = teeth[i], Counted = counted, Shaft = shaft[i] };
                if (i > 0)
                {
                    Cog p = l2[i - 1]; g.Plane = p.Plane + (g.Shaft ? 1 : 0);
                    if (g.Shaft) { g.U = p.U; g.V = p.V; }
                    else { float s = R(p.Teeth) + R(g.Teeth); g.V = i % 2 == 0 ? 0f : zig; float dv = g.V - p.V; g.U = p.U + Mathf.Sqrt(Mathf.Max(0.0001f, s * s - dv * dv)); }
                }
                if (answered) g.Speed = i == 0 ? first : g.Shaft ? l2[i - 1].Speed : -l2[i - 1].Speed * l2[i - 1].Teeth / g.Teeth;
                l2.Add(g);
            }
            bool arrows = !counted;
            for (int i = 0; i < l2.Count; i++)
                if (arrows && answered) l2[i].Arrow = l2[i].Speed > 0f ? 1 : -1;
                else if (i == 0 && stated && !answered) l2[i].Arrow = first;
            float uMin = float.MaxValue, uMax = float.MinValue, vMin = float.MaxValue, vMax = float.MinValue;
            foreach (Cog g in l2) { float r = R(g.Teeth) + 0.7f * Steam15GearWorld.Module; uMin = Mathf.Min(uMin, g.U - r); uMax = Mathf.Max(uMax, g.U + r); vMin = Mathf.Min(vMin, g.V - r); vMax = Mathf.Max(vMax, g.V + r); }
            foreach (Cog g in l2) { g.U -= (uMin + uMax) * 0.5f; g.V += MidV - (vMin + vMax) * 0.5f; }
            return l2;
        }

        // ------------------------------------------------------------------ the board

        Steam15GearWorld _w; Transform _job;
        readonly List<Transform> _cogs = new List<Transform>(); readonly List<float> _phase = new List<float>(), _rate = new List<float>();
        Transform _lead; float _leadRate, _t;
        static readonly Color Brass = new Color(0.82f, 0.62f, 0.20f), Copper = new Color(0.72f, 0.42f, 0.22f), Steel = new Color(0.56f, 0.58f, 0.62f), Iron = new Color(0.20f, 0.20f, 0.23f), Mark = new Color(0.98f, 0.97f, 0.90f);

        public int CogCount { get { return _cogs.Count; } }
        public Transform CogAt(int i) { return _cogs[i]; }
        /// <summary>The turning arrow on gear 1 before the answer (null when the question states no direction).</summary>
        public Transform LeadArrow { get { return _lead; } }

        public static Steam15GearShow For(Steam15GearWorld w)
        {
            if (w == null || w.Frame == null) return null;
            var s = w.Frame.GetComponent<Steam15GearShow>(); if (s == null) s = w.Frame.gameObject.AddComponent<Steam15GearShow>();
            s._w = w; return s;
        }

        public static void Present(Steam15GearWorld w, GearQuestion q, bool answered)
        {
            if (!On) return;
            var s = For(w); if (s != null) s.Build(Plan(q, answered), answered);
        }

        /// <summary>Back to the six-gear machine.</summary>
        public void Clear()
        {
            if (_job == null) return;
            Drop(); Machine(true);
        }

        void Drop()
        {
            if (_job != null) { _job.gameObject.SetActive(false); if (Application.isPlaying) Destroy(_job.gameObject); else DestroyImmediate(_job.gameObject); }
            _job = null; _lead = null; _cogs.Clear(); _phase.Clear(); _rate.Clear(); _t = 0f;
        }

        void Machine(bool visible)
        {
            foreach (Transform c in _w.Frame)
                if ((c.name.StartsWith("Gear", StringComparison.Ordinal) && c.name.IndexOf('_') > 0) || c.name.StartsWith("Axle", StringComparison.Ordinal))
                    foreach (Renderer r in c.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        void Build(List<Cog> plan, bool answered)
        {
            Drop();
            if (plan == null) { Machine(true); return; }
            Machine(false);
            _job = new GameObject("JobGears").transform; _job.SetParent(_w.Frame, false);
            float fastest = 1f; foreach (Cog g in plan) fastest = Mathf.Max(fastest, Mathf.Abs(g.Speed));
            float perSecond = Mathf.Min(ArrowSpeed, 60f / fastest);
            Color[] cols = { Brass, Copper, Steel };
            var at = new List<Vector2>();
            for (int i = 0; i < plan.Count; i++)
            {
                Cog g = plan[i]; var p = new Vector2(-g.U, g.V); at.Add(p);   // the reader's right is the frame's -x
                float z = 0.06f + g.Plane * PlaneStep, phase = 0f;
                if (i > 0 && !g.Shaft)
                {   // the rule of Steam15GearWorld.MeshPhases, against the gear it meshes with
                    Vector2 d = p - at[i - 1]; float alpha = Mathf.Atan2(d.y, d.x), pi = Mathf.PI * 2f / plan[i - 1].Teeth, pj = Mathf.PI * 2f / g.Teeth;
                    phase = alpha + Mathf.PI - pj * (0.5f - Mathf.Repeat((alpha - _phase[i - 1] * Mathf.Deg2Rad) / pi, 1f));
                }
                phase *= Mathf.Rad2Deg;
                if (!g.Shaft) _w.Part(_job, "Shaft" + i, Steam15GearMeshes.Cylinder(), new Vector3(p.x, p.y, g.Plane * PlaneStep * 0.5f - 0.02f), new Vector3(0.14f, 0.14f, 0.4f + g.Plane * PlaneStep), Iron);
                Color col = cols[i % 3];
                Transform cog;
                if (g.Counted) cog = Toothed(i, g.Teeth, new Vector3(p.x, p.y, z), col);
                else cog = _w.Part(_job, "Cog" + i, Steam15GearMeshes.Gear(g.Teeth, Steam15GearWorld.Module, Steam15GearWorld.Thick), new Vector3(p.x, p.y, z), Vector3.one, col);
                _w.Part(cog, "Hub", Steam15GearMeshes.Cylinder(), new Vector3(0f, 0f, 0.09f), new Vector3(0.22f, 0.22f, 0.06f), Iron);
                cog.localRotation = Quaternion.Euler(0f, 0f, phase);
                _cogs.Add(cog); _phase.Add(phase); _rate.Add(g.Speed * perSecond);
                if (g.Arrow != 0)
                {
                    var a = new GameObject("Arrow").transform;
                    if (answered) { a.SetParent(cog, false); a.localPosition = new Vector3(0f, 0f, Steam15GearWorld.Thick * 0.5f + 0.015f); a.localRotation = Quaternion.Euler(0f, 0f, -phase); }
                    else { a.SetParent(_job, false); a.localPosition = new Vector3(p.x, p.y, z + Steam15GearWorld.Thick * 0.5f + 0.015f); _lead = a; _leadRate = g.Arrow * ArrowSpeed; }
                    Arrow(a, R(g.Teeth) * 0.62f, g.Arrow);
                }
            }
        }

        /// <summary>A gear with exactly this many teeth: a disc and one cube per tooth, at the Gear Works' module.</summary>
        Transform Toothed(int i, int teeth, Vector3 local, Color col)
        {
            var cog = new GameObject("Cog" + i).transform; cog.SetParent(_job, false); cog.localPosition = local;
            float m = Steam15GearWorld.Module, root = R(teeth) - 0.7f * m, tip = R(teeth) + 0.7f * m, wide = 0.45f * Mathf.PI * m;
            var disc = _w.Part(cog, "Disc", Steam15GearMeshes.Cylinder(), Vector3.zero, new Vector3(root * 2f, root * 2f, Steam15GearWorld.Thick), col).GetComponent<Renderer>();
            var pb = new MaterialPropertyBlock(); disc.GetPropertyBlock(pb);
            for (int k = 0; k < teeth; k++)
            {
                float a = k * 360f / teeth, len = tip - root + 0.05f;
                var t = _w.Part(cog, "Tooth" + k, Steam15GearMeshes.Cube(), Quaternion.Euler(0f, 0f, a) * new Vector3(tip - len * 0.5f, 0f, 0f), new Vector3(len, wide, Steam15GearWorld.Thick * 0.96f), col);
                t.localRotation = Quaternion.Euler(0f, 0f, a);
                var r = t.GetComponent<Renderer>(); r.sharedMaterial = disc.sharedMaterial; r.SetPropertyBlock(pb);
            }
            return cog;
        }

        /// <summary>Three quarters of a ring of short bars with a two-bar head, pointing the way of turning (+1 clockwise from the front). Angles are the reader's (counterclockwise from the right); the frame's x is the reader's left.</summary>
        void Arrow(Transform a, float radius, int sense)
        {
            const float Step = 34f;
            for (int k = 0; k <= 7; k++)
            {
                float f = 90f - sense * k * Step;
                Bar(a, "Arc" + k, At(f, radius), f + 90f, radius * Step * Mathf.Deg2Rad * 1.05f);
            }
            float end = 90f - sense * 7.5f * Step, travel = end - sense * 90f, leg = 0.2f;
            Vector2 tip = At(end, radius) + At(travel, 0.07f);
            foreach (int side in new[] { -1, 1 })
            {
                float back = travel + 180f + side * 38f;
                Bar(a, "Head" + (side + 1) / 2, tip + At(back, leg * 0.5f), back, leg);
            }
        }

        static Vector2 At(float readerDeg, float r) { float x = readerDeg * Mathf.Deg2Rad; return new Vector2(Mathf.Cos(x) * r, Mathf.Sin(x) * r); }

        void Bar(Transform parent, string name, Vector2 reader, float readerDeg, float length)
        {
            var b = _w.Part(parent, name, Steam15GearMeshes.Cube(), new Vector3(-reader.x, reader.y, 0f), new Vector3(length, 0.06f, 0.02f), Mark);
            b.localRotation = Quaternion.Euler(0f, 0f, 180f - readerDeg);
        }

        /// <summary>One step of the turning (positive local z is clockwise from the front).</summary>
        public void Step(float dt)
        {
            _t += dt;
            for (int i = 0; i < _cogs.Count; i++) if (_rate[i] != 0f) _cogs[i].localRotation = Quaternion.Euler(0f, 0f, _phase[i] + _rate[i] * _t);
            if (_lead != null) _lead.localRotation = Quaternion.Euler(0f, 0f, _leadRate * _t);
        }

        void Update() { if (_job != null && !GameSettings.ReducedMotion) Step(Time.deltaTime); }
    }
}
