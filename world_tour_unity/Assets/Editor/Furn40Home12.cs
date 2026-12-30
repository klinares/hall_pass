// FURN40: her rooms' floor (a picture with boards and a soft darker edge, under the room's colour and her own floor colour as before) and thin
// picture-frame mouldings on the three walls. Nothing she has placed is moved; no slot, footprint or blocker changes.
using UnityEditor;
using UnityEngine;
using WorldTour.World;

public static partial class Home12Builder
{
    static Material Floor40(string name, Color tint)
    {
        const int N = 1024;
        const string path = MatDir + "/f40_floor_home.png";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null || !s_Floor40)
        {
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false, true);
            t.SetPixels(Furn40Floor.Paint(Furn40Floor.Home, N)); t.Apply();
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.Refresh();
            Furn40Import.Picture(path, N, true);
            s_Floor40 = true;
        }
        var m = Paint(name + "_f40", "#ffffff", 0.3f);
        Furn40Import.Floor(m, AssetDatabase.LoadAssetAtPath<Texture2D>(path), Furn40Floor.Area(Furn40Floor.Home), tint);
        return m;
    }
    static bool s_Floor40;
}
