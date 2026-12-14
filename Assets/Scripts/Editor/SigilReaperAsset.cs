using System;
using System.IO;
using System.Linq;
using LastGamble.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastGamble.EditorTools
{
    public sealed class SigilReaperAsset : AssetPostprocessor
    {
        private const string Folder = "Assets/LastGambleArt/Reaper78";
        private const string Model = Folder + "/LastGamble_Reaper_Rigged.fbx";

        private void OnPreprocessModel()
        {
            if (assetPath != Model)
                return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.optimizeGameObjects = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.isReadable = true;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/Textures/", StringComparison.Ordinal))
                return;
            var map = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            map.textureType = name == "Reaper_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            map.sRGBTexture = name == "Reaper_BaseColor";
            map.maxTextureSize = 2048;
            map.mipmapEnabled = true;
        }
    }
}
