using System;
using UnityEditor;
using UnityEngine;

namespace LastGamble.EditorTools
{
    public sealed class SigilCardImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            const string root = "Assets/Resources/PrototypeCards/Phase3/";
            if (!assetPath.StartsWith(root, StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}

