using System;
using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.Rendering;
using LastGamble.Core;
using Object = UnityEngine.Object;

namespace LastGamble.Presentation
{
    internal sealed class Environment83Batches : IDisposable
    {
        private readonly GameObject _root;
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private readonly List<MeshRenderer> _grouped = new List<MeshRenderer>();

        public int BatchCount => _meshes.Count;

        public Environment83Batches(Transform room)
        {
            var renderers = room.GetComponentsInChildren<MeshRenderer>();
            _root = new GameObject("StaticRoomSurfaces83");
            _root.transform.SetParent(room,false);
            _root.SetActive(false);
            var copies = new Dictionary<Mesh,Mesh>();
            try
            {
                var modules = renderers.Where(r => r.enabled && r.sharedMaterials.Length == 1 &&
                        r.GetComponent<MeshFilter>()?.sharedMesh?.subMeshCount == 1)
                    .GroupBy(r => (Material: r.sharedMaterial, Zone: Zone(room, r), Shadow: CastShadow(r)));
                foreach (var module in modules)
                {
                    MeshRenderer[] objects = module.ToArray();
                    var parts = new CombineInstance[objects.Length];
                    for (int i = 0; i < objects.Length; i++)
                    {
                        Mesh source = objects[i].GetComponent<MeshFilter>().sharedMesh;
                        if (!copies.TryGetValue(source, out Mesh readable))
                        {
                            readable = ReadableCopy(source);
                            copies.Add(source,readable);
                        }
                        parts[i] = new CombineInstance { mesh = readable,
                            transform = room.worldToLocalMatrix * objects[i].localToWorldMatrix };
                    }
                    if (parts.Any(part => part.mesh == null))
                        continue;
                    var mesh = new Mesh { name = "Room83 " + module.Key.Material.name + " " + module.Key.Zone };
                    _meshes.Add(mesh);
                    mesh.CombineMeshes(parts, true, true, false);
                    mesh.UploadMeshData(true);
                    var combined = new GameObject(mesh.name);
                    combined.transform.SetParent(_root.transform,false);
                    combined.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = combined.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = module.Key.Material;
                    renderer.shadowCastingMode = module.Key.Shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    _grouped.AddRange(objects);
                }
            }
            finally
            {
                foreach (Mesh copy in copies.Values)
                    Object.Destroy(copy);
            }
        }

        private static int Zone(Transform room, Renderer renderer)
        {
            Vector3 at = room.InverseTransformPoint(renderer.bounds.center);
            if (at.x < -1.35f) return 1;
            if (at.x > 1.35f) return 2;
            return at.z > 2.70f ? 3 : 0;
        }

        private static bool CastShadow(Renderer renderer) =>
            renderer.name.StartsWith("CeilingBeam",StringComparison.Ordinal) ||
            renderer.name.StartsWith("MainPipe",StringComparison.Ordinal);

        public static Mesh ReadableCopy(Mesh original)
        {
#if UNITY_EDITOR
            // Use the Editor snapshot API without touching the importer or the Unity asset.
            using var source = MeshUtility.AcquireReadOnlyMeshData(original);
            var destination = Mesh.AllocateWritableMeshData(1);
            var from = source[0];
            var to = destination[0];
            to.SetVertexBufferParams(from.vertexCount, original.GetVertexAttributes());
            for (int i=0; i<from.vertexBufferCount; i++)
                from.GetVertexData<byte>(i).CopyTo(to.GetVertexData<byte>(i));
            int indexSize = from.indexFormat == IndexFormat.UInt16 ? 2 : 4;
            to.SetIndexBufferParams(from.GetIndexData<byte>().Length / indexSize, from.indexFormat);
            from.GetIndexData<byte>().CopyTo(to.GetIndexData<byte>());
            to.subMeshCount = from.subMeshCount;
            const MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            for (int i=0; i<from.subMeshCount; i++)
                to.SetSubMesh(i,from.GetSubMesh(i),flags);
            var mesh = new Mesh { name = original.name };
            Mesh.ApplyAndDisposeWritableMeshData(destination,mesh,flags);
            mesh.bounds = original.bounds;
            return mesh;
#else
            var catalog = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
            var mesh = catalog != null ? catalog.ReadableRoomMesh(original) : null;
            return mesh != null ? Object.Instantiate(mesh) : null;
#endif
        }

