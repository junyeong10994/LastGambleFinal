using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastGamble.EditorTools
{
    public sealed class SigilProtagonistAsset : AssetPostprocessor
    {
        private const string Folder = "Assets/LastGambleArt/Protagonist77";
        private const string Body = Folder + "/LastGamble_Protagonist_Rigged.fbx";
        private const string Arms = Folder + "/LastGamble_Protagonist_FirstPersonArms.fbx";

        private void OnPreprocessModel()
        {
            if (assetPath != Body && assetPath != Arms)
                return;

            var importer = (ModelImporter)assetImporter;
            bool body = assetPath == Body;
            importer.animationType = body ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = body;
            importer.optimizeGameObjects = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.isReadable = true;
            if (!body)
                return;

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
            importer.textureType = map == "Protagonist_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = map == "Protagonist_BaseColor";
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
        }
    }
}
