using UnityEngine;

namespace WorldTour.World.Dogs125
{
    /// <summary>
    /// Stage 12.5 (DOGS): Bellatrix's play bow when she greets a dog. Put on her root by the host. Before anything else each frame it takes back the tip it added the frame before (so DogFollower's own
    /// turning never sees it), and after everything it dips her nose and lifts her rump a little (her prefab's nose points along its own -z, so a negative turn about its x axis lowers it). Nothing else
    /// of hers is touched.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class Dogs125Bow : MonoBehaviour
    {
        /// <summary>0 = nothing, 1 = a full bow.</summary>
        public float Amount;
        Quaternion _applied = Quaternion.identity;
        Vector3 _lift;
        bool _on;

        void Update() { Undo(); }

        void Undo()
        {
            if (!_on) return;
            transform.rotation = transform.rotation * Quaternion.Inverse(_applied);
            transform.position -= _lift;
            _on = false;
        }

        void LateUpdate()
        {
            Undo();
            if (Amount <= 0.01f) return;
            _applied = Quaternion.Euler(-17f * Amount, 0f, 0f);
            _lift = Vector3.up * 0.05f * Amount;
            transform.rotation = transform.rotation * _applied;
            transform.position += _lift;
            _on = true;
        }

        void OnDisable() { Undo(); }
    }
}
