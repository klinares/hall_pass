using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldTour.World;

namespace WorldTour.World.CamTests
{
    /// <summary>LOOK1: the pure rules of the mouse look.</summary>
    public class LookTests
    {
        static LookMath.Limits Town { get { return LookMath.LimitsFor("Hub12", false); } }
        static LookMath.Limits Room { get { return LookMath.LimitsFor("Home12", false); } }
        static readonly Vector3 Std = new Vector3(0f, 6.6f, -11.4f);

        static void Run(LookState s, float seconds, string place, bool suspended = false, bool cut = false)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) s.Tick(1f / 60f, place, suspended, cut);
        }

        // ---------- click against drag ----------
        [Test] public void APulledInLensKeepsHerInThePicture()
        {
            Vector3 lens = new Vector3(-1.46f, 2.79f, 0f), feet = Vector3.zero;
            Quaternion rot = MouseLook.KeepInView(Quaternion.LookRotation(new Vector3(1f, -0.17f, 0f)), lens, feet, 40f);
            Vector3 local = Quaternion.Inverse(rot) * (feet + Vector3.up * 0.9f - lens);
            Assert.LessOrEqual(Mathf.Atan2(-local.y, local.z) * Mathf.Rad2Deg, 20f - MouseLook.ViewMargin + 0.01f);
            Quaternion far = Quaternion.LookRotation(new Vector3(1f, -0.3f, 0f));
            Assert.AreEqual(0f, Quaternion.Angle(far, MouseLook.KeepInView(far, new Vector3(-8f, 3.4f, 0f), feet, 40f)), 0.01f, "a lens at its usual distance is left alone");
        }

        [Test] public void Left_Press_That_Stays_Put_Is_A_Click_On_Release_Where_It_Went_Down()
        {
            var g = new MouseGesture(); bool c, d; Vector2 at;
            g.Press(0, new Vector2(100, 100), true);
            Assert.AreEqual(Vector2.zero, g.Move(new Vector2(108, 104), 12f));
            g.Release(0, 1f, out c, out at, out d);
            Assert.IsTrue(c); Assert.AreEqual(new Vector2(100, 100), at); Assert.IsFalse(d);
        }

        [Test] public void A_Press_That_Moves_Far_Is_A_Drag_And_Never_A_Click_Even_When_It_Comes_Back()
        {
            var g = new MouseGesture(); bool c, d; Vector2 at;
            g.Press(0, new Vector2(100, 100), true);
            Assert.AreEqual(Vector2.zero, g.Move(new Vector2(130, 100), 12f), "no jump where the drag begins");
            Assert.AreEqual(new Vector2(10, 0), g.Move(new Vector2(140, 100), 12f));
            g.Move(new Vector2(100, 100), 12f);
            g.Release(0, 1f, out c, out at, out d);
            Assert.IsFalse(c);
        }

        [Test] public void The_Click_That_Closed_A_Card_Does_Not_Walk_And_A_Cancelled_Press_Does_Nothing()
        {
            var g = new MouseGesture(); bool c, d; Vector2 at;
            g.Press(0, Vector2.zero, false); g.Release(0, 1f, out c, out at, out d); Assert.IsFalse(c);
            g.Press(0, Vector2.zero, true); g.Cancel(); g.Release(0, 2f, out c, out at, out d); Assert.IsFalse(c);
        }

        [Test] public void Two_Quick_Right_Clicks_Put_The_View_Back_Slow_Ones_And_Drags_Do_Not()
        {
            var g = new MouseGesture(); bool c, d; Vector2 at;
            g.Press(1, Vector2.zero, false); g.Release(1, 1.0f, out c, out at, out d); Assert.IsFalse(d); Assert.IsFalse(c, "a right click never walks");
            g.Press(1, new Vector2(5, 0), false); g.Release(1, 1.3f, out c, out at, out d); Assert.IsTrue(d);
            g.Press(1, Vector2.zero, false); g.Release(1, 3f, out c, out at, out d);
            g.Press(1, Vector2.zero, false); g.Release(1, 4f, out c, out at, out d); Assert.IsFalse(d);
            g.Press(1, Vector2.zero, false); g.Move(new Vector2(60, 0), 12f); g.Release(1, 4.1f, out c, out at, out d); Assert.IsFalse(d);
        }

        [Test] public void Drag_Threshold_Grows_With_The_Screen()
        {
            Assert.AreEqual(12f, MouseGesture.Threshold(600f), 0.01f);
            Assert.AreEqual(24f, MouseGesture.Threshold(1600f), 0.01f);
        }

        // ---------- fingers ----------
        [Test] public void One_Finger_Taps_When_It_Lifts_Where_It_Began_And_Turns_When_It_Drags()
        {
            var g = new TouchGesture(); bool tap, two; Vector2 at;
            g.Down(0, new Vector2(500, 300), 0f, false); g.Move(0, new Vector2(510, 300), 24f); g.Up(0, 0.2f, out tap, out at, out two);
            Assert.IsTrue(tap); Assert.AreEqual(new Vector2(500, 300), at); Assert.IsFalse(two);
            g.Down(1, new Vector2(500, 300), 1f, false); g.Move(1, new Vector2(560, 300), 24f);
            Assert.AreEqual(new Vector2(20, 0), g.Move(1, new Vector2(580, 300), 24f));
            g.Up(1, 2f, out tap, out at, out two); Assert.IsFalse(tap);
        }

        [Test] public void A_Finger_On_A_Control_Neither_Taps_Nor_Turns()
        {
            var g = new TouchGesture(); bool tap, two; Vector2 at;
            g.Down(0, Vector2.zero, 0f, true); g.Move(0, new Vector2(100, 0), 24f);
            Assert.AreEqual(Vector2.zero, g.Move(0, new Vector2(140, 0), 24f));
            g.Up(0, 1f, out tap, out at, out two); Assert.IsFalse(tap);
        }

        [Test] public void Two_Fingers_Pinch_And_Never_Walk()
        {
            var g = new TouchGesture(); bool tap, two; Vector2 at;
            g.Down(0, new Vector2(400, 300), 0f, false); g.Down(1, new Vector2(600, 300), 0f, false);
            Assert.AreEqual(0f, g.Pinch(), 1e-5f, "the first reading only sets the distance");
            g.Move(1, new Vector2(800, 300), 24f);
            Assert.Less(g.Pinch(), 0f, "fingers apart = closer");
            g.Up(0, 0.3f, out tap, out at, out two); Assert.IsFalse(tap); Assert.IsFalse(two);
            g.Up(1, 0.3f, out tap, out at, out two); Assert.IsFalse(tap); Assert.IsFalse(two, "a pinch is not a two-finger tap");
        }

        [Test] public void A_Quick_Two_Finger_Tap_Puts_The_View_Back()
        {
            var g = new TouchGesture(); bool tap, two; Vector2 at;
            g.Down(0, new Vector2(400, 300), 0f, false); g.Down(1, new Vector2(600, 300), 0.05f, false);
            g.Up(0, 0.2f, out tap, out at, out two); Assert.IsFalse(two);
            g.Up(1, 0.22f, out tap, out at, out two); Assert.IsTrue(two); Assert.IsFalse(tap);
        }

        // ---------- arcs, tilt, zoom ----------
        [Test] public void The_Town_Turns_All_The_Way_Rooms_Only_A_Little()
        {
            Assert.IsTrue(LookMath.LimitsFor("Hub12", false).Full);
            Assert.IsTrue(LookMath.LimitsFor("Steam15", true).Full);
            foreach (string p in new[] { "Home12", "Interior12_Pets", "Rest20", "SomewhereNew" }) Assert.AreEqual(35f, LookMath.LimitsFor(p, false).Yaw, p);
            Assert.AreEqual(35f, LookMath.LimitsFor("Dog16", false).Yaw);
            Assert.IsTrue(LookMath.LimitsFor("Place_Theater12", false).Full, "BUILD36: all the way round in the venues");
            Assert.IsTrue(LookMath.LimitsFor("Place_Coffee12", false).Full);
            Assert.IsTrue(LookMath.LimitsFor("Street125_club", false).Full, "and in their streets");
            Assert.Less(LookMath.LimitsFor("Hub12", true).ZoomOut, Town.ZoomOut, "Lite zooms out less");
        }

        [Test] public void An_Arc_Stops_Softly_And_Drags_Back_Freely()
        {
            float y = 0f;
            for (int i = 0; i < 200; i++) y = LookMath.SoftAdd(y, 2f, 35f);
            Assert.AreEqual(35f, y, 0.01f);
            Assert.Less(LookMath.SoftAdd(30f, 4f, 35f) - 30f, 4f, "heavier near the stop");
            Assert.AreEqual(26f, LookMath.SoftAdd(30f, -4f, 35f), 0.001f, "back counts fully");
            Assert.AreEqual(400f, LookMath.SoftAdd(390f, 10f, 180f), 0.001f, "a full turn has no stop");
        }

        [Test] public void Tilt_And_Zoom_Stay_Inside_The_Limits()
        {
            var s = new LookState(); s.Tick(0.016f, "Hub12", false, false);
            s.Input(0f, 500f, 5f, Town); Assert.AreEqual(Town.PitchUp, s.WantPitch); Assert.AreEqual(Town.ZoomOut, s.WantZoom, 1e-4f);
            s.Input(0f, -500f, -9f, Town); Assert.AreEqual(-Town.PitchDown, s.WantPitch); Assert.AreEqual(Town.ZoomIn, s.WantZoom, 1e-4f);
        }

        [Test] public void The_Offset_At_Rest_Is_The_Standard_One_And_A_Half_Turn_Is_Opposite()
        {
            Assert.Less((LookMath.Offset(Std, 0f, 0f, 1f) - Std).magnitude, 1e-4f);
            Vector3 back = LookMath.Offset(Std, 180f, 0f, 1f);
            Assert.AreEqual(11.4f, back.z, 1e-3f); Assert.AreEqual(6.6f, back.y, 1e-3f);
            Vector3 low = LookMath.Offset(Std, 0f, -60f, 1f), high = LookMath.Offset(Std, 0f, 80f, 1f);
            Assert.GreaterOrEqual(Mathf.Asin(low.y / low.magnitude) * Mathf.Rad2Deg, LookMath.MinElev - 0.01f);
            Assert.LessOrEqual(Mathf.Asin(high.y / high.magnitude) * Mathf.Rad2Deg, LookMath.MaxElev + 0.01f);
        }

        // ---------- walking as seen on screen ----------
        [Test] public void Keys_Are_Away_Left_Right_As_Seen()
        {
            Assert.AreEqual(new Vector3(0, 0, 1), LookMath.Turn(new Vector2(0, 1), 0f), "unturned: the old world axis, exactly");
            Assert.Less((LookMath.Turn(new Vector2(0, 1), 90f) - Vector3.right).magnitude, 1e-4f);
            Assert.Less((LookMath.Turn(new Vector2(1, 0), 90f) - Vector3.back).magnitude, 1e-4f);
            Assert.Less((LookMath.Turn(new Vector2(0, 1), 180f) - Vector3.back).magnitude, 1e-4f);
            Assert.Less((LookMath.Unturn(LookMath.Turn(new Vector2(1, 0), 70f), 70f) - Vector3.right).magnitude, 1e-4f);
        }

        // ---------- when the view goes back ----------
        static LookState Turned90()
        {
            var s = new LookState(); s.Tick(0.016f, "Hub12", false, false);
            s.Input(90f, 0f, 0f, Town); Run(s, 1f, "Hub12");
            Assert.AreEqual(90f, s.Yaw, 0.1f);
            return s;
        }

        [Test] public void Nobody_Dragging_Means_Not_Turned_At_All()
        {
            var s = new LookState();
            Run(s, 1f, "Hub12"); Assert.IsFalse(s.Turned);
            Run(s, 0.5f, "Hub12", true); Run(s, 0.5f, "Hub12"); Assert.IsFalse(s.Turned); Assert.IsFalse(s.HasSaved);
        }

        [Test] public void The_View_Stays_Where_She_Put_It()
        {
            var s = Turned90(); Run(s, 10f, "Hub12"); Assert.AreEqual(90f, s.Yaw, 0.01f);
        }

        [Test] public void A_Card_Brings_The_Standard_View_And_Closing_It_Brings_Hers_Back()
        {
            var s = Turned90();
            Run(s, 2f, "Hub12", true); Assert.IsFalse(s.Turned); Assert.IsTrue(s.HasSaved);
            s.Input(20f, 0f, 0f, Town); Assert.AreEqual(0f, s.WantYaw, "no turning while a card is up");
            Run(s, 2f, "Hub12"); Assert.AreEqual(90f, s.Yaw, 0.1f);
        }

        [Test] public void A_Stage_Camera_Cuts_At_Once_And_Hers_Comes_Back_After()
        {
            var s = Turned90();
            s.Tick(0.016f, "Hub12", true, true); Assert.IsFalse(s.Turned);
            Run(s, 2f, "Hub12"); Assert.AreEqual(90f, s.Yaw, 0.1f);
        }

        [Test] public void A_New_Place_Starts_Standard_And_Forgets()
        {
            var s = Turned90();
            Run(s, 0.2f, "Home12"); Assert.IsFalse(s.Turned);
            Run(s, 1f, "Hub12"); Assert.IsFalse(s.Turned);
        }

        [Test] public void The_Gesture_Eases_Home_The_Short_Way_And_Forgets()
        {
            var s = new LookState(); s.Tick(0.016f, "Hub12", false, false);
            s.Input(350f, 0f, 0f, Town); Run(s, 1f, "Hub12");
            s.Home(); Assert.LessOrEqual(Mathf.Abs(s.Yaw), 11f, "350 degrees round is 10 degrees from home");
            Run(s, 2f, "Hub12"); Assert.IsFalse(s.Turned);
        }

        // ---------- the wall map files ----------
        static byte[] File(int w, uint cell, float zmin)
        {
            var ms = new MemoryStream();
            using (var b = new BinaryWriter(ms))
            {
                b.Write(LookMath.GridMagic); b.Write(-2f); b.Write(-2f); b.Write(1f); b.Write(w); b.Write(w); b.Write(8.5f); b.Write((byte)1);
                b.Write(-5f); b.Write(5f); b.Write(zmin); b.Write(5f); b.Write(3.6f);
                for (int i = 0; i < w * w; i++) b.Write(i == 0 ? cell : 0u);
            }
            return ms.ToArray();
        }

        [Test] public void A_Room_Map_Keeps_Only_Its_Walls_And_Never_Pulls_The_Standard_Lens_In_From_The_South()
        {
            var g = LookMath.ReadGrid(File(4, 0xFFu, -6f));
            Assert.AreEqual(4, g.w); Assert.AreEqual(0xFFu, g.occ[0]);
            LookMath.Adapt(g, "Home12");
            Assert.AreEqual(7u, g.occ[0]);
            Assert.IsFalse(g.Outside(0f, 7f, -11.4f));
            Assert.IsTrue(g.Outside(6f, 2f, 0f), "the side wall still holds");
            Assert.IsNull(LookMath.ReadGrid(new byte[10]));
        }
    }
}
