using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Mountain
{
    // One decorative mesh per ore-bearing chunk. Only the rock surface participates in physics.
    internal sealed class OreCrystals
    {
        [System.Serializable]
        internal struct Outcrop
        {
            public Vector3 Point, Normal;
            public Vector3Int Sample;
            public Mineral Kind;
            public uint Rank;
        }

        // Many surface vertices can see the same deposit. Keep one stable anchor per
        // pocket and material in this chunk, including when a tunnel is restored.
        private readonly Dictionary<(Vector3Int, Mineral), Outcrop> anchors =
            new Dictionary<(Vector3Int, Mineral), Outcrop>();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<Vector2> facets = new List<Vector2>();
        private readonly List<int> indices = new List<int>();
        private readonly Vector3[] baseRing = new Vector3[6];
        private readonly Vector3[] shoulder = new Vector3[6];

        public void Clear()
        {
            anchors.Clear();
            vertices.Clear();
            indices.Clear();
            colors.Clear();
            facets.Clear();
        }

        public Outcrop[] Snapshot(Outcrop[] reuse = null)
        {
            if (anchors.Count == 0) return System.Array.Empty<Outcrop>();
            var result = reuse != null && reuse.Length == anchors.Count ? reuse : new Outcrop[anchors.Count];
            anchors.Values.CopyTo(result, 0);
            return result;
        }

        internal void PrepareFacets()
        {
            foreach (var anchor in anchors.Values) Grow(anchor);
        }

        public Mesh Finish(Mesh reuse)
        {
            if (anchors.Count == 0) return null;
            if (vertices.Count == 0) PrepareFacets();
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

        public void Consider(Vector3 point, Vector3 normal, Mineral kind, int x, int y, int z, int seed, bool exposed)
        {
            uint rank = RockField.OutcropRank(x,y,z,seed);
            // Show all shallow iron and gold. Limit the denser coal seams on cliffs.
            if (!exposed && kind == Mineral.Coal && (rank & 63) != 0) return;
            var key = (RockField.Pocket(x,y,z), kind);
            if (anchors.TryGetValue(key, out var current) && current.Rank <= rank) return;
            anchors[key] = new Outcrop { Point = point, Normal = normal, Sample = new Vector3Int(x,y,z), Kind = kind, Rank = rank };
        }

        // Rendering and picking share the two rings and tip. Each builder owns
        // its scratch buffers. Picking always uses the main-thread builder.
        private int Shape(Outcrop ore, ref uint state, out Vector3 tip)
        {
            var point = ore.Point;
            var normal = ore.Normal;
            var kind = ore.Kind;
            Vector3 tangent = Vector3.Cross(normal, Mathf.Abs(normal.y) > .9f ? Vector3.right : Vector3.up).normalized;
            Vector3 across = Vector3.Cross(normal, tangent);
            float rotation = Next(ref state) * (2*Mathf.PI);
            float scale = .87f + .27f*Next(ref state);
            bool diamond = kind == Mineral.Diamond;
            bool quartz = kind == Mineral.Crystal;
            int sides = diamond ? 5 : 6;
            Vector3 u = tangent*Mathf.Cos(rotation) + across*Mathf.Sin(rotation);
            Vector3 v = Vector3.Cross(normal,u);
            float radius = scale * (diamond ? .46f : quartz ? .33f : .39f);
            float height = scale * (quartz ? 1.18f : diamond ? .81f : .92f);
            if (quartz && RockField.IsGeode(ore.Sample.x,ore.Sample.y,ore.Sample.z))
            {
                radius *= 2.25f;
                height *= 3.4f;
            }
            Vector3 rise = (normal + u*(Next(ref state)*.32f-.16f)) * height;
            tip = point + rise;
            float bevel = diamond ? .39f : .65f;
            for (int k = 0; k < sides; k++)
            {
                float a = k*(2*Mathf.PI/sides);
                Vector3 rim = (u*Mathf.Cos(a) + v*Mathf.Sin(a)) * radius;
                baseRing[k] = point - normal*.28f + rim*(diamond ? .38f : .91f);
                shoulder[k] = point + rise*bevel + rim;
            }
            return sides;
        }

        private void Grow(Outcrop ore)
        {
            uint state = ore.Rank;
            int sides = Shape(ore, ref state, out var tip);
            var kind = ore.Kind;
            bool gem = kind == Mineral.Diamond || kind == Mineral.Crystal;
            var tint = kind switch
            {
                Mineral.Coal => new Color32(10,14,24,255),
                Mineral.Iron => new Color32(189,49,20,255),
                Mineral.Gold => new Color32(255,131,5,255),
                Mineral.Diamond => new Color32(21,189,255,255),
                _ => new Color32(151,38,255,255)
            };
            for (int k = 0; k < sides; k++)
            {
                int next = (k+1)%sides;
                float brightness = .56f + .43f*Next(ref state);
                Facet(baseRing[k],baseRing[next],shoulder[next],tint,brightness*.8f,gem,2);
                Facet(baseRing[k],shoulder[next],shoulder[k],tint,brightness,gem,1);
                Facet(shoulder[k],shoulder[next],tip,tint,.75f+.25f*Next(ref state),gem,0);
            }
        }

        internal const float MaxExtent = 5f;

        public bool Intersect(Outcrop ore, Vector3 origin, Vector3 direction, ref float nearest, out Vector3 normal)
        {
            normal = Vector3.zero;
            // Include the longest geode spires in the broad phase.
            var offset = ore.Point - origin;
            float along = Mathf.Clamp(Vector3.Dot(offset,direction),0,nearest);
            if ((offset-direction*along).sqrMagnitude > MaxExtent*MaxExtent) return false;

            uint state = ore.Rank;
            int sides = Shape(ore, ref state, out var tip);
            float limit = nearest;
            for (int k = 0; k < sides; k++)
            {
                int next = (k+1)%sides;
                TestFace(origin,direction,baseRing[k],baseRing[next],shoulder[next],ref nearest,ref normal);
                TestFace(origin,direction,baseRing[k],shoulder[next],shoulder[k],ref nearest,ref normal);
                TestFace(origin,direction,shoulder[k],shoulder[next],tip,ref nearest,ref normal);
            }
            return nearest < limit;
        }

        // Front-facing ray / triangle test. The limit starts at the first solid obstruction.
        private static void TestFace(Vector3 origin, Vector3 direction, Vector3 a, Vector3 b, Vector3 c,
            ref float nearest, ref Vector3 normal)
        {
            Vector3 ab = b-a, ac = c-a;
            Vector3 p = Vector3.Cross(direction,ac);
            float det = Vector3.Dot(ab,p);
            if (det <= 1e-7f) return;
            Vector3 delta = origin-a;
            float u = Vector3.Dot(delta,p);
            if (u < 0 || u > det) return;
            Vector3 q = Vector3.Cross(delta,ab);
            float v = Vector3.Dot(direction,q);
            if (v < 0 || u+v > det) return;
            float distance = Vector3.Dot(ac,q)/det;
            if (distance <= 0 || distance >= nearest) return;
            nearest = distance;
            normal = Vector3.Cross(ab,ac).normalized;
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
                // Alpha interpolates across the prism. The shared diagonal stays unlit.
                byte edge = k == 1 || (roots == 2 && k == 2) ? (byte)255 : (byte)0;
                colors.Add(new Color32(color.r,color.g,color.b,edge));
                // First vertices on side triangles are buried. Darken them where they meet the wall.
                float exposure = k < roots ? 0 : roots == 0 && k == 2 ? 1 : .72f;
                facets.Add(new Vector2(1 + exposure, gem ? 1 : 0));
            }
        }
    }
}
