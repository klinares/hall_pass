using UnityEngine;

namespace WorldTour.World
{
    /// <summary>
    /// Stage CAM360: the switch asset and the voxel map for the orbit-and-zoom camera. It is in a player build ONLY when the build's Cam360 word is "test" or "on"
    /// (Assets/Editor/BuildWebCam360.cs, BuildWeb.Cam360Default, -cam360 off|test|on): added to the preloaded assets for that build alone. Without it nothing changes:
    /// FollowCamera behaves exactly as before. The voxel map is measured once per scene in the Editor (Cam360Builder) because the web build has no colliders.
    /// </summary>
    public sealed class Cam360Set : ScriptableObject
    {
        [Tooltip("\"test\": on only for a ?wt_test page with cam360=on; \"on\": on for everyone (a ?wt_test page can still say cam360=off). Set by the build.")]
        public string mode = "test";

        [Tooltip("Free text, shown in the build log.")]
        public string note = "orbit and zoom camera (stage CAM360)";

        /// <summary>
        /// One scene's solid space as 1 m voxels: a bit per layer (32 layers, the first covering 1 to 2 m above the ground, the last 32 to 33 m) in a uint per ground cell. A voxel is set when
        /// anything the lens must not enter (walls, buildings, the underside of a balcony, a trunk, a hill) touches it; things that fade for the lens are not counted. Below 1 m and above 33 m
        /// nothing is stored (the lens keeps 0.8 m off the ground). Unlike a height map this lets the lens pass under a tree crown or an awning.
        /// </summary>
        [System.Serializable]
        public sealed class VoxelGrid
        {
            public string scene;
            public float x0, z0, cell = 1f;
            public int w, h;
            public uint[] occ = new uint[0];
            [Tooltip("CAM360D: the widest the lens may stand from her here, in metres (0 = the tier's own limit). Venues and rooms are smaller than the town.")]
            public float maxRadius;
            [Tooltip("CAM360D: when hasLimit, the lens never leaves this box (xmin, xmax, zmin, zmax) and stays under limitY: the walls of a room or the edge of what is built. Measured from what is drawn.")]
            public bool hasLimit;
            public Vector4 limitXZ;
            public float limitY = 99f;

            /// <summary>CAM360D: is the point outside the box the lens must stay in (only in places that have one)?</summary>
            public bool Outside(float x, float y, float z)
            {
                return hasLimit && (x < limitXZ.x || x > limitXZ.y || z < limitXZ.z || z > limitXZ.w || y > limitY);
            }

            public const int Layers = 32;
            public const float Base = 1f;

            bool Col(int i, int j, int k)
            {
                if (i < 0 || j < 0 || i >= w || j >= h || k < 0 || k >= Layers) return false;
                return (occ[i + j * w] & (1u << k)) != 0;
            }

            /// <summary>Is any voxel within one step of the point (3 x 3 x 3) set? The Editor check uses it to tell a thin prop (a lamp post, a trunk: removed from the map) from a wall.</summary>
            public bool Near(Vector3 p)
            {
                int i = Mathf.FloorToInt((p.x - x0) / cell), j = Mathf.FloorToInt((p.z - z0) / cell), k = Mathf.Max(0, Mathf.FloorToInt(p.y - Base));
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) for (int c = -1; c <= 1; c++) if (Col(i + a, j + b, k + c)) return true;
                return false;
            }

            /// <summary>Is the point inside a set voxel, or within pad metres of one?</summary>
            public bool Solid(float x, float y, float z, float pad)
            {
                if (hasLimit && Outside(x, y, z)) return true;
                float fx = (x - x0) / cell, fz = (z - z0) / cell, fy = y - Base;
                int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz), k = Mathf.FloorToInt(fy);
                if (k < 0) k = 0;
                if (Col(i, j, k)) return true;
                if (pad <= 0f) return false;
                float p = pad / cell, ax = fx - i, az = fz - j, ay = fy - Mathf.Floor(fy);
                if (ax < p && Col(i - 1, j, k)) return true;
                if (ax > 1f - p && Col(i + 1, j, k)) return true;
                if (az < p && Col(i, j - 1, k)) return true;
                if (az > 1f - p && Col(i, j + 1, k)) return true;
                if (ay < pad && fy >= 0f && Col(i, j, k - 1)) return true;
                if (ay > 1f - pad && Col(i, j, k + 1)) return true;
                return false;
            }
        }

        [Tooltip("Per scene: the voxel maps (Cam360Builder).")]
        public VoxelGrid[] grids = new VoxelGrid[0];

        /// <summary>CAM360B: small dressing that only the new camera shows (see Cam360Dress): where to put chimneys on plain roofs and lantern heads on the string-light posts (measured from the scene by Cam360Builder).</summary>
        [System.Serializable]
        public sealed class Dress
        {
            public string scene;
            [Tooltip("x, y, z = the base of a chimney (inside the roof), w = its yaw in degrees.")]
            public Vector4[] chimneys = new Vector4[0];
            [Tooltip("The top of each string-light post.")]
            public Vector3[] heads = new Vector3[0];
        }
        public Dress[] dress = new Dress[0];
        public Dress DressFor(string scene)
        {
            for (int i = 0; i < dress.Length; i++) if (dress[i] != null && dress[i].scene == scene) return dress[i];
            return null;
        }

        public VoxelGrid GridFor(string scene)
        {
            for (int i = 0; i < grids.Length; i++) if (grids[i] != null && grids[i].scene == scene) return grids[i];
            return null;
        }

        void OnEnable() { if (!Application.isEditor) Cam360.Use(this); }
    }
}
