using System.Collections.Generic;
using UnityEngine;
using static DestroyTheMountain.Mountain.MountainDensity;

namespace DestroyTheMountain.Mountain
{
    // Surface nets. A chunk owns lattice edges starting inside it. The negative
    // halo supplies the shared vertices for faces crossing a chunk boundary.
    internal sealed class IsoSurfaceBuilder
    {
        internal readonly OreCrystals Ore = new OreCrystals();
        private const int N = CellsPerChunkAxis;
        private const int Row = N + 2;
        private const int Slice = Row * Row;
        private readonly int[] signs = new int[Slice];
        private readonly int[] samples = new int[Row * Slice];
        private readonly bool[] cuts = new bool[Row * Slice];
        private readonly List<Color32> colors = new List<Color32>();
        private readonly int[] ids = new int[Row * Slice];
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<int> indices = new List<int>();

        public Mesh Build(Vector3Int chunk, RockField field, Mesh reuse, int seed)
        {
            Prepare(chunk,field,seed);
            return Upload(reuse);
        }

        // CPU buffers belong to this builder. Keep the field stable while preparing
        // a chunk, and upload it on the Unity thread before reusing the buffers.
        internal void Prepare(Vector3Int chunk, RockField field, int seed)
        {
            Ore.Clear();
            vertices.Clear();
            indices.Clear();
            normals.Clear();
            colors.Clear();
            int layers=field.ActiveLayers(chunk);
            if (layers==0) return;
            int needed=layers|(layers<<1);
            for (int z=0;z<Row;z++)
            for (int y=0;y<Row;y++)
            {
                if ((needed & (1<<y))==0) continue;
                int row=z*Row+y;
                signs[row]=field.CopyRow(chunk.x*N,chunk.y*N+y-1,chunk.z*N+z-1,samples,cuts,row*Row);
            }

            for (int z = 0; z <= N; z++)
            for (int y = 0; y <= N; y++)
            {
                if ((layers & (1<<y))==0) continue;
                int row=z*Row+y;
                if ((signs[row]|signs[row+1]|signs[row+Row]|signs[row+Row+1])!=3) continue;
                BuildStrip(chunk,field,seed,y,z);
            }
        }

        internal Mesh Upload(Mesh reuse)
        {
            if (indices.Count == 0) return null;
            var mesh = reuse != null ? reuse : new Mesh();
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            return mesh;
        }

        private void BuildStrip(Vector3Int chunk, RockField field, int seed, int y, int z)
        {
            for (int x = 0; x <= N; x++)
            {
                int i = z * Slice + y * Row + x;
                int a = samples[i], b = samples[i+1], c = samples[i+Row], d = samples[i+Row+1];
                int e = samples[i+Slice], f = samples[i+Slice+1], g = samples[i+Slice+Row], h = samples[i+Slice+Row+1];
                if ((a|b|c|d|e|f|g|h) >= 0 || (a&b&c&d&e&f&g&h) < 0) continue;

                var p = Vector3.zero;
                int count = 0;
                Cross(ref p, ref count, a,b, 0,0,0, 0);
                Cross(ref p, ref count, c,d, 0,1,0, 0);
                Cross(ref p, ref count, e,f, 0,0,1, 0);
                Cross(ref p, ref count, g,h, 0,1,1, 0);
                Cross(ref p, ref count, a,c, 0,0,0, 1);
                Cross(ref p, ref count, b,d, 1,0,0, 1);
                Cross(ref p, ref count, e,g, 0,0,1, 1);
                Cross(ref p, ref count, f,h, 1,0,1, 1);
                Cross(ref p, ref count, a,e, 0,0,0, 2);
                Cross(ref p, ref count, b,f, 1,0,0, 2);
                Cross(ref p, ref count, c,g, 0,1,0, 2);
                Cross(ref p, ref count, d,h, 1,1,0, 2);
                ids[i] = vertices.Count;
                bool exposed = cuts[i] || cuts[i+1] || cuts[i+Row] || cuts[i+Row+1] ||
                    cuts[i+Slice] || cuts[i+Slice+1] || cuts[i+Slice+Row] || cuts[i+Slice+Row+1];
                // Alpha alone marks cuts. Ore never tints the underlying terrain.
                colors.Add(new Color32(255,255,255,exposed ? (byte)255 : (byte)0));
                // Round the cell-relative offset before adding the integer lattice
                // position. Neighbours then agree bit-for-bit even 500 m from zero.
                p *= Spacing * 1024 / count;
                var fraction = new Vector3(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z)) / 1024;
                vertices.Add(new Vector3(x-1,y-1,z-1) * Spacing + fraction);
                var normal = new Vector3(a+c+e+g-b-d-f-h, a+b+e+f-c-d-g-h, a+b+c+d-e-f-g-h);
                normals.Add(normal.sqrMagnitude > 0 ? normal.normalized : Vector3.up);

                if (x == 0 || y == 0 || z == 0) continue;
                // Ignore halo copies. Use the same solid sample for the marker and mining reward.
                if (chunk.y > 0 || vertices[ids[i]].y > .35f)
                {
                    int corner = a>0 ? 0 : b>0 ? 1 : c>0 ? 2 : d>0 ? 3 : e>0 ? 4 : f>0 ? 5 : g>0 ? 6 : 7;
                    int sx = chunk.x*N + x-1 + (corner & 1);
                    int sy = chunk.y*N + y-1 + ((corner >> 1) & 1);
                    int sz = chunk.z*N + z-1 + (corner >> 2);
                    var mineral = field.MaterialAt(sx,sy,sz,seed);
                    if (mineral != Mineral.Stone && mineral != Mineral.Soil)
                        Ore.Consider(vertices[ids[i]], normals[ids[i]], mineral, sx,sy,sz, seed, exposed);
                }
                if ((a^b) < 0) Face(i, Row, Slice, a > 0);
                if ((a^c) < 0) Face(i, Slice, 1, a > 0);
                if ((a^e) < 0) Face(i, 1, Row, a > 0);
            }
        }

