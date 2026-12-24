using NUnit.Framework;
using UnityEditor.SceneManagement;

namespace WorldTour.World.Dog16.Tests
{
    public class ArtJDog16Tests
    {
        [Test]
        public void OpenSky_FindsTheBackdropWall()
        {
            var sc = EditorSceneManager.OpenScene("Assets/World/Dog16/Dog16.unity", OpenSceneMode.Additive);
            try
            {
                Assert.GreaterOrEqual(Dog16Sky.HideBackdrop(sc), 1, "the room has its backdrop wall");
                Assert.AreEqual(0, Dog16Sky.HideBackdrop(sc), "a second call finds none left");
            }
            finally { EditorSceneManager.CloseScene(sc, true); }   // closed without saving
        }
    }
}
