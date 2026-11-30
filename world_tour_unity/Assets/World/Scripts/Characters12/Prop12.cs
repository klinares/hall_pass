using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>Phase 12.1: the body types of the new-look people. The Star is an 11-year-old; crew and townspeople are adults, elders and younger kids.</summary>
    public enum Body12 { Girl = 0, Woman = 1, Man = 2, ElderWoman = 3, ElderMan = 4, Boy = 5, Kid = 6 }

    /// <summary>
    /// Phase 12.1 (CHAR12b): the proportions of a body type, as fractions of the height H (model units: world metres over the rig root's scale, 0.85 on every KayKit
    /// human prefab). Animated-film proportions, not a toy: the Star is about six heads tall (head a sixth of her height), slim, with a waist, real shoulders, a neck and
    /// long legs; adults are seven heads and more, small kids about five. The joints (<see cref="Joints"/>) reshape the KayKit Rig_Medium skeleton (a humanoid Avatar is
    /// rebuilt from it, so the same Idle/Walk/Cheer clips retarget onto the new lengths); the girths size the mesh in <see cref="Human12"/>.
    /// </summary>
    public struct Prop12
    {
        public Body12 Body;
        /// <summary>Standing height in world metres (crown, without hair).</summary>
        public float World;
        public float Heads;
        // joint heights (fractions of H)
        public float HipJ, Knee, Ankle;
        // joint widths and limb lengths (fractions of H)
        public float ShX, HipX, UpperArm, ForeArm, Hand, Foot;
        // girths: half widths (W) and half depths (D) of the torso, limb radii (fractions of H)
        public float ShoulderW, ChestW, ChestD, Bust, WaistW, WaistD, HipW, HipD;
        public float Thigh, KneeR, Calf, AnkleR, UpperArmR, ForeArmR, WristR, NeckR;
        /// <summary>The canonical head the face is built on (Face12 units), its jaw (0 round .. 0.4 a long chin), the eye size and the neck length (heads).</summary>
        public Vector3 HeadR;
        public float Jaw, EyeScale, NeckLen, Stoop;
        public bool Adult, Male;

        /// <summary>Every KayKit human prefab is scaled 0.85 at its root; model units are world metres over this.</summary>
        public const float RootScale = 0.85f;

        public float H { get { return World / RootScale; } }
        public float HeadH { get { return H / Heads; } }

        public static Prop12 Of(Body12 b)
        {
            Prop12 p = Girl();
            switch (b)
            {
                case Body12.Woman:
                    p.World = 1.68f; p.Heads = 6.2f; p.HipJ = 0.5f; p.Knee = 0.28f; p.Ankle = 0.04f;
                    p.ShX = 0.094f; p.HipX = 0.056f; p.UpperArm = 0.152f; p.ForeArm = 0.126f; p.Hand = 0.1f; p.Foot = 0.145f;
                    p.ShoulderW = 0.098f; p.ChestW = 0.084f; p.ChestD = 0.058f; p.Bust = 0.012f; p.WaistW = 0.066f; p.WaistD = 0.048f; p.HipW = 0.094f; p.HipD = 0.066f;
                    p.Thigh = 0.05f; p.KneeR = 0.03f; p.Calf = 0.033f; p.AnkleR = 0.019f; p.UpperArmR = 0.026f; p.ForeArmR = 0.022f; p.WristR = 0.016f; p.NeckR = 0.03f;
                    p.HeadR = new Vector3(0.3f, 0.4f, 0.35f); p.Jaw = 0.32f; p.EyeScale = 1.05f; p.NeckLen = 0.24f; p.Adult = true;
                    break;
                case Body12.Man:
                    p.World = 1.8f; p.Heads = 6.4f; p.HipJ = 0.505f; p.Knee = 0.285f; p.Ankle = 0.04f;
                    p.ShX = 0.112f; p.HipX = 0.054f; p.UpperArm = 0.158f; p.ForeArm = 0.13f; p.Hand = 0.104f; p.Foot = 0.15f;
                    p.ShoulderW = 0.12f; p.ChestW = 0.1f; p.ChestD = 0.066f; p.Bust = 0f; p.WaistW = 0.085f; p.WaistD = 0.06f; p.HipW = 0.088f; p.HipD = 0.062f;
                    p.Thigh = 0.05f; p.KneeR = 0.031f; p.Calf = 0.035f; p.AnkleR = 0.021f; p.UpperArmR = 0.031f; p.ForeArmR = 0.026f; p.WristR = 0.019f; p.NeckR = 0.033f;
                    p.HeadR = new Vector3(0.3f, 0.4f, 0.355f); p.Jaw = 0.22f; p.EyeScale = 0.9f; p.NeckLen = 0.26f; p.Adult = true; p.Male = true;
                    break;
                case Body12.ElderWoman:
                    p = Of(Body12.Woman);
                    p.Body = b; p.World = 1.6f; p.Heads = 6.0f; p.HipJ = 0.49f; p.Knee = 0.275f;
                    p.ChestW = 0.09f; p.ChestD = 0.066f; p.WaistW = 0.084f; p.WaistD = 0.066f; p.HipW = 0.1f; p.HipD = 0.072f; p.Bust = 0.01f;
                    p.Stoop = 0.05f; p.EyeScale = 0.95f;
                    return p;
                case Body12.ElderMan:
                    p = Of(Body12.Man);
                    p.Body = b; p.World = 1.7f; p.Heads = 6.2f; p.HipJ = 0.495f;
                    p.ChestW = 0.1f; p.ChestD = 0.074f; p.WaistW = 0.096f; p.WaistD = 0.078f; p.HipW = 0.092f; p.HipD = 0.068f;
                    p.Stoop = 0.06f; p.EyeScale = 0.85f;
                    return p;
                case Body12.Boy:
                    p.World = 1.36f; p.Heads = 5.6f; p.HipJ = 0.475f; p.Knee = 0.27f; p.Ankle = 0.045f;
                    p.ShX = 0.094f; p.HipX = 0.052f; p.ShoulderW = 0.092f; p.ChestW = 0.082f; p.ChestD = 0.058f; p.WaistW = 0.074f; p.WaistD = 0.055f; p.HipW = 0.082f; p.HipD = 0.06f;
                    p.HeadR = new Vector3(0.345f, 0.4f, 0.37f); p.Jaw = 0.22f; p.EyeScale = 1.2f; p.Male = true; p.NeckLen = 0.3f;
                    break;
                case Body12.Kid:
                    p.World = 1.17f; p.Heads = 4.9f; p.HipJ = 0.455f; p.Knee = 0.255f; p.Ankle = 0.05f;
                    p.ShX = 0.092f; p.HipX = 0.055f; p.UpperArm = 0.138f; p.ForeArm = 0.114f; p.Hand = 0.092f; p.Foot = 0.15f;
                    p.ShoulderW = 0.096f; p.ChestW = 0.092f; p.ChestD = 0.068f; p.WaistW = 0.088f; p.WaistD = 0.07f; p.HipW = 0.09f; p.HipD = 0.066f;
                    p.Thigh = 0.05f; p.KneeR = 0.034f; p.Calf = 0.036f; p.AnkleR = 0.024f; p.UpperArmR = 0.03f; p.ForeArmR = 0.026f; p.WristR = 0.02f; p.NeckR = 0.031f;
                    p.HeadR = new Vector3(0.36f, 0.4f, 0.38f); p.Jaw = 0.16f; p.EyeScale = 1.32f; p.NeckLen = 0.24f;
                    break;
            }
            p.Body = b;
            return p;
        }

        /// <summary>The Star: an 11-year-old, 1.50 m, 5.5 heads (ADVISOR 22:30: "about 1/5.5" for a friendly animated look), slim with a waist, legs half her height, wrists at hip height.</summary>
        static Prop12 Girl()
        {
            return new Prop12
            {
                Body = Body12.Girl, World = 1.5f, Heads = 5.5f, HipJ = 0.5f, Knee = 0.272f, Ankle = 0.045f,
                ShX = 0.08f, HipX = 0.048f, UpperArm = 0.142f, ForeArm = 0.124f, Hand = 0.088f, Foot = 0.148f,
                ShoulderW = 0.079f, ChestW = 0.073f, ChestD = 0.052f, Bust = 0f, WaistW = 0.06f, WaistD = 0.045f, HipW = 0.082f, HipD = 0.059f,
                Thigh = 0.046f, KneeR = 0.028f, Calf = 0.032f, AnkleR = 0.017f, UpperArmR = 0.022f, ForeArmR = 0.019f, WristR = 0.0145f, NeckR = 0.023f,
                HeadR = new Vector3(0.335f, 0.4f, 0.365f), Jaw = 0.27f, EyeScale = 1.25f, NeckLen = 0.24f,
            };
        }

        // ---------------------------------------------------------------- landmarks (model units)

        public float Crown { get { return H; } }
        public float Chin { get { return H - HeadH; } }
        /// <summary>The base of the neck, the top of the shoulders' slope.</summary>
        public float NeckBase { get { return Chin - NeckLen * HeadH; } }
        public float ShoulderY { get { return NeckBase - 0.22f * HeadH; } }
        public float HipY { get { return HipJ * H; } }
        public float KneeY { get { return Knee * H; } }
        public float SeatY { get { return HipY - 0.045f * H; } }
        public float WaistY { get { return Mathf.Lerp(HipY, NeckBase, 0.4f); } }
        public float ChestY { get { return Mathf.Lerp(HipY, NeckBase, 0.74f); } }
        /// <summary>The head's forward lean (elders stoop a little): z of the head and neck top.</summary>
        public float HeadZ { get { return Stoop * HeadH; } }

        /// <summary>
        /// The rest (T-pose) position of each humanoid joint of the KayKit Rig_Medium skeleton for this body, in root space (model units), by bone name; false for a
        /// bone this body does not move (IK and control bones, the root).
        /// </summary>
        public bool Joint(string bone, out Vector3 p)
        {
            float h = H;
            float sx = 1f;
            string b = bone;
            if (bone.EndsWith(".l")) { sx = -1f; b = bone.Substring(0, bone.Length - 2); }
            else if (bone.EndsWith(".r")) { sx = 1f; b = bone.Substring(0, bone.Length - 2); }
            float shY = ShoulderY, shX = ShX * h;
            float elX = shX + UpperArm * h, wrX = elX + ForeArm * h;
            switch (b)
            {
                case "hips": p = new Vector3(0f, HipY + 0.02f * h, 0f); return true;
                case "spine": p = new Vector3(0f, WaistY, 0f); return true;
                case "chest": p = new Vector3(0f, ChestY, 0.002f * h); return true;
                case "head": p = new Vector3(0f, Chin + 0.05f * HeadH, HeadZ - 0.012f * h); return true;
                case "upperarm": p = new Vector3(sx * shX, shY, 0f); return true;
                case "lowerarm": p = new Vector3(sx * elX, shY, -0.008f * h); return true;
                case "wrist": p = new Vector3(sx * wrX, shY, 0f); return true;
                case "hand": p = new Vector3(sx * (wrX + 0.03f * h), shY, 0f); return true;
                case "handslot": p = new Vector3(sx * (wrX + 0.07f * h), shY - 0.02f * h, 0f); return true;
                case "upperleg": p = new Vector3(sx * HipX * h, HipY, 0f); return true;
                case "lowerleg": p = new Vector3(sx * HipX * h * 0.96f, Knee * h, 0.006f * h); return true;
                case "foot": p = new Vector3(sx * HipX * h * 0.94f, Ankle * h, -0.01f * h); return true;
                case "toes": p = new Vector3(sx * HipX * h * 0.94f, 0.012f * h, (Foot * 0.62f) * h); return true;
            }
            p = Vector3.zero;
            return false;
        }
    }
}
