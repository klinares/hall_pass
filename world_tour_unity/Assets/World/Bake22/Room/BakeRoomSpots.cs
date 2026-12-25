using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// BAKE22: the rest of what the bakery room's builder (Assets/Editor/Bake22Dress) puts in the scene, beside the contract's <see cref="BakeBenchPlace"/> on the same object.
    /// cam is the game's camera, carried in with her; it is filled as soon as there is one. The room also knows its other spots, hands the food material to the meshes,
    /// and leaves out the small extras on Lite.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class BakeRoomSpots : MonoBehaviour
    {
        public BakeBenchPlace place;

        [Header("Room")]
        public Transform doorSpot, spawn, customerSpot, serveSpot, benchSpot, ovenSpot, caseSpot, tillSpot, dogMatSpot, signSpot, boardSpot;
        public float bounds = 4.7f;
        public float benchFov = 45f, ovenFov = 45f, caseFov = 45f;
        public GameObject prettyOnly;

        public BakeBenchPlace Place { get { return place; } }
        public static BakeRoomSpots Current { get; private set; }

        void Awake()
        {
            Current = this;
            if (place == null) place = GetComponent<BakeBenchPlace>();
            if (place != null && place.food != null) BakeFoodMeshes.Food = place.food;
            Lite();
        }

        void Start() { Camera(); }
        void Update() { Camera(); Lite(); }

        void Camera() { if (place != null && place.cam == null) place.cam = UnityEngine.Camera.main; }

        void Lite() { if (prettyOnly != null && prettyOnly.activeSelf == LiteLevel.On) prettyOnly.SetActive(!LiteLevel.On); }

        // the food material goes with the room's bundle: the street window makes its own again
        void OnDestroy() { if (Current == this) Current = null; BakeFoodMeshes.ForgetFood(); BakeFoodMeshes.FreeKept(); }
    }
}
