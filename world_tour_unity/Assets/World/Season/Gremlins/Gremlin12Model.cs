using UnityEngine;

namespace WorldTour.World.Gremlins
{
    /// <summary>
    /// Stage 12X gremlins (GREMCODE): a plain stand-in body made of Unity primitives (a round body, two eyes, a little red hat), used only when the art worker's prefab
    /// (Resources/Gremlin12) is not in the build. It is never the real look; it keeps the hunt and the battle playable and testable without it.
    /// </summary>
    public static class Gremlin12Model
    {
        public static GameObject Build(int n)
        {
            var root = new GameObject("Model");
            Color c = Gremlin12Rules.ColorOf(n);
            Part(root.transform, PrimitiveType.Sphere, "Body", new Vector3(0f, 0.36f, 0f), new Vector3(0.72f, 0.66f, 0.7f), c);
            Part(root.transform, PrimitiveType.Sphere, "EyeL", new Vector3(-0.14f, 0.44f, 0.29f), new Vector3(0.2f, 0.24f, 0.12f), Color.white);
            Part(root.transform, PrimitiveType.Sphere, "EyeR", new Vector3(0.14f, 0.44f, 0.29f), new Vector3(0.2f, 0.24f, 0.12f), Color.white);
            Part(root.transform, PrimitiveType.Sphere, "PupilL", new Vector3(-0.14f, 0.43f, 0.35f), new Vector3(0.08f, 0.1f, 0.05f), new Color(0.1f, 0.08f, 0.2f));
            Part(root.transform, PrimitiveType.Sphere, "PupilR", new Vector3(0.14f, 0.43f, 0.35f), new Vector3(0.08f, 0.1f, 0.05f), new Color(0.1f, 0.08f, 0.2f));
            Part(root.transform, PrimitiveType.Cylinder, "Hat", new Vector3(0f, 0.78f, -0.02f), new Vector3(0.36f, 0.12f, 0.36f), new Color(0.82f, 0.12f, 0.16f));
            Part(root.transform, PrimitiveType.Sphere, "HatPom", new Vector3(0f, 0.95f, -0.02f), new Vector3(0.12f, 0.12f, 0.12f), Color.white);
            Part(root.transform, PrimitiveType.Sphere, "FootL", new Vector3(-0.17f, 0.04f, 0.05f), new Vector3(0.2f, 0.1f, 0.26f), c * 0.8f);
            Part(root.transform, PrimitiveType.Sphere, "FootR", new Vector3(0.17f, 0.04f, 0.05f), new Vector3(0.2f, 0.1f, 0.26f), c * 0.8f);
            return root;
        }

        static void Part(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Object.Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            var r = g.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var m = r.material;
            color.a = 1f;
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        }
    }
}
