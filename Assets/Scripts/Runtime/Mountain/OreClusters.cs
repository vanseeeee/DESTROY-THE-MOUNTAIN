using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Mountain
{
    // One decorative mesh per ore-bearing chunk. Only the rock surface participates in physics.
    internal sealed class OreClusters
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<Vector2> facets = new List<Vector2>();
        private readonly List<int> indices = new List<int>();
        private readonly Vector3[] baseRing = new Vector3[6];
        private readonly Vector3[] shoulder = new Vector3[6];

        public void Clear()
        {
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            facets.Clear();
        }

        public Mesh Finish(Mesh reuse)
        {
            if (vertices.Count == 0) return null;
            var mesh = reuse ? reuse : new Mesh { name = "Ore facets" };
            mesh.Clear();
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, facets);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        // Stable cell-local variation, independent of mining order and Unity's global RNG.
        private static float Next(ref uint state)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (state >> 8) * (1f / 16777216);
        }

        public void Add(Vector3 point, Vector3 normal, Mineral kind, int x, int y, int z, int seed)
        {
            uint state = unchecked((uint)(x*73856093 ^ y*19349663 ^ z*83492791 ^ seed));
            Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.up).normalized;
            Vector3 across = Vector3.Cross(normal, tangent);
            float rotation = Next(ref state) * (2*Mathf.PI);
            float scale = .48f + .73f * Next(ref state);
            point += tangent * (.35f * (Next(ref state)-.5f)) + across * (.35f * (Next(ref state)-.5f));
            bool gem = kind == Mineral.Diamond || kind == Mineral.Crystal;
            bool quartz = kind == Mineral.Crystal;
            bool plate = kind == Mineral.Iron;
            int sides = quartz || kind == Mineral.Gold ? 6 : plate || gem ? 4 : 5;
            int count = 3 + (int)(Next(ref state)*3);
            var tint = kind switch
            {
                Mineral.Coal => new Color32(10,14,24,255),
                Mineral.Iron => new Color32(189,49,20,255),
                Mineral.Gold => new Color32(255,131,5,255),
                Mineral.Diamond => new Color32(21,189,255,255),
                _ => new Color32(151,38,255,255)
            };
            for (int j = 0; j < count; j++)
            {
                float angle = rotation + j*2.4f;
                Vector3 u = tangent*Mathf.Cos(angle) + across*Mathf.Sin(angle);
                Vector3 v = Vector3.Cross(normal,u);
                float size = scale * (j == 0 ? 1 : .35f + .42f*Next(ref state));
                float radius = size * (quartz ? .14f : plate ? .32f : .23f);
                float height = size * (quartz ? .46f : gem ? .31f : plate ? .135f : .21f);
                float width = plate ? .48f : gem ? 1 : .65f + .32f*Next(ref state);
                Vector3 center = point + u * (j == 0 ? 0 : scale*(.11f+.16f*Next(ref state)));
                Vector3 rise = (normal + u*(j == 0 ? .12f : .45f)) * height;
                Vector3 tip = center + rise;
                float bevel = quartz ? .7f : gem ? .36f : .62f;
                for (int k = 0; k < sides; k++)
                {
                    float a = k*(2*Mathf.PI/sides);
                    Vector3 rim = (u*Mathf.Cos(a) + v*(Mathf.Sin(a)*width)) * radius;
                    float rough = gem ? 1 : .76f+.43f*Next(ref state);
                    baseRing[k] = center - normal*.18f + rim*(gem && !quartz ? .4f : 1);
                    shoulder[k] = center + rise*bevel + rim*rough;
                }
                for (int k = 0; k < sides; k++)
                {
                    int next = (k+1)%sides;
                    float brightness = .56f + .43f*Next(ref state);
                    Facet(baseRing[k],baseRing[next],shoulder[next],tint,brightness*.68f,gem,2);
                    Facet(baseRing[k],shoulder[next],shoulder[k],tint,brightness,gem,1);
                    Facet(shoulder[k],shoulder[next],tip,tint,.75f+.25f*Next(ref state),gem,0);
                }
            }
        }

        private void Facet(Vector3 a, Vector3 b, Vector3 c, Color32 tint, float value, bool gem, int roots)
        {
            // Split vertices at every hard edge. UV0 distinguishes facets from plain terrain.
            var color = new Color32((byte)(tint.r*value),(byte)(tint.g*value),(byte)(tint.b*value),255);

            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            for (int k = 0; k < 3; k++)
            {
                indices.Add(indices.Count);
                colors.Add(color);
                // First vertices on side triangles are buried. Darken them where they meet the wall.
                float exposure = k < roots ? 0 : roots == 0 && k == 2 ? 1 : .72f;
                facets.Add(new Vector2(1 + exposure, gem ? 1 : 0));
            }
        }
    }
}
