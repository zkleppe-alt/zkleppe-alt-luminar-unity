using UnityEditor;
using UnityEngine;

// The opening's pages (Resources/Intro) are drawn flat on the screen: keep their own size, no smaller copies.
public sealed class LuminarIntroImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("Luminar/Resources/Intro/") && !assetPath.Contains("Luminar/Resources/Books/")) return;
        var t = (TextureImporter)assetImporter; t.npotScale = TextureImporterNPOTScale.None; t.mipmapEnabled = false; t.wrapMode = TextureWrapMode.Clamp; t.maxTextureSize = 2048;
        t.textureCompression = assetPath.Contains("show") ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
    }
}
