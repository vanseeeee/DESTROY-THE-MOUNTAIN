using System;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Editor
{
    internal static class ValleySmokeTest
    {
        [MenuItem("Tools/Destroy the Mountain/Test valley geometry")]
        public static void Check()
        {
            var ground = ValleyBuilder.Ground();
            try
            {
                Validate(ground, true);
                int batches = 0, triangles = 0;
                foreach (var mesh in ValleyBuilder.Vegetation(ground))
                {
                    try
                    {
                        triangles += Validate(mesh, false);
                        batches++;
                    }
                    finally { UnityEngine.Object.DestroyImmediate(mesh); }
                }
                if (batches == 0) throw new Exception("No vegetation generated.");
                Debug.Log($"Valley OK. {batches} vegetation meshes, {triangles} vegetation triangles.");
            }
            finally { UnityEngine.Object.DestroyImmediate(ground); }
        }

        private static int Validate(Mesh mesh, bool ground)
        {
            Vector3[] points = mesh.vertices;
            int[] indices = mesh.triangles;
            if (indices.Length == 0 || mesh.colors.Length != points.Length)
                throw new Exception($"Missing geometry or colors in {mesh.name}");
            foreach (Vector3 p in points)
            {
                float radiusSquared = p.x * p.x + p.z * p.z;
                if (!ground && radiusSquared < 444 * 444) throw new Exception($"Plant inside mountain in {mesh.name}");
                if (ground && radiusSquared <= 447 * 447 && p.y != 0) throw new Exception("Uneven tunnel floor");
            }
            for (int i = 0; i < indices.Length; i += 3)
            {
                Vector3 a = points[indices[i]];
                Vector3 cross = Vector3.Cross(points[indices[i + 1]] - a, points[indices[i + 2]] - a);
                if (!(cross.sqrMagnitude > 0) || (ground && cross.y <= 0))
                    throw new Exception($"Invalid triangle in {mesh.name} at {i / 3}");
            }
            return indices.Length / 3;
        }
    }
}
