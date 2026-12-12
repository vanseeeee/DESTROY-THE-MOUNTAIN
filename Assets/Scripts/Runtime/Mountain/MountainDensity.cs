using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    public static class MountainDensity
    {
        // Overlapping glacial peaks, tapering into the meadow before the grid edge.
        public static float Height(float x, float z, int seed)
        {
            float broad = Mathf.PerlinNoise((x + seed) * .09f, (z - seed) * .09f) - .5f;
            float detail = Mathf.PerlinNoise((x - seed) * .24f, (z + seed) * .24f) - .5f;
            float u = x + 3f * broad;
            float v = z + 2f * detail;
            float crest = Peak(u + 4, v - 4, 17, 20, 35);
            crest = Blend(crest, Peak(u - 9, v, 12, 19, 26));
            crest = Blend(crest, Peak(u + 11, v + 6, 12, 14, 19));
            float skirt = 27f - Mathf.Sqrt(x * x + z * z);
            // Eroded shelves expose stone faces along the approach from the meadow.
            float ledge = skirt + 2.2f * broad + detail + 1.2f * Mathf.Sin(.41f * x + .18f * z);
            float slope = .21f * skirt + 3.8f * Mathf.SmoothStep(0, 1, (ledge - 1) / 2.4f)
                + 4.2f * Mathf.SmoothStep(0, 1, (ledge - 8) / 3);
            float height = Blend(crest + 5f * broad, slope + 1.6f * broad) + 1.6f * detail;
            return Mathf.Min(height, (skirt + 2f * broad) * 1.6f);
        }

        private static float Peak(float x, float z, float width, float depth, float height)
        {
            x /= width;
            z /= depth;
            return height * (1f - Mathf.Sqrt(.009f + x * x + z * z));
        }

        private static float Blend(float a, float b)
        {
            float overlap = Mathf.Max(0, 4f - Mathf.Abs(a - b));
            return Mathf.Max(a, b) + overlap * overlap / 16f;
        }

        // Keep the linear band wide enough for gradients across steep faces,
        // but cap density so a strike also works under a tall roof.
        public static float Sample(float height, float y, float spacing) =>
            Mathf.Clamp((height - y) * .42f, -spacing, spacing);
    }
}
