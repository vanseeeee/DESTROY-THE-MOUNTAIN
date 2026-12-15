using System;
using DestroyTheMountain.Player;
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
                foreach (var site in new[] { new CaveSites().Pool(17,14), new CaveSites().Pool(12,10),
                    new CaveSites().Fossil(),new CaveSites().Bunker(),new CaveSites().Saucer() })
                {
                    try { Validate(site,false,false); }
                    finally { UnityEngine.Object.DestroyImmediate(site); }
                }
                var cascade = ValleyBuilder.Cascade(ground);
                try
                {
                    Validate(cascade,false);
                    if (cascade.bounds.size.y < 12 || cascade.bounds.size.x < 40)
                        throw new Exception("Missing lake or waterfall.");
                }
                finally { UnityEngine.Object.DestroyImmediate(cascade); }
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

        [MenuItem("Tools/Destroy the Mountain/Test crawler geometry")]
        private static void CheckCrawler()
        {
            Bounds CheckPart(Mesh part)
            {
                try
                {
                    int triangles = Validate(part,false,false);
                    Debug.Log($"{part.name} OK. {triangles} triangles.");
                    return part.bounds;
                }
                finally { UnityEngine.Object.DestroyImmediate(part); }
            }

            CheckPart(new RigBuilder().Garage());
            CheckPart(new RigBuilder().Chassis());
            Bounds bit=CheckPart(new RigBuilder().Rotor());
            Bounds rod=CheckPart(new RigBuilder().Spindle());
            float reach=DrillCrawler.Mount.z+bit.max.z;
            if (Mathf.Abs(reach-DrillCrawler.TipReach)>.001f)
                throw new Exception("Cutter tip and contact sweep differ by more than 1 mm.");
            if (rod.min.z+DrillCrawler.Stroke>=0 || rod.max.z<bit.min.z)
                throw new Exception("Spindle detaches at full extension.");
            CheckPart(new RigBuilder().Belts());
            CheckPart(new RigBuilder().Drone());
            CheckPart(new RigBuilder().Emitter(false));
            CheckPart(new RigBuilder().Emitter(true));
            CheckPart(new RigBuilder().Console());
            CheckPart(new RigBuilder().Pointer());
            CheckPart(new RigBuilder().Stick());
            for (int i=0;i<10;i++) CheckPart(new RigBuilder().Digit(i));
        }

        private static int Validate(Mesh mesh, bool ground, bool inValley = true)
        {
            Vector3[] points = mesh.vertices;
            int[] indices = mesh.triangles;
            Color[] colors = mesh.colors;
            if (indices.Length == 0 || colors.Length != points.Length)
                throw new Exception($"Missing geometry or colors in {mesh.name}");
            if (mesh.name.StartsWith("Grass_"))
            {
                bool anchored = false, flexible = false, tip = false;
                foreach (Color color in colors)
                {
                    anchored |= color.a == 0;
                    flexible |= color.a > 0 && color.a < 1;
                    tip |= color.a == 1;
                }
                if (!anchored || !flexible || !tip)
                    throw new Exception($"Missing blade wind weights in {mesh.name}");
            }
            foreach (Vector3 p in points)
            {
                float radiusSquared = p.x * p.x + p.z * p.z;
                if (inValley && !ground && radiusSquared < 444 * 444) throw new Exception($"Plant inside mountain in {mesh.name}");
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
