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
    public sealed class SigilGangsterAsset : AssetPostprocessor
    {
        private const string Folder = "Assets/LastGambleArt/Gangster";
        private const string Model = Folder + "/LastGamble_Gangster_Rigged.fbx";
        private const string Prefab = Folder + "/SigilGangster.prefab";
        private const string Controller = Folder + "/Seated.controller";
        private const string MaterialPath = Folder + "/Gangster.mat";

        private void OnPreprocessModel()
        {
            if (assetPath != Model)
                return;

            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            importer.isReadable = true; // Development validation inspects the skinned geometry.
            HumanDescription description = importer.humanDescription;
            description.human = HumanTrait.BoneName.Select(human => (human, bone: SigilHousewifeAsset.SourceBone(human)))
                .Where(pair => pair.bone != null)
                .Select(pair => new HumanBone
                {
                    humanName = pair.human,
                    boneName = pair.bone,
                    limit = new HumanLimit { useDefaultValues = true }
                }).ToArray();
            importer.humanDescription = description;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder + "/Textures/", StringComparison.Ordinal))
                return;

            var importer = (TextureImporter)assetImporter;
            string map = Path.GetFileNameWithoutExtension(assetPath);
            importer.sRGBTexture = map == "Gangster_BaseColor";
            importer.textureType = map == "Gangster_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
        }
    }
}
