using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastGamble.EditorTools
{
    public sealed class Environment82Assets : AssetPostprocessor
    {
        private const string Root = "Assets/LastGambleArt/Environment82";
        internal static readonly string[] ModelNames = {
            "GamingTable", "IndustrialChair", "Harness", "PendantLamp", "BasementRoom",
            "RevolverProp", "RedRound", "WaxCandle", "CigaretteSet", "MatchBox", "TonicBottle"
        };

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root + "/Models/", StringComparison.Ordinal))
                return;
            var settings = (ModelImporter)assetImporter;
            settings.animationType = ModelImporterAnimationType.None;
            settings.importAnimation = false;
            settings.importCameras = false;
            settings.importLights = false;
            settings.preserveHierarchy = true;
            settings.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            settings.materialLocation = ModelImporterMaterialLocation.InPrefab;
            settings.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root + "/Textures/", StringComparison.Ordinal))
                return;
            var map = (TextureImporter)assetImporter;
            map.textureType = assetPath.EndsWith("_Normal.png", StringComparison.Ordinal) ? TextureImporterType.NormalMap : TextureImporterType.Default;
            map.sRGBTexture = assetPath.EndsWith("_BaseColor.png", StringComparison.Ordinal);
            map.maxTextureSize = 2048;
            map.npotScale = TextureImporterNPOTScale.None;
            map.isReadable = false;
            map.mipmapEnabled = true;
            map.wrapMode = assetPath.Contains("Label_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            map.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
