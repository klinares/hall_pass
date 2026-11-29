using UnityEngine;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11B: the person at the science lab or the library on the hub (an invented scientist or librarian, a crew model in their own colors).
    /// Sits on the root of the front prefab built by SubjectFrontBuilder; <see cref="SubjectDesk"/> finds it, shows the name tag and starts that
    /// subject's round when she talks to them.
    /// </summary>
    public sealed class SubjectKeeper : MonoBehaviour
    {
        /// <summary>"science" or "social_studies".</summary>
        public string subject = "science";
        /// <summary>What the tag says ("scientist").</summary>
        public string displayName = "scientist";
        /// <summary>Where the person stands (her talk range is measured from here).</summary>
        public Transform figure;
        public Animator animator;

        public Vector3 Where { get { return figure != null ? figure.position : transform.position; } }
    }
}
