// Phase 12.1 (CHAR12b): a batch probe of the reshaped humanoid rigs, no GPU needed. Poses the live Star, Star12 and test variants of Star12 with the idle clip
// in an empty scene and logs where the feet and toes end up (WT_C12_PROBE), so a retargeting fault (the feet pointing down) can be found without a build.
//   Unity.exe -batchmode -projectPath world_tour_unity -executeMethod WorldTour.World.Characters12.EditorTools.Char12Probe.Feet -quit
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WorldTour.World.Characters12.EditorTools
{
    public static class Char12Probe
    {
        public static void Feet()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var star = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/World/Prefabs/Star.prefab");
            var star12 = AssetDatabase.LoadAssetAtPath<GameObject>(Char12Builder.PrefabDir + "/Star12.prefab");
            Probe("live_star", (GameObject)PrefabUtility.InstantiatePrefab(star), null);
            Probe("star12", (GameObject)PrefabUtility.InstantiatePrefab(star12), null);
            // variant: toes put back along the source rig's foot direction (45 degrees down), avatar rebuilt
            Probe("star12_rebuilt", (GameObject)PrefabUtility.InstantiatePrefab(star12), "toes45");
            // variant: no toes in the human map
            Probe("star12_notoes", (GameObject)PrefabUtility.InstantiatePrefab(star12), "notoes");
        }

        static Transform Find(GameObject g, string n) { foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }

        static void Probe(string label, GameObject g, string variant)
        {
            Animator an = g.GetComponentInChildren<Animator>(true);
            Transform foot = Find(g, "foot.l"), toes = Find(g, "toes.l"), hips = Find(g, "hips");
            if (variant != null && an != null && an.avatar != null)
            {
                HumanDescription hd = an.avatar.humanDescription;
                if (variant == "toes45x")
                {
                    Vector3 d = new Vector3(0f, -0.119f, 0.115f).normalized;   // the KayKit foot: from the ankle (0.145, -0.019) to the toes (0.026, 0.096)
                    float len = (toes.position - foot.position).magnitude;
                    toes.position = foot.position + g.transform.TransformDirection(d) * len;
                }
                if (variant == "notoes")
                {
                    var list = new System.Collections.Generic.List<HumanBone>();
                    foreach (HumanBone hb in hd.human) if (hb.humanName != "LeftToes" && hb.humanName != "RightToes") list.Add(hb);
                    hd.human = list.ToArray();
                }
                var sk = new System.Collections.Generic.List<SkeletonBone>();
                foreach (Transform tr in an.GetComponentsInChildren<Transform>(true)) { bool rt = tr == an.transform; sk.Add(new SkeletonBone { name = tr.name, position = rt ? Vector3.zero : tr.localPosition, rotation = rt ? Quaternion.identity : tr.localRotation, scale = rt ? Vector3.one : tr.localScale }); }
                hd.skeleton = sk.ToArray();
                Avatar av = AvatarBuilder.BuildHumanAvatar(an.gameObject, hd);
                an.avatar = av;
                an.Rebind();
            }
            Vector3 f0 = foot.position, t0 = toes.position;
            if (an != null)
            {
                an.Rebind();
                an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (an.HasState(0, Animator.StringToHash("Move"))) an.Play("Move", 0, 0.3f);
                an.Update(0f); an.Update(0.05f); an.Update(0.05f);
            }
            Vector3 f = foot.position, t = toes.position, h = hips.position;
            float ang0 = Vector3.Angle(t0 - f0, Vector3.ProjectOnPlane(t0 - f0, Vector3.up));
            float ang = Vector3.Angle(t - f, Vector3.ProjectOnPlane(t - f, Vector3.up));
            Debug.Log("WT_C12_PROBE " + label + " avatar=" + (an != null && an.avatar != null ? an.avatar.name + (an.avatar.isHuman ? ":human" : ":generic") : "none")
                + " humanScale=" + (an != null ? an.humanScale.ToString("0.000") : "?")
                + " rest foot->toes down " + ang0.ToString("0") + "deg; posed: foot y " + f.y.ToString("0.000") + " toes y " + t.y.ToString("0.000") + " down " + ang.ToString("0") + "deg (toes " + (t.y < f.y ? "below" : "above") + ")"
                + " hips y " + h.y.ToString("0.000") + " foot rot " + foot.rotation.eulerAngles.ToString("0"));
        }
    }
}
