using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    public static class MountainDensity
    {
        // Positive = solid, negative = empty.
        public static float Evaluate(Vector3 p, int seed)
        {
            float normalizedX = p.x / 27f;
            float normalizedZ = p.z / 27f;
            float radial = Mathf.Sqrt(normalizedX * normalizedX + normalizedZ * normalizedZ);
            float mountainHeight = 2f + 27f * Mathf.Pow(Mathf.Clamp01(1f - radial), 1.5f);
            float ridges = (Mathf.PerlinNoise((p.x + seed) * 0.055f, (p.z + seed) * 0.055f) - .5f) * 5f;
            mountainHeight += ridges * Mathf.Clamp01(1.3f - radial);
            return Mathf.Min(mountainHeight - p.y, (28f - Mathf.Abs(p.x)), (28f - Mathf.Abs(p.z)));
        }
    }
}
