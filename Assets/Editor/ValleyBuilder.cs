using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DestroyTheMountain.Editor
{
    // Baked by the scene tool. Keep all roots beyond the editable field's footprint.
    internal static class ValleyBuilder
    {
        private const int Edge = 200;
        private const int Step = 3;
        private const int Width = Edge * 2 + 1;
        private const int Tile = 40;
        private static readonly Color Moss = new Color(.13f, .29f, .065f);
        private static readonly Color Hay = new Color(.34f, .46f, .092f);

        internal sealed class Batch
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            public readonly List<int> Indices = new List<int>();

            public int Vertex(Vector3 p, Color tint)
            {
                Points.Add(p);
                Colors.Add(tint);
                return Points.Count - 1;
            }

            public void Triangle(int a, int b, int c)
            {
                Indices.Add(a);
                Indices.Add(b);
                Indices.Add(c);
            }

            public Mesh Finish(string name, bool grass = false)
            {
                var mesh = new Mesh { name = name };
                if (Points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(Points);
                mesh.SetColors(Colors);
                mesh.SetTriangles(Indices, 0);
                if (grass)
                {
                    var normals = new List<Vector3>(Points.Count);
                    for (int i = 0; i < Points.Count; i++) normals.Add(Vector3.up);
                    mesh.SetNormals(normals);
                    var bounds = mesh.bounds;
                    bounds.Expand(.4f);
                    mesh.bounds = bounds;
                }
                else mesh.RecalculateNormals();
                return mesh;
            }
        }

        private static float PathDistance(float x, float z) =>
            Mathf.Abs(x - 1.8f * Mathf.Sin((z + 471) * .115f)) + Mathf.Max(0, Mathf.Max(z + 425, -z - 508));

        private static float Patch(float x, float z) => Mathf.PerlinNoise(13 + x * .13f, 20 + z * .13f);

        public static Mesh Ground()
        {
            var land = new Batch();
            for (int z = -Edge*Step; z <= Edge*Step; z += Step)
            for (int x = -Edge*Step; x <= Edge*Step; x += Step)
            {
                float radius = Mathf.Sqrt(x * x + z * z);
                float noise = Mathf.PerlinNoise(9 + x * .012f, 17 + z * .012f);
                float patch = Patch(x, z);
                float rise = Mathf.SmoothStep(0, 1, (radius - 451) / 54);
                float rim = Mathf.SmoothStep(0, 1, (radius - 530) / 67);
                float y = rise * (.35f + noise * 5 + patch) + rim * (38 + 46 * noise + 6 * patch);
                float path = Mathf.SmoothStep(0, 1, PathDistance(x, z) - 1.8f + patch * .65f);
                y *= Mathf.Lerp(.12f, 1, Mathf.SmoothStep(0, 1, PathDistance(x, z) / 9));
                Color meadow = Color.Lerp(Moss, Hay, patch);
                Color color = Color.Lerp(new Color(.48f, .32f, .15f), meadow, path);
                // Excavation exposes the valley floor. Leave bare gravel within the footprint.
                Color gravel = Color.Lerp(new Color(.145f, .103f, .09f), new Color(.31f, .23f, .17f), patch);
                float edge = Mathf.SmoothStep(0, 1, (radius + 2 * patch - 429) / 17);
                color = Color.Lerp(gravel, color, edge);
                color = Color.Lerp(color, new Color(.09f, .18f, .17f), rim);
                int i = land.Vertex(new Vector3(x, y, z), color);
                if (x == -Edge*Step || z == -Edge*Step) continue;
                land.Triangle(i - Width - 1, i - 1, i - Width);
                land.Triangle(i, i - Width, i - 1);
            }
            return land.Finish("Valley");
        }

        // Match the exact diagonal and barycentric heights of the collision mesh.
        private static float Height(Vector3[] ground, float x, float z)
        {
            x /= Step;
            z /= Step;
            int u = Mathf.FloorToInt(x), v = Mathf.FloorToInt(z);
            int i = (v + Edge) * Width + u + Edge;
            float a = x - u, b = z - v;
            float right = ground[i + 1].y, far = ground[i + Width].y;
            if (a + b <= 1) return ground[i].y * (1 - a - b) + right * a + far * b;
            return ground[i + Width + 1].y * (a + b - 1) + right * (1 - b) + far * (1 - a);
        }

        public static IEnumerable<Mesh> Vegetation(Mesh ground)
        {
            var rng = new System.Random(481);
            Vector3[] grid = ground.vertices;
            var roots = new List<Vector3>();
            var entrance = new Batch();
            Fir(entrance, new Vector3(-9, Height(grid, -9, -462), -462), 6.8f, .29f);
            Fir(entrance, new Vector3(-11, Height(grid, -11, -460), -460), 4.4f, .99f);
            Fir(entrance, new Vector3(12, Height(grid, 12, -460), -460), 8.1f, .51f);
            yield return entrance.Finish("Firs_trail");
            for (int z = -Edge*Step; z < Edge*Step; z += Tile)
            for (int x = -Edge*Step; x < Edge*Step; x += Tile)
            {
                float distance = Mathf.Sqrt((x + 20)*(x + 20) + (z + 20)*(z + 20));
                if (distance < 420 || distance > 570) continue;
                bool trail = x >= -40 && x < 40 && z >= -520 && z < -440;
                roots.Clear();
                var grass = new Batch();
                var forest = new Batch();
                for (int i = 0; i < (trail ? 3500 : 55); i++)
                {
                    float u = x + (float)rng.NextDouble() * Tile;
                    float v = z + (float)rng.NextDouble() * Tile;
                    float r = Mathf.Sqrt(u * u + v * v);
                    if (r < 448 || r > 535 || PathDistance(u, v) < 1.3f) continue;
                    float patch = Patch(u, v);
                    var p = new Vector3(u, Height(grid, u, v), v);
                    if (r > 458 && PathDistance(u, v) > 8 && rng.NextDouble() < (trail ? .006 : .35) * patch * patch * 4)
                    {
                        bool crowded = false;
                        foreach (var root in roots)
                            if (Vector3.Distance(root, p) < 4.2f) { crowded = true; break; }
                        if (crowded) continue;
                        roots.Add(p);
                        float size = 5f + (float)rng.NextDouble() * 9f;
                        Fir(forest, p, size, (float)rng.NextDouble());
                    }
                    else if (trail && r < 499 && rng.NextDouble() < patch + .16f)
                        Tuft(grass, p, patch, (float)rng.NextDouble());
                }
                if (forest.Points.Count > 0) yield return forest.Finish($"Firs_{x}_{z}");
                if (grass.Points.Count > 0) yield return grass.Finish($"Grass_{x}_{z}", true);
            }
        }

        private static void Tuft(Batch batch, Vector3 p, float patch, float variation)
        {
            Color baseTint = Color.Lerp(Moss, Hay, patch) * .68f;
            baseTint.a = 0;
            Color tip = Color.Lerp(new Color(.32f, .55f, .085f), new Color(.75f, .69f, .21f), variation * variation);
            float height = .12f + patch * .18f + variation * .2f;
            for (int i = 0; i < 6; i++)
            {
                float angle = variation * 6 + i * 2.4f;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var side = new Vector3(-dir.z, 0, dir.x) * .046f;
                Vector3 root = p + dir * (.024f * i) - Vector3.up * .055f;
                Vector3 peak = root + Vector3.up * (height * (1 - .08f * i)) + dir * (.06f + .024f * i);
                int a = batch.Vertex(root - side, baseTint);
                batch.Vertex(root + side, baseTint);
                batch.Vertex(peak, tip);
                batch.Triangle(a, a + 1, a + 2);
            }
        }

        private static void Fir(Batch batch, Vector3 p, float size, float variation)
        {
            Color bark = new Color(.135f, .067f, .038f);
            Ring(batch, p - Vector3.up * .52f, size * .028f, bark, 0, false);
            Ring(batch, p + Vector3.up * (size * .72f), size * .012f, bark, 0, true);
            Color leaf = Color.Lerp(new Color(.022f, .115f, .102f), new Color(.115f, .255f, .08f), variation);
            if (variation > .92f) leaf = new Color(.56f, .255f, .036f);
            for (int i = 0; i < 4; i++)
            {
                float angle = variation * 6 + i * .83f;
                float radius = size * (.22f - i * .035f);
                var center = p + new Vector3(.016f * Mathf.Sin(angle), .19f + i * .158f, .012f * i) * size;
                Ring(batch, center, radius * .28f, leaf * .42f, angle, false);
                Ring(batch, center + Vector3.up * (.03f * size), radius, leaf * (.6f + .09f * i), angle, true);
                Ring(batch, center + Vector3.up * (.17f * size), radius * .57f, leaf * (1 + .12f * i), angle, true);
                int peak = batch.Vertex(center + Vector3.up * (.36f * size), leaf * 1.55f);
                for (int j = 0; j < Sides; j++)
                    batch.Triangle(peak - Sides + j, peak, peak - Sides + (j + 1) % Sides);
            }
        }

        private const int Sides = 10;
        private static void Ring(Batch batch, Vector3 center, float radius, Color tint, float phase, bool connect)
        {
            int start = batch.Points.Count;
            for (int i = 0; i < Sides; i++)
            {
                float a = i * 2 * Mathf.PI / Sides + phase;
                float lobe = i % 2 == 0 ? 1f : -.6f;
                float extent = radius * (1 + .11f * Mathf.Sin(a * 3) + .18f * lobe);
                var offset = new Vector3(Mathf.Cos(a), .10f * Mathf.Sin(4 * a) - .18f * lobe, Mathf.Sin(a)) * extent;
                batch.Vertex(center + offset, tint);
                if (!connect) continue;
                int u = start + i, v = start + (i + 1) % Sides;
                batch.Triangle(u - Sides, u, v);
                batch.Triangle(u - Sides, v, v - Sides);
            }
        }
    }
}
