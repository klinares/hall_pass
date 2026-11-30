using System.Collections;
using UnityEngine;
using WorldTour.World.Characters12;

namespace WorldTour.World.Art12
{
    /// <summary>
    /// Phase 12.2: wakes the town preview's people (Town12_Preview only). The holders under <see cref="root"/> are saved inactive and switched on here.
    /// TOWN12b did the queueing itself (one holder a frame, then reflection on Char12Body's private fields to drop each body's build buffers and share
    /// meshes). TOWN12c: that now lives in CHAR12d's character code (<see cref="Char12Queue"/>): the Crew12_* and Folk12_* prefabs are saved with
    /// Char12Body.queued and shareMesh on, so their bodies build at most Char12Queue.PerFrame a frame into one shared Build12 buffer, and bodies with the
    /// same look share one mesh. So this only switches every holder on in one frame, waits until no body is waiting, lets the shared buffers go and logs
    /// WT_TOWN12_PEOPLE.
    /// </summary>
    public sealed class Town12People : MonoBehaviour
    {
        public Transform root;

        void Start() { if (root != null) StartCoroutine(Wake()); }

        IEnumerator Wake()
        {
            int woke = 0;
            for (int i = 0; i < root.childCount; i++)
            {
                GameObject holder = root.GetChild(i).gameObject;
                if (holder.activeSelf) continue;
                holder.SetActive(true);
                woke++;
            }
            int frames = 0;
            yield return null;
            while (Char12Queue.Waiting > 0 && frames < 600) { frames++; yield return null; }
            long buffers = Char12Queue.BufferBytes;
            Char12Queue.ReleaseBuffers();
            Debug.Log("WT_TOWN12_PEOPLE woke=" + woke + " frames=" + frames + " waiting=" + Char12Queue.Waiting + " built=" + Char12Queue.Built + " reused=" + Char12Queue.Reused
                + " shared_meshes=" + Char12Queue.SharedMeshes + " buffers_released_mb=" + (buffers / 1048576f).ToString("0.0"));
        }
    }
}
