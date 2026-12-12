using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // Untouched samples come from the height map. Only modified pages need 3D storage.
    internal sealed class RockField
    {
        private const int N = Resolution;
        private const int Width = Across * N;
        private const int Depth = Layers * N;
        private readonly float[,] heights = new float[Width + 1, Width + 1];
        private readonly sbyte[][] pages = new sbyte[Across * Layers * Across][];
        public int InitialSamples { get; }
        public int RemovedSamples { get; private set; }
        public int AllocatedPages { get; private set; }

        public RockField(int seed)
        {
            int total = 0;
            for (int z = 0; z <= Width; z++)
            for (int x = 0; x <= Width; x++)
            {
                float height = Height(x * Spacing - HalfWidth, z * Spacing - HalfWidth, seed) / Spacing;
                heights[x,z] = height;
                total += Mathf.Max(0, Mathf.CeilToInt(height));
            }
            InitialSamples = total;
        }

        public void SurfaceRange(int cx, int cz, out int bottom, out int top)
        {
            float low = Depth, high = 0;
            for (int z = Mathf.Max(0, cz*N-1); z <= (cz+1)*N; z++)
            for (int x = Mathf.Max(0, cx*N-1); x <= (cx+1)*N; x++)
            {
                float h = heights[x,z];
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
            float d = (heights[x,z] - y) * 54;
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
