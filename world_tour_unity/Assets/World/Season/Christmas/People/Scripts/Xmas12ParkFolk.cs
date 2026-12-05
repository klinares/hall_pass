using System;
using System.Collections;
using UnityEngine;
using WorldTour.World.Art12;
using WorldTour.World.Characters12;

namespace WorldTour.World.XmasPeople
{
    /// <summary>
    /// 12X.1 polish (XMASPEOPLE): replaces the art's peg-figure skaters (<c>Fade12_Xmas_Skater_n</c>) and sledding kids (<c>Fade12_Xmas_Kid_n</c>) with townsperson bodies in winter clothes on
    /// the same loops. The pegs are switched off (their paths are read from their <c>Xmas12Mover</c> by the serializer, so this assembly needs no reference to it); if a peg is
    /// not found nothing is spawned for it. The bodies are the hub's own prefabs, so they share the meshes of the people already in the town.
    /// </summary>
    public sealed class Xmas12ParkFolk : MonoBehaviour
    {
        public static int Skaters, Sledders;

        public GameObject[] skaterPrefabs = new GameObject[0], sledderPrefabs = new GameObject[0];
        [Tooltip("The sled the sledders sit on (an inactive child of the prefab).")]
        public GameObject sledTemplate;
        public string skaterPeg = "Fade12_Xmas_Skater_", sledderPeg = "Fade12_Xmas_Kid_";
        public int skaterCount = 6, sledderCount = 3;
        [Tooltip("Sledder pose: hips on the sled, hands on the rope.")]
        public Vector3 seat = new Vector3(0f, 0.16f, -0.12f), gripL = new Vector3(-0.2f, 0.22f, 0.42f), gripR = new Vector3(0.2f, 0.22f, 0.42f);
        public float sledFloor = 0.1f;

        [Serializable] sealed class MoverData { public Vector3[] pts; public float speed, phase, bob; public int slideFrom; public float slideSpeed; }

        readonly System.Collections.Generic.List<GameObject> _made = new System.Collections.Generic.List<GameObject>();

        IEnumerator Start()
        {
            yield return null;
            yield return null;   // the art's pegs and their movers have started
            for (int i = 1; i <= skaterCount; i++) Spawn(skaterPeg + i, skaterPrefabs, i - 1, false);
            for (int i = 1; i <= sledderCount; i++) Spawn(sledderPeg + i, sledderPrefabs, i - 1, true);
        }

        void OnDestroy() { Skaters = 0; Sledders = 0; }

        void Spawn(string pegName, GameObject[] prefabs, int index, bool sled)
        {
            if (prefabs == null || prefabs.Length == 0) return;
            GameObject peg = GameObject.Find(pegName);
            if (peg == null) return;
            Component mv = peg.GetComponent("Xmas12Mover");
            if (mv == null) return;
            var data = new MoverData();
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(mv), data);
            if (data.pts == null || data.pts.Length < 2) return;
            GameObject prefab = prefabs[index % prefabs.Length];
            if (prefab == null) return;

            var holder = new GameObject(sled ? "Xmas12_Sledder_" + (index + 1) : "Xmas12_Skater_" + (index + 1));
            holder.transform.SetParent(transform, false);
            holder.transform.position = data.pts[0];
            var body = Instantiate(prefab, holder.transform);
            body.name = prefab.name;
            body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity;
            var cb = body.GetComponent<Char12Body>();
            if (cb != null && Xmas12Winter.Current != null) Xmas12Winter.Current.Dress(cb);

            var mover = holder.AddComponent<Xmas12PersonMover>();
            mover.pts = data.pts; mover.speed = data.speed; mover.phase = data.phase; mover.bob = 0f;
            if (sled)
            {
                mover.slideFrom = data.slideFrom; mover.slideSpeed = data.slideSpeed;
                if (sledTemplate != null) { var s = Instantiate(sledTemplate, holder.transform); s.name = "Sled"; s.SetActive(true); s.transform.localPosition = Vector3.zero; s.transform.localRotation = Quaternion.identity; }
                var pose = holder.AddComponent<Town12Pose>();
                pose.mode = Town12Pose.Mode.Sit; pose.seat = seat; pose.floor = sledFloor; pose.gripL = gripL; pose.gripR = gripR; pose.lean = 6f;
                Sledders++;
            }
            else { mover.bankDegrees = 7f; Skaters++; }
            peg.SetActive(false);
            _made.Add(holder);
        }
    }
}
