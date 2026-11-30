using UnityEngine;

namespace WorldTour.World.Characters12
{
    /// <summary>
    /// Phase 12.0: a skeleton's rest pose, recorded once from a prefab by the editor builder (Char12Builder): the bone names, each bone's bind pose relative to the
    /// character's root (the SkinnedMeshRenderer sits on the root with an identity transform) and each joint's position in root space. The mesh builders place every
    /// shape from these positions, so the same code fits any rig with the same bone names.
    /// Phase 12.1: a rest can also RESHAPE a rig: the local positions of the bones it moved (a body type's proportions, <see cref="Prop12"/>), the humanoid Avatar built
    /// from the reshaped skeleton (so the same clips retarget onto it), and for the dog the scale of its model. <see cref="Reshape"/> puts all of that on a live rig.
    /// </summary>
    public sealed class Rest12 : ScriptableObject
    {
        public string[] names = new string[0];
        public Matrix4x4[] bind = new Matrix4x4[0];
        public Vector3[] pos = new Vector3[0];

        [Tooltip("Phase 12.1: the body type (Body12) this rest was reshaped to; -1 = the rig as it came (the 12.0 rests).")]
        public int body = -1;
        [Tooltip("Phase 12.1: bones whose local position the reshape sets, and those positions.")]
        public string[] shapeNames = new string[0];
        public Vector3[] shapeLocal = new Vector3[0];
        [Tooltip("Phase 12.1: the humanoid avatar of the reshaped skeleton (people), or none.")]
        public Avatar avatar;
        [Tooltip("Phase 12.1: a child whose local scale the reshape sets (the dog's \"Model\"), and that scale (0 = leave it).")]
        public string scaleChild = "";
        public float scaleValue;
        [Tooltip("Phase 12.1: the dog's design scale: rest positions over the positions the mesh is designed at (1 for people).")]
        public float design = 1f;

        public int Index(string name)
        {
            for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
            return -1;
        }

        public Vector3 At(string name)
        {
            int i = Index(name);
            return i >= 0 ? pos[i] : Vector3.zero;
        }

        /// <summary>The bone transforms under <paramref name="root"/> in this rest's order (null for any that is missing).</summary>
        public Transform[] Find(Transform root)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            var o = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                foreach (Transform t in all) if (t.name == names[i]) { o[i] = t; break; }
                if (o[i] == null) o[i] = root;   // a rig without this bone: its vertices (if any) stay with the root
            }
            return o;
        }

        /// <summary>
        /// Phase 12.1: gives a live rig this rest's shape: moves the bones, scales the dog's model, and swaps the Animator to the reshaped humanoid avatar (then rebinds).
        /// Returns false when there is nothing to do. Safe to call twice.
        /// </summary>
        public bool Reshape(Transform root)
        {
            if (root == null) return false;
            bool any = false;
            // 12.1 (CHAR12c): the avatar FIRST. Changing it rebinds the Animator, and a rebind writes back the bone positions it captured before: done after the
            // bones were moved, it undid the whole reshape (the round-1/2 prefabs were saved with the KayKit chibi skeleton under the new skin: stilt legs, arms to
            // the knees, feet under the ground).
            if (avatar != null)
            {
                Animator an = root.GetComponentInChildren<Animator>(true);
                if (an != null && an.avatar != avatar) { an.avatar = avatar; an.Rebind(); any = true; }
            }
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < shapeNames.Length && i < shapeLocal.Length; i++)
                foreach (Transform t in all)
                    if (t.name == shapeNames[i]) { if ((t.localPosition - shapeLocal[i]).sqrMagnitude > 1e-10f) { t.localPosition = shapeLocal[i]; any = true; } break; }
            if (!string.IsNullOrEmpty(scaleChild) && scaleValue > 0f)
                foreach (Transform t in all)
                    if (t.name == scaleChild) { if (Mathf.Abs(t.localScale.x - scaleValue) > 1e-6f) { t.localScale = Vector3.one * scaleValue; any = true; } break; }
            return any;
        }
    }
}
