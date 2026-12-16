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
        private readonly HashSet<Vector3Int> edited = new HashSet<Vector3Int>();
        private readonly List<Vector3Int> dirty = new List<Vector3Int>(32);
        private readonly bool[] marked = new bool[Across*Layers*Across];
        private readonly IsoSurfaceBuilder builder = new IsoSurfaceBuilder();
        private RockField field;
        [SerializeField] private bool backgroundRebuilds = true;
        private ChunkBatch batch;
        private readonly HashSet<Vector3Int> deferred = new HashSet<Vector3Int>();
        private int retries;
        public bool RebuildPending => batch != null && batch.Running;

        internal int Seed => seed;
        internal event System.Action<DigCommand> Dug;
        internal Vector3? LastBreak { get; set; }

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

        private void Update()
        {
            RefreshNearbyChunks();
            if (batch != null && batch.Ready) PublishBatch(false);
        }

        private void RefreshNearbyChunks()
        {
            if (field == null) return;
            bool tracking = observer != null;
            Vector3Int center = tracking ? Vector3Int.FloorToInt(
                (transform.InverseTransformPoint(observer.position) - Origin) / (N * Spacing)) : Vector3Int.zero;
            if (trackObserver == tracking && center == observerChunk) return;
            var previous = observerChunk;
            bool moving = tracking && trackObserver;
            observerChunk = center;
            trackObserver = tracking;
            if (moving)
            {
                // All entries outside both windows were and remain inactive.
                SyncWindow(previous,center);
                SyncWindow(center,previous);
                return;
            }
            foreach (var entry in chunks) SyncCollider(entry.Key, entry.Value);
            foreach (var entry in ores) SyncOreVisibility(entry.Key, entry.Value);
        }

#if UNITY_EDITOR
        // Full scan for the tunnel regression test only. Compare the incremental
        // update with the exact sets, including the meshes bound to PhysX.
        public void CheckObserverWindow()
        {
            int expected = 0;
            foreach (var pair in chunks)
            {
                if (trackObserver && !Near(pair.Key,observerChunk,1)) continue;
                expected++;
                if (!physics.TryGetValue(pair.Key,out var collider) || !collider ||
                    collider.sharedMesh != pair.Value.sharedMesh)
                    throw new System.InvalidOperationException($"Missing or stale collider at {pair.Key}");
            }
            if (physics.Count != expected)
                throw new System.InvalidOperationException("Unexpected distant collider.");
            foreach (var pair in ores)
                if (pair.Value.gameObject.activeSelf != (!trackObserver || Near(pair.Key,observerChunk,2)))
                    throw new System.InvalidOperationException($"Incorrect outcrop visibility at {pair.Key}");
        }
