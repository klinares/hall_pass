using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WorldTour.World.Stickers125.Editor
{
    /// <summary>
    /// Stage 12.5 (STICKERS), editor only: imports the sticker PNGs (Assets/World/Stickers125/Art, drawn by Tools~/stickers125.py) as sprites, makes the decal material and fills the switch asset
    /// <c>Stickers125Live.asset</c> (<see cref="Stickers125Set"/>) with every sprite. Run: Unity -batchmode -executeMethod WorldTour.World.Stickers125.Editor.Stickers125Setup.Build
    /// </summary>
    public sealed class Stickers125Importer : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Stickers125Setup.ArtDir, System.StringComparison.Ordinal)) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsToUnits = 100f;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.isReadable = false;
            ti.filterMode = FilterMode.Bilinear;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 128;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.crunchedCompression = true;
            ti.compressionQuality = 60;
        }
    }

    public static class Stickers125Setup
    {
        public const string ArtDir = "Assets/World/Stickers125/Art/";
        public const string SetPath = "Assets/World/Stickers125/Stickers125Live.asset";
        public const string MatPath = "Assets/World/Stickers125/Stickers125Decal.mat";

        [MenuItem("Tools/Stickers125/Build set")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Material mat = EnsureMaterial();
            var set = AssetDatabase.LoadAssetAtPath<Stickers125Set>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<Stickers125Set>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            set.decal = mat;
            set.sprites = new List<Sprite>();
            var names = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtDir.TrimEnd('/') })) names.Add(AssetDatabase.GUIDToAssetPath(guid));
            names.Sort(System.StringComparer.Ordinal);
            foreach (string p in names)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) set.sprites.Add(sp);
            }
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("WT_STICK125_SETUP sprites=" + set.sprites.Count + " mat=" + (mat != null ? 1 : 0));
        }

        /// <summary>URP Unlit, alpha blended, no depth write, two sided: a flat decal that is lit by nothing.</summary>
        static Material EnsureMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat != null) return mat;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            mat = new Material(sh) { name = "Stickers125Decal" };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3010;
            mat.SetColor("_BaseColor", Color.white);
            Directory.CreateDirectory(Path.GetDirectoryName(MatPath));
            AssetDatabase.CreateAsset(mat, MatPath);
            return mat;
        }
    }
}
