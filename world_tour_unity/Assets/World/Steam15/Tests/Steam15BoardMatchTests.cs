using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using WorldTour.Core.Data;

namespace WorldTour.World.Steam15.Tests
{
    /// <summary>ART-G: what the Brasswick boards show agrees with the question on the card, for every job in the three data files.</summary>
    public class Steam15BoardMatchTests
    {
        static string Data(string name) { return File.ReadAllText(Path.Combine(Application.dataPath, "World/Steam15/Data/steam15_" + name + ".json")); }

        static List<string> Stated(string text, string pattern) { var l = new List<string>(); foreach (Match m in Regex.Matches(text, pattern)) l.Add(m.Groups[1].Value); return l; }

        [Test] public void Gear_EveryJob_OrderDirectionAndCountMatchTheCard()
        {
            var words = new Dictionary<string, int> { { "four", 4 }, { "five", 5 }, { "seven", 7 } };
            var d = Steam15GearData.Parse(Data("gear")); Assert.Greater(d.Questions.Count, 0);
            foreach (GearQuestion q in d.Questions)
            {
                List<Steam15GearShow.Cog> before = Steam15GearShow.Plan(q, false), after = Steam15GearShow.Plan(q, true);
                Assert.IsNotNull(before, q.id); Assert.IsNotNull(after, q.id);
                bool cw = q.text.Contains("turns clockwise"), ccw = q.text.Contains("turns counterclockwise");
                // before the answer: nothing turns; an arrow only on gear 1 and only when its direction is stated
                for (int i = 0; i < before.Count; i++)
                {
                    Assert.AreEqual(0f, before[i].Speed, q.id);
                    Assert.AreEqual(i == 0 && cw ? 1 : i == 0 && ccw ? -1 : 0, before[i].Arrow, q.id + " gear " + (i + 1));
                }
                // order: gear 1 on the left, counting to the right (a shared shaft stays in place)
                for (int i = 1; i < after.Count; i++)
                    if (after[i].Shaft) Assert.AreEqual(after[i - 1].U, after[i].U, 1e-4f, q.id);
                    else
                    {
                        Assert.Greater(after[i].U, after[i - 1].U, q.id);
                        Assert.Less(after[i].Speed * after[i - 1].Speed, 0f, q.id + ": meshing gears turn opposite ways");
                        Assert.AreEqual(Mathf.Abs(after[i - 1].Speed) * after[i - 1].Teeth, Mathf.Abs(after[i].Speed) * after[i].Teeth, 1e-3f, q.id + ": speed by teeth");
                        float s = (after[i - 1].Teeth + after[i].Teeth) * Steam15GearWorld.Module * 0.5f;
                        Assert.AreEqual(s, Vector2.Distance(new Vector2(after[i - 1].U, after[i - 1].V), new Vector2(after[i].U, after[i].V)), 1e-3f, q.id + ": they touch");
                    }
                if (cw || ccw) Assert.AreEqual(cw ? 1f : -1f, after[0].Speed, q.id);
                // counts and teeth as stated
                List<string> teeth = Stated(q.text, @"(\d+) teeth");
                if (teeth.Count > 0)
                {
                    for (int i = 0; i < teeth.Count; i++) { Assert.AreEqual(int.Parse(teeth[i]), before[i].Teeth, q.id); Assert.IsTrue(before[i].Counted, q.id); }
                    Assert.AreEqual(teeth.Count, before.Count, q.id + ": no gear the card does not give");
                }
                else
                {
                    int top = 0; foreach (string n in Stated(q.text, @"gear (\d)")) top = Mathf.Max(top, int.Parse(n));
                    foreach (var w in words) if (q.text.Contains(w.Key + " gears")) top = w.Value;
                    Assert.AreEqual(top, before.Count, q.id);
                }
                // the true result
                string op = q.calc["op"].String, right = Steam15GearMath.Compute(q);
                Steam15GearShow.Cog last = after[after.Count - 1];
                if (op == "chain_dir") Assert.AreEqual(right == "cw" ? 1 : -1, last.Arrow, q.id);
                if (op == "count_same") { int same = 0; foreach (var g in after) if (g.Speed * after[0].Speed > 0f) same++; Assert.AreEqual(int.Parse(right), same, q.id); }
                if (op == "times" || op == "compound_times") Assert.AreEqual((float)Steam15GearMath.Parse(right).N / Steam15GearMath.Parse(right).D, Mathf.Abs(after[0].Speed / last.Speed), 1e-3f, q.id);
                if (op == "pick_driven" || op == "pick_turns") { Assert.AreEqual(1, before.Count, q.id); Assert.AreEqual(int.Parse(right), last.Teeth, q.id); }
                if (op == "pick_idler") { Assert.AreEqual(before.Count + int.Parse(right), after.Count, q.id); if (q.text.Contains("same way")) Assert.Greater(last.Speed * after[0].Speed, 0f, q.id); }
                // on the board (inside the frame the camera shows)
                foreach (var g in after)
                {
                    float r = (g.Teeth * 0.5f + 0.7f) * Steam15GearWorld.Module;
                    Assert.LessOrEqual(Mathf.Abs(g.U) + r, 3.4f, q.id); Assert.GreaterOrEqual(g.V - r, 0.42f, q.id); Assert.LessOrEqual(g.V + r, 3.98f, q.id);
                }
            }
        }

        static float ScreenAngle(Transform t, Vector3 local, Vector3 right) { Vector3 v = t.TransformVector(local); return Mathf.Atan2(v.y, Vector3.Dot(v, right)) * Mathf.Rad2Deg; }

