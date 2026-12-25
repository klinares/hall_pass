using UnityEngine;

namespace WorldTour.World.Bake22
{
    /// <summary>
    /// POL31: the hand-over. The pastry at its real size, level, held by the customer in both hands in front of the lower chest (a croissant or tart on a small
    /// plate, a baguette as it is, across the body), and the customer half turned toward the lens. Off: <see cref="On"/> = false (the plate as it was).
    /// </summary>
    public static class BakeHandOver
    {
        public static bool On = true;
        /// <summary>The plate mesh's own radius (BakeFoodShapes "plate") and the height of its middle.</summary>
        public const float PlateMesh = 0.295f, PlateTop = 0.012f;

        /// <summary>The longest side of one piece, metres.</summary>
        public static float Size(string recipe)
        {
            switch (recipe)
            {
                case "baguette": return 0.60f;
                case "croissant": return 0.17f;
                case "strawberry_tart": return 0.18f;
                case "eclair": return 0.15f;
                case "macaron": return 0.07f;
                case "madeleine": return 0.09f;
                case "dog_biscuit": return 0.13f;
                default: return 0.15f;
            }
        }

        /// <summary>A baguette is carried as it is; everything else comes on a small plate.</summary>
        public static float PlateRadius(string recipe) { return recipe == "baguette" ? 0f : Mathf.Max(0.12f, Size(recipe) * 0.68f); }

        /// <summary>Where the food stands (the middle of its underside) and where the two hands go, in the customer's own space.</summary>
        public struct Pose { public Vector3 Food, Left, Right; }

        /// <param name="shoulders">the middle between the shoulders</param>
        /// <param name="upper">shoulder to elbow</param>
        /// <param name="fore">elbow to the palm</param>
        public static Pose Plan(string recipe, Vector3 shoulders, float upper, float fore)
        {
            float r = PlateRadius(recipe), reach = upper + fore;
            float ahead = r > 0f ? Mathf.Max(0.5f * reach, r + 0.12f) : Mathf.Max(0.45f * reach, 0.20f);
            var food = new Vector3(shoulders.x, shoulders.y - 0.75f * upper, shoulders.z + ahead);
            Vector3 side = r > 0f ? new Vector3(r * 0.92f, -0.01f, -r * 0.25f) : new Vector3(Mathf.Min(0.17f, 0.28f * Size(recipe)), -0.015f, 0f);
            return new Pose { Food = food, Right = food + side, Left = food + new Vector3(-side.x, side.y, side.z) };
        }

        public struct Arms
        {
            public Transform UpperL, LowerL, PalmL, UpperR, LowerR, PalmR;
            public bool Ok { get { return UpperL != null && LowerL != null && PalmL != null && UpperR != null && LowerR != null && PalmR != null; } }
        }

        /// <summary>The town people's arm bones, by name (all six customers have them).</summary>
        public static Arms Find(Transform guest)
        {
            var a = new Arms();
            foreach (Transform t in guest.GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "upperarm.l": a.UpperL = t; break;
                    case "lowerarm.l": a.LowerL = t; break;
                    case "handslot.l": a.PalmL = t; break;
                    case "upperarm.r": a.UpperR = t; break;
                    case "lowerarm.r": a.LowerR = t; break;
                    case "handslot.r": a.PalmR = t; break;
                }
            return a;
        }

        /// <summary>The bounds of everything under <paramref name="root"/>, in its own space.</summary>
        public static Bounds LocalBounds(Transform root)
        {
            var b = new Bounds(); bool any = false;
            foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (f.sharedMesh == null) continue;
                Matrix4x4 m = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Bounds own = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = m.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f)));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>Puts <paramref name="pastry"/> in the customer's hands; the answer is where the food is, in the world.</summary>
        public static Vector3 Give(Transform guest, GameObject pastry, string recipe, Vector3 her, Camera cam)
        {
            // half to her, half to the lens: a loaf across the body is not seen end on, and the plate is not behind the arm
            Vector3 to = her - guest.position; to.y = 0f;
            Vector3 lens = cam != null ? -cam.transform.forward : Vector3.zero; lens.y = 0f;
            Vector3 face = to.normalized + lens.normalized;
            if (face.sqrMagnitude > 0.1f) guest.rotation = Quaternion.LookRotation(face);

            Arms a = Find(guest);
            Pose pose = a.Ok
                ? Plan(recipe, guest.InverseTransformPoint((a.UpperL.position + a.UpperR.position) * 0.5f), Vector3.Distance(a.UpperL.position, a.LowerL.position), Vector3.Distance(a.LowerL.position, a.PalmL.position))
                : Plan(recipe, new Vector3(0f, 1.2f, 0f), 0.24f, 0.3f);

            var tray = new GameObject("Bake22Plate").transform;
            tray.SetParent(guest, false);
            tray.localPosition = pose.Food;   // level: the customer only ever turns about up
            float r = PlateRadius(recipe), top = 0f;
            Mesh plate = r > 0f && BakeWire.Meshes != null ? BakeWire.Meshes.Tool("plate") : null;
            if (plate != null)
            {
                var g = new GameObject("Plate"); g.transform.SetParent(tray, false);
                g.transform.localScale = Vector3.one * (r / PlateMesh);
                g.AddComponent<MeshFilter>().sharedMesh = plate;
                var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = BakeFoodMeshes.Food; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                top = PlateTop * r / PlateMesh;
            }
            Transform p = pastry.transform;
            p.SetParent(tray, false);
            p.localPosition = Vector3.zero; p.localRotation = Quaternion.identity; p.localScale = Vector3.one;   // out of the case's slant
            Bounds b = LocalBounds(p);
            float s = Size(recipe) / Mathf.Max(1e-4f, Mathf.Max(b.size.x, b.size.z));
            p.localScale = Vector3.one * s;
            p.localPosition = new Vector3(-b.center.x * s, top - b.min.y * s, -b.center.z * s);

            if (a.Ok) guest.gameObject.AddComponent<BakeHoldArms>().Hold(a, pose);
            else Debug.Log("B22_NO_ARMS");
            return tray.position;
        }

        /// <summary>Where the lens goes: nearer than before (2.3 m), the food a little above the middle of the picture, clear of the thank-you card.</summary>
        public static Vector3 Eye(Vector3 food, Vector3 her, Vector3 forward)
        {
            Vector3 aim = Vector3.Lerp(food, her, 0.3f); aim.y = food.y - 0.08f;
            float back = 2.3f + Mathf.Max(0f, 0.9f - food.y);   // a short customer: a little further, so her head stays in
            return aim - forward * back;
        }
    }
}