        public void Show(bool show)
        {
            _root.SetActive(show);
            foreach (var source in _grouped)
                source.enabled = !show;
        }

        public void Dispose()
        {
            foreach (Mesh mesh in _meshes)
                Object.Destroy(mesh);
        }
    }

    internal sealed class Environment83Harness
    {
        private readonly Transform _collar;
        private readonly Transform _band;
        private readonly Quaternion _collarBasis, _bandBasis;
        private readonly (Transform Bone, Vector3 Position, Quaternion Rotation, Vector3 Scale)[] _parts;
        private readonly Transform[][] _rows;
        private readonly Quaternion[][] _linkBasis;
        private readonly Vector3[] _linkTangent;
        private Transform _leftAnchor, _rightAnchor;
        private Transform _chair;
        private Transform _neck, _head, _chest, _spine;
        private Animator _rig;

        public GameObject Root { get; }
        internal bool CanFit => Root != null && _collar != null && _band != null
            && _leftAnchor != null && _rightAnchor != null
            && _rows.All(row => row.Length >= 2 && row.All(link => link != null));

        public Environment83Harness(GameObject asset)
        {
            Root = asset;
            Transform[] descendants = asset.GetComponentsInChildren<Transform>(true);
            _collar = descendants.FirstOrDefault(t => t.name == "Collar");
            _band = descendants.FirstOrDefault(t => t.name == "TorsoBand");
            Quaternion frame = Quaternion.Inverse(asset.transform.rotation);
            _collarBasis = _collar != null ? frame * _collar.rotation : Quaternion.identity;
            _bandBasis = _band != null ? frame * _band.rotation : Quaternion.identity;
            _rows = Enumerable.Range(0,3).Select(i => descendants
                .Where(t => t.name.StartsWith($"Chain_{i}_",StringComparison.Ordinal))
                .OrderBy(t => t.name,StringComparer.Ordinal).ToArray()).ToArray();
            _linkBasis = _rows.Select(row => row.Select(link => frame * link.rotation).ToArray()).ToArray();
            _linkTangent = _rows.Select(row => row.Length >= 2
                ? frame * (row.Last().position - row.First().position).normalized : Vector3.forward).ToArray();
            _parts = new[] { _collar,_band }.Concat(_rows.SelectMany(row => row))
                .Where(t => t != null).Select(t => (t,t.localPosition,t.localRotation,t.localScale)).ToArray();
        }

        public void ResetParts()
        {
            foreach (var part in _parts)
            {
                if (part.Bone == null)
                    continue;
                part.Bone.SetLocalPositionAndRotation(part.Position,part.Rotation);
                part.Bone.localScale = part.Scale;
            }
        }