        private static void Cross(ref Vector3 sum, ref int count, int a, int b, int x, int y, int z, int axis)
        {
            if ((a^b) >= 0) return;
            float t = (float)a / (a-b);
            sum.x += axis == 0 ? t : x;
            sum.y += axis == 1 ? t : y;
            sum.z += axis == 2 ? t : z;
            count++;
        }

        private void Face(int i, int u, int v, bool outward)
        {
            if (!outward) (u, v) = (v, u);
            int a = ids[i], b = ids[i-u], c = ids[i-u-v], d = ids[i-v];
            int axis = 1 + Row + Slice - u - v;
            bool ab = Saddle(i, axis, v);
            bool bc = Saddle(i, axis, -u);
            bool cd = Saddle(i, axis, -v);
            bool da = Saddle(i, axis, u);
            if (!ab && !bc && !cd && !da)
            {
                Triangle(a,b,c);
                Triangle(a,c,d);
                return;
            }

            // Four quads would share a single edge at a checkerboard of signs.
            // Route the two sheets around their respective solid corners instead.
            Vector3 start = new Vector3(i%Row-1, i/Row%Row-1, i/Slice-1) * Spacing;
            Vector3 step = Direction(axis) * Spacing;
            int center = vertices.Count;
            vertices.Add(start + step * ((float)samples[i] / (samples[i] - samples[i+axis])));
            colors.Add(Color32.Lerp(Color32.Lerp(colors[a],colors[c],.5f),Color32.Lerp(colors[b],colors[d],.5f),.5f));
            normals.Add(outward ? step.normalized : -step.normalized);
            Vector3 anchor = start + step * (outward ? .25f : .75f);
            Fan(center,a,b,ab,anchor,v);
            Fan(center,b,c,bc,anchor,-u);
            Fan(center,c,d,cd,anchor,-v);
            Fan(center,d,a,da,anchor,u);
        }

        private bool Saddle(int i, int axis, int side) =>
            (samples[i] ^ samples[i+side]) < 0 && (samples[i] ^ samples[i+side+axis]) >= 0;

        private static Vector3 Direction(int stride)
        {
            int n = Mathf.Abs(stride);
            var axis = n == 1 ? Vector3.right : n == Row ? Vector3.up : Vector3.forward;
            return stride > 0 ? axis : -axis;
        }

        private void Fan(int center, int a, int b, bool split, Vector3 anchor, int side)
        {
            if (!split)
            {
                Triangle(center,a,b);
                return;
            }
            int mid = vertices.Count;
            vertices.Add(anchor + Direction(side) * (.25f * Spacing));
            colors.Add(Color32.Lerp(colors[a],colors[b],.5f));
            var average = normals[a] + normals[b];
            normals.Add(average.sqrMagnitude > 0 ? average.normalized : normals[center]);
            Triangle(center,a,mid);
            Triangle(center,mid,b);
        }

        private void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }
    }
}
