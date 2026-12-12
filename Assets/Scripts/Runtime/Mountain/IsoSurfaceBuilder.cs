using System.Collections.Generic;
using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    /// <summary>Surface extraction using a six-tetrahedra cube decomposition.</summary>
    internal static class IsoSurfaceBuilder
    {
        private static readonly int[,] CubeCorners =
        {
            {0,0,0}, {1,0,0}, {1,1,0}, {0,1,0},
            {0,0,1}, {1,0,1}, {1,1,1}, {0,1,1}
        };
        private static readonly int[,] Tetrahedra =
        {
            {0,5,1,6}, {0,1,2,6}, {0,2,3,6},
            {0,3,7,6}, {0,7,4,6}, {0,4,5,6}
        };

        public static Mesh Build(Vector3Int offset, int resolution, float spacing, float[,,] field)
        {
            var vertices = new List<Vector3>(resolution * resolution * 12);
            var triangles = new List<int>(resolution * resolution * 18);
            Vector3[] points = new Vector3[8];
            float[] values = new float[8];
            int[] inside = new int[4], outside = new int[4];
            int ox = offset.x + 1, oy = offset.y + 1, oz = offset.z + 1;
            for (int z = 0; z < resolution; z++)
            for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int solid = 0;
                for (int c = 0; c < 8; c++)
                {
                    int px = x + CubeCorners[c,0], py = y + CubeCorners[c,1], pz = z + CubeCorners[c,2];
                    values[c] = field[ox + px, oy + py, oz + pz];
                    if (values[c] > 0) solid++;
                }
                if (solid == 0 || solid == 8) continue;
                for (int c = 0; c < 8; c++)
                    points[c] = new Vector3(x + CubeCorners[c,0], y + CubeCorners[c,1],
                        z + CubeCorners[c,2]) * spacing;
                for (int t = 0; t < 6; t++)
                    PolygonizeTetra(points, values, t, inside, outside, vertices, triangles);
            }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            // Orient each tetrahedron at extraction time; use continuous grid gradients for shading.
            var normals = new List<Vector3>(vertices.Count);
            foreach (Vector3 v in vertices)
            {
                Vector3 p = v / spacing;
                int x = Mathf.Clamp(Mathf.FloorToInt(p.x), 0, resolution - 1);
                int y = Mathf.Clamp(Mathf.FloorToInt(p.y), 0, resolution - 1);
                int z = Mathf.Clamp(Mathf.FloorToInt(p.z), 0, resolution - 1);
                Vector3 g = Vector3.zero;
                for (int c = 0; c < 8; c++)
                {
                    int a = x + CubeCorners[c,0], b = y + CubeCorners[c,1], d = z + CubeCorners[c,2];
                    float w = (1 - Mathf.Abs(p.x - a)) * (1 - Mathf.Abs(p.y - b)) * (1 - Mathf.Abs(p.z - d));
                    if (w <= 0) continue;
                    a += ox;
                    b += oy;
                    d += oz;
                    g += new Vector3(field[a+1,b,d] - field[a-1,b,d],
                        field[a,b+1,d] - field[a,b-1,d], field[a,b,d+1] - field[a,b,d-1]) * w;
                }
                normals.Add(g.sqrMagnitude > 1e-10f ? -g.normalized : Vector3.up);
            }
            mesh.SetNormals(normals);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Cross(Vector3 a, float av, Vector3 b, float bv)
        {
            float delta = av - bv;
            float t = Mathf.Abs(delta) < 0.000001f ? .5f : Mathf.Clamp01(av / delta);
            return Vector3.Lerp(a, b, t);
        }

        private static void PolygonizeTetra(Vector3[] points, float[] values,
            int t, int[] inside, int[] outside, List<Vector3> vertices, List<int> triangles)
        {
            int ni = 0, no = 0;
            for (int i = 0; i < 4; i++)
            {
                int id = Tetrahedra[t, i];
                if (values[id] > 0f) inside[ni++] = id; else outside[no++] = id;
            }
            if (ni == 0 || ni == 4) return;
            Vector3 solid = Vector3.zero, empty = Vector3.zero;
            for (int i = 0; i < ni; i++) solid += points[inside[i]];
            for (int i = 0; i < no; i++) empty += points[outside[i]];
            Vector3 outward = empty / no - solid / ni;

            if (ni == 1 || ni == 3)
            {
                bool flip = ni == 3;
                int core = flip ? outside[0] : inside[0];
                int[] others = flip ? inside : outside;
                Vector3 v0 = Cross(points[core], values[core], points[others[0]], values[others[0]]);
                Vector3 v1 = Cross(points[core], values[core], points[others[1]], values[others[1]]);
                Vector3 v2 = Cross(points[core], values[core], points[others[2]], values[others[2]]);
                AddTriangle(v0, v1, v2, outward, vertices, triangles);
            }
            else
            {
                Vector3 a0 = Cross(points[inside[0]], values[inside[0]], points[outside[0]], values[outside[0]]);
                Vector3 a1 = Cross(points[inside[0]], values[inside[0]], points[outside[1]], values[outside[1]]);
                Vector3 b0 = Cross(points[inside[1]], values[inside[1]], points[outside[0]], values[outside[0]]);
                Vector3 b1 = Cross(points[inside[1]], values[inside[1]], points[outside[1]], values[outside[1]]);
                AddTriangle(a0, a1, b0, outward, vertices, triangles);
                AddTriangle(a1, b1, b0, outward, vertices, triangles);
            }
        }

        private static void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 outward,
            List<Vector3> vertices, List<int> triangles)
        {
            Vector3 cross = Vector3.Cross(b - a, c - a);
            if (cross.sqrMagnitude < 1e-12f) return;
            if (Vector3.Dot(cross, outward) < 0f) { Vector3 temp = b; b = c; c = temp; }
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
    }
}
