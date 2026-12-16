using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // Untouched samples come from the height map. Only caves and edits need 3D storage.
    internal sealed partial class RockField
    {
        private const int N = CellsPerChunkAxis;
        private const int Width = Across * N;
        private const int Depth = Layers * N;
        private readonly float[] heights;
        internal float[] Heights => heights;
        private readonly sbyte[][] pages = new sbyte[Across * Layers * Across][];
        // Heights never change. Share existing page storage with the single reader
        // and detach only pages hit again before the reader finishes.
        private RockField reader;
        // A bit marks a horizontal level containing at least one excavated sample.
        // Removal is monotone, so bits never need clearing within a world.
        private readonly int[] openings=new int[Across*Layers*Across];

        // Heights are immutable. Cache the lowest sample in each column of
        // chunks, including the halo. Each worker owns a separate cache.
        private readonly int[] solidUntil=new int[Across*Across];

        // Deep in solid rock only cells touching air can generate triangles.
        // Include the one-sample halo, the bottom clamp and neighbouring pages.
        internal int ActiveLayers(Vector3Int chunk)
        {
            const int all=(1<<(N+1))-1;
            int x=chunk.x*N, y=chunk.y*N, z=chunk.z*N;
            if (x==0 || z==0 || x+N>=Width || z+N>=Width || y+N>=Depth) return all;
            int column=chunk.z*Across+chunk.x;
            if (solidUntil[column]==0)
            {
                float lowest=Depth;
                for (int k=z-1;k<=z+N;k++)
                {
                    int row=k*(Width+1)+x;
                    for (int i=-1;i<=N;i++) lowest=Mathf.Min(lowest,heights[row+i]);
                }
                solidUntil[column]=1+Mathf.Max(0,Mathf.CeilToInt(lowest));
            }
            if (y+N>=solidUntil[column]-1) return all;

            int air=0;
            for(int k=chunk.z-1;k<=chunk.z+1;k++)
            for(int i=chunk.x-1;i<=chunk.x+1;i++)
            {
                int page=(k*Layers+chunk.y)*Across+i;
                int below=y==0 ? openings[page]&1 : (openings[page-Across]>>(N-1))&1;
                air|=below | (openings[page]<<1) | ((openings[page+Across]&1)<<(N+1));
            }
            return (air | (air>>1)) & all;
        }

        internal void SharePages(RockField snapshot)
        {
            System.Array.Copy(pages,snapshot.pages,pages.Length);
            System.Array.Copy(openings,snapshot.openings,openings.Length);
            reader = snapshot;
        }

        internal void ReleasePages()
        {
            System.Array.Clear(reader.pages,0,pages.Length);
            reader = null;
        }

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
            InitialSamples = total - FormCaves();
        }

        internal RockField(float[] baseHeights, int initialSamples, bool snapshot = false)
        {
            heights = baseHeights;
            InitialSamples = initialSamples;
            if (!snapshot) FormCaves();
        }

        internal System.Collections.Generic.IEnumerable<Vector3Int> SurfaceChunks()
        {
            for (int z = 0; z < Across; z++)
            for (int x = 0; x < Across; x++)
            {
                SurfaceRange(x, z, out int bottom, out int top);
                for (int y = 0; y < Layers; y++)
                    if ((y >= bottom && y <= top) || caveChunks[(z*Layers+y)*Across+x])
                        yield return new Vector3Int(x,y,z);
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
        private int Original(int x, int y, int z) => Density(heights[z * (Width + 1) + x],y);

        private static int Density(float height, int y)
        {
            float d = (height - y) * 54;
            return d > 0 ? Mathf.Clamp((int)d, 1, 127) : Mathf.Clamp((int)d, -127, -1);
        }

        public int Read(int x, int y, int z) => Read(x,y,z,out _);

        private int Read(int x, int y, int z, out bool cut)
        {
            cut = false;
            if ((uint)x >= Width || (uint)z >= Width || y >= Depth) return -127;
            if (y < 0) y = 0;
            var page = pages[Page(x,y,z)];
            int value = page == null ? 0 : page[Slot(x,y,z)];
            if (value == 0) return Original(x,y,z);
            cut = value < 0 && heights[z * (Width + 1) + x] > y;
            return value;
        }

        // Copy a contiguous page row and its two neighbour samples. Bit 0 marks
        // air, bit 1 rock. Four uniform rows can skip a whole strip of cells.
        internal int CopyRow(int x, int y, int z, int[] samples, bool[] cuts, int start)
        {
            if ((uint)z >= Width || y >= Depth)
            {
                System.Array.Clear(cuts,start,N+2);
                for (int i=0;i<N+2;i++) samples[start+i]=-127;
                return 1;
            }
            if (y < 0) y=0;
            int end=start+N+1;
            int left=samples[start]=Read(x-1,y,z,out cuts[start]);
            int right=samples[end]=Read(x+N,y,z,out cuts[end]);
            int signs=(left<0 ? 1 : 2) | (right<0 ? 1 : 2);
            var page=pages[Page(x,y,z)];
            int offset=Slot(x,y,z);
            int column=z*(Width+1)+x;
            for (int i=0;i<N;i++)
            {
                int value=page==null ? 0 : page[offset+i];
                float height=heights[column+i];
                cuts[start+1+i]=value<0 && height>y;
                if (value==0) value=Density(height,y);
                samples[start+1+i]=value;
                signs |= value<0 ? 1 : 2;
            }
            return signs;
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
            if (depth > 20 && IsGeode(x,y,z))
            {
                if (roll < 190) return Mineral.Crystal;
                if (roll < 300) return Mineral.Diamond;
            }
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

        public bool Remove(int x, int y, int z, float amount, out bool broken)
        {
            broken = false;
            if ((uint)x >= Width || (uint)y >= Depth || (uint)z >= Width) return false;
            int current = Read(x,y,z);
            int next = Mathf.Max(-127, current - Mathf.RoundToInt(127 * amount / Spacing));
            if (next >= current) return false;
            if (next == 0) next = -1;
            int index = Page(x,y,z);
            if (natural[index] != null && pages[index] == natural[index])
            {
                pages[index] = (sbyte[])natural[index].Clone();
                AllocatedPages++;
            }
            else if (pages[index] == null)
            {
                pages[index] = new sbyte[N*N*N];
                AllocatedPages++;
            }
            else if (reader != null && reader.pages[index] == pages[index])
                pages[index] = (sbyte[])pages[index].Clone();
            pages[index][Slot(x,y,z)] = (sbyte)next;
            broken = current > 0 && next < 0;
            if (broken)
            {
                openings[index]|=1<<(y%N);
                RemovedSamples++;
            }
            return true;
        }
    }
}
