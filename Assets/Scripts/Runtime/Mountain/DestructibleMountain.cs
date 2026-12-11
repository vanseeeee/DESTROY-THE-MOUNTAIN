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

        private readonly Dictionary<Vector3Int, float> edits = new Dictionary<Vector3Int, float>();
        private readonly Dictionary<Vector3Int, Chunk> chunks = new Dictionary<Vector3Int, Chunk>();
        private Vector3 localMin;
        private struct Chunk { public GameObject GameObject; public MeshFilter Filter; public MeshCollider Collider; public Mesh Mesh; }

        private void Start() => Generate();

        public void Generate()
        {
            Clear();
            localMin = -new Vector3(chunkCounts.x, 0f, chunkCounts.z) * (chunkResolution * voxelSize * .5f);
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
            if (command.Strength <= 0f) return;
            Vector3 localCenter = transform.InverseTransformPoint(command.Center);
            // World-aligned grids and uniform object scale only; see docs.
            float radius = command.Radius;
            Vector3Int min = SampleIndex(localCenter - Vector3.one * radius);
            Vector3Int max = SampleIndex(localCenter + Vector3.one * radius);
            min = Vector3Int.Max(min, Vector3Int.zero);
            max = Vector3Int.Min(max, chunkCounts * chunkResolution);
            HashSet<Vector3Int> dirty = new HashSet<Vector3Int>();
            for (int x = min.x; x <= max.x; x++)
            for (int y = Mathf.Max(0, min.y); y <= max.y; y++)
            for (int z = min.z; z <= max.z; z++)
            {
                var sampleId = new Vector3Int(x,y,z);
                Vector3 position = SamplePosition(sampleId);
                float distance = Vector3.Distance(position, localCenter);
                if (distance > radius) continue;
                float delta = command.Strength * (1f - distance / radius);
                edits.TryGetValue(sampleId, out float existing);
                edits[sampleId] = existing - delta;
                var owner = new Vector3Int(Mathf.FloorToInt((float)x / chunkResolution),
                    Mathf.FloorToInt((float)y / chunkResolution), Mathf.FloorToInt((float)z / chunkResolution));
                for (int dx = x % chunkResolution == 0 ? -1 : 0; dx <= 0; dx++)
                for (int dy = y % chunkResolution == 0 ? -1 : 0; dy <= 0; dy++)
                for (int dz = z % chunkResolution == 0 ? -1 : 0; dz <= 0; dz++)
                {
                    var key = owner + new Vector3Int(dx,dy,dz);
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

        private float Sample(Vector3 position)
        {
            Vector3Int id = new Vector3Int(
                Mathf.RoundToInt((position.x - localMin.x) / voxelSize),
                Mathf.RoundToInt((position.y - localMin.y) / voxelSize),
                Mathf.RoundToInt((position.z - localMin.z) / voxelSize));
            edits.TryGetValue(id, out float edit);
            Vector3 gridPosition = SamplePosition(id);
            return MountainDensity.Evaluate(gridPosition, seed) + edit;
        }

        private void Rebuild(Vector3Int index)
        {
            Chunk chunk = chunks[index];
            Vector3 origin = ChunkOrigin(index);
            Mesh mesh = IsoSurfaceBuilder.Build(origin, chunkResolution, voxelSize, Sample);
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
