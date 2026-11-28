using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>Pixel fonts render as hinted raster (no smoothing); the icon stays uncompressed.</summary>
    public class ImportRules : AssetPostprocessor
    {
        void OnPreprocessAsset()
        {
            if (assetImporter is TrueTypeFontImporter f) { f.fontRenderingMode = FontRenderingMode.HintedRaster; f.fontTextureCase = FontTextureCase.Dynamic; }
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Icons/")) return;
            var ti = (TextureImporter)assetImporter; ti.mipmapEnabled = false; ti.npotScale = TextureImporterNPOTScale.None; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.isReadable = true;
        }
    }
}
