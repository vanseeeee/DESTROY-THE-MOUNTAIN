using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // One writer (game thread) and one bounded CPU job per mountain. The worker
    // never sees a component, collider or Unity mesh. Reuse buffers across cuts.
    internal sealed class ChunkBatch
    {
        internal const int Limit = 32;
        private readonly IsoSurfaceBuilder[] buffers = new IsoSurfaceBuilder[Limit];
        private readonly Vector3Int[] indices = new Vector3Int[Limit];
        private readonly RockField snapshot;
        private readonly int seed;
        private Task task;
        private int count;
        private volatile bool abandoned;

        internal void Abandon() => abandoned = true;

        internal ChunkBatch(RockField source, int worldSeed)
        {
            snapshot = new RockField(source.Heights, source.InitialSamples, snapshot:true);
            seed = worldSeed;
        }

        internal bool Running => task != null;
        internal bool Ready => task != null && task.IsCompleted;
        internal int Count => count;
        internal Vector3Int Index(int i) => indices[i];
        internal IsoSurfaceBuilder Prepared(int i) => buffers[i];

        internal void Start(RockField source, List<Vector3Int> dirty)
        {
            count = dirty.Count;
            dirty.CopyTo(indices);
            source.SharePages(snapshot);
            task = Task.Run(Prepare);
        }

        private void Prepare()
        {
            for (int i=0; i<count && !abandoned; i++)
            {
                var buffer = buffers[i] ??= new IsoSurfaceBuilder();
                buffer.Prepare(indices[i], snapshot, seed);
                buffer.Ore.PrepareFacets();
            }
        }

        internal void Join(RockField source)
        {
            try { task.GetAwaiter().GetResult(); }
            finally
            {
                source.ReleasePages();
                task = null;
            }
        }
    }
}
