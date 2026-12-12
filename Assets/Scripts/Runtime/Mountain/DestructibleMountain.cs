using System.Collections.Generic;
using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    public sealed class DestructibleMountain : MonoBehaviour
    {
        [SerializeField] private int seed = 42;
        [SerializeField] private Material surfaceMaterial;

        [SerializeField] private MountainBake bake;
        [SerializeField] private Transform observer;
        private Vector3Int observerChunk;
        private bool trackObserver;
        private readonly HashSet<Vector3Int> runtimeMeshes = new HashSet<Vector3Int>();
        private readonly Dictionary<Vector3Int, MeshCollider> physics = new Dictionary<Vector3Int, MeshCollider>();

        private const int N = Resolution;
        private static readonly Vector3 Origin = new Vector3(-HalfWidth, 0, -HalfWidth);
        private readonly Dictionary<Vector3Int, MeshFilter> chunks = new Dictionary<Vector3Int, MeshFilter>();
        private readonly HashSet<Vector3Int> dirty = new HashSet<Vector3Int>();
        private readonly IsoSurfaceBuilder builder = new IsoSurfaceBuilder();
        private RockField field;

        internal int Seed => seed;
        internal event System.Action<DigCommand> Dug;

        public int InitialSamples => field?.InitialSamples ?? 0;
        public int RemovedSamples => field?.RemovedSamples ?? 0;
        public int ActiveChunks => chunks.Count;
        public int ModifiedPages => field?.AllocatedPages ?? 0;

        public bool UsingBake { get; private set; }
        public int ActiveColliders => physics.Count;

        public void SetObserver(Transform target)
        {
            observer = target;
            RefreshPhysics();
        }

        private void Update() => RefreshPhysics();

        private void RefreshPhysics()
        {
            if (field == null) return;
            bool tracking = observer != null;
            Vector3Int center = tracking ? Vector3Int.FloorToInt(
                (transform.InverseTransformPoint(observer.position) - Origin) / (N * Spacing)) : Vector3Int.zero;
            if (trackObserver == tracking && center == observerChunk) return;
            observerChunk = center;
            trackObserver = tracking;
            foreach (var entry in chunks) SyncCollider(entry.Key, entry.Value);
        }

        private void SyncCollider(Vector3Int index, MeshFilter filter)
        {
            // Keep a full chunk of lead (36 m) for walking, falling and the 5 m tool.
            bool nearby = !trackObserver || (Mathf.Abs(index.x-observerChunk.x) <= 1 &&
                Mathf.Abs(index.y-observerChunk.y) <= 1 && Mathf.Abs(index.z-observerChunk.z) <= 1);
            if (!nearby)
            {
                if (physics.TryGetValue(index, out var old))
                {
                    old.sharedMesh = null;
                    physics.Remove(index);
                }
                return;
            }
            if (!physics.TryGetValue(index, out var collider))
            {
                collider = filter.GetComponent<MeshCollider>();
                if (!collider) collider = filter.gameObject.AddComponent<MeshCollider>();
                physics.Add(index, collider);
            }
            if (collider.sharedMesh != filter.sharedMesh) collider.sharedMesh = filter.sharedMesh;
        }

        private void Start()
        {
            if (field == null) Generate();
        }

        public void Generate()
        {
            if (field != null) return;
            UsingBake = bake && bake.Matches(seed);
            field = UsingBake ? bake.Open() : new RockField(seed);
            RefreshPhysics();
            if (UsingBake)
            {
                for (int i = 0; i < bake.Count; i++)
                    Attach(bake.Index(i), bake.Surface(i));
            }
            else
            {
                foreach (var index in field.SurfaceChunks()) Rebuild(index);
            }
        }

        public void ApplyDig(DigCommand command)
        {
            if (field == null || command.Strength <= 0f) return;
            var local = new DigCommand(transform.InverseTransformPoint(command.Center), command.Radius, command.Strength);
            dirty.Clear();
            Carve(local);
            if (dirty.Count == 0) return;
            foreach (var index in dirty) Rebuild(index);
            Dug?.Invoke(local);
        }

        internal void Restore(IReadOnlyList<DigCommand> journal)
        {
            if (field == null || ModifiedPages != 0)
                throw new System.InvalidOperationException("Restore needs a fresh mountain.");
            dirty.Clear();
            foreach (var command in journal) Carve(command);
            foreach (var index in dirty) Rebuild(index);
        }

        private void Carve(DigCommand command)
        {
            Vector3 center = (command.Center - Origin) / Spacing;
            float radius = command.Radius / Spacing;
            var min = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt(center - Vector3.one * radius));
            var max = Vector3Int.Min(new Vector3Int(Across, Layers, Across) * N,
                Vector3Int.FloorToInt(center + Vector3.one * radius));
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
        }

        private void Rebuild(Vector3Int index)
        {
            chunks.TryGetValue(index, out var filter);
            if (physics.TryGetValue(index, out var collider)) collider.sharedMesh = null;
            Mesh owned = runtimeMeshes.Contains(index) ? filter.sharedMesh : null;
            var mesh = builder.Build(index, field, owned);
            if (!mesh)
            {
                if (filter)
                {
                    chunks.Remove(index);
                    physics.Remove(index);
                    if (runtimeMeshes.Remove(index)) Destroy(owned);
                    Destroy(filter.gameObject);
                }
                return;
            }
            runtimeMeshes.Add(index);
            if (!filter) Attach(index, mesh);
            else
            {
                filter.sharedMesh = mesh;
                SyncCollider(index, filter);
            }
        }

        private void Attach(Vector3Int index, Mesh mesh)
        {
            var child = new GameObject($"Rock_{index.x}_{index.y}_{index.z}");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = Origin + new Vector3(index.x,index.y,index.z) * (N * Spacing);
            var filter = child.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = surfaceMaterial;
            chunks.Add(index, filter);
            SyncCollider(index, filter);
        }

        private void OnDestroy()
        {
            foreach (var index in runtimeMeshes)
            {
                var filter = chunks[index];
                if (filter) Destroy(filter.sharedMesh);
            }
        }
    }
}
