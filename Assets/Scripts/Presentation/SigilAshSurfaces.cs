using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using Unity.Collections;
using UnityEditor;
#endif

namespace LastGamble.Presentation
{
    // Store samples separately so the approved FBX importers can keep their CPU mesh data disabled.
    public sealed class SigilAshSurfaces : ScriptableObject
    {
        [Serializable]
        private struct Surface
        {
            public Mesh mesh;
            public Vector3[] points;
            public float area;
        }

        [SerializeField] private Surface[] surfaces;
        private Dictionary<Mesh, Surface> _lookup;

        internal bool TryGet(Mesh mesh, out Vector3[] points, out float area)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<Mesh, Surface>();
                foreach (var surface in surfaces)
                    if (surface.mesh != null) _lookup[surface.mesh] = surface;
            }
            bool found = _lookup.TryGetValue(mesh, out var data);
            points = data.points;
            area = data.area;
            return found;
        }

#if UNITY_EDITOR
        [MenuItem("Tools/Last Gamble/Phase 17.3.2/Bake Ash Surface Samples")]
        public static void Bake()
        {
            var meshes = new HashSet<Mesh>();
            foreach (var kind in new[] { "CigaretteSet", "MatchBox", "TonicBottle" })
                AddMeshes(AssetDatabase.LoadAssetAtPath<GameObject>(
                    $"Assets/LastGambleArt/Environment82/Prefabs/{kind}.prefab"), meshes);
            AddMeshes(Resources.Load<GameObject>("SigilProps1731/MeshyDecorativeBound"), meshes);
            var entries = new List<Surface>(meshes.Count);
            foreach (var mesh in meshes)
            {
                var data = SampleMesh(mesh);
                if (data.area > 0f) entries.Add(data);
            }
            if (entries.Count == 0) throw new InvalidOperationException("Ash bake found no prop geometry.");

            entries.Sort((a, b) => string.CompareOrdinal(
                AssetDatabase.GetAssetPath(a.mesh) + a.mesh.name, AssetDatabase.GetAssetPath(b.mesh) + b.mesh.name));
            const string path = "Assets/Resources/SigilAshSurfaces.asset";
            var asset = AssetDatabase.LoadAssetAtPath<SigilAshSurfaces>(path);
            if (asset == null)
            {
                asset = CreateInstance<SigilAshSurfaces>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.surfaces = entries.ToArray();
            asset._lookup = null;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"Ash surface bake: {entries.Count} meshes, {entries.Count * 512} surface samples.");
        }

        private static void AddMeshes(GameObject prefab, HashSet<Mesh> meshes)
        {
            if (prefab == null) throw new InvalidOperationException("An ash prop prefab is missing.");
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) meshes.Add(filter.sharedMesh);
        }

        public static void BakeArt(List<Mesh> meshes,string path)
        {
            var asset=AssetDatabase.LoadAssetAtPath<SigilAshSurfaces>(path);
            if(!asset){asset=CreateInstance<SigilAshSurfaces>();AssetDatabase.CreateAsset(asset,path);}
            asset.surfaces=meshes.ConvertAll(SampleMesh).ToArray();
            asset._lookup=null;
            EditorUtility.SetDirty(asset);
        }
        private static Surface SampleMesh(Mesh mesh)
        {
            using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
            var source = data[0];
            using var vertices = new NativeArray<Vector3>(source.vertexCount, Allocator.Temp);
            source.GetVertices(vertices);
            var triangles = new List<(Vector3 a, Vector3 b, Vector3 c, float cumulative)>();
            float area = 0f;
            for (int submesh = 0; submesh < source.subMeshCount; submesh++)
            {
                var sub = source.GetSubMesh(submesh);
                if (sub.topology != MeshTopology.Triangles) continue;
                using var indices = new NativeArray<int>(sub.indexCount, Allocator.Temp);
                source.GetIndices(indices, submesh, true);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]], b = vertices[indices[i + 1]], c = vertices[indices[i + 2]];
                    float triangleArea = Vector3.Cross(b - a, c - a).magnitude * .5f;
                    if (triangleArea <= 0f) continue;
                    area += triangleArea;
                    triangles.Add((a, b, c, area));
                }
            }

            var surface = new Surface { mesh = mesh, area = area, points = new Vector3[512] };
            var random = new System.Random(1732);
            if (area <= 0f) return surface;
            for (int i = 0; i < surface.points.Length; i++)
            {
                float target = (float)random.NextDouble() * area;
                int first = 0, last = triangles.Count - 1;
                while (first < last)
                {
                    int mid = (first + last) / 2;
                    if (triangles[mid].cumulative < target) first = mid + 1;
                    else last = mid;
                }
                var triangle = triangles[first];
                float u = (float)random.NextDouble(), v = (float)random.NextDouble();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                surface.points[i] = triangle.a + (triangle.b - triangle.a) * u + (triangle.c - triangle.a) * v;
            }
            return surface;
        }
#endif
    }
}