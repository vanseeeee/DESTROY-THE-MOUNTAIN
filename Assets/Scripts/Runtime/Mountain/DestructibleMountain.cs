using System;
using System.Collections.Generic;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    public sealed class DestructibleMountain : MonoBehaviour
    {
        [SerializeField, Range(4, 24)] private int chunkResolution = 20;
        [SerializeField, Range(.5f, 3f)] private float voxelSize = .75f;
        [SerializeField] private Vector3Int chunkCounts = new Vector3Int(4, 3, 4);
        [SerializeField] private int seed = 42;
        [SerializeField] private Material surfaceMaterial;

        // Shared samples plus a one-cell halo for normals at the world boundary.
        private float[,,] field;
        private readonly HashSet<Vector3Int> dirty = new HashSet<Vector3Int>();
        private readonly Dictionary<Vector3Int, Chunk> chunks = new Dictionary<Vector3Int, Chunk>();
        private Vector3 localMin;
        private struct Chunk { public GameObject GameObject; public MeshFilter Filter; public MeshCollider Collider; public Mesh Mesh; }

        private void Start() => Generate();

        public void Generate()
        {
            Clear();
            localMin = -new Vector3(chunkCounts.x, 0f, chunkCounts.z) * (chunkResolution * voxelSize * .5f);
            if (field == null)
            {
                Vector3Int size = chunkCounts * chunkResolution;
                field = new float[size.x + 3, size.y + 3, size.z + 3];
                for (int x = -1; x <= size.x + 1; x++)
                for (int z = -1; z <= size.z + 1; z++)
                {
                    float height = MountainDensity.Height(localMin.x + x * voxelSize, localMin.z + z * voxelSize, seed);
                    for (int y = -1; y <= size.y + 1; y++)
                        field[x + 1, y + 1, z + 1] = MountainDensity.Sample(height, y * voxelSize, voxelSize);
                }
            }
            for (int x = 0; x < chunkCounts.x; x++)
            for (int y = 0; y < chunkCounts.y; y++)
            for (int z = 0; z < chunkCounts.z; z++)
            {
                var index = new Vector3Int(x,y,z);
                var child = new GameObject($"Chunk_{x}_{y}_{z}");
                child.transform.SetParent(transform, false);
                child.transform.localPosition = ChunkOrigin(index);
                var filter = child.AddComponent<MeshFilter>();
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = surfaceMaterial;
                var collider = child.AddComponent<MeshCollider>();
                chunks.Add(index, new Chunk {GameObject = child, Filter = filter, Collider = collider});
                Rebuild(index);
            }
        }

        public void ApplyDig(DigCommand command)
        {
            if (field == null || command.Strength <= 0f) return;
            Vector3 localCenter = transform.InverseTransformPoint(command.Center);
            // World-aligned grids and uniform object scale only; see docs.
            float radius = command.Radius;
            Vector3Int min = SampleIndex(localCenter - Vector3.one * radius);
            Vector3Int max = SampleIndex(localCenter + Vector3.one * radius);
            min = Vector3Int.Max(min, Vector3Int.zero);
            max = Vector3Int.Min(max, chunkCounts * chunkResolution);
            dirty.Clear();
            for (int x = min.x; x <= max.x; x++)
            for (int y = Mathf.Max(0, min.y); y <= max.y; y++)
            for (int z = min.z; z <= max.z; z++)
            {
                var sampleId = new Vector3Int(x,y,z);
                Vector3 position = SamplePosition(sampleId);
                float distance = Vector3.Distance(position, localCenter);
                if (distance > radius) continue;
                float delta = command.Strength * (1f - distance / radius);
                ref float density = ref field[x + 1, y + 1, z + 1];
                float next = Mathf.Max(-voxelSize, density - delta);
                if (next >= density) continue;
                density = next;
                // Include one extra sample for central differences across seams.
                for (int cx = (x - 2) / chunkResolution; cx <= (x + 1) / chunkResolution; cx++)
                for (int cy = (y - 2) / chunkResolution; cy <= (y + 1) / chunkResolution; cy++)
                for (int cz = (z - 2) / chunkResolution; cz <= (z + 1) / chunkResolution; cz++)
                {
                    var key = new Vector3Int(cx, cy, cz);
                    if (chunks.ContainsKey(key)) dirty.Add(key);
                }
            }
            foreach (var index in dirty) Rebuild(index);
        }

        private Vector3 ChunkOrigin(Vector3Int index) => localMin +
            new Vector3(index.x, index.y, index.z) * (chunkResolution * voxelSize);

        private Vector3Int SampleIndex(Vector3 local) => new Vector3Int(
            Mathf.FloorToInt((local.x - localMin.x) / voxelSize),
            Mathf.FloorToInt((local.y - localMin.y) / voxelSize),
            Mathf.FloorToInt((local.z - localMin.z) / voxelSize));

        private Vector3 SamplePosition(Vector3Int index) => localMin +
            new Vector3(index.x, index.y, index.z) * voxelSize;

        private void Rebuild(Vector3Int index)
        {
            Chunk chunk = chunks[index];
            Mesh mesh = IsoSurfaceBuilder.Build(index * chunkResolution, chunkResolution, voxelSize, field);
            chunk.Collider.sharedMesh = null;
            chunk.Filter.sharedMesh = mesh;
            chunk.Collider.sharedMesh = mesh.vertexCount > 0 ? mesh : null;
            if (chunk.Mesh != null) Destroy(chunk.Mesh);
            chunk.Mesh = mesh;
            chunks[index] = chunk;
        }

        private void Clear()
        {
            foreach (Chunk chunk in chunks.Values)
            {
                if (chunk.Mesh != null) Destroy(chunk.Mesh);
                if (chunk.GameObject != null) Destroy(chunk.GameObject);
            }
            chunks.Clear();
        }

        private void OnDestroy() => Clear();
    }
}
