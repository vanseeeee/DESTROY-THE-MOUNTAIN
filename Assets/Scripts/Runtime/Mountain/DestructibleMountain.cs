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

        [SerializeField] private MiningBalance campaignBalance = new MiningBalance();
        public MiningBalance Balance => campaignBalance;
        public MiningState Inventory { get; private set; } = new MiningState();
        private readonly int[] loot = new int[MiningState.Kinds];

        public long LastAutoSale { get; private set; }
        public int LastYield(Mineral kind) => loot[(int)kind];

        private const int N = CellsPerChunkAxis;
        private static readonly Vector3 Origin = new Vector3(-HalfWidth, 0, -HalfWidth);
        private readonly Dictionary<Vector3Int, MeshFilter> chunks = new Dictionary<Vector3Int, MeshFilter>();
        private readonly Dictionary<Vector3Int, MeshFilter> ores = new Dictionary<Vector3Int, MeshFilter>();
        private readonly Dictionary<Vector3Int, OreCrystals.Outcrop[]> targets =
            new Dictionary<Vector3Int, OreCrystals.Outcrop[]>();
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
            RefreshNearbyChunks();
        }

        private void Update() => RefreshNearbyChunks();

        private void RefreshNearbyChunks()
        {
            if (field == null) return;
            bool tracking = observer != null;
            Vector3Int center = tracking ? Vector3Int.FloorToInt(
                (transform.InverseTransformPoint(observer.position) - Origin) / (N * Spacing)) : Vector3Int.zero;
            if (trackObserver == tracking && center == observerChunk) return;
            observerChunk = center;
            trackObserver = tracking;
            foreach (var entry in chunks) SyncCollider(entry.Key, entry.Value);
            foreach (var entry in ores) SyncOreVisibility(entry.Key, entry.Value);
        }

        private void SyncOreVisibility(Vector3Int index, MeshFilter filter)
        {
            // Keep at least 72 m of lead and avoid submitting distant outcrop batches.
            bool visible = !trackObserver || (Mathf.Abs(index.x-observerChunk.x) <= 2 &&
                Mathf.Abs(index.y-observerChunk.y) <= 2 && Mathf.Abs(index.z-observerChunk.z) <= 2);
            if (filter.gameObject.activeSelf != visible) filter.gameObject.SetActive(visible);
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
            RefreshNearbyChunks();
            if (UsingBake)
            {
                for (int i = 0; i < bake.Count; i++)
                {
                    var index = bake.Index(i);
                    Attach(index, bake.Surface(i));
                    if (bake.Outcrop(i))
                    {
                        AttachOre(index, bake.Outcrop(i));
                        targets.Add(index, bake.Targets(i));
                    }
                }
            }
            else
            {
                foreach (var index in field.SurfaceChunks()) Rebuild(index);
            }
        }

        public struct CrystalHit
        {
            public Mineral Kind;
            public Vector3 Point, Normal, DigCenter;
        }

        // The caller shortens the ray at the nearest physical hit. This keeps crystal
        // picking independent from movement colliders and avoids mining through walls.
        public bool TryCrystal(Ray ray, float limit, out CrystalHit hit)
        {
            hit = default;
            if (!(limit > 0) || float.IsInfinity(limit) || targets.Count == 0) return false;
            Vector3 origin = transform.InverseTransformPoint(ray.origin) - Origin;
            Vector3 direction = transform.InverseTransformDirection(ray.direction);
            const float size = N * Spacing;
            var padding = Vector3.one * 1.5f;
            Vector3 end = origin + direction*limit;
            var min = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt((Vector3.Min(origin,end)-padding)/size));
            var max = Vector3Int.Min(new Vector3Int(Across-1, Layers-1, Across-1),
                Vector3Int.FloorToInt((Vector3.Max(origin,end)+padding)/size));
            float nearest = limit;
            for (int z = min.z; z <= max.z; z++)
            for (int y = min.y; y <= max.y; y++)
            for (int x = min.x; x <= max.x; x++)
            {
                var index = new Vector3Int(x,y,z);
                if (!targets.TryGetValue(index, out var batch) || !ores[index].gameObject.activeSelf) continue;
                var chunk = new Vector3(x,y,z)*size;
                foreach (var ore in batch)
                {
                    if (!builder.Ore.Intersect(ore,origin-chunk,direction,ref nearest,out var normal)) continue;
                    hit.Kind = ore.Kind;
                    hit.Point = ray.GetPoint(nearest);
                    hit.Normal = transform.TransformDirection(normal);
                    // Keep the source sample inside the base pickaxe's full-strength cut.
                    var sample = new Vector3(ore.Sample.x,ore.Sample.y,ore.Sample.z)*Spacing;
                    var center = Vector3.MoveTowards(sample, chunk+ore.Point, Spacing);
                    hit.DigCenter = transform.TransformPoint(Origin+center);
                }
            }
            return nearest < limit;
        }

        // Unrestricted world edits are reserved for terrain tests and scripted operations.
        public void ApplyDig(DigCommand command) => Apply(command, false);

        public enum StrikeResult { Miss, Full, Hit }

        public StrikeResult Mine(DigCommand command) => Apply(command, true);

        private StrikeResult Apply(DigCommand command, bool collect)
        {
            LastAutoSale = 0;
            int amount = 0;
            if (field == null || command.Strength <= 0f) return StrikeResult.Miss;
            var local = new DigCommand(transform.InverseTransformPoint(command.Center), command.Radius, command.Strength);
            if (collect)
            {
                System.Array.Clear(loot, 0, loot.Length);
                amount = Carve(local, true);
                if (!Inventory.CanCollect(amount,Balance))
                {
                    System.Array.Clear(loot, 0, loot.Length);
                    return StrikeResult.Full;
                }
            }
            dirty.Clear();
            Carve(local);
            if (dirty.Count == 0) return StrikeResult.Miss;
            if (collect) LastAutoSale = Inventory.Deposit(loot,amount,Balance);
            foreach (var index in dirty) Rebuild(index);
            Dug?.Invoke(local);
            return StrikeResult.Hit;
        }

        internal void Restore(IReadOnlyList<DigCommand> journal, MiningState inventory)
        {
            if (field == null || ModifiedPages != 0)
                throw new System.InvalidOperationException("Restore needs a fresh mountain.");
            dirty.Clear();
            Inventory = inventory;
            foreach (var command in journal) Carve(command);
            foreach (var index in dirty) Rebuild(index);
        }

        private int Carve(DigCommand command, bool preview = false)
        {
            int count = 0;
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
                if (distance >= radius) continue;
                float amount = command.Strength * (1 - distance/radius);
                if (preview)
                {
                    if (field.WouldBreak(x,y,z,amount))
                    {
                        loot[(int)field.MaterialAt(x,y,z,seed)]++;
                        count++;
                    }
                    continue;
                }
                if (!field.Remove(x,y,z,amount)) continue;
                // Each sample contributes to the cells on either side of each axis.
                for (int cz = (z-1)/N; cz <= Mathf.Min(Across-1, (z+1)/N); cz++)
                for (int cy = (y-1)/N; cy <= Mathf.Min(Layers-1, (y+1)/N); cy++)
                for (int cx = (x-1)/N; cx <= Mathf.Min(Across-1, (x+1)/N); cx++)
                    dirty.Add(new Vector3Int(cx,cy,cz));
            }
            return count;
        }

        private void Rebuild(Vector3Int index)
        {
            chunks.TryGetValue(index, out var filter);
            if (physics.TryGetValue(index, out var collider)) collider.sharedMesh = null;
            Mesh owned = runtimeMeshes.Contains(index) ? filter.sharedMesh : null;
            var mesh = builder.Build(index, field, owned, seed);
            UpdateOre(index, mesh, owned != null);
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

        private void UpdateOre(Vector3Int index, Mesh rock, bool runtime)
        {
            ores.TryGetValue(index, out var filter);
            // Rock and ore transition from shared assets to runtime meshes together.
            Mesh previous = runtime && filter ? filter.sharedMesh : null;
            Mesh mesh = rock ? builder.Ore.Finish(previous) : null;
            if (mesh)
            {
                targets[index] = builder.Ore.Snapshot(previous ? targets[index] : null);
                if (!filter) AttachOre(index, mesh);
                else filter.sharedMesh = mesh;
            }
            else if (filter)
            {
                targets.Remove(index);
                ores.Remove(index);
                filter.gameObject.SetActive(false);
                if (previous) Destroy(previous);
                Destroy(filter.gameObject);
            }
        }

        private MeshFilter CreateRenderer(Vector3Int index, Mesh mesh, string prefix)
        {
            var child = new GameObject($"{prefix}_{index.x}_{index.y}_{index.z}");
            child.transform.SetParent(transform, false);
            child.transform.localPosition = Origin + new Vector3(index.x,index.y,index.z) * (N * Spacing);
            var filter = child.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = surfaceMaterial;
            return filter;
        }

        private void AttachOre(Vector3Int index, Mesh mesh)
        {
            var filter = CreateRenderer(index, mesh, "Ore");
            ores.Add(index, filter);
            SyncOreVisibility(index, filter);
        }

        private void Attach(Vector3Int index, Mesh mesh)
        {
            var filter = CreateRenderer(index, mesh, "Rock");
            chunks.Add(index, filter);
            SyncCollider(index, filter);
        }

        private void OnDestroy()
        {
            foreach (var index in runtimeMeshes)
            {
                if (ores.TryGetValue(index, out var ore) && ore) Destroy(ore.sharedMesh);
                var filter = chunks[index];
                if (filter) Destroy(filter.sharedMesh);
            }
        }
    }
}