        // The straps are fitted in the seated rig's space. Only the visible links are repositioned.
        public void Fit(Animator rig, Transform chair, OpponentId? role, float pull = 0f)
        {
            if (Root == null)
                return;
            if (_rig != rig)
            {
                _rig = rig;
                _neck = Bone(HumanBodyBones.Neck);
                _head = Bone(HumanBodyBones.Head);
                _chest = Bone(HumanBodyBones.Chest);
                _spine = Bone(HumanBodyBones.Spine);
            }
            if (_chair != chair)
            {
                _chair = chair;
                var anchors = chair != null ? chair.GetComponentsInChildren<Transform>(true) : Array.Empty<Transform>();
                _leftAnchor = anchors.FirstOrDefault(t => t.name == "HarnessRearLeft");
                _rightAnchor = anchors.FirstOrDefault(t => t.name == "HarnessRearRight");
            }
            bool visible = rig != null && _neck != null && _head != null && _chest != null && _spine != null
                && chair != null && CanFit;
            if (Root.activeSelf != visible)
                Root.SetActive(visible);
            if (!visible)
                return;

            Quaternion facing = chair.rotation;
            Vector3 ahead = facing * Vector3.forward;
            Vector3 right = facing * Vector3.right;
            var fit = role switch
            {
                OpponentId.Player2 => (Collar: .98f, Width: 1.05f, Depth: 1.06f, NeckShift: .023f, Front: .157f),
                OpponentId.Player3 => (Collar: 1.09f, Width: 1.17f, Depth: 1.17f, NeckShift: .020f, Front: .176f),
                OpponentId.Player4 => (Collar: 1.08f, Width: 1.14f, Depth: 1.19f, NeckShift: .025f, Front: .175f),
                _ => (Collar: 1.01f, Width: 1.08f, Depth: 1.13f, NeckShift: .023f, Front: .168f),
            };
            Root.transform.SetPositionAndRotation(chair.position,facing);
            Vector3 neck = Vector3.Lerp(_neck.position,_head.position,.21f) + ahead * fit.NeckShift - Vector3.up * .020f;
            Vector3 waist = Vector3.Lerp(_spine.position,_chest.position,.35f) + ahead * .017f;
            Quaternion collarTilt = Quaternion.Slerp(Quaternion.identity,
                Quaternion.FromToRotation(Vector3.up,(_head.position - _neck.position).normalized),.33f * pull);
            _collar.SetPositionAndRotation(neck,collarTilt * facing * _collarBasis);
            _collar.localScale = new Vector3(fit.Collar,.73f,fit.Collar);
            _band.SetPositionAndRotation(waist,facing * _bandBasis);
            _band.localScale = new Vector3(fit.Width,.78f,fit.Depth);

            Vector3 upper = neck + ahead * (.112f * fit.Collar) - Vector3.up * .023f;
            Vector3 lower = waist + ahead * fit.Front + Vector3.up * .014f;
            Vector3 swing = Vector3.up * (Mathf.Sin(Time.time * 18f) * .014f * pull);
            PlaceLinks(0,upper,Vector3.Lerp(upper,lower,.50f) + ahead * Mathf.Lerp(.082f,.034f,pull) + swing,lower,facing);
            Side(1,_leftAnchor.position,waist,ahead,right,-1,fit.Width,facing,pull,swing);
            Side(2,_rightAnchor.position,waist,ahead,right,1,fit.Width,facing,pull,-swing);
        }

        private Transform Bone(HumanBodyBones id) =>
            _rig != null && _rig.isHuman ? _rig.GetBoneTransform(id) : null;

        private void Side(int row, Vector3 start, Vector3 waist, Vector3 ahead, Vector3 right, int side,
            float width, Quaternion facing, float pull, Vector3 swing)
        {
            Vector3 end = waist + right * (side * .14f * width) + ahead*.104f;
            Vector3 bend = Vector3.Lerp(start,end,.55f) + right * (side * Mathf.Lerp(.11f,.075f,pull))
                - Vector3.up * Mathf.Lerp(.11f,.048f,pull) + swing;
            PlaceLinks(row,start,bend,end,facing);
        }

        private void PlaceLinks(int index, Vector3 start, Vector3 bend, Vector3 end, Quaternion facing)
        {
            Transform[] row = _rows[index];
            Vector3 originalAxis = facing * _linkTangent[index];
            for (int i=0; i<row.Length; i++)
            {
                float t = (i + .5f) / row.Length;
                Vector3 from = Vector3.Lerp(start,bend,t);
                Vector3 to = Vector3.Lerp(bend,end,t);
                Quaternion tilt = Quaternion.FromToRotation(originalAxis,to-from);
                row[i].SetPositionAndRotation(Vector3.Lerp(from,to,t),tilt * facing * _linkBasis[index][i]);
                row[i].localScale = Vector3.one * .87f;
            }
        }
    }
}
