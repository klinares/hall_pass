// FURN40, editor only: the floor and wallpaper pictures of Furn40Floor written to PNG and put on a material. The floor's material takes the place of the
// room's floor material (the same one mesh, so no new draw) and lies over the whole floor once.
using System.IO;
using UnityEditor;
using UnityEngine;
using WorldTour.World;
using WorldTour.Core.Meta;

public static partial class Interior12Builder
{
    static Material Floor40(string id)
    {
        int room = id == ShopRules.Boutique ? Furn40Floor.Boutique : id == ShopRules.Furniture ? Furn40Floor.Furniture : id == ShopRules.Music ? Furn40Floor.Music : Furn40Floor.Pets;
        const int N = 1024;
        string tex = "f40_floor_" + id;
        WritePng(tex, Furn40Floor.Paint(room, N), N);
        AssetDatabase.Refresh();
        Furn40Import.Picture(TexDir + "/" + tex + ".png", N, true);
        var m = NewMat("i12_floor_" + id + "_f40");
        Furn40Import.Floor(m, Tex(tex), Furn40Floor.Area(room), Color.white);
        return m;
    }

    static Material Wall40(int kind, string id)
    {
        const int N = 256;
        string tex = "f40_wall_" + id;
        WritePng(tex, Furn40Floor.Wallpaper(kind, N), N);
        AssetDatabase.Refresh();
        Furn40Import.Picture(TexDir + "/" + tex + ".png", N, false);
        // plaster's own normal and mask under the paper, a metre a repeat
        return Pbr("i12_wall_" + id + "_f40", "plaster", Color.white, 1f, 0.35f, 0.4f, tex);
    }
}

public static class Furn40Import
{
    public static void Picture(string path, int size, bool clamp)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.None;
        ti.mipmapEnabled = true; ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; ti.anisoLevel = 4;
        ti.maxTextureSize = size; ti.textureCompression = TextureImporterCompression.Compressed; ti.crunchedCompression = false;
        ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "WebGL", overridden = true, maxTextureSize = size, format = TextureImporterFormat.DXT1Crunched,
            compressionQuality = 70, textureCompression = TextureImporterCompression.Compressed,
        });
        ti.SaveAndReimport();
    }

    /// <summary>A floor picture on a lit material without other maps: the floor mesh's UVs are metres (x, z), so scale and offset lay it over <paramref name="area"/> once.</summary>
    public static void Floor(Material m, Texture2D picture, Rect area, Color tint)
    {
        m.SetFloat("_WorkflowMode", 1f);
        m.SetTexture("_BaseMap", picture);
        m.SetColor("_BaseColor", tint);
        m.SetTextureScale("_BaseMap", new Vector2(1f / area.width, 1f / area.height));
        m.SetTextureOffset("_BaseMap", new Vector2(-area.x / area.width, -area.y / area.height));
        m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Metallic", 0f); m.SetFloat("_Surface", 0f); m.SetFloat("_ZWrite", 1f);
        m.renderQueue = -1; m.SetOverrideTag("RenderType", "Opaque");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
    }
}
