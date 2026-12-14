using System;
using System.IO;
using System.Linq;
using LastGamble.Presentation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastGamble.EditorTools
{
    public sealed class SigilHousewifeAsset : AssetPostprocessor
    {
        private const string Folder = "Assets/Resources/SigilHousewife";
        private const string Model = Folder + "/LastGamble_Housewife_Rigged.fbx";
        private const string Prefab = Folder + "/SigilHousewife.prefab";
        private const string Controller = Folder + "/Seated.controller";
        private const string MaterialPath = Folder + "/Housewife.mat";

        private void OnPreprocessModel()
        {
            if (assetPath != Model)
                return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importBlendShapes = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.skinWeights = ModelImporterSkinWeights.Standard;
            HumanDescription description = importer.humanDescription;
            description.human = HumanTrait.BoneName.Select(human => (human, bone: SourceBone(human)))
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
            importer.sRGBTexture = map == "Housewife_BaseColor";
            importer.textureType = map == "Housewife_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
        }

        internal static string SourceBone(string human)
        {
            // Unity calls these joints "Little". The authored FBX uses "Pinky".
            string bone = human.Replace(" ", string.Empty).Replace("Little", "Pinky");
            if (bone == "Jaw" || bone.EndsWith("Eye", StringComparison.Ordinal))
                return null;
            foreach ((string joint, string order) in new[] { ("Proximal", "1"), ("Intermediate", "2"), ("Distal", "3") })
            {
                if (bone.EndsWith(joint, StringComparison.Ordinal))
                    return bone.Substring(0, bone.Length - joint.Length) + order;
            }
            return bone;
        }
    }
}
