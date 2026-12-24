using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldTour.World.Rest20.Tests
{
    public class ArtJRest20Tests
    {
        [Test]
        public void WallPlate_CoversTheHands_AndFacesTheRoom()
        {
            var sc = EditorSceneManager.OpenScene("Assets/World/Rest20/Rest20.unity", OpenSceneMode.Additive);
            try
            {
                var plate = Rest20WallPlate.Apply(sc);
                Assert.IsNotNull(plate, "the room has the paper and ink materials");
                var rs = plate.GetComponentsInChildren<MeshRenderer>();
                Assert.AreEqual(2, rs.Length);
                foreach (var r in rs)
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var v = mesh.vertices; var t = mesh.triangles;
                    for (int i = 0; i < t.Length; i += 3)
                        Assert.Less(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).x, 0f, r.name + " triangle " + i / 3 + " faces -x");
                    foreach (var p in v)
                    {
                        Assert.Less(p.x, 5.905f, "in front of the hands");
                        Assert.Less(new Vector2(p.y - Rest20WallPlate.Centre.y, p.z - Rest20WallPlate.Centre.z).magnitude, 0.3f, "inside the brass ring");
                    }
                }
            }
            finally { EditorSceneManager.CloseScene(sc, true); }
        }
    }
}
