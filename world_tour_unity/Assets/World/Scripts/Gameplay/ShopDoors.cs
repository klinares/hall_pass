using System.Collections.Generic;
using UnityEngine;
using WorldTour.Core.Progress;
using WorldTour.Core.Tour;
using WorldTour.Game;

namespace WorldTour.World.Gameplay
{
    /// <summary>
    /// Phase 11A: the entry and exit hook of every walk-in shop and her home. A street or hub scene marks a door with an empty named "ShopDoor_" + id
    /// (id = boutique, furniture, music, pets or home) on the threshold, with a child "Stand" where she comes back out. The coffee street's older
    /// "BoutiqueDoor" and "HomeDoor" still count. Going out of a shop goes back to the place the save holds (where she came in), else to the coffee street.
    /// </summary>
    public static class ShopDoors
    {
        public const string Prefix = "ShopDoor_";

        /// <summary>Every door in the open scene for this id (the new name, and the old coffee street name on the coffee street).</summary>
        public static List<Transform> Find(string id, string legacyName, string placeId)
        {
            var l = new List<Transform>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (t.name == Prefix + id) l.Add(t);
                else if (legacyName != null && placeId == "coffee" && t.name == legacyName) l.Add(t);
            }
            l.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
            return l;
        }

        /// <summary>Where she is put back on the street: the door's "Stand" child, else a step in front of it.</summary>
        public static Vector3 ReturnSpot(Transform door, Vector3 fallbackOffset)
        {
            Transform s = door.Find("Stand");
            return s != null ? s.position : door.position + fallbackOffset;
        }

        /// <summary>The scene she came in from (the place in the save), or null when there is none to load.</summary>
        public static string BackScene()
        {
            SaveBlob b = Boot.Store != null ? Boot.Store.Blob : null;
            if (b == null) return null;
            WorldState w = WorldSave.Read(b);
            if (string.IsNullOrEmpty(w.Place)) return null;
            string scene = WorldPlace.SceneName(w.Place);
            return Application.CanStreamedLevelBeLoaded(scene) ? scene : null;
        }

        /// <summary>Out of a shop or her home, back where she came in.</summary>
        public static void Leave(WorldGame game)
        {
            string scene = BackScene();
            Debug.Log("WT_SHOP_LEAVE to=" + (scene ?? "street"));
            if (scene != null) game.GoThroughDoor(scene, null);
            else game.LeaveInterior();
        }
    }
}
