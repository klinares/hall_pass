using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>One made pastry: knows what it is, holds its share of the cached mesh and owns its topping mesh.</summary>
    public sealed class BakeFoodPiece : MonoBehaviour
    {
        public string RecipeId, Look;
        public bool Low;
        public float Bake;
        public string Key;                 // the shared mesh it holds, "" = none
        public Mesh Own;                   // the topping mesh, its own
        public MeshFilter Body, Top;

        void OnDestroy() { BakeFoodMeshes.Drop(Key); Key = ""; BakeFoodMeshes.Kill(Own); Own = null; }
    }
}
