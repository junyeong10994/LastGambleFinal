using System;
using System.Collections.Generic;
using LastGamble.Game;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal static class SigilFinish
    {
        internal static bool Enabled => true;

        internal static bool ApplySleeves(GameObject placed,bool current = false)
        {
            if (!Enabled) return false;
            var resource = current && LaunchOptions.CurrentStage ? Resources.Load<GameObject>("FirstPersonArms174") : null;
            if (resource == null) return false;

            var destination = placed.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var source = resource.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var joints = new Dictionary<string,Transform>();
            foreach (var joint in placed.GetComponentsInChildren<Transform>(true)) joints.TryAdd(joint.name,joint);
            var swaps = new List<(SkinnedMeshRenderer target,Mesh mesh,Transform[] bones)>();
            foreach (var old in destination)
            {
                var revised = Array.Find(source,sleeve => sleeve.name == old.name);
                if (revised == null || revised.sharedMesh == null || old.sharedMesh == null
                    || revised.sharedMesh.subMeshCount != old.sharedMesh.subMeshCount) return false;
                var bones = revised.bones;
                for (int i = 0; i < bones.Length; i++)
                {
                    if (bones[i] == null || !joints.TryGetValue(bones[i].name,out var bone)) return false;
                    bones[i] = bone;
                }
                swaps.Add((old,revised.sharedMesh,bones));
            }
            foreach (var (target,mesh,bones) in swaps)
            {
                target.sharedMesh = mesh;
                target.bones = bones;
                target.updateWhenOffscreen = true;
            }
            return swaps.Count > 0;
        }
    }
}