        [Test] public void Gear_InTheWorld_SeenFromTheFront_Gear1IsLeftAndTurnsAsStated()
        {
            var parent = new GameObject("t").transform;
            try
            {
                Steam15GearWorld w = Steam15GearWorld.Build(parent, null, null);
                Vector3 right = Vector3.Cross(Vector3.up, -w.Frame.forward);   // the right of a camera that faces the board
                var show = Steam15GearShow.For(w);
                foreach (GearQuestion q in Steam15GearData.Parse(Data("gear")).Questions)
                {
                    Steam15GearShow.Present(w, q, false);
                    for (int i = 1; i < show.CogCount; i++) Assert.GreaterOrEqual(Vector3.Dot(show.CogAt(i).position - show.CogAt(i - 1).position, right), -1e-3f, q.id);
                    int sense = q.text.Contains("turns counterclockwise") ? -1 : q.text.Contains("turns clockwise") ? 1 : 0;
                    Assert.AreEqual(sense != 0, show.LeadArrow != null, q.id);
                    var still = new List<Quaternion>(); for (int i = 0; i < show.CogCount; i++) still.Add(show.CogAt(i).localRotation);
                    float a0 = sense != 0 ? ScreenAngle(show.LeadArrow, Vector3.right, right) : 0f;
                    show.Step(0.1f);
                    for (int i = 0; i < show.CogCount; i++) Assert.AreEqual(0f, Quaternion.Angle(still[i], show.CogAt(i).localRotation), 1e-3f, q.id + ": still before the answer");
                    if (sense != 0) Assert.Greater(-sense * Mathf.DeltaAngle(a0, ScreenAngle(show.LeadArrow, Vector3.right, right)), 0f, q.id + ": the arrow turns the stated way");
                    Steam15GearShow.Present(w, q, true);
                    float b0 = ScreenAngle(show.CogAt(0), Vector3.right, right); show.Step(0.1f);
                    Assert.Greater(-(sense != 0 ? sense : 1) * Mathf.DeltaAngle(b0, ScreenAngle(show.CogAt(0), Vector3.right, right)), 0f, q.id + ": gear 1 turns the stated way (clockwise lowers the screen angle)");
                }
                show.Clear(); Assert.AreEqual(0, show.CogCount);
                foreach (Transform c in w.Frame) if (c.name.StartsWith("Gear")) Assert.IsTrue(c.GetComponent<Renderer>().enabled, "the machine is back");
            }
            finally { Object.DestroyImmediate(parent.gameObject); Steam15GearMeshes.Clear(); }
        }

        [Test] public void Airship_EveryJob_MarkersAndDirectionsMatchTheCard()
        {
            var d = Steam15AirshipMath.Parse(Data("airship")); Assert.Greater(d.Questions.Count, 0);
            var names = new[] { "n", "ne", "e", "se", "s", "sw", "w", "nw" };
            foreach (ActQuestion q in d.Questions)
            {
                string op = q.calc["op"].String, right = Steam15AirshipMath.Compute(q);
                List<ChartMark> before = Steam15AirshipMath.Marks(q, false), after = Steam15AirshipMath.Marks(q, true);
                var named = Stated(q.text, @"\b(red|blue|green|yellow) marker");
                if (op == "dir_to" || op == "dir_back" || op == "coord_of" || op == "coord_dist")
                    foreach (string col in named) Assert.IsTrue(before.Exists(m => m.Color == col), q.id + ": the card names a " + col + " marker");
                if (op == "dir_to" || op == "dir_back")
                {   // on the chart x grows to the reader's right (east) and y upward (north)
                    Assert.AreEqual(named[0], before[0].Color, q.id); Assert.AreEqual(named[1], before[1].Color, q.id);
                    float dx = before[1].X - before[0].X, dy = before[1].Y - before[0].Y;
                    int i = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(dx, dy) * Mathf.Rad2Deg, 360f) / 45f) % 8;
                    Assert.AreEqual(right, names[op == "dir_back" ? (i + 4) % 8 : i], q.id);
                }
                if (op == "scale_div") { Assert.AreEqual(1, before.Count, q.id + ": the number of squares is the answer"); Assert.AreEqual(float.Parse(right), after[1].X - after[0].X, 1e-4f, q.id); }
                if (op == "coord_move") Assert.AreEqual(1, before.Count, q.id);
                if (op == "turn") Assert.AreEqual(0, before.Count, q.id);
            }
        }

        [Test] public void Dispatch_EveryJob_ClockMatchesTheCard_AndTheLampsDoNotAnswer()
        {
            var d = Steam15DispatchMath.Parse(Data("dispatch")); Assert.Greater(d.Questions.Count, 0);
            var parent = new GameObject("t").transform;
            try
            {
                Steam15DispatchWorld w = Steam15DispatchWorld.Build(parent, null, null);
                foreach (ActQuestion q in d.Questions)
                {
                    int m = Steam15DispatchMath.ShownMinutes(q);
                    var times = Stated(q.text, @"(\d{1,2}:\d\d [ap]m)");
                    if (m >= 0) { int want; ActNum.TryTime(q.kind == "board" ? Stated(q.text, @"(?:at|between) (\d{1,2}:\d\d [ap]m)(?=\. what| and)")[0] : times[0], out want); Assert.AreEqual(want, m, q.id); }
                    if (q.kind != "platform") continue;
                    int platforms = (int)q.calc["platforms"].Number;
                    w.SetWaiting(platforms);
                    for (int i = 0; i < 4; i++) Assert.IsFalse(w.LampBusy(i), q.id + ": no lamp says busy before the answer");
                    w.SetLamps(Steam15DispatchMath.BusyAt(q), platforms);
                    int free = int.Parse(Steam15DispatchMath.Compute(q));
                    for (int i = 0; i < platforms; i++) Assert.AreEqual(i + 1 != free, w.LampBusy(i), q.id + " platform " + (i + 1));
                }
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }
    }
}
