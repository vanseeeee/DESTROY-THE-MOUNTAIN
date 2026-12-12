using System.Collections.Generic;
using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    public sealed class DestructibleMountain : MonoBehaviour
    {
        [SerializeField] private int seed = 42;
        [SerializeField] private Material surfaceMaterial;

        private const int N = Resolution;
        private static readonly Vector3 Origin = new Vector3(-HalfWidth, 0, -HalfWidth);
        private readonly Dictionary<Vector3Int, MeshFilter> chunks = new Dictionary<Vector3Int, MeshFilter>();
        private readonly HashSet<Vector3Int> dirty = new HashSet<Vector3Int>();
        private readonly IsoSurfaceBuilder builder = new IsoSurfaceBuilder();
        private RockField field;

        public int InitialSamples => field?.InitialSamples ?? 0;
        public int RemovedSamples => field?.RemovedSamples ?? 0;
        public int ActiveChunks => chunks.Count;
        public int ModifiedPages => field?.AllocatedPages ?? 0;

        private void Start()
        {
            if (field == null) Generate();
        }

        public void Generate()
        {
            if (field != null) return;
            field = new RockField(seed);
            for (int z = 0; z < Across; z++)
            for (int x = 0; x < Across; x++)
            {
                field.SurfaceRange(x, z, out int bottom, out int top);
                for (int y = bottom; y <= top; y++) Rebuild(new Vector3Int(x,y,z));
            }
        }

        public void ApplyDig(DigCommand command)
        {
            if (field == null || command.Strength <= 0f) return;
            Vector3 center = (transform.InverseTransformPoint(command.Center) - Origin) / Spacing;
            float radius = command.Radius / Spacing;
            var min = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt(center - Vector3.one * radius));
            var max = Vector3Int.Min(new Vector3Int(Across, Layers, Across) * N,
                Vector3Int.FloorToInt(center + Vector3.one * radius));
            dirty.Clear();
            for (int z = min.z; z <= max.z; z++)
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                float distance = Vector3.Distance(new Vector3(x,y,z), center);
                if (distance >= radius || !field.Remove(x,y,z,command.Strength * (1 - distance/radius))) continue;
                // Each sample contributes to the cells on either side of each axis.
                for (int cz = (z-1)/N; cz <= Mathf.Min(Across-1, (z+1)/N); cz++)
                for (int cy = (y-1)/N; cy <= Mathf.Min(Layers-1, (y+1)/N); cy++)
                for (int cx = (x-1)/N; cx <= Mathf.Min(Across-1, (x+1)/N); cx++)
                    dirty.Add(new Vector3Int(cx,cy,cz));
            }
            foreach (var index in dirty) Rebuild(index);
        }

        private void Rebuild(Vector3Int index)
        {
            chunks.TryGetValue(index, out var filter);
            MeshCollider collider = filter ? filter.GetComponent<MeshCollider>() : null;
            if (collider) collider.sharedMesh = null;
            var mesh = builder.Build(index, field, filter ? filter.sharedMesh : null);
            if (!mesh)
            {
                if (filter)
                {
                    chunks.Remove(index);
                    Destroy(filter.sharedMesh);
                    Destroy(filter.gameObject);
                }
                return;
            }
            if (!filter)
            {
                var child = new GameObject($"Rock_{index.x}_{index.y}_{index.z}");
                child.transform.SetParent(transform, false);
                child.transform.localPosition = Origin + new Vector3(index.x,index.y,index.z) * (N * Spacing);
                filter = child.AddComponent<MeshFilter>();
                child.AddComponent<MeshRenderer>().sharedMaterial = surfaceMaterial;
                collider = child.AddComponent<MeshCollider>();
                chunks.Add(index, filter);
            }
            filter.sharedMesh = mesh;
            collider.sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            foreach (var filter in chunks.Values)
                if (filter) Destroy(filter.sharedMesh);
        }
    }
}
