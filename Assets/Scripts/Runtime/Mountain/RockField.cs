using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // Untouched samples come from the height map. Only modified pages need 3D storage.
    internal sealed class RockField
    {
        private const int N = CellsPerChunkAxis;
        private const int Width = Across * N;
        private const int Depth = Layers * N;
        private readonly float[] heights;
        internal float[] Heights => heights;
        private readonly sbyte[][] pages = new sbyte[Across * Layers * Across][];
        public int InitialSamples { get; }
        public int RemovedSamples { get; private set; }
        public int AllocatedPages { get; private set; }

        public RockField(int seed)
        {
            heights = new float[(Width + 1) * (Width + 1)];
            int total = 0;
            for (int z = 0; z <= Width; z++)
            for (int x = 0; x <= Width; x++)
            {
                float height = Height(x * Spacing - HalfWidth, z * Spacing - HalfWidth, seed) / Spacing;
                heights[z * (Width + 1) + x] = height;
                total += Mathf.Max(0, Mathf.CeilToInt(height));
            }
            InitialSamples = total;
        }

        internal RockField(float[] baseHeights, int initialSamples)
        {
            heights = baseHeights;
            InitialSamples = initialSamples;
        }

        internal System.Collections.Generic.IEnumerable<Vector3Int> SurfaceChunks()
        {
            for (int z = 0; z < Across; z++)
            for (int x = 0; x < Across; x++)
            {
                SurfaceRange(x, z, out int bottom, out int top);
                for (int y = bottom; y <= top; y++) yield return new Vector3Int(x,y,z);
            }
        }

        private void SurfaceRange(int cx, int cz, out int bottom, out int top)
        {
            float low = Depth, high = 0;
            for (int z = Mathf.Max(0, cz*N-1); z <= (cz+1)*N; z++)
            for (int x = Mathf.Max(0, cx*N-1); x <= (cx+1)*N; x++)
            {
                float h = heights[z * (Width + 1) + x];
                low = Mathf.Min(low, h);
                high = Mathf.Max(high, h);
            }
            bottom = Mathf.Max(0, Mathf.FloorToInt((low - 1) / N));
            top = Mathf.Min(Layers - 1, Mathf.CeilToInt(high / N) - 1);
        }

        private static int Page(int x, int y, int z) => (z/N * Layers + y/N) * Across + x/N;
        private static int Slot(int x, int y, int z) => (z%N * N + y%N) * N + x%N;

        // Zero in a page means untouched. A narrow signed band smooths steep faces.
        private int Original(int x, int y, int z)
        {
            float d = (heights[z * (Width + 1) + x] - y) * 54;
            return d > 0 ? Mathf.Clamp((int)d, 1, 127) : Mathf.Clamp((int)d, -127, -1);
        }

        public int Read(int x, int y, int z)
        {
            if ((uint)x >= Width || (uint)z >= Width || y >= Depth) return -127;
            if (y < 0) y = 0;
            var page = pages[Page(x,y,z)];
            if (page != null)
            {
                int value = page[Slot(x,y,z)];
                if (value != 0) return value;
            }
            return Original(x,y,z);
        }

        public bool IsCut(int x, int y, int z)
        {
            if (AllocatedPages == 0 || (uint)x >= Width || (uint)z >= Width || y >= Depth) return false;
            if (y < 0) y = 0;
            var page = pages[Page(x,y,z)];
            return page != null && page[Slot(x,y,z)] < 0 && heights[z * (Width + 1) + x] > y;
        }

        // Tilt the ore bands so nearby samples form continuous pockets.
        internal static Vector3Int Pocket(int x, int y, int z) => new Vector3Int(x/4, (y+x/3+z/5)/2, z/5);

        internal static uint OutcropRank(int x, int y, int z, int seed)
        {
            uint rank = unchecked((uint)(x*73856093 ^ y*19349663 ^ z*83492791 ^ seed));
            rank = unchecked((rank ^ (rank >> 16)) * 0x7feb352du);
            return rank ^ (rank >> 15);
        }

        // Overburden is measured against the original surface, even inside a tunnel.
        public Mineral MaterialAt(int x, int y, int z, int seed)
        {
            float depth = (heights[z * (Width + 1) + x] - y) * Spacing;
            if (depth < 1.8f)
            {
                // Sparse surface samples carry real loot, even before a tunnel is opened.
                uint rank = OutcropRank(x,y,z,seed);
                if ((rank & 511) != 0) return Mineral.Soil;
                return (rank & 3584) == 0 ? Mineral.Gold : Mineral.Iron;
            }
            var pocket = Pocket(x,y,z);
            uint h = unchecked((uint)(pocket.x*73856093 ^ pocket.y*19349663 ^ pocket.z*83492791 ^ seed));
            h = unchecked((h ^ (h >> 16)) * 0x7feb352du);
            h = unchecked((h ^ (h >> 15)) * 0x846ca68bu);
            uint roll = (h ^ (h >> 16)) % 1000;
            if (depth >= 110 && roll < 9) return Mineral.Crystal;
            if (depth >= 65 && roll < 26) return Mineral.Diamond;
            if (depth >= 32 && roll < 65) return Mineral.Gold;
            if (depth >= 10 && roll < 154) return Mineral.Iron;
            return roll < 305 ? Mineral.Coal : Mineral.Stone;
        }

        public bool WouldBreak(int x, int y, int z, float amount)
        {
            int current = Read(x,y,z);
            return current > 0 && current <= Mathf.RoundToInt(127 * amount / Spacing);
        }

        public bool Remove(int x, int y, int z, float amount)
        {
            if ((uint)x >= Width || (uint)y >= Depth || (uint)z >= Width) return false;
            int current = Read(x,y,z);
            int next = Mathf.Max(-127, current - Mathf.RoundToInt(127 * amount / Spacing));
            if (next >= current) return false;
            if (next == 0) next = -1;
            int index = Page(x,y,z);
            if (pages[index] == null)
            {
                pages[index] = new sbyte[N*N*N];
                AllocatedPages++;
            }
            pages[index][Slot(x,y,z)] = (sbyte)next;
            if (current > 0 && next < 0) RemovedSamples++;
            return true;
        }
    }
}
