using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    public static class MountainDensity
    {
        public const int CellsPerChunkAxis = 24;
        public const float Spacing = 1.5f;
        public const int Across = 28;
        public const int Layers = 17;
        public const float HalfWidth = Across * CellsPerChunkAxis * Spacing * .5f;

        // A broken ridgeline. Each segment has two altitudes and different slopes
        // on its two sides. Ridge coordinates are in metres, relative to the centre.
        private static float Ridge(float x, float z, float ax, float az, float ah,
            float bx, float bz, float bh, float left, float right)
        {
            float dx = bx - ax, dz = bz - az;
            float t = Mathf.Clamp01(((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz));
            float u = x - ax - t * dx, v = z - az - t * dz;
            float side = (dx * v - dz * u) / Mathf.Sqrt(dx * dx + dz * dz);
            float fall = side > 0 ? left : right;
            float endSquared = Mathf.Max(0, u * u + v * v - side * side);
            return Mathf.Lerp(ah, bh, t) - Mathf.Sqrt(fall * fall * side * side + 3 * endSquared + 80);
        }

        public static float Height(float x, float z, int seed)
        {
            float broad = Mathf.PerlinNoise(seed + x * .006f, seed + z * .006f) - .5f;
            float folds = Mathf.PerlinNoise(seed - z * .017f, seed + x * .012f) - .5f;
            float detail = Mathf.PerlinNoise(seed + x * .067f, seed - z * .067f) - .5f;
            float u = x + 66 * broad + 17 * folds;
            float v = z + 43 * folds + 10 * detail;
            float spine = Ridge(u,v, -350,48,140, -130,95,434, 1.3f,1.65f);
            spine = Mathf.Max(spine, Ridge(u,v, -130,95,434, -38,52,528, 1.16f,2.4f));
            spine = Mathf.Max(spine, Ridge(u,v, -38,52,528, 78,94,474, 1.25f,2.1f));
            spine = Mathf.Max(spine, Ridge(u,v, 78,94,474, 306,38,195, 1.3f,1.72f));
            spine = Mathf.Max(spine, Ridge(u,v, 88,68,413, 201,8,368, 2.45f,2.1f));
            float west = Ridge(u,v, -85,42,390, -234,-245,114, 1.3f,1.72f);
            float east = Ridge(u,v, 116,54,351, 254,-182,207, 1.55f,1.36f);
            float spur = Ridge(u,v, 6,-30,308, 89,-316,86, 1.8f,1.45f);
            float crest = Mathf.Max(spine, Mathf.Max(west, Mathf.Max(east, spur)));
            float skirt = 432 - Mathf.Sqrt(u * u + v * v);
            float foothills = .42f * skirt + 42 * broad + 25 * folds;
            float ribs = Mathf.Abs(Mathf.PerlinNoise(seed + u * .026f, v * .018f) - .5f);
            float scree = Mathf.PerlinNoise(x * .19f, z * .19f + seed) - .5f;
            float rock = Mathf.Max(crest + 36 * folds, foothills) + 12 * detail + 3 * scree;
            rock += Mathf.SmoothStep(0, 1, rock / 150) * (12 - 68 * ribs);
            // Keep the entire footprint inside the bare valley floor.
            float edge = 429 + 24 * broad + 9 * folds - Mathf.Sqrt(x * x + z * z);
            float apron = edge * .37f + 6 * detail + 1.8f * scree;
            return Mathf.Min(Mathf.Max(rock, apron), edge * 1.55f);
        }
    }
}
