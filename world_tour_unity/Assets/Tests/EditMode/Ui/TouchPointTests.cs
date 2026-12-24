using NUnit.Framework;
using WorldTour.Game.Ui;

namespace WorldTour.Game.Tests
{
    public class TouchPointTests
    {
        [Test]
        public void SideIsTheMouseRule()
        {
            Assert.AreEqual(-1f, TouchPoint.Side(0f, 1194f));
            Assert.AreEqual(-1f, TouchPoint.Side(390f, 1194f));
            Assert.AreEqual(0f, TouchPoint.Side(597f, 1194f));
            Assert.AreEqual(1f, TouchPoint.Side(900f, 1194f));
            Assert.AreEqual(1f, TouchPoint.Side(5f, 0f));
        }

        [Test]
        public void SwitchesAreOn()
        {
            Assert.IsTrue(TouchPoint.HomeOn && TouchPoint.FlightOn && TouchPoint.PlayTimeOn && TouchPoint.SoundOn);
        }
    }
}
