// BAKE22 contract (part of BakeTypes.cs, in its own file so that Unity can save it in the room's scene).
using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>The spots in the room the bench needs. Set by the room builder in the scene.</summary>
    public sealed class BakeBenchPlace : MonoBehaviour
    {
        public Camera cam;
        /// <summary>Top face of the marble bench: local x is right, z is away from her, y is up. Work area 1.6 m by 0.9 m.</summary>
        public Transform bench;
        public Transform benchView, ovenView, caseView, ovenDoor, ovenShelf;
        public Transform[] caseSlots = new Transform[12];
        public Material dough, crust, butter, glaze, chocolate, cream, fruit, leaf, metal, wood, paper, flour;
        /// <summary>The material of the meshes that carry their colours in the vertices (all food, tools and toppings).</summary>
        public Material food;
    }
}