#endif

        private void SyncWindow(Vector3Int center, Vector3Int other)
        {
            VisitDifference(center,other,1);
            VisitDifference(center,other,2);
        }

        // Skip shared rows or jump over the common span within a row. A one-axis
        // step visits only the outgoing and incoming faces. Even on a diagonal,
        // each corner is handled once. Disjoint windows need no special case.
        private void VisitDifference(Vector3Int center, Vector3Int other, int radius)
        {
            int first=center.x-radius, last=center.x+radius;
            int left=center.x>other.x ? Mathf.Max(first,other.x+radius+1) : first;
            int right=center.x<=other.x ? Mathf.Min(last,other.x-radius-1) : last;
            for (int z=center.z-radius; z<=center.z+radius; z++)
            for (int y=center.y-radius; y<=center.y+radius; y++)
            {
                bool shared=Mathf.Abs(z-other.z)<=radius && Mathf.Abs(y-other.y)<=radius;
                int end=shared ? right : last;
                for (int x=shared ? left : first; x<=end; x++)
                {
                    var index=new Vector3Int(x,y,z);
                    if (radius==1)
                    {
                        if (chunks.TryGetValue(index,out var rock)) SyncCollider(index,rock);
                    }
                    else if (ores.TryGetValue(index,out var ore)) SyncOreVisibility(index,ore);
                }
            }
        }

        private static bool Near(Vector3Int a, Vector3Int b, int radius) =>
            Mathf.Abs(a.x-b.x)<=radius && Mathf.Abs(a.y-b.y)<=radius && Mathf.Abs(a.z-b.z)<=radius;

        private void SyncOreVisibility(Vector3Int index, MeshFilter filter)
        {
            // Keep at least 72 m of lead and avoid submitting distant outcrop batches.
            bool visible = !trackObserver || Near(index,observerChunk,2);
            if (filter.gameObject.activeSelf != visible) filter.gameObject.SetActive(visible);
        }

        private void SyncCollider(Vector3Int index, MeshFilter filter)
        {
            // Keep a full chunk of lead (36 m) for walking, falling and the 5 m tool.
            bool nearby = !trackObserver || Near(index,observerChunk,1);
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
            if (collider.sharedMesh == filter.sharedMesh) return;
            // A repeatedly cut wall favours short cook time. Keep cleaning and
            // welding for seams, leave immutable baked terrain at Unity defaults.
            if (runtimeMeshes.Contains(index))
            {
                const MeshColliderCookingOptions dynamicCook = MeshColliderCookingOptions.UseFastMidphase |
                    MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices;
                if (collider.cookingOptions != dynamicCook) collider.cookingOptions = dynamicCook;
            }
            collider.sharedMesh = filter.sharedMesh;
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

        // The guest can reach a long tip while the base is beyond normal reach.
        // Match the exact dig centre even when the host is too far to render this ore.
        internal bool IsGeodeTarget(Vector3 worldCenter)
        {
            Vector3 local=transform.InverseTransformPoint(worldCenter)-Origin;
            const float size=N*Spacing;
            var cell=Vector3Int.FloorToInt(local/size);
            for (int z=cell.z-1;z<=cell.z+1;z++)
            for (int y=cell.y-1;y<=cell.y+1;y++)
            for (int x=cell.x-1;x<=cell.x+1;x++)
            {
                if (!targets.TryGetValue(new Vector3Int(x,y,z),out var entries)) continue;
                foreach (var ore in entries)
                {
                    var s=ore.Sample;
                    if (ore.Kind!=Mineral.Crystal || !RockField.IsGeode(s.x,s.y,s.z)) continue;
                    var point=new Vector3(x,y,z)*size+ore.Point;
                    var anchor=Vector3.MoveTowards(new Vector3(s.x,s.y,s.z)*Spacing,point,Spacing);
                    if (Vector3.Distance(anchor,local)<.05f) return true;
                }
            }
            return false;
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
            var padding = Vector3.one * OreCrystals.MaxExtent;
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
        internal StrikeResult Mine(DigCommand command,int author) => Apply(command,true,false,author);

        internal void Replicate(DigCommand local) =>
            Apply(new DigCommand(transform.TransformPoint(local.Center),local.Radius,local.Strength),false,true);

        private StrikeResult Apply(DigCommand command, bool collect, bool replica=false,int author=0)
        {
            LastAutoSale = 0;
            int amount = 0;
            if (field == null || command.Strength <= 0f) return StrikeResult.Miss;
            var local = new DigCommand(transform.InverseTransformPoint(command.Center), command.Radius, command.Strength);
            if (collect)
            {
                System.Array.Clear(loot, 0, loot.Length);
                // Auto-sale accepts any yield. Only limited packs need a dry run.
                if (!Inventory.AutoSell) amount = Carve(local, preview:true);
                if (!Inventory.CanCollect(amount,Balance))
                {
                    System.Array.Clear(loot, 0, loot.Length);
                    return StrikeResult.Full;
                }
            }
            int before=field.RemovedSamples;
            bool countOnCommit = collect && Inventory.AutoSell;
            int removed = Carve(local, countOnCommit:countOnCommit);
            if (countOnCommit) amount = removed;
            if (dirty.Count == 0) return StrikeResult.Miss;
            if (collect)
            {
                LastAutoSale = Inventory.Deposit(loot,amount,Balance);
                Inventory.RecordStrike(before,field.RemovedSamples,field.InitialSamples,Balance,author);
            }
            if ((collect || replica) && before<field.InitialSamples && field.RemovedSamples>=field.InitialSamples)
                LastBreak=command.Center;
            // The journal and inventory commit immediately. Keep tiny hits responsive.
            if (RebuildPending)
            {
                foreach (var index in dirty) deferred.Add(index);
                ClearDirty();
            }
            else if ((collect || replica) && backgroundRebuilds && dirty.Count<=ChunkBatch.Limit &&
                     (author==MiningState.Bores || local.Radius>=8 || (local.Radius>=4.7f && dirty.Count>1)))
                Schedule();
            else RebuildDirty();
            if (!replica) Dug?.Invoke(local);
            return StrikeResult.Hit;
        }

        // A guest may already have excavated a different local world. Rebuild the
        // union of both journals so chunks removed entirely can reappear too.
        internal void SwitchWorld(IReadOnlyList<DigCommand> commands,MiningState inventory)
        {
            CompleteRebuilds();
            field=new RockField(field.Heights,field.InitialSamples);
            foreach (var index in edited)
            {
                dirty.Add(index);
                marked[ChunkId(index.x,index.y,index.z)]=true;
            }
            Restore(commands,inventory);
        }

        internal void SetReplicaInventory(MiningState inventory)
        {
            inventory.SelectTool(Inventory.SelectedSlot);
            Inventory=inventory;
        }

        internal void Restore(IReadOnlyList<DigCommand> journal, MiningState inventory)
        {
            if (field == null || ModifiedPages != 0)
                throw new System.InvalidOperationException("Restore needs a fresh mountain.");
            LastBreak=null;
            Inventory = inventory;
            foreach (var command in journal) Carve(command);
            RebuildDirty();
        }

        private static int ChunkId(int x,int y,int z) => (z*Layers+y)*Across+x;

        private void ClearDirty()
        {
            foreach (var index in dirty) marked[ChunkId(index.x,index.y,index.z)]=false;
            dirty.Clear();
        }

        private void RebuildDirty()
        {
            foreach (var index in dirty) Rebuild(index);
            ClearDirty();
        }

        private void Schedule()
        {
            batch ??= new ChunkBatch(field,seed);
            batch.Start(field,dirty);
            ClearDirty();
        }

        // Explicit barrier for tests and callers that need an immediate physics query.
        // Normal gameplay only publishes completed tasks from Update.
        public void CompleteRebuilds()
        {
            if (RebuildPending) PublishBatch(true);
        }

        private void PublishBatch(bool flush)
        {
            try { batch.Join(field); }
            catch (System.Exception error)
            {
                Debug.LogError($"Background terrain build failed. Using synchronous rebuilds. {error}");
                backgroundRebuilds=false;
                for (int i=0;i<batch.Count;i++) deferred.Add(batch.Index(i));
            }

            // If newer edits overlap, never upload obsolete geometry, even for one
            // frame. Keep seam neighbours in the same commit as their replacements.
            bool stale=false;
            for (int i=0;i<batch.Count;i++)
                if (deferred.Contains(batch.Index(i))) { stale=true; break; }
            for (int i=0;i<batch.Count;i++)
            {
                if (stale) deferred.Add(batch.Index(i));
                else Publish(batch.Index(i),batch.Prepared(i));
            }
            if (deferred.Count>0)
            {
                dirty.AddRange(deferred);
                deferred.Clear();
                // Bound latency when multiple tools continuously excavate the same wall.
                if (!flush && backgroundRebuilds && retries<2 && dirty.Count<=ChunkBatch.Limit)
                {
                    retries++;
                    Schedule();
                    return;
                }
                RebuildDirty();
            }
            retries=0;
        }

        private int Carve(DigCommand command, bool preview = false, bool countOnCommit = false)
        {
            int count = 0;
            Vector3 center = (command.Center - Origin) / Spacing;
            float radius = command.Radius / Spacing;
            var min = Vector3Int.Max(Vector3Int.zero, Vector3Int.FloorToInt(center - Vector3.one * radius));
            var max = Vector3Int.Min(new Vector3Int(Across, Layers, Across) * N,
                Vector3Int.FloorToInt(center + Vector3.one * radius));
            float radiusSquared = radius * radius;
            for (int z = min.z; z <= max.z; z++)
            for (int y = min.y; y <= max.y; y++)
            {
                float dy = y - center.y, dz = z - center.z;
                float yy = dy * dy, zz = dz * dz;
                if (yy + zz > radiusSquared) continue;
                int lastChunk = -1;
                for (int x = min.x; x <= max.x; x++)
                {
                    float dx = x - center.x;
                    float squared = dx * dx + yy + zz;
                    if (squared > radiusSquared) continue;
                    float distance = Mathf.Sqrt(squared);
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
                    if (!field.Remove(x,y,z,amount,out bool broken)) continue;
                    if (countOnCommit && broken)
                    {
                        loot[(int)field.MaterialAt(x,y,z,seed)]++;
                        count++;
                    }
                    // Along a row the halo advances monotonically. Visit each
                    // intersecting chunk column once, even with holes in the row.
                    int right = Mathf.Min(Across-1, (x+1)/N);
                    if (right <= lastChunk) continue;
                    int left = Mathf.Max(lastChunk+1, (x-1)/N);
                    lastChunk = right;
                    for (int cz = (z-1)/N; cz <= Mathf.Min(Across-1, (z+1)/N); cz++)
                    for (int cy = (y-1)/N; cy <= Mathf.Min(Layers-1, (y+1)/N); cy++)
                    for (int cx = left; cx <= right; cx++)
                    {
                        int id=ChunkId(cx,cy,cz);
                        if (marked[id]) continue;
                        marked[id]=true;
                        var index=new Vector3Int(cx,cy,cz);
                        edited.Add(index);
                        dirty.Add(index);
                    }
                }
            }
            return count;
        }

        private void Rebuild(Vector3Int index)
        {
            builder.Prepare(index,field,seed);
            Publish(index,builder);
        }

        private void Publish(Vector3Int index, IsoSurfaceBuilder prepared)
        {
            chunks.TryGetValue(index, out var filter);
            if (physics.TryGetValue(index, out var collider)) collider.sharedMesh = null;
            Mesh owned = runtimeMeshes.Contains(index) ? filter.sharedMesh : null;
            var mesh = prepared.Upload(owned);
            UpdateOre(index, mesh, owned != null, prepared.Ore);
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

        private void UpdateOre(Vector3Int index, Mesh rock, bool runtime, OreCrystals crystals)
        {
            ores.TryGetValue(index, out var filter);
            // Rock and ore transition from shared assets to runtime meshes together.
            Mesh previous = runtime && filter ? filter.sharedMesh : null;
            Mesh mesh = rock ? crystals.Finish(previous) : null;
            if (mesh)
            {
                targets[index] = crystals.Snapshot(previous ? targets[index] : null);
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
            batch?.Abandon();
            foreach (var index in runtimeMeshes)
            {
                if (ores.TryGetValue(index, out var ore) && ore) Destroy(ore.sharedMesh);
                var filter = chunks[index];
                if (filter) Destroy(filter.sharedMesh);
            }
        }
    }
}
